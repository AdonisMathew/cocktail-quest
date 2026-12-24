using CocktailQuest.Api.Models;

namespace CocktailQuest.Api.Services;

/// <summary>
/// Dónde está parado un usuario dentro de su nivel: los datos para dibujar la barra de progreso.
/// </summary>
/// <param name="Nivel">El nivel actual.</param>
/// <param name="XpNivelActual">La XP total con la que empieza el nivel actual.</param>
/// <param name="XpProximoNivel">La XP total que hay que juntar para el próximo nivel.</param>
/// <param name="XpFaltante">Cuánta XP falta para el próximo nivel.</param>
/// <param name="PorcentajeNivel">Qué parte del nivel actual ya recorrió, de 0 a 99.</param>
public record AvanceNivel(int Nivel, int XpNivelActual, int XpProximoNivel, int XpFaltante, int PorcentajeNivel);

/// <summary>
/// Lo que ganó el usuario al rendir un quiz.
/// </summary>
public record RecompensaQuiz(int XpGanada, bool SubioDeNivel);

/// <summary>
/// Las reglas de XP y niveles. No accede a la base: trabaja con los objetos ya cargados.
/// </summary>
public interface IProgresoService
{
    /// <summary>
    /// La XP total que hay que juntar para llegar a un nivel. El nivel 1 empieza en 0.
    /// </summary>
    int XpParaNivel(int nivel);

    /// <summary>
    /// El nivel que corresponde a una cantidad de XP total.
    /// </summary>
    int CalcularNivel(int xp);

    /// <summary>
    /// El nivel que corresponde a la XP y cuánto falta para el próximo.
    /// </summary>
    AvanceNivel CalcularAvance(int xp);

    /// <summary>
    /// Aplica el resultado de un quiz: actualiza el progreso en la lección y, si el usuario
    /// la completa por primera vez, le suma la XP y recalcula su nivel.
    /// Modifica los objetos que recibe; guardarlos es tarea de quien llama.
    /// </summary>
    RecompensaQuiz RegistrarQuiz(
        Usuario usuario, ProgresoLeccion progreso, Leccion leccion, ResultadoQuiz resultado, DateTime fecha);
}
