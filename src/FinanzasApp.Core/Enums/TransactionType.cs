namespace FinanzasApp.Core.Enums;

/// <summary>
/// Tipo de transacción financiera.
/// Evita errores de escritura usando enumeración en lugar de strings.
/// </summary>
public enum TransactionType
{
    /// <summary>
    /// Ingreso: Dinero que entra (salarios, ventas, devoluciones, etc.).
    /// </summary>
    Income = 0,

    /// <summary>
    /// Gasto: Dinero que sale (compras, servicios, facturas, etc.).
    /// </summary>
    Expense = 1
}
