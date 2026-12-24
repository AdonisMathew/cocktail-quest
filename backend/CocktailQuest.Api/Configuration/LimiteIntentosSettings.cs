namespace CocktailQuest.Api.Configuration;

/// <summary>
/// Cuántas veces seguidas se puede intentar entrar o registrarse desde una misma dirección de internet.
/// Se lee de la sección "LimiteIntentos" de appsettings.
/// </summary>
public class LimiteIntentosSettings
{
    public const string SectionName = "LimiteIntentos";

    public Limite Login { get; set; } = new() { Rafaga = 20, SegundosPorIntento = 15 };

    public Limite Registro { get; set; } = new() { Rafaga = 20, SegundosPorIntento = 180 };

    /// <summary>
    /// Funciona como un frasco de fichas: cada intento gasta una, y el frasco se va rellenando solo.
    /// </summary>
    public class Limite
    {
        /// <summary>Fichas con el frasco lleno: los intentos que se pueden hacer de corrido.</summary>
        public int Rafaga { get; set; }

        /// <summary>Cada cuántos segundos vuelve una ficha.</summary>
        public int SegundosPorIntento { get; set; }

        public bool EsValido => Rafaga >= 1 && SegundosPorIntento >= 1;
    }
}
