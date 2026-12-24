using CocktailQuest.Api.Data;
using CocktailQuest.Api.Dtos.Usuarios;
using CocktailQuest.Api.Extensions;
using CocktailQuest.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CocktailQuest.Api.Controllers;

/// <summary>
/// Datos del usuario autenticado. Todos los endpoints requieren token.
/// </summary>
[ApiController]
[Route("api/usuarios")]
[Authorize]
[Produces("application/json")]
public class UsuariosController : ControllerBase
{
    private readonly CocktailQuestContext _context;
    private readonly IProgresoService _progresoService;

    public UsuariosController(CocktailQuestContext context, IProgresoService progresoService)
    {
        _context = context;
        _progresoService = progresoService;
    }

    /// <summary>
    /// Devuelve el perfil del usuario dueño del token.
    /// </summary>
    /// <response code="200">Perfil del usuario.</response>
    /// <response code="401">Falta el token o no es válido.</response>
    /// <response code="404">El usuario del token ya no existe.</response>
    [HttpGet("me")]
    [ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioResponse>> ObtenerPerfil()
    {
        if (!User.TryObtenerUsuarioId(out var usuarioId))
        {
            return Unauthorized();
        }

        var usuario = await _context.Usuarios
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == usuarioId);

        if (usuario is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "El usuario no existe.");
        }

        return UsuarioResponse.Desde(usuario);
    }

    /// <summary>
    /// Devuelve el progreso del usuario dueño del token: XP, nivel, cuánto falta para el
    /// próximo y lecciones completadas.
    /// </summary>
    /// <response code="200">Progreso del usuario.</response>
    /// <response code="401">Falta el token o no es válido.</response>
    /// <response code="404">El usuario del token ya no existe.</response>
    [HttpGet("me/progreso")]
    [ProducesResponseType(typeof(ProgresoUsuarioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProgresoUsuarioResponse>> ObtenerProgreso()
    {
        if (!User.TryObtenerUsuarioId(out var usuarioId))
        {
            return Unauthorized();
        }

        // Solo hace falta la XP. Es int? para distinguir "tiene 0" de "el usuario no existe".
        var xp = await _context.Usuarios
            .Where(u => u.Id == usuarioId)
            .Select(u => (int?)u.Xp)
            .SingleOrDefaultAsync();

        if (xp is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "El usuario no existe.");
        }

        var completadas = await _context.ProgresosLeccion
            .CountAsync(p => p.UsuarioId == usuarioId && p.Completada);
        var totales = await _context.Lecciones.CountAsync();

        var avance = _progresoService.CalcularAvance(xp.Value);

        return ProgresoUsuarioResponse.Desde(xp.Value, avance, completadas, totales);
    }
}
