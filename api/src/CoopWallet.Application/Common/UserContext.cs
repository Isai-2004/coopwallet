using CoopWallet.Domain.Enums;

namespace CoopWallet.Application.Common;

/// <summary>Identidad del usuario autenticado, extraída del JWT por la capa API.</summary>
public record UserContext(Guid UsuarioId, Rol Rol, Guid? SocioId)
{
    public bool EsSocio => Rol == Rol.Socio;
    public bool EsOficial => Rol == Rol.OficialCredito;
    public bool EsAdmin => Rol == Rol.Administrador;
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}

public static class Paging
{
    public static (int Page, int PageSize) Normalize(int page, int pageSize)
        => (Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
}

/// <summary>Zona horaria de Honduras (UTC-6, sin horario de verano) para el límite diario y los reportes.</summary>
public static class HoraLocal
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(-6);

    /// <summary>Devuelve el inicio y fin (en UTC) del día local que contiene <paramref name="utc"/>.</summary>
    public static (DateTime DesdeUtc, DateTime HastaUtc) DiaLocal(DateTime utc)
    {
        var local = utc + Offset;
        var inicioLocal = local.Date;
        var desde = DateTime.SpecifyKind(inicioLocal - Offset, DateTimeKind.Utc);
        return (desde, desde.AddDays(1));
    }
}
