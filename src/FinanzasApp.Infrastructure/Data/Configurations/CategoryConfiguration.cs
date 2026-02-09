using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FinanzasApp.Core.Entities;

namespace FinanzasApp.Infrastructure.Data.Configurations;

/// <summary>
/// Configuración Fluent API para la entidad Category.
/// </summary>
public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        // Propiedades heredadas de BaseEntity
        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(c => c.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        // Propiedades específicas de Category
        builder.Property(c => c.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.Description)
            .HasColumnName("description")
            .HasMaxLength(500);

        builder.Property(c => c.Color)
            .HasColumnName("color")
            .HasMaxLength(7); // "#RRGGBB"

        builder.Property(c => c.Icon)
            .HasColumnName("icon")
            .HasMaxLength(10);

        // Índice único para el nombre (no puede haber categorías duplicadas)
        builder.HasIndex(c => c.Name)
            .IsUnique()
            .HasDatabaseName("idx_category_name_unique");

        // Navigation property hacia Transactions (configurada en TransactionConfiguration)
        builder.HasMany(c => c.Transactions)
            .WithOne(t => t.Category)
            .HasForeignKey(t => t.CategoryId);
    }
}
