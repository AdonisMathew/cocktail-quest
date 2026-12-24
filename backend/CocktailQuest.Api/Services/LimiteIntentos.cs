using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using CocktailQuest.Api.Configuration;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace CocktailQuest.Api.Services;

/// <summary>
/// Frena a quien prueba muchas contraseñas o crea muchos usuarios desde una misma dirección (IP).
/// Los intentos se cuentan en la memoria de la API: se olvidan cuando se reinicia o se duerme.
/// </summary>
public static class LimiteIntentos
{
    /// <summary>Nombres para usar con [EnableRateLimiting] en los endpoints.</summary>
    public const string Login = "login";
    public const string Registro = "registro";

    public static IServiceCollection AddLimiteIntentos(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddOptions<LimiteIntentosSettings>()
            .Bind(configuracion.GetSection(LimiteIntentosSettings.SectionName))
            .Validate(s => s.Login.EsValido && s.Registro.EsValido,
                "En 'LimiteIntentos', 'Rafaga' y 'SegundosPorIntento' tienen que ser 1 o más.")
            .ValidateOnStart();

        return services.AddRateLimiter(opciones =>
        {
            opciones.AddPolicy(Login, contexto => FrascoPorIp(contexto, s => s.Login));
            opciones.AddPolicy(Registro, contexto => FrascoPorIp(contexto, s => s.Registro));
            opciones.OnRejected = ResponderDemasiadosIntentosAsync;
        });
    }

    /// <summary>
    /// A quién se le cuenta el intento. RemoteIpAddress ya es la IP de la persona y no la de Azure:
    /// la completa ASPNETCORE_FORWARDEDHEADERS_ENABLED (ver el Dockerfile) con el último valor de la
    /// cabecera X-Forwarded-For, el único que escribe Azure. Los anteriores los puede inventar cualquiera.
    /// </summary>
    public static string Clave(IPAddress? ip)
    {
        if (ip is null)
        {
            return "sin-ip";
        }

        if (ip.IsIPv4MappedToIPv6)
        {
            ip = ip.MapToIPv4();
        }

        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            return ip.ToString();
        }

        // En IPv6 cada casa recibe millones de direcciones que comparten la primera mitad (/64).
        // Se cuenta por esa mitad: si no, alcanzaría con ir cambiando la otra.
        var bytes = ip.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes).ToString();
    }

    private static RateLimitPartition<string> FrascoPorIp(
        HttpContext contexto, Func<LimiteIntentosSettings, LimiteIntentosSettings.Limite> elegir)
    {
        var ajustes = contexto.RequestServices.GetRequiredService<IOptions<LimiteIntentosSettings>>().Value;
        var limite = elegir(ajustes);

        return RateLimitPartition.GetTokenBucketLimiter(Clave(contexto.Connection.RemoteIpAddress), _ => new()
        {
            TokenLimit = limite.Rafaga,
            TokensPerPeriod = 1,
            ReplenishmentPeriod = TimeSpan.FromSeconds(limite.SegundosPorIntento),
            // Sin fila de espera: el que se pasa recibe la respuesta en el momento.
            QueueLimit = 0
        });
    }

    private static async ValueTask ResponderDemasiadosIntentosAsync(
        OnRejectedContext contexto, CancellationToken cancelacion)
    {
        var espera = "un rato";

        if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var tiempo))
        {
            var segundos = Math.Max(1, (int)Math.Ceiling(tiempo.TotalSeconds));
            // Cabecera estándar, para que la app sepa cuánto esperar sin leer el texto.
            contexto.HttpContext.Response.Headers.RetryAfter = segundos.ToString();
            espera = segundos < 60 ? $"{segundos} segundos" : $"{(segundos + 59) / 60} min";
        }

        await Results.Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                title: $"Demasiados intentos seguidos. Esperá {espera} y probá de nuevo.")
            .ExecuteAsync(contexto.HttpContext);
    }
}
