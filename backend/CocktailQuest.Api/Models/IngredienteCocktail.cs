namespace CocktailQuest.Api.Models;

/// <summary>Un ingrediente de una receta, con su cantidad como texto ("45 ml", "2 dashes", "a gusto").</summary>
public class IngredienteCocktail
{
    public int Id { get; set; }
    public int CocktailId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Cantidad { get; set; } = string.Empty;

    public Cocktail Cocktail { get; set; } = null!;
}
