using Microsoft.EntityFrameworkCore;
using FinanzasApp.Core.Entities;
using FinanzasApp.Infrastructure.Data.Configurations;

namespace FinanzasApp.Infrastructure.Data;

/// <summary>
/// DbContext principal de la aplicación.
/// Gestiona las entidades Transaction, Category y ExchangeRate con soporte PostgreSQL.
/// CRÍTICO: Configurado para manejar backing fields de Transaction y conversión UTC de fechas.
/// </summary>
public class FinanzasAppDbContext : DbContext
{
    public FinanzasAppDbContext(DbContextOptions<FinanzasAppDbContext> options)
        : base(options)
    {
    }

    // DbSets (conjuntos de entidades)
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();

    /// <summary>
    /// Configuración del modelo usando Fluent API.
    /// Aplica las configuraciones específicas de cada entidad desde clases separadas.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar configuraciones desde clases IEntityTypeConfiguration
        modelBuilder.ApplyConfiguration(new TransactionConfiguration());
        modelBuilder.ApplyConfiguration(new CategoryConfiguration());
        modelBuilder.ApplyConfiguration(new ExchangeRateConfiguration());

        // Convención global: Todos los enums se guardan como strings
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType.IsEnum)
                {
                    property.SetColumnType("varchar(50)");
                }
            }
        }
    }

    /// <summary>
    /// Configuración adicional para PostgreSQL.
    /// </summary>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Configuración adicional si es necesario
        // NOTA: La connection string se debe configurar en Program.cs/Startup.cs
        if (!optionsBuilder.IsConfigured)
        {
            // Esta línea solo es para desarrollo/testing sin DI
            // En producción, la configuración se hace en Program.cs
            optionsBuilder.UseNpgsql("Host=localhost;Database=finanzas_db;Username=postgres;Password=postgres");
        }
    }

    /// <summary>
    /// Interceptor para SaveChanges: Actualiza automáticamente UpdatedAt en modificaciones.
    /// Garantiza que todas las fechas se guarden en UTC.
    /// </summary>
    public override int SaveChanges()
    {
        UpdateAuditFields();
        return base.SaveChanges();
    }

    /// <summary>
    /// Versión async del SaveChanges con actualización de campos de auditoría.
    /// </summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateAuditFields();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Método privado: Actualiza automáticamente CreatedAt y UpdatedAt.
    /// Convierte todas las fechas a UTC para consistencia con PostgreSQL.
    /// </summary>
    private void UpdateAuditFields()
    {
        var entries = ChangeTracker.Entries<BaseEntity>();

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    // Al crear: Establece CreatedAt en UTC
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    entry.Entity.UpdatedAt = null;
                    entry.Entity.IsActive = true;
                    break;

                case EntityState.Modified:
                    // Al modificar: Actualiza UpdatedAt en UTC
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    // Prevenir modificación accidental de CreatedAt
                    entry.Property(e => e.CreatedAt).IsModified = false;
                    break;

                case EntityState.Deleted:
                    // Soft delete: Cambia IsActive a false en lugar de borrar físicamente
                    entry.State = EntityState.Modified;
                    entry.Entity.IsActive = false;
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    break;
            }
        }

        // Garantizar que todas las fechas de Transaction se guarden en UTC
        var transactionEntries = ChangeTracker.Entries<Transaction>();
        foreach (var entry in transactionEntries)
        {
            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
            {
                // Convertir TransactionDate a UTC si no lo está
                if (entry.Entity.TransactionDate.Kind != DateTimeKind.Utc)
                {
                    entry.Entity.GetType()
                        .GetProperty(nameof(Transaction.TransactionDate))!
                        .SetValue(entry.Entity, DateTime.SpecifyKind(entry.Entity.TransactionDate, DateTimeKind.Utc));
                }
            }
        }
    }
}
