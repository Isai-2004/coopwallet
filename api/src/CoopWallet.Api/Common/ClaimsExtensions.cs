using System.Security.Claims;
using CoopWallet.Application.Common;
using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;

namespace CoopWallet.Api.Common;

public static class ClaimsExtensions
{
    /// <summary>Construye el contexto del usuario autenticado a partir de los claims del JWT.</summary>
    public static UserContext ToUserContext(this ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue("sub");
        var rol = user.FindFirstValue("role");
        if (!Guid.TryParse(sub, out var id) || !Enum.TryParse<Rol>(rol, out var r))
            throw new UnauthorizedException("Token inválido.");
        Guid? socio = Guid.TryParse(user.FindFirstValue("socio_id"), out var s) ? s : null;
        return new UserContext(id, r, socio);
    }
}

public static class Roles
{
    public const string Socio = nameof(Rol.Socio);
    public const string Oficial = nameof(Rol.OficialCredito);
    public const string Admin = nameof(Rol.Administrador);
}
