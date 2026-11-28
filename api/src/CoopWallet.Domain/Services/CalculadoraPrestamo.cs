using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;

namespace CoopWallet.Domain.Services;

/// <summary>Reglas de los productos de préstamo y cálculo de cuota (sistema francés, cuota fija).</summary>
public static class CalculadoraPrestamo
{
    public const decimal MontoMinimo = 1_000m;
    public const decimal MontoMaximo = 500_000m;

    public static (decimal TasaAnual, int PlazoMaximo) Producto(TipoPrestamo tipo) => tipo switch
    {
        TipoPrestamo.Personal => (0.18m, 36),
        TipoPrestamo.Consumo => (0.15m, 24),
        _ => throw new DomainException("Tipo de préstamo no válido.")
    };

    public static void Validar(TipoPrestamo tipo, decimal monto, int plazoMeses)
    {
        var (_, plazoMax) = Producto(tipo);
        if (monto < MontoMinimo || monto > MontoMaximo)
            throw new DomainException($"El monto debe estar entre L {MontoMinimo:N2} y L {MontoMaximo:N2}.");
        if (plazoMeses < 1 || plazoMeses > plazoMax)
            throw new DomainException($"El plazo para préstamo {tipo} debe ser de 1 a {plazoMax} meses.");
    }

    /// <summary>Cuota = P·i / (1 − (1+i)^−n), con i = tasa anual / 12.</summary>
    public static decimal CuotaMensual(decimal monto, decimal tasaAnual, int plazoMeses)
    {
        var i = (double)tasaAnual / 12d;
        var cuota = (double)monto * i / (1 - Math.Pow(1 + i, -plazoMeses));
        return Math.Round((decimal)cuota, 2, MidpointRounding.AwayFromZero);
    }

    public static IReadOnlyList<CuotaAmortizacion> TablaAmortizacion(decimal monto, decimal tasaAnual, int plazoMeses)
    {
        var cuota = CuotaMensual(monto, tasaAnual, plazoMeses);
        var i = tasaAnual / 12m;
        var saldo = monto;
        var tabla = new List<CuotaAmortizacion>(plazoMeses);
        for (var n = 1; n <= plazoMeses; n++)
        {
            var interes = Math.Round(saldo * i, 2, MidpointRounding.AwayFromZero);
            var capital = n == plazoMeses ? saldo : cuota - interes;
            saldo = Math.Max(0, saldo - capital);
            tabla.Add(new CuotaAmortizacion(n, n == plazoMeses ? capital + interes : cuota, capital, interes, saldo));
        }
        return tabla;
    }
}

public record CuotaAmortizacion(int Numero, decimal Cuota, decimal Capital, decimal Interes, decimal SaldoPendiente);
