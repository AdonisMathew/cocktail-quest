using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CocktailQuest.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CocktailQuest.Api.Tests;

/// <summary>
/// El límite de intentos del registro y del login. Los pedidos van sin datos a propósito:
/// la validación los corta con 400 antes de llegar a la base, pero igual gastan un intento.
/// </summary>
public class LimiteIntentosTests
{
    private const string Login = "/api/auth/login";
    private const string Registro = "/api/auth/registro";

    [Theory]
    [InlineData(Login)]
    [InlineData(Registro)]
    public async Task AlPasarseDelLimite_Devuelve429ConCuantoEsperar(string ruta)
    {
        using var api = CrearApi();
        var cliente = api.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await PedirAsync(cliente, ruta, "203.0.113.1")).StatusCode);
        }

        var respuesta = await PedirAsync(cliente, ruta, "203.0.113.1");

        Assert.Equal(HttpStatusCode.TooManyRequests, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.InRange(respuesta.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 600);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Demasiados intentos seguidos. Esperá 10 min y probá de nuevo.",
            problema.GetProperty("title").GetString());
    }

    [Fact]
    public async Task OtraIp_TieneSusPropiosIntentos()
    {
        using var api = CrearApi();
        var cliente = api.CreateClient();
        await GastarIntentosAsync(cliente, Login, "203.0.113.1");

        Assert.Equal(HttpStatusCode.BadRequest, (await PedirAsync(cliente, Login, "203.0.113.2")).StatusCode);
    }

    [Fact]
    public async Task InventarLaIp_NoSaltaElLimite()
    {
        // Azure agrega la IP real al final de lo que haya mandado el cliente.
        using var api = CrearApi();
        var cliente = api.CreateClient();
        await GastarIntentosAsync(cliente, Login, "203.0.113.1");

        var respuesta = await PedirAsync(cliente, Login, "198.51.100.77, 203.0.113.1");

        Assert.Equal(HttpStatusCode.TooManyRequests, respuesta.StatusCode);
    }

    [Fact]
    public async Task GastarElLogin_NoFrenaElRegistroNiElResto()
    {
        using var api = CrearApi();
        var cliente = api.CreateClient();
        await GastarIntentosAsync(cliente, Login, "203.0.113.1");

        Assert.Equal(HttpStatusCode.BadRequest, (await PedirAsync(cliente, Registro, "203.0.113.1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/health")).StatusCode);
    }

    [Theory]
    [InlineData("203.0.113.1", "203.0.113.1")]
    [InlineData("::ffff:203.0.113.1", "203.0.113.1")] // la misma IPv4, escrita como IPv6
    [InlineData("2001:db8:1:2:3:4:5:6", "2001:db8:1:2::")]
    [InlineData("2001:db8:1:2:ffff::1", "2001:db8:1:2::")] // misma casa que la anterior
    [InlineData("2001:db8:1:3::1", "2001:db8:1:3::")]
    public void Clave_AgrupaPorConexion(string ip, string esperada)
    {
        Assert.Equal(esperada, LimiteIntentos.Clave(IPAddress.Parse(ip)));
    }

    /// <summary>La API con 3 intentos, y como corre en Azure: detrás de un intermediario.</summary>
    private static WebApplicationFactory<Program> CrearApi() =>
        new ApiDePrueba().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ForwardedHeaders_Enabled", "true");
            foreach (var limite in new[] { "Login", "Registro" })
            {
                builder.UseSetting($"LimiteIntentos:{limite}:Rafaga", "3");
                builder.UseSetting($"LimiteIntentos:{limite}:SegundosPorIntento", "600");
            }
        });

    private static async Task GastarIntentosAsync(HttpClient cliente, string ruta, string ip)
    {
        for (var i = 0; i < 3; i++)
        {
            await PedirAsync(cliente, ruta, ip);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await PedirAsync(cliente, ruta, ip)).StatusCode);
    }

    private static Task<HttpResponseMessage> PedirAsync(HttpClient cliente, string ruta, string ip)
    {
        var pedido = new HttpRequestMessage(HttpMethod.Post, ruta) { Content = JsonContent.Create(new { }) };
        pedido.Headers.Add("X-Forwarded-For", ip);
        return cliente.SendAsync(pedido);
    }
}
