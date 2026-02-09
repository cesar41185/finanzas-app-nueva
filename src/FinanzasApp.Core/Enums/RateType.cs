namespace FinanzasApp.Core.Enums;

/// <summary>
/// Tipos de tasas de cambio disponibles en el sistema.
/// Permite análisis financiero comparativo (BCV vs Paralelo).
/// </summary>
public enum RateType
{
    /// <summary>
    /// Tasa oficial del Banco Central de Venezuela.
    /// Referencia gubernamental para transacciones legales.
    /// </summary>
    BCV = 0,

    /// <summary>
    /// Tasa del mercado paralelo (también conocido como "dólar blue" o "monitor dólar").
    /// Refleja el valor real del mercado no oficial.
    /// </summary>
    Paralelo = 1,

    /// <summary>
    /// Tasa personalizada ingresada manualmente por el usuario.
    /// Útil para casos específicos: pagos con tarjeta internacional, remesas, etc.
    /// </summary>
    Manual = 2
}
