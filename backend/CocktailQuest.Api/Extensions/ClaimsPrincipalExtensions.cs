using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CocktailQuest.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// El Id del usuario dueño del token. Viaja en el claim "sub" (subject), que pone TokenService.
    /// Devuelve false si falta o no es un número.
    /// </summary>
    public static bool TryObtenerUsuarioId(this ClaimsPrincipal usuario, out int usuarioId) =>
        int.TryParse(usuario.FindFirstValue(JwtRegisteredClaimNames.Sub), out usuarioId);
}
