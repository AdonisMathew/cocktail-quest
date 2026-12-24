using CocktailQuest.Api.Data;
using CocktailQuest.Api.Dtos.Catalogo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CocktailQuest.Api.Controllers;

/// <summary>
/// Categorías del catálogo de cócteles. Todos los endpoints requieren token.
/// </summary>
[ApiController]
[Route("api/categorias")]
[Authorize]
[Produces("application/json")]
public class CategoriasController : ControllerBase
{
    private readonly CocktailQuestContext _context;

    public CategoriasController(CocktailQuestContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Lista las categorías por nombre, cada una con la cantidad de cócteles que tiene.
    /// </summary>
    /// <response code="200">Categorías ordenadas por nombre.</response>
    /// <response code="401">Falta el token o no es válido.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<CategoriaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<CategoriaResponse>>> Listar()
    {
        // Cocktails.Count() dentro del Select se traduce a un COUNT en SQL:
        // no trae los cócteles a memoria para contarlos.
        var categorias = await _context.CategoriasCocktail
            .OrderBy(c => c.Nombre)
            .Select(c => new CategoriaResponse
            {
                Id = c.Id,
                Nombre = c.Nombre,
                CantidadCocteles = c.Cocktails.Count()
            })
            .ToListAsync();

        return categorias;
    }
}
