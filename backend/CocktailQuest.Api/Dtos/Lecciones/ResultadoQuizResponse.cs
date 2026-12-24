using CocktailQuest.Api.Models;
using CocktailQuest.Api.Services;

namespace CocktailQuest.Api.Dtos.Lecciones;

/// <summary>
/// El resultado de rendir un quiz: el puntaje de este intento y cómo quedaron el progreso en la lección,
/// la XP y el nivel.
/// </summary>
public class ResultadoQuizResponse
{
    public int IntentoId { get; set; }
    public int Correctas { get; set; }
    public int Total { get; set; }

    /// <summary>Puntaje de este intento, de 0 a 100.</summary>
    public int Puntaje { get; set; }

    /// <summary>Si este intento llegó al puntaje mínimo para aprobar.</summary>
    public bool Aprobado { get; set; }

    /// <summary>Si la lección está completada (alcanza con haberla aprobado alguna vez).</summary>
    public bool LeccionCompletada { get; set; }

    /// <summary>El mejor puntaje del usuario en esta lección, contando este intento.</summary>
    public int MejorPuntaje { get; set; }

    /// <summary>XP ganada con este intento. Es 0 si no aprobó o si la lección ya estaba completada.</summary>
    public int XpGanada { get; set; }

    /// <summary>La XP total del usuario, contando la de este intento.</summary>
    public int XpTotal { get; set; }

    /// <summary>El nivel del usuario después de este intento.</summary>
    public int Nivel { get; set; }

    /// <summary>Si subió de nivel con este intento (para mostrar el festejo).</summary>
    public bool SubioDeNivel { get; set; }

    public List<CorreccionPreguntaResponse> Preguntas { get; set; } = new();

    public static ResultadoQuizResponse Desde(
        int intentoId,
        ResultadoQuiz resultado,
        ProgresoLeccion progreso,
        RecompensaQuiz recompensa,
        Usuario usuario) => new()
    {
        IntentoId = intentoId,
        Correctas = resultado.Correctas,
        Total = resultado.Total,
        Puntaje = resultado.Puntaje,
        Aprobado = resultado.Aprobado,
        LeccionCompletada = progreso.Completada,
        MejorPuntaje = progreso.MejorPuntaje,
        XpGanada = recompensa.XpGanada,
        XpTotal = usuario.Xp,
        Nivel = usuario.Nivel,
        SubioDeNivel = recompensa.SubioDeNivel,
        Preguntas = resultado.Detalle
            .Select(d => CorreccionPreguntaResponse.Desde(d))
            .ToList()
    };
}