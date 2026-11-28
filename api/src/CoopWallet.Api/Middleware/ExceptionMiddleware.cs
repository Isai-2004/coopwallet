using CoopWallet.Api.Common;
using CoopWallet.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoopWallet.Api.Middleware;

/// <summary>Manejo global de excepciones: traduce las excepciones de dominio a códigos HTTP estándar.</summary>
public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await next(ctx);
        }
        catch (Exception ex)
        {
            var (status, message) = ex switch
            {
                DomainException => (StatusCodes.Status422UnprocessableEntity, ex.Message),
                NotFoundException => (StatusCodes.Status404NotFound, ex.Message),
                ForbiddenException => (StatusCodes.Status403Forbidden, ex.Message),
                UnauthorizedException => (StatusCodes.Status401Unauthorized, ex.Message),
                ConflictException => (StatusCodes.Status409Conflict, ex.Message),
                AccountLockedException => (StatusCodes.Status423Locked, ex.Message),
                DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "El saldo cambió durante la operación. Intente de nuevo."),
                DbUpdateException => (StatusCodes.Status409Conflict, "La operación entra en conflicto con datos existentes (posible solicitud duplicada)."),
                _ => (StatusCodes.Status500InternalServerError, "Ocurrió un error inesperado.")
            };
            if (status == 500) logger.LogError(ex, "Error no controlado");
            if (ctx.Response.HasStarted) throw;
            ctx.Response.Clear();
            ctx.Response.StatusCode = status;
            await ctx.Response.WriteAsJsonAsync(ApiResponse.Fail(message));
        }
    }
}
