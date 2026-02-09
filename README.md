# 💰 Finanzas App - Gestor de Finanzas Personales (VZLA Edition)

Aplicación web full-stack para control de gastos e ingresos personales, diseñada específicamente para el contexto venezolano con **soporte nativo de bimonetarismo USD/VES**.

---

## 🏗️ Arquitectura del Proyecto

### Backend: .NET 8 Web API + PostgreSQL

**Patrón:** Clean Architecture (Arquitectura en Capas)

```
src/
├── FinanzasApp.Core/              ✅ Entidades de dominio
│   ├── Entities/
│   │   ├── BaseEntity.cs          # Clase base con auditoría
│   │   ├── Transaction.cs         # Transacción con backing fields
│   │   ├── Category.cs            # Categorías de gastos/ingresos
│   │   └── ExchangeRate.cs        # Tasas de cambio USD/VES
│   └── Enums/
│       ├── Currency.cs            # USD/VES
│       ├── RateType.cs            # BCV/Paralelo/Manual
│       └── TransactionType.cs     # Income/Expense
│
├── FinanzasApp.Infrastructure/    ✅ Acceso a datos (EF Core)
│   └── Data/
│       ├── FinanzasAppDbContext.cs
│       └── Configurations/         # Fluent API
│           ├── TransactionConfiguration.cs
│           ├── CategoryConfiguration.cs
│           └── ExchangeRateConfiguration.cs
│
└── FinanzasApp.Api/               ✅ Capa de presentación (API REST)
    ├── Controllers/
    │   ├── TransactionsController.cs
    │   ├── CategoriesController.cs
    │   └── ExchangeRatesController.cs
    ├── Program.cs                  # Configuración principal
    └── appsettings.json            # Connection strings
```

### Frontend: React + Vite + Tailwind CSS

```
client/                            🚧 Pendiente de implementación
├── src/
│   ├── components/
│   ├── pages/
│   ├── services/
│   └── utils/
└── public/
```

---

## 🎯 Características Principales

### 1. Sistema Multimoneda USD/VES (PRIORIDAD #1)

#### Modelo de Datos con Backing Fields

```csharp
public class Transaction
{
    // Backing fields privados para recalcular AmountBase automáticamente
    private decimal _amountOriginal;
    private Currency _currency;
    private decimal _exchangeRate = 1.0m;

    public decimal AmountOriginal {
        get => _amountOriginal;
        set {
            _amountOriginal = value;
            RecalculateAmountBase(); // ← Automático
        }
    }

    public decimal AmountBase { get; private set; } // Calculado automáticamente
    public RateType RateType { get; set; }          // BCV/Paralelo/Manual
}
```

**Ventajas:**

- ✅ **Cálculo automático**: `AmountBase` se recalcula al modificar monto, moneda o tasa
- ✅ **Precisión decimal**: `decimal(18,2)` para montos, `decimal(18,6)` para tasas
- ✅ **Trazabilidad**: Cada transacción guarda qué tipo de tasa usó
- ✅ **Análisis financiero**: Reportes como "Cuánto perdí por pagar a tasa paralela"

### 2. Validaciones Estrictas

```csharp
// Tasa NUNCA puede ser 0 o negativa
if (ExchangeRate <= 0)
    throw new ArgumentException("La tasa de cambio debe ser mayor a cero");
```

### 3. Auditoría Automática

- `CreatedAt` / `UpdatedAt` (UTC)
- **Soft Delete**: `IsActive = false` (no se borra físicamente)
- Conversión automática de fechas a UTC en `SaveChanges()`

### 4. Tipo de Datos Robustos

- ✅ **Enums en lugar de strings**: `TransactionType.Expense` vs `"Gasto"`
- ✅ **Enums guardados como strings en DB**: Legibles en SQL
- ✅ **PostgreSQL** con `timestamp with time zone` para fechas

---

## 🚀 Inicio Rápido

### Requisitos Previos

