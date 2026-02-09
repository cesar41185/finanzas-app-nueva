using System.ComponentModel.DataAnnotations;

namespace FinanzasApp.Core.Entities;

/// <summary>
/// Categoría para clasificar transacciones (ej: Alimentación, Transporte, Salud).
/// Permite generar reportes segmentados por áreas de gasto.
/// </summary>
public class Category : BaseEntity
{
    /// <summary>
    /// Nombre de la categoría (debe ser único y descriptivo).
    /// Ejemplo: "Alimentación", "Transporte", "Entretenimiento".
    /// </summary>
    [Required(ErrorMessage = "El nombre de la categoría es obligatorio")]
    [MaxLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Descripción opcional para aclarar el propósito de la categoría.
    /// Ejemplo: "Gastos relacionados con supermercados y restaurantes".
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Código de color hexadecimal para visualización en gráficos/UI.
    /// Ejemplo: "#FF5733" (naranja rojizo).
    /// </summary>
    [RegularExpression(@"^#[0-9A-Fa-f]{6}$", ErrorMessage = "El color debe ser un hexadecimal válido (#RRGGBB)")]
    public string? Color { get; set; }

    /// <summary>
    /// Icono o emoji Unicode para representar la categoría.
    /// Ejemplo: "🍔" (comida), "🚗" (transporte), "🏥" (salud).
    /// </summary>
    [MaxLength(10)]
    public string? Icon { get; set; }

    /// <summary>
    /// Relación inversa: Transacciones asociadas a esta categoría.
    /// Navigation property para Entity Framework Core.
    /// </summary>
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
