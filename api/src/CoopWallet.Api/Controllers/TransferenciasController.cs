using CoopWallet.Api.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoopWallet.Api.Controllers;

[ApiController]
[Route("api/transferencias")]
[Authorize(Roles = Roles.Socio)]
[Produces("application/json")]
public class TransferenciasController(TransferenciaService service) : ControllerBase
{
    /// <summary>Genera un OTP de 6 dígitos (vigencia 5 min) y lo envía al correo del socio.</summary>
    [HttpPost("otp")]
    public async Task<ActionResult<ApiResponse<OtpEnviadoDto>>> Otp(CancellationToken ct) =>
        ApiResponse<OtpEnviadoDto>.Ok(await service.SolicitarOtpAsync(User.ToUserContext(), ct));

    /// <summary>Consulta cuánto puede transferir hoy (límite diario L 10,000).</summary>
    [HttpGet("limite")]
    public async Task<ActionResult<ApiResponse<LimiteDiarioDto>>> Limite(CancellationToken ct) =>
        ApiResponse<LimiteDiarioDto>.Ok(await service.GetLimiteDiarioAsync(User.ToUserContext(), ct));

    /// <summary>Valida que la cuenta destino exista y muestra el titular (enmascarado).</summary>
    [HttpGet("destinatario/{numeroCuenta}")]
    public async Task<ActionResult<ApiResponse<DestinatarioDto>>> Destinatario(string numeroCuenta, CancellationToken ct) =>
        ApiResponse<DestinatarioDto>.Ok(await service.BuscarDestinatarioAsync(User.ToUserContext(), numeroCuenta, ct));

    /// <summary>Ejecuta la transferencia. Requiere OTP y el encabezado Idempotency-Key (un GUID por intento de transferencia).
    /// Repetir la misma clave devuelve 200 con la transferencia original sin volver a debitar.</summary>
    [HttpPost]
    [ProducesResponseType<ApiResponse<TransferenciaDto>>(201)]
    [ProducesResponseType<ApiResponse<TransferenciaDto>>(200)]
    [ProducesResponseType<ApiResponse<object>>(422)]
    public async Task<IActionResult> Transferir(
        CrearTransferenciaRequest req, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken ct)
    {
        var (dto, creada) = await service.TransferirAsync(User.ToUserContext(), req, idempotencyKey ?? "", ct);
        var body = ApiResponse<TransferenciaDto>.Ok(dto, creada ? "Transferencia realizada." : "Transferencia ya procesada (idempotente).");
        return creada ? CreatedAtAction(nameof(Get), new { id = dto.Id }, body) : Ok(body);
    }

    /// <summary>Detalle de una transferencia (para el comprobante PDF).</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<TransferenciaDto>>> Get(Guid id, CancellationToken ct) =>
        ApiResponse<TransferenciaDto>.Ok(await service.GetAsync(User.ToUserContext(), id, ct));
}
