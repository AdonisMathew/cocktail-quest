namespace CocktailQuest.Api.Dtos.Catalogo;

/// <summary>
/// Un ingrediente de la receta con su cantidad ("45 ml", "2 dashes").
/// </summary>
public class IngredienteResponse
{
    public string Nombre { get; set; } = string.Empty;
    public string Cantidad { get; set; } = string.Empty;
}
