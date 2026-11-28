using CoopWallet.Application.DTOs;
using FluentValidation;

namespace CoopWallet.Application.Validators;

internal static class Reglas
{
    public static IRuleBuilderOptions<T, string> PasswordSegura<T>(this IRuleBuilder<T, string> r) => r
        .NotEmpty().WithMessage("La contraseña es obligatoria.")
        .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.")
        .Matches("[A-Z]").WithMessage("La contraseña debe tener al menos una mayúscula.")
        .Matches("[a-z]").WithMessage("La contraseña debe tener al menos una minúscula.")
        .Matches("[0-9]").WithMessage("La contraseña debe tener al menos un número.");

    public static IRuleBuilderOptions<T, string> Codigo6<T>(this IRuleBuilder<T, string> r) => r
        .NotEmpty().Matches("^[0-9]{6}$").WithMessage("El código debe tener 6 dígitos.");
}

public class RegisterValidator : AbstractValidator<RegisterRequest>
{
    public RegisterValidator()
    {
        RuleFor(x => x.NumeroSocio).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Identidad).NotEmpty().Matches(@"^\d{13}$").WithMessage("La identidad debe tener 13 dígitos, sin guiones.");
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.Password).PasswordSegura();
    }
}

public class VerifyEmailValidator : AbstractValidator<VerifyEmailRequest>
{
    public VerifyEmailValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Codigo).Codigo6();
    }
}

public class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class ResetPasswordValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Codigo).Codigo6();
        RuleFor(x => x.NuevaPassword).PasswordSegura();
    }
}

public class TransferenciaValidator : AbstractValidator<CrearTransferenciaRequest>
{
    public TransferenciaValidator()
    {
        RuleFor(x => x.CuentaOrigenId).NotEmpty();
        RuleFor(x => x.NumeroCuentaDestino).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Monto).GreaterThan(0).LessThanOrEqualTo(10_000)
            .WithMessage("El monto debe ser mayor que 0 y no superar L 10,000.")
            .Must(m => decimal.Round(m, 2) == m).WithMessage("El monto admite máximo 2 decimales.");
        RuleFor(x => x.Descripcion).MaximumLength(140);
        RuleFor(x => x.CodigoOtp).Codigo6();
    }
}

public class SimularPrestamoValidator : AbstractValidator<SimularPrestamoRequest>
{
    public SimularPrestamoValidator()
    {
        RuleFor(x => x.Tipo).NotEmpty();
        RuleFor(x => x.Monto).GreaterThan(0);
        RuleFor(x => x.PlazoMeses).GreaterThan(0);
    }
}

public class CrearSolicitudValidator : AbstractValidator<CrearSolicitudRequest>
{
    public CrearSolicitudValidator()
    {
        RuleFor(x => x.Tipo).NotEmpty();
        RuleFor(x => x.Monto).GreaterThan(0);
        RuleFor(x => x.PlazoMeses).GreaterThan(0);
        RuleFor(x => x.Destino).MaximumLength(250);
    }
}

public class ResolverSolicitudValidator : AbstractValidator<ResolverSolicitudRequest>
{
    public ResolverSolicitudValidator()
    {
        RuleFor(x => x.Comentario).NotEmpty().WithMessage("El comentario es obligatorio.").MaximumLength(500);
    }
}

public class CrearSocioValidator : AbstractValidator<CrearSocioRequest>
{
    public CrearSocioValidator()
    {
        RuleFor(x => x.Identidad).NotEmpty().Matches(@"^\d{13}$").WithMessage("La identidad debe tener 13 dígitos.");
        RuleFor(x => x.NombreCompleto).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Telefono).MaximumLength(20);
        RuleFor(x => x.DepositoInicialAhorro).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DepositoInicialAportaciones).GreaterThanOrEqualTo(0);
    }
}

public class ActualizarSocioValidator : AbstractValidator<ActualizarSocioRequest>
{
    public ActualizarSocioValidator()
    {
        RuleFor(x => x.NombreCompleto).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Telefono).MaximumLength(20);
    }
}
