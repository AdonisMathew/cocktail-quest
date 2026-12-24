using CocktailQuest.Api.Services;

namespace CocktailQuest.Api.Dtos.Usuarios;

/// <summary>
/// El progreso general del usuario: su XP, su nivel, cuánto le falta para el próximo
/// y cuántas lecciones completó.
/// </summary>
public class ProgresoUsuarioResponse
{
    /// <summary>La XP total del usuario.</summary>
    public int Xp { get; set; }

    public int Nivel { get; set; }

    /// <summary>La XP total con la que empieza el nivel actual.</summary>
    public int XpNivelActual { get; set; }

    /// <summary>La XP total que hay que juntar para el próximo nivel.</summary>
    public int XpProximoNivel { get; set; }

    /// <summary>Cuánta XP falta para el próximo nivel.</summary>
    public int XpFaltante { get; set; }

    /// <summary>Qué parte del nivel actual ya recorrió, de 0 a 99. Sirve directo para una barra.</summary>
    public int PorcentajeNivel { get; set; }

    public int LeccionesCompletadas { get; set; }
    public int LeccionesTotales { get; set; }

    public static ProgresoUsuarioResponse Desde(
        int xp, AvanceNivel avance, int leccionesCompletadas, int leccionesTotales) => new()
    {
        Xp = xp,
        Nivel = avance.Nivel,
        XpNivelActual = avance.XpNivelActual,
        XpProximoNivel = avance.XpProximoNivel,
        XpFaltante = avance.XpFaltante,
        PorcentajeNivel = avance.PorcentajeNivel,
        LeccionesCompletadas = leccionesCompletadas,
        LeccionesTotales = leccionesTotales
    };
}
