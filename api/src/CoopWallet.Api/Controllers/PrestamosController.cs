using CoopWallet.Api.Common;
using CoopWallet.Application.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoopWallet.Api.Controllers;

[ApiController]
[Route("api/prestamos")]
[Authorize]
[Produces("application/json")]
public class PrestamosController(PrestamoService service) : ControllerBase
{
    /// <summary>Calcula la cuota mensual y la tabla de amortización. Personal: 18 % hasta 36 meses; Consumo: 15 % hasta 24 meses.</summary>
    [HttpPost("simular")]
    [Authorize(Roles = Roles.Socio + "," + Roles.Oficial)]
    public ActionResult<ApiResponse<SimulacionDto>> Simular(SimularPrestamoRequest req) =>
        ApiResponse<SimulacionDto>.Ok(service.Simular(req));

    /// <summary>El socio crea una solicitud de préstamo (queda Pendiente).</summary>
    [HttpPost("solicitudes")]
    [Authorize(Roles = Roles.Socio)]
    public async Task<IActionResult> Solicitar(CrearSolicitudRequest req, CancellationToken ct) =>
        StatusCode(201, ApiResponse<SolicitudDto>.Ok(await service.SolicitarAsync(User.ToUserContext(), req, ct), "Solicitud enviada."));

    /// <summary>Socio: sus solicitudes. Oficial / Admin: todas (filtro opcional estado=Pendiente|Aprobada|Rechazada).</summary>
    [HttpGet("solicitudes")]
    public async Task<ActionResult<ApiResponse<PagedResult<SolicitudDto>>>> Listar(
        [FromQuery] string? estado, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        ApiResponse<PagedResult<SolicitudDto>>.Ok(await service.ListarAsync(User.ToUserContext(), estado, page, pageSize, ct));

    /// <summary>Aprueba o rechaza una solicitud con comentario. Solo Oficial de créditos.</summary>
    [HttpPatch("solicitudes/{id:guid}")]
    [Authorize(Roles = Roles.Oficial)]
    public async Task<ActionResult<ApiResponse<SolicitudDto>>> Resolver(Guid id, ResolverSolicitudRequest req, CancellationToken ct) =>
        ApiResponse<SolicitudDto>.Ok(await service.ResolverAsync(User.ToUserContext(), id, req, ct));
}
