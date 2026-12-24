using CocktailQuest.Api.Models;

namespace CocktailQuest.Api.Dtos.Catalogo;

/// <summary>
/// La receta completa de un cóctel: ingredientes en orden, pasos, método y vaso.
/// </summary>
public class CoctelDetalleResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public Dificultad Dificultad { get; set; }
    public MetodoPreparacion Metodo { get; set; }
    public TipoVaso Vaso { get; set; }
    public string Instrucciones { get; set; } = string.Empty;
    public string? ImagenUrl { get; set; }
    public List<IngredienteResponse> Ingredientes { get; set; } = new();
}
