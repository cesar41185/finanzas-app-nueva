using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FinanzasApp.Core.Entities;
using FinanzasApp.Core.Enums;

namespace FinanzasApp.Infrastructure.Data.Configurations;

/// <summary>
/// Configuración Fluent API para la entidad ExchangeRate.
/// </summary>
public class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> builder)
    {
        builder.ToTable("exchange_rates");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        // Propiedades heredadas de BaseEntity
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(e => e.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        // Propiedades específicas de ExchangeRate
        builder.Property(e => e.Date)
            .HasColumnName("date")
            .HasColumnType("date") // Solo fecha, sin hora
            .IsRequired();

        builder.Property(e => e.RateType)
            .HasColumnName("rate_type")
            .HasConversion<string>() // "BCV", "Paralelo", "Manual"
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.Rate)
            .HasColumnName("rate")
            .HasColumnType("decimal(18,6)") // Alta precisión para tasas
            .IsRequired();

        builder.Property(e => e.Source)
            .HasColumnName("source")
            .HasMaxLength(100);

        builder.Property(e => e.Notes)
            .HasColumnName("notes")
            .HasMaxLength(500);

        builder.Property(e => e.IsDefault)
            .HasColumnName("is_default")
            .HasDefaultValue(true)
            .IsRequired();

        // Índice compuesto único: Solo una tasa por defecto por fecha y tipo
        builder.HasIndex(e => new { e.Date, e.RateType, e.IsDefault })
            .HasDatabaseName("idx_exchange_rate_date_type_default")
            .HasFilter("is_default = true"); // Índice parcial en PostgreSQL

        // Índice por fecha (consultas de "tasa del día")
        builder.HasIndex(e => e.Date)
            .HasDatabaseName("idx_exchange_rate_date");
    }
}
