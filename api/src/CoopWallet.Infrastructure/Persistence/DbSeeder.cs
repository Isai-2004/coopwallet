using CoopWallet.Application.Abstractions;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoopWallet.Infrastructure.Persistence;

/// <summary>Datos de ejemplo (seed): usuarios de prueba para cada rol, socios, cuentas, movimientos y solicitudes.</summary>
public static class DbSeeder
{
    public const string PasswordDemo = "CoopWallet2026!";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher)
    {
        if (await db.Usuarios.AnyAsync()) return;

        var hash = hasher.Hash(PasswordDemo);
        var hoy = DateTime.UtcNow;

        db.Usuarios.Add(new Usuario { Email = "admin@coopwallet.hn", PasswordHash = hash, Rol = Rol.Administrador, EmailVerificado = true });
        db.Usuarios.Add(new Usuario { Email = "oficial@coopwallet.hn", PasswordHash = hash, Rol = Rol.OficialCredito, EmailVerificado = true });

        var datos = new[]
        {
            ("S-01001", "0801199012345", "María José López Hernández", "9876-5432", "Col. Kennedy, Tegucigalpa", 25_000m, 5_000m, "maria@coopwallet.hn"),
            ("S-01002", "0501198567890", "Carlos Alberto Mejía Ramos", "9988-7766", "Barrio Guamilito, San Pedro Sula", 12_500m, 3_200m, "carlos@coopwallet.hn"),
            ("S-01003", "1804199254321", "Ana Lucía Martínez Flores", "3344-5566", "El Progreso, Yoro", 8_750m, 2_000m, "ana@coopwallet.hn"),
            // Socio sin usuario: sirve para demostrar el registro con verificación de correo.
            ("S-01004", "0101199511223", "José Manuel Castillo Reyes", "3322-1100", "La Ceiba, Atlántida", 4_300m, 1_500m, null),
        };

        int seq = 10001;
        var socios = new List<Socio>();
        foreach (var (num, idn, nombre, tel, dir, ahorro, aport, email) in datos)
        {
            var s = new Socio { NumeroSocio = num, Identidad = idn, NombreCompleto = nombre, Telefono = tel, Direccion = dir, FechaIngreso = hoy.AddYears(-3) };
            var ca = new Cuenta { Numero = $"10000{seq}", Tipo = TipoCuenta.AhorroVista, SocioId = s.Id, AbiertaEn = s.FechaIngreso };
            var cp = new Cuenta { Numero = $"20000{seq}", Tipo = TipoCuenta.Aportaciones, SocioId = s.Id, AbiertaEn = s.FechaIngreso };
            seq++;

            // Historial de 60 días para probar los filtros por fecha.
            ca.Acreditar(ahorro * 0.6m, "Depósito en ventanilla", hoy.AddDays(-60));
            ca.Acreditar(ahorro * 0.3m, "Depósito de planilla", hoy.AddDays(-30));
            ca.Debitar(ahorro * 0.05m, "Retiro en ventanilla", hoy.AddDays(-20));
            ca.Acreditar(ahorro * 0.15m, "Depósito en ventanilla", hoy.AddDays(-5));
            cp.Acreditar(aport * 0.5m, "Aportación ordinaria", hoy.AddDays(-60));
            cp.Acreditar(aport * 0.5m, "Aportación ordinaria", hoy.AddDays(-30));

            s.Cuentas.AddRange([ca, cp]);
            db.Socios.Add(s);
            if (email is not null)
                db.Usuarios.Add(new Usuario { Email = email, PasswordHash = hash, Rol = Rol.Socio, EmailVerificado = true, SocioId = s.Id });
            socios.Add(s);
        }

        db.SolicitudesPrestamo.AddRange(
            new SolicitudPrestamo { SocioId = socios[1].Id, Tipo = TipoPrestamo.Personal, Monto = 50_000, PlazoMeses = 24, TasaAnual = 0.18m, CuotaMensual = Domain.Services.CalculadoraPrestamo.CuotaMensual(50_000, 0.18m, 24), Destino = "Mejoras de vivienda", FechaSolicitud = hoy.AddDays(-2) },
            new SolicitudPrestamo { SocioId = socios[2].Id, Tipo = TipoPrestamo.Consumo, Monto = 15_000, PlazoMeses = 12, TasaAnual = 0.15m, CuotaMensual = Domain.Services.CalculadoraPrestamo.CuotaMensual(15_000, 0.15m, 12), Destino = "Compra de electrodomésticos", FechaSolicitud = hoy.AddDays(-1) });

        await db.SaveChangesAsync();
    }
}
