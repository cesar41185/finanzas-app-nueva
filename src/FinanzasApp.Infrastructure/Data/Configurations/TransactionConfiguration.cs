using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FinanzasApp.Core.Entities;
using FinanzasApp.Core.Enums;

namespace FinanzasApp.Infrastructure.Data.Configurations;

/// <summary>
/// Configuración Fluent API para la entidad Transaction.
/// CRÍTICO: Maneja backing fields privados para AmountOriginal, Currency y ExchangeRate.
/// </summary>
public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        // Nombre de la tabla en PostgreSQL (snake_case es convención en Postgres)
        builder.ToTable("transactions");

        // Configuración de la clave primaria
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd(); // GUID generado automáticamente

        // ===== CONFIGURACIÓN DE BACKING FIELDS (CRÍTICO) =====
        // EF Core necesita acceder a los backing fields privados para cargar/guardar datos

        // AmountOriginal: Usa backing field "_amountOriginal"
        builder.Property(t => t.AmountOriginal)
            .HasColumnName("amount_original")
            .HasColumnType("decimal(18,2)") // Precisión financiera: 18 dígitos, 2 decimales
            .HasField("_amountOriginal")    // Indica el backing field privado
            .UsePropertyAccessMode(PropertyAccessMode.Field) // EF lee/escribe directamente al field
            .IsRequired();

        // Currency: Usa backing field "_currency"
        builder.Property(t => t.Currency)
            .HasColumnName("currency")
            .HasConversion<string>() // Guarda el enum como string en la DB ("USD" o "VES")
            .HasMaxLength(3)
            .HasField("_currency")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired();

        // ExchangeRate: Usa backing field "_exchangeRate"
        builder.Property(t => t.ExchangeRate)
            .HasColumnName("exchange_rate")
            .HasColumnType("decimal(18,6)") // Más precisión para tasas (ej: 36.487523)
            .HasField("_exchangeRate")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasDefaultValue(1.0m) // Default 1.0 para transacciones en USD
            .IsRequired();

        // ===== PROPIEDADES CALCULADAS Y ENUMS =====

        // AmountBase: Calculado automáticamente, pero se persiste en DB
        builder.Property(t => t.AmountBase)
            .HasColumnName("amount_base")
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        // RateType: Enum guardado como string para legibilidad en DB
        builder.Property(t => t.RateType)
            .HasColumnName("rate_type")
            .HasConversion<string>() // "BCV", "Paralelo", "Manual"
            .HasMaxLength(20)
            .IsRequired();

        // Type: Enum TransactionType guardado como string
        builder.Property(t => t.Type)
            .HasColumnName("type")
            .HasConversion<string>() // "Income" o "Expense"
            .HasMaxLength(20)
            .IsRequired();

        // ===== PROPIEDADES DE AUDITORÍA (de BaseEntity) =====

        // TransactionDate: Fecha de la transacción (UTC)
        builder.Property(t => t.TransactionDate)
            .HasColumnName("transaction_date")
            .HasColumnType("timestamp with time zone") // PostgreSQL: TIMESTAMPTZ
            .IsRequired();

        // CreatedAt: Fecha de creación del registro (UTC)
        builder.Property(t => t.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP") // PostgreSQL genera automáticamente
            .IsRequired();

        // UpdatedAt: Fecha de última modificación (UTC, nullable)
        builder.Property(t => t.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");

        // IsActive: Soft delete (eliminación lógica)
        builder.Property(t => t.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        // ===== PROPIEDADES DE TEXTO =====

        // Description: Concepto de la transacción
        builder.Property(t => t.Description)
            .HasColumnName("description")
            .HasMaxLength(500)
            .IsRequired();

        // Notes: Notas adicionales (opcional)
        builder.Property(t => t.Notes)
            .HasColumnName("notes")
            .HasMaxLength(1000);

        // ===== RELACIONES (FOREIGN KEYS) =====

        // Relación con Category (Many-to-One)
        builder.HasOne(t => t.Category)
            .WithMany(c => c.Transactions)
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.Restrict) // Evita borrado en cascada accidental
            .IsRequired();

        builder.Property(t => t.CategoryId)
            .HasColumnName("category_id");

        // Relación con ExchangeRate (Many-to-One, opcional)
        builder.HasOne(t => t.ExchangeRateReference)
            .WithMany()
            .HasForeignKey(t => t.ExchangeRateId)
            .OnDelete(DeleteBehavior.SetNull); // Si se borra la tasa, no afecta la transacción

        builder.Property(t => t.ExchangeRateId)
            .HasColumnName("exchange_rate_id");

        // ===== ÍNDICES PARA OPTIMIZACIÓN DE CONSULTAS =====

        // Índice compuesto por fecha y tipo (consultas comunes: "gastos del mes")
        builder.HasIndex(t => new { t.TransactionDate, t.Type })
            .HasDatabaseName("idx_transaction_date_type");

        // Índice por categoría (reportes por categoría)
        builder.HasIndex(t => t.CategoryId)
            .HasDatabaseName("idx_transaction_category");

        // Índice por moneda (filtrar por USD/VES)
        builder.HasIndex(t => t.Currency)
            .HasDatabaseName("idx_transaction_currency");

        // Índice por estado activo (filtrar registros no eliminados)
        builder.HasIndex(t => t.IsActive)
            .HasDatabaseName("idx_transaction_active");
    }
}
