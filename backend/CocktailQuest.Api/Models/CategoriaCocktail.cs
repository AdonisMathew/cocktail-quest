namespace CocktailQuest.Api.Models;

/// <summary>Agrupa los cócteles del catálogo (por ejemplo: "Clásicos", "Tiki", "Sours").</summary>
public class CategoriaCocktail
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;

    public List<Cocktail> Cocktails { get; set; } = new();
}
