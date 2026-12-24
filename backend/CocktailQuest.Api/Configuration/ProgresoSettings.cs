namespace CocktailQuest.Api.Configuration;

/// <summary>
/// Configuración de los niveles. Se lee de la sección "Progreso" de appsettings.
/// </summary>
public class ProgresoSettings
{
    public const string SectionName = "Progreso";

    /// <summary>
    /// XP que cuesta pasar del nivel 1 al 2. Cada nivel siguiente cuesta esto mismo de más:
    /// con 20, pasar al 2 cuesta 20, al 3 cuesta 40, al 4 cuesta 60...
    /// Más alto = se sube de nivel más lento.
    /// </summary>
    public int XpBase { get; set; } = 20;
}
