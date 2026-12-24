namespace CocktailQuest.Api.Dtos.Catalogo;

/// <summary>
/// Una categoría del catálogo con la cantidad de cócteles que tiene.
/// </summary>
public class CategoriaResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int CantidadCocteles { get; set; }
}
