namespace CocktailQuest.Api.Dtos.Modulos;

/// <summary>
/// Una lección dentro del listado de módulos: solo lo necesario para mostrarla en el mapa.
/// </summary>
public class LeccionResumenResponse
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public int Orden { get; set; }
    public int XpRecompensa { get; set; }

    /// <summary>Si el usuario ya la aprobó alguna vez.</summary>
    public bool Completada { get; set; }

    /// <summary>El mejor puntaje del usuario, de 0 a 100. Es null si nunca rindió el quiz.</summary>
    public int? MejorPuntaje { get; set; }
}