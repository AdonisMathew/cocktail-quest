namespace CocktailQuest.Api.Models;

/// <summary>
/// Una receta del catálogo. Es contenido curado por nosotros y de solo lectura para los usuarios.
/// </summary>
public class Cocktail
{
    public int Id { get; set; }
    public int CategoriaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Instrucciones { get; set; } = string.Empty;  // Markdown con pasos numerados, como Leccion.Contenido.
    public Dificultad Dificultad { get; set; } = Dificultad.Facil;
    public MetodoPreparacion Metodo { get; set; } = MetodoPreparacion.Directo;
    public TipoVaso Vaso { get; set; } = TipoVaso.OldFashioned;
    public string? ImagenUrl { get; set; }  // null por ahora: las imágenes llegan más adelante.

    public CategoriaCocktail Categoria { get; set; } = null!;
    public List<IngredienteCocktail> Ingredientes { get; set; } = new();
}
