using CocktailQuest.Api.Data;
using CocktailQuest.Api.Dtos.Catalogo;
using CocktailQuest.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CocktailQuest.Api.Controllers;

/// <summary>
/// Catálogo de cócteles: listado con filtros y receta completa. Todos los endpoints requieren token.
/// </summary>
[ApiController]
[Route("api/cocteles")]
[Authorize]
[Produces("application/json")]
public class CoctelesController : ControllerBase
{
    private readonly CocktailQuestContext _context;

    public CoctelesController(CocktailQuestContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Lista los cócteles por nombre. Los filtros son opcionales y se pueden combinar.
    /// </summary>
    /// <param name="categoriaId">Solo los cócteles de esa categoría.</param>
    /// <param name="dificultad">Solo los de esa dificultad: Facil, Media o Dificil (sin distinguir mayúsculas).</param>
    /// <param name="busqueda">Texto a buscar en el nombre del cóctel o en sus ingredientes, sin distinguir mayúsculas.</param>
    /// <response code="200">Los cócteles que cumplen los filtros (puede ser una lista vacía).</response>
    /// <response code="400">La dificultad no es un valor válido.</response>
    /// <response code="401">Falta el token o no es válido.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<CoctelResumenResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<CoctelResumenResponse>>> Listar(
        [FromQuery] int? categoriaId,
        [FromQuery] string? dificultad,
        [FromQuery] string? busqueda)
    {
        // IQueryable: cada Where se suma a la consulta, pero nada viaja a la base
        // hasta el ToListAsync del final. Así los filtros terminan en un solo SELECT.
        var consulta = _context.Cocktails.AsQueryable();

        if (categoriaId is not null)
        {
            consulta = consulta.Where(c => c.CategoriaId == categoriaId);
        }

        if (!string.IsNullOrWhiteSpace(dificultad))
        {
            if (!TryParseDificultad(dificultad, out var valor))
            {
                ModelState.AddModelError(nameof(dificultad),
                    $"La dificultad \"{dificultad}\" no existe. Valores válidos: {string.Join(", ", Enum.GetNames<Dificultad>())}.");
                return ValidationProblem(ModelState);
            }

            consulta = consulta.Where(c => c.Dificultad == valor);
        }

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            // ToLower de los dos lados = buscar sin distinguir mayúsculas ("CAMPARI" encuentra "Campari").
            var texto = busqueda.Trim().ToLower();
            consulta = consulta.Where(c =>
                c.Nombre.ToLower().Contains(texto) ||
                c.Ingredientes.Any(i => i.Nombre.ToLower().Contains(texto)));
        }

        var cocteles = await consulta
            .OrderBy(c => c.Nombre)
            .Select(c => new CoctelResumenResponse
            {
                Id = c.Id,
                Nombre = c.Nombre,
                CategoriaId = c.CategoriaId,
                Categoria = c.Categoria.Nombre,
                Dificultad = c.Dificultad,
                Metodo = c.Metodo,
                Vaso = c.Vaso
            })
            .ToListAsync();

        return cocteles;
    }

    /// <summary>
    /// Devuelve la receta completa de un cóctel: ingredientes, pasos, método y vaso.
    /// </summary>
    /// <param name="id">Id del cóctel.</param>
    /// <response code="200">La receta del cóctel.</response>
    /// <response code="401">Falta el token o no es válido.</response>
    /// <response code="404">No existe un cóctel con ese id.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CoctelDetalleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CoctelDetalleResponse>> Obtener(int id)
    {
        var coctel = await _context.Cocktails
            .Where(c => c.Id == id)
            .Select(c => new CoctelDetalleResponse
            {
                Id = c.Id,
                Nombre = c.Nombre,
                CategoriaId = c.CategoriaId,
                Categoria = c.Categoria.Nombre,
                Dificultad = c.Dificultad,
                Metodo = c.Metodo,
                Vaso = c.Vaso,
                Instrucciones = c.Instrucciones,
                ImagenUrl = c.ImagenUrl,
                // Por Id = en el orden en que están en el JSON, que es el orden de la receta.
                Ingredientes = c.Ingredientes
                    .OrderBy(i => i.Id)
                    .Select(i => new IngredienteResponse { Nombre = i.Nombre, Cantidad = i.Cantidad })
                    .ToList()
            })
            .SingleOrDefaultAsync();

        if (coctel is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "El cóctel no existe.");
        }

        return coctel;
    }

    /// <summary>
    /// Convierte "media" o "Media" en Dificultad.Media. Un número ("1") no vale aunque exista ese valor.
    /// </summary>
    private static bool TryParseDificultad(string texto, out Dificultad valor) =>
        Enum.TryParse(texto.Trim(), ignoreCase: true, out valor)
        && Enum.IsDefined(valor)
        && !int.TryParse(texto, out _);
}
