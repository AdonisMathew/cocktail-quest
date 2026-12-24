using CocktailQuest.Api.Models;

namespace CocktailQuest.Api.Dtos.Catalogo;

/// <summary>
/// Un cóctel dentro del listado: lo necesario para mostrar la tarjeta, sin ingredientes ni pasos.
/// </summary>
public class CoctelResumenResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public Dificultad Dificultad { get; set; }
    public MetodoPreparacion Metodo { get; set; }
    public TipoVaso Vaso { get; set; }
}
