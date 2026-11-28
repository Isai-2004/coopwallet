using CoopWallet.Api.Common;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoopWallet.Api.Middleware;

/// <summary>Ejecuta automáticamente el validador FluentValidation de cada argumento del endpoint (400 si falla).</summary>
public class ValidationFilter(IServiceProvider sp) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var arg in context.ActionArguments.Values.Where(a => a is not null))
        {
            var validatorType = typeof(IValidator<>).MakeGenericType(arg!.GetType());
            if (sp.GetService(validatorType) is not IValidator validator) continue;
            var result = await validator.ValidateAsync(new ValidationContext<object>(arg));
            if (!result.IsValid)
            {
                var errors = result.Errors.GroupBy(e => JsonName(e.PropertyName))
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
                context.Result = new BadRequestObjectResult(ApiResponse.Fail("Datos de entrada no válidos.", errors));
                return;
            }
        }
        await next();
    }

    private static string JsonName(string n) => string.IsNullOrEmpty(n) ? n : char.ToLowerInvariant(n[0]) + n[1..];
}
