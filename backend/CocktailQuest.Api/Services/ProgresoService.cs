using CocktailQuest.Api.Configuration;
using CocktailQuest.Api.Models;
using Microsoft.Extensions.Options;

namespace CocktailQuest.Api.Services;

public class ProgresoService : IProgresoService
{
    private readonly ProgresoSettings _settings;

    public ProgresoService(IOptions<ProgresoSettings> options)
    {
        _settings = options.Value;
    }

    // Pasar del nivel n al n+1 cuesta XpBase × n. Sumando desde el nivel 1:
    // XpBase × (1 + 2 + ... + (n - 1)) = XpBase × n × (n - 1) / 2.
    // Con XpBase = 20: nivel 2 a los 20, nivel 3 a los 60, nivel 4 a los 120, nivel 5 a los 200.
    public int XpParaNivel(int nivel)
    {
        if (nivel < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(nivel), "Los niveles empiezan en 1.");
        }

        return _settings.XpBase * (nivel * (nivel - 1) / 2);
    }

    public int CalcularNivel(int xp)
    {
        // Sube de a un nivel mientras la XP alcance para el siguiente.
        var nivel = 1;
        while (xp >= XpParaNivel(nivel + 1))
        {
            nivel++;
        }

        return nivel;
    }

    public AvanceNivel CalcularAvance(int xp)
    {
        var nivel = CalcularNivel(xp);
        var inicio = XpParaNivel(nivel);
        var proximo = XpParaNivel(nivel + 1);

        // División entera: redondea para abajo, así nunca muestra 100 % antes de subir de nivel.
        var porcentaje = (xp - inicio) * 100 / (proximo - inicio);

        return new AvanceNivel(nivel, inicio, proximo, proximo - xp, porcentaje);
    }

    public RecompensaQuiz RegistrarQuiz(
        Usuario usuario, ProgresoLeccion progreso, Leccion leccion, ResultadoQuiz resultado, DateTime fecha)
    {
        // El mejor puntaje solo puede subir.
        progreso.MejorPuntaje = Math.Max(progreso.MejorPuntaje, resultado.Puntaje);

        // La XP se gana una sola vez por lección: la primera vez que se aprueba.
        // Si no, alcanzaría con repetir la lección más fácil para subir de nivel.
        if (!resultado.Aprobado || progreso.Completada)
        {
            return new RecompensaQuiz(XpGanada: 0, SubioDeNivel: false);
        }

        progreso.Completada = true;
        progreso.FechaCompletado = fecha;

        var nivelAnterior = usuario.Nivel;
        usuario.Xp += leccion.XpRecompensa;
        usuario.Nivel = CalcularNivel(usuario.Xp);

        return new RecompensaQuiz(leccion.XpRecompensa, SubioDeNivel: usuario.Nivel > nivelAnterior);
    }
}
