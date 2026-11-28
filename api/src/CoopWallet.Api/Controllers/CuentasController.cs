using CoopWallet.Api.Common;
using CoopWallet.Application.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoopWallet.Api.Controllers;

[ApiController]
[Route("api/cuentas")]
[Authorize(Roles = Roles.Socio)]
[Produces("application/json")]
public class CuentasController(CuentaService cuentas) : ControllerBase
{
    /// <summary>Cuentas del socio autenticado con su saldo.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CuentaDto>>>> Get(CancellationToken ct) =>
        ApiResponse<IReadOnlyList<CuentaDto>>.Ok(await cuentas.GetMisCuentasAsync(User.ToUserContext(), ct));

    /// <summary>Movimientos de una cuenta propia, filtrados por fecha (yyyy-MM-dd) y paginados.</summary>
    [HttpGet("{id:guid}/movimientos")]
    public async Task<ActionResult<ApiResponse<PagedResult<MovimientoDto>>>> Movimientos(
        Guid id, [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        ApiResponse<PagedResult<MovimientoDto>>.Ok(await cuentas.GetMovimientosAsync(User.ToUserContext(), id, desde, hasta, page, pageSize, ct));
}
