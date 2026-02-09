namespace FinanzasApp.Core.Enums;

/// <summary>
/// Monedas soportadas en el sistema.
/// Diseñado para el contexto venezolano con USD como moneda base.
/// </summary>
public enum Currency
{
    /// <summary>
    /// Dólar estadounidense - Moneda base del sistema para reportes estables.
    /// </summary>
    USD = 0,

    /// <summary>
    /// Bolívar venezolano - Moneda local sujeta a conversión con tasa de cambio.
    /// </summary>
    VES = 1
}
