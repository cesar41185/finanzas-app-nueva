namespace FinanzasApp.Core.Entities;

/// <summary>
/// Clase base para todas las entidades del dominio.
/// Proporciona propiedades comunes de auditoría y control.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>
    /// Identificador único de la entidad (GUID para evitar colisiones en sistemas distribuidos).
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Fecha y hora de creación del registro (UTC para consistencia global).
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Fecha y hora de la última modificación (nullable para detectar entidades sin modificaciones).
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Indica si el registro está activo o ha sido eliminado lógicamente.
    /// </summary>
    public bool IsActive { get; set; } = true;
}
