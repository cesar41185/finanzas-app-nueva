using System.ComponentModel.DataAnnotations;
using FinanzasApp.Core.Enums;

namespace FinanzasApp.Core.Entities;

/// <summary>
/// Registro histórico de tasas de cambio USD/VES.
/// Permite conversiones precisas y análisis retroactivos de fluctuaciones monetarias.
/// </summary>
public class ExchangeRate : BaseEntity
{
    /// <summary>
    /// Fecha de vigencia de la tasa (sin hora, solo YYYY-MM-DD).
    /// Se usa DateOnly para evitar problemas de zona horaria.
    /// </summary>
    [Required]
    public DateOnly Date { get; set; }

    /// <summary>
    /// Tipo de tasa: BCV (oficial), Paralelo (mercado negro) o Manual (personalizada).
    /// </summary>
    [Required]
    public RateType RateType { get; set; }

    /// <summary>
    /// Valor de la tasa: cuántos VES equivalen a 1 USD.
    /// Ejemplo: 36.50 significa 1 USD = 36.50 VES.
    /// CRITICAL: Debe ser decimal para evitar errores de redondeo.
    /// </summary>
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "La tasa debe ser mayor a cero")]
    [DataType(DataType.Currency)]
    public decimal Rate { get; set; }

    /// <summary>
    /// Fuente de la tasa (opcional): BCV, DolarToday, MonitorDolar, etc.
    /// Permite rastrear la procedencia de los datos.
    /// </summary>
    [MaxLength(100)]
    public string? Source { get; set; }

    /// <summary>
    /// Notas adicionales sobre la tasa (opcional).
    /// Ejemplo: "Tasa ajustada manualmente por error en API".
    /// </summary>
    [MaxLength(500)]
    public string? Notes { get; set; }

    /// <summary>
    /// Indica si esta es la tasa predeterminada para el día (solo una por fecha/tipo).
    /// Útil cuando hay múltiples registros de tasa para la misma fecha.
    /// </summary>
    public bool IsDefault { get; set; } = true;
}