- **.NET SDK 8.0+** ([Descargar](https://dotnet.microsoft.com/download/dotnet/8.0))
- **PostgreSQL 15+** ([Descargar](https://www.postgresql.org/download/))
- **Node.js 18+** (para el frontend)

### 1. Configurar PostgreSQL

```bash
# Crear base de datos
psql -U postgres
CREATE DATABASE finanzas_db_dev;
\q
```

### 2. Configurar Connection String

Editar `src/FinanzasApp.Api/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=finanzas_db_dev;Username=TU_USUARIO;Password=TU_PASSWORD;Port=5432"
  }
}
```

### 3. Ejecutar Migraciones de EF Core

```bash
cd src/FinanzasApp.Api
dotnet ef migrations add InitialCreate --project ../FinanzasApp.Infrastructure
dotnet ef database update
```

### 4. Ejecutar la API

```bash
cd src/FinanzasApp.Api
dotnet run
```

La API estará disponible en:

- **Swagger UI (Documentación interactiva)**: http://localhost:5000
- **Health Check**: http://localhost:5000/health

---

## 📡 Endpoints de la API

### Transacciones

| Método | Endpoint                                                                  | Descripción                           |
| ------ | ------------------------------------------------------------------------- | ------------------------------------- |
| GET    | `/api/transactions`                                                       | Lista todas las transacciones         |
| GET    | `/api/transactions/{id}`                                                  | Obtiene una transacción por ID        |
| POST   | `/api/transactions`                                                       | Crea una nueva transacción            |
| PUT    | `/api/transactions/{id}`                                                  | Actualiza una transacción             |
| DELETE | `/api/transactions/{id}`                                                  | Elimina una transacción (soft delete) |
| GET    | `/api/transactions/by-date-range?startDate=2025-01-01&endDate=2025-12-31` | Filtrar por fecha                     |
| GET    | `/api/transactions/summary`                                               | Resumen por categoría                 |

### Categorías

| Método | Endpoint               | Descripción                |
| ------ | ---------------------- | -------------------------- |
| GET    | `/api/categories`      | Lista todas las categorías |
| POST   | `/api/categories`      | Crea una nueva categoría   |
| PUT    | `/api/categories/{id}` | Actualiza una categoría    |
| DELETE | `/api/categories/{id}` | Elimina una categoría      |

### Tasas de Cambio

| Método | Endpoint                                                  | Descripción                  |
| ------ | --------------------------------------------------------- | ---------------------------- |
| GET    | `/api/exchangerates`                                      | Lista todas las tasas        |
| GET    | `/api/exchangerates/latest?rateType=BCV`                  | Última tasa por tipo         |
| GET    | `/api/exchangerates/by-date?date=2025-01-15&rateType=BCV` | Tasa de una fecha específica |
| POST   | `/api/exchangerates`                                      | Registra una nueva tasa      |

---

## 🧪 Ejemplo de Uso

### Crear una Transacción en VES

**Request:**

```bash
POST http://localhost:5000/api/transactions
Content-Type: application/json

{
  "amountOriginal": 50000.00,
  "currency": "VES",
  "exchangeRate": 36.50,
  "rateType": "Paralelo",
  "type": "Expense",
  "description": "Compra de supermercado",
  "transactionDate": "2025-01-15T10:30:00Z",
  "categoryId": "guid-de-categoria",
  "notes": "Pago con tarjeta"
}
```

**Response:**

```json
{
  "id": "nuevo-guid",
  "amountOriginal": 50000.0,
  "currency": "VES",
  "exchangeRate": 36.5,
  "amountBase": 1369.86, // ← Calculado: 50000 / 36.50
  "rateType": "Paralelo",
  "type": "Expense",
  "description": "Compra de supermercado",
  "transactionDate": "2025-01-15T10:30:00Z",
  "createdAt": "2025-01-15T10:35:22.123Z"
}
```

---

## 📐 Principios de Diseño

1. **Cálculo automático de `AmountBase`**: Usa backing fields para recalcular sin intervención manual
2. **Tipos de datos precisos**: `decimal` para montos (nunca `float` o `double`)
3. **Validaciones estrictas**: `ExchangeRate > 0`, categorías obligatorias
4. **Auditoría completa**: `CreatedAt`, `UpdatedAt`, `IsActive`
5. **Soft delete**: Los registros nunca se borran físicamente
6. **UTC obligatorio**: Todas las fechas en PostgreSQL con `TIMESTAMPTZ`
7. **Enums tipados**: Evita errores como `"Gasto"` vs `"Expense"`

---

## 📝 Próximos Pasos

- [ ] **Frontend React**: Componentes para registro de transacciones
- [ ] **Repositorios**: Capa de abstracción sobre el DbContext
- [ ] **DTOs**: Data Transfer Objects para la API
- [ ] **Autenticación**: JWT para usuarios
- [ ] **Reportes avanzados**: Gráficos de gastos por categoría/moneda
- [ ] **Dashboard**: Visualización de balance USD/VES
- [ ] **Integración con API BCV**: Actualización automática de tasas

---

## 📚 Documentación Adicional

- **[INSTRUCTIONS.md](INSTRUCTIONS.md)**: Especificaciones técnicas completas
- **[PROJECT_RULES.md](PROJECT_RULES.md)**: Reglas del proyecto
- **[API README](src/FinanzasApp.Api/README.md)**: Documentación de la API

---

## 🛠️ Tecnologías

- **.NET 8**: Framework backend
- **Entity Framework Core 8**: ORM
- **PostgreSQL**: Base de datos relacional
- **Swagger/OpenAPI**: Documentación de API
- **React 18**: Frontend (pendiente)
- **Vite**: Build tool para React
- **Tailwind CSS**: Estilos (pendiente)

---

## 📄 Licencia

Este proyecto es de uso personal/educativo.

---

**Desarrollado específicamente para el contexto venezolano con manejo de USD y VES diariamente. 🇻🇪**
