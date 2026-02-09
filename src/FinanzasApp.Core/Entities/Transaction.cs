using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FinanzasApp.Core.Enums;

namespace FinanzasApp.Core.Entities;

/// <summary>
/// Entidad principal: Representa un ingreso o gasto con soporte multimoneda.
/// PRIORIDAD #1: Garantiza precisión decimal y trazabilidad de tasas de cambio.
/// AmountBase se calcula AUTOMÁTICAMENTE al establecer AmountOriginal, Currency o ExchangeRate.
/// </summary>
public class Transaction : BaseEntity
{
    // Backing fields privados para recalcular AmountBase automáticamente
    private decimal _amountOriginal;
    private Currency _currency;
    private decimal _exchangeRate = 1.0m;

    /// <summary>
    /// Monto en la moneda ORIGINAL en que se realizó el pago.
    /// Ejemplo: Si pagaste 50.000 VES, este campo es 50000.00.
    /// CRITICAL: Tipo decimal para evitar errores de redondeo financiero.
    /// Al modificar este valor, AmountBase se recalcula automáticamente.
    /// </summary>
    [Required(ErrorMessage = "El monto es obligatorio")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a cero")]
    [Column(TypeName = "decimal(18,2)")] // PostgreSQL: NUMERIC(18,2)
    public decimal AmountOriginal
    {
        get => _amountOriginal;
        set
        {
            _amountOriginal = value;
            RecalculateAmountBase();
        }
    }

    /// <summary>
    /// Moneda en la que se realizó la transacción: USD o VES.
    /// Al modificar este valor, AmountBase se recalcula automáticamente.
    /// </summary>
    [Required]
    public Currency Currency
    {
        get => _currency;
        set
        {
            _currency = value;
            RecalculateAmountBase();
        }
    }

    /// <summary>
    /// Tasa de cambio utilizada para la conversión a moneda base (USD).
    /// - Si Currency = USD, este campo es 1.00 (no hay conversión).
    /// - Si Currency = VES, almacena cuántos VES = 1 USD en el momento del pago.
    /// CRITICAL: NUNCA puede ser 0 o negativo.
    /// Al modificar este valor, AmountBase se recalcula automáticamente.
    /// </summary>
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "La tasa de cambio debe ser mayor a cero")]
    [Column(TypeName = "decimal(18,6)")] // Más precisión para tasas (ej: 36.487523)
    public decimal ExchangeRate
    {
        get => _exchangeRate;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentException("La tasa de cambio debe ser mayor a cero", nameof(ExchangeRate));
            }
            _exchangeRate = value;
            RecalculateAmountBase();
        }
    }

    /// <summary>
    /// Tipo de tasa utilizada: BCV, Paralelo o Manual.
    /// Permite análisis de impacto financiero ("¿Cuánto perdí por usar tasa paralela?").
    /// </summary>
    [Required]
    public RateType RateType { get; set; }

    /// <summary>
    /// Monto convertido a la moneda BASE del sistema (USD).
    /// Se calcula AUTOMÁTICAMENTE cuando se establecen AmountOriginal, Currency o ExchangeRate.
    /// Este campo garantiza reportes estables sin fluctuaciones de tasa.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountBase { get; private set; }

    /// <summary>
    /// Fecha y hora en que ocurrió la transacción (no confundir con CreatedAt).
    /// Ejemplo: Pagaste el 15/01/2025 pero lo registraste el 20/01/2025.
    /// </summary>
    [Required]
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Descripción o concepto de la transacción.
    /// Ejemplo: "Compra de supermercado - Farmatodo", "Pago de factura CANTV".
    /// </summary>
    [Required(ErrorMessage = "La descripción es obligatoria")]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Tipo de transacción: Income (ingreso) o Expense (gasto).
    /// Usar enum evita errores de escritura como "Gasto", "expense", "egreso", etc.
    /// </summary>
    [Required]
    public TransactionType Type { get; set; } = TransactionType.Expense;

    /// <summary>
    /// ID de la categoría a la que pertenece esta transacción.
    /// Foreign key hacia Category.
    /// </summary>
    [Required(ErrorMessage = "La categoría es obligatoria")]
    public Guid CategoryId { get; set; }

    /// <summary>
    /// Navigation property: Categoría asociada.
    /// Entity Framework Core la usa para cargar la relación.
    /// </summary>
    [ForeignKey(nameof(CategoryId))]
    public Category Category { get; set; } = null!;

    /// <summary>
    /// Notas adicionales opcionales.
    /// Ejemplo: "Pagué con tarjeta de débito internacional (+3% comisión)".
    /// </summary>
    [MaxLength(1000)]
    public string? Notes { get; set; }

    /// <summary>
    /// ID de referencia a la tasa de cambio usada (opcional, para auditoría).
    /// Permite rastrear qué registro de ExchangeRate se utilizó.
    /// </summary>
    public Guid? ExchangeRateId { get; set; }

    /// <summary>
    /// Navigation property opcional hacia ExchangeRate.
    /// </summary>
    [ForeignKey(nameof(ExchangeRateId))]
    public ExchangeRate? ExchangeRateReference { get; set; }

    /// <summary>
    /// Método privado: Recalcula AmountBase automáticamente cuando cambian las propiedades relacionadas.
    /// Se ejecuta automáticamente al modificar AmountOriginal, Currency o ExchangeRate.
    /// SEGURIDAD: Solo calcula si los valores son válidos (ExchangeRate > 0 y AmountOriginal > 0).
    /// </summary>
    private void RecalculateAmountBase()
    {
        // Solo calcular si ExchangeRate es válido (mayor a 0)
        if (_exchangeRate > 0 && _amountOriginal > 0)
        {
            AmountBase = _currency == Currency.USD
                ? _amountOriginal
                : _amountOriginal / _exchangeRate;
        }
    }

    /// <summary>
    /// Método público opcional para forzar recalcular AmountBase manualmente.
    /// Útil para casos edge en pruebas unitarias o migraciones de datos.
    /// </summary>
    public void ForceRecalculateAmountBase()
    {
        RecalculateAmountBase();
    }
}
