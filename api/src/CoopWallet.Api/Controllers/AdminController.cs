using CoopWallet.Api.Common;
using CoopWallet.Application.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoopWallet.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = Roles.Admin)]
[Produces("application/json")]
public class AdminController(AdminService service) : ControllerBase
{
    [HttpGet("socios")]
    public async Task<ActionResult<ApiResponse<PagedResult<SocioDto>>>> Socios(
        [FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        ApiResponse<PagedResult<SocioDto>>.Ok(await service.ListarSociosAsync(User.ToUserContext(), q, page, pageSize, ct));

    [HttpGet("socios/{id:guid}")]
    public async Task<ActionResult<ApiResponse<SocioDto>>> Socio(Guid id, CancellationToken ct) =>
        ApiResponse<SocioDto>.Ok(await service.GetSocioAsync(User.ToUserContext(), id, ct));

    /// <summary>Alta de socio con cuenta de ahorro y de aportaciones.</summary>
    [HttpPost("socios")]
    public async Task<IActionResult> Crear(CrearSocioRequest req, CancellationToken ct)
    {
        var dto = await service.CrearSocioAsync(User.ToUserContext(), req, ct);
        return CreatedAtAction(nameof(Socio), new { id = dto.Id }, ApiResponse<SocioDto>.Ok(dto, "Socio creado."));
    }

    [HttpPut("socios/{id:guid}")]
    public async Task<ActionResult<ApiResponse<SocioDto>>> Actualizar(Guid id, ActualizarSocioRequest req, CancellationToken ct) =>
        ApiResponse<SocioDto>.Ok(await service.ActualizarSocioAsync(User.ToUserContext(), id, req, ct));

    /// <summary>Bloquea (con motivo) o desbloquea a un socio. Bloquear revoca sus sesiones activas.</summary>
    [HttpPatch("socios/{id:guid}/bloqueo")]
    public async Task<ActionResult<ApiResponse<SocioDto>>> Bloqueo(Guid id, BloqueoRequest req, CancellationToken ct) =>
        ApiResponse<SocioDto>.Ok(await service.CambiarBloqueoAsync(User.ToUserContext(), id, req, ct));

    /// <summary>Reporte de transferencias con filtros de fecha y número de socio.</summary>
    [HttpGet("transacciones")]
    public async Task<ActionResult<ApiResponse<ReporteTransaccionesDto>>> Transacciones(
        [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, [FromQuery] string? numeroSocio,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default) =>
        ApiResponse<ReporteTransaccionesDto>.Ok(await service.ReporteTransaccionesAsync(User.ToUserContext(), desde, hasta, numeroSocio, page, pageSize, ct));
}
