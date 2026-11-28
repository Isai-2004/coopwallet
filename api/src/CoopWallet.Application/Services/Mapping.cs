using CoopWallet.Application.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Domain.Entities;

namespace CoopWallet.Application.Services;

internal static class Mapping
{
    public static CuentaDto ToDto(this Cuenta c) => new(c.Id, c.Numero, c.Tipo.ToString(), c.Saldo);

    public static MovimientoDto ToDto(this Movimiento m) =>
        new(m.Id, m.Tipo.ToString(), m.Monto, m.SaldoResultante, m.Descripcion, m.Fecha, m.TransferenciaId);

    public static UsuarioDto ToDto(this Usuario u) =>
        new(u.Id, u.Email, u.Rol.ToString(), u.SocioId, u.Socio?.NumeroSocio, u.Socio?.NombreCompleto);

    public static SolicitudDto ToDto(this SolicitudPrestamo s) =>
        new(s.Id, s.Socio?.NumeroSocio ?? "", s.Socio?.NombreCompleto ?? "", s.Tipo.ToString(), s.Monto, s.PlazoMeses,
            s.TasaAnual, s.CuotaMensual, s.Destino, s.Estado.ToString(), s.Comentario, s.FechaSolicitud, s.FechaResolucion);

    public static SocioDto ToDto(this Socio s, DateTime ahora) =>
        new(s.Id, s.NumeroSocio, s.Identidad, s.NombreCompleto, s.Telefono, s.Direccion, s.Bloqueado, s.MotivoBloqueo,
            s.Usuario?.Email, s.Usuario is not null, s.Usuario?.EstaBloqueadoTemporalmente(ahora) ?? false, s.FechaIngreso,
            s.Cuentas.OrderBy(c => c.Tipo).Select(c => c.ToDto()).ToList());

    public static PagedResultDto<T> ToDto<T>(this PagedResult<T> p) => new(p.Items, p.Page, p.PageSize, p.Total, p.TotalPages);

    public static string EnmascararEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1) return email;
        return email[0] + new string('*', Math.Max(1, at - 2)) + email[at - 1] + email[at..];
    }
}
