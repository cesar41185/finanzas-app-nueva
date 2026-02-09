using Microsoft.EntityFrameworkCore;
using FinanzasApp.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// ===== CONFIGURACIÓN DE SERVICIOS =====

// 1. DbContext con PostgreSQL
builder.Services.AddDbContext<FinanzasAppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorCodesToAdd: null);
    });

    // En desarrollo: mostrar SQL generado en consola
    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
    }
});

// 2. Controladores con soporte para JSON
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Configuración de serialización JSON
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.WriteIndented = true; // JSON legible en desarrollo
    });

// 3. Documentación con Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Finanzas App API - VZLA Edition",
        Version = "v1",
        Description = "API REST para gestión de finanzas personales con soporte bimonetario USD/VES",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Finanzas App",
            Email = "support@finanzasapp.com"
        }
    });
});

// 4. CORS (Cross-Origin Resource Sharing) para frontend React
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins(
                "http://localhost:5173",  // Vite dev server (React)
                "http://localhost:3000")  // Create React App dev server
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// 5. Health Checks para monitoreo
builder.Services.AddHealthChecks();

var app = builder.Build();

// ===== CONFIGURACIÓN DE MIDDLEWARE (PIPELINE) =====

// 1. Swagger UI (solo en desarrollo)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Finanzas App API v1");
        options.RoutePrefix = string.Empty; // Swagger en la raíz (http://localhost:5000/)
    });
}

// 2. Redireccion HTTPS (producción)
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// 3. CORS (debe ir antes de Authorization)
app.UseCors("AllowReactApp");

// 4. Autenticación y Autorización (para futuras implementaciones)
app.UseAuthentication();
app.UseAuthorization();

// 5. Mapeo de controladores
app.MapControllers();

// 6. Health Check endpoint
app.MapHealthChecks("/health");

// ===== MIGRACIÓN AUTOMÁTICA DE BASE DE DATOS (SOLO DESARROLLO) =====
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<FinanzasAppDbContext>();

    try
    {
        // Aplicar migraciones pendientes automáticamente
        dbContext.Database.Migrate();
        Console.WriteLine("✅ Base de datos actualizada correctamente");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error al aplicar migraciones: {ex.Message}");
    }
}

// ===== EJECUTAR LA APLICACIÓN =====
app.Run();
