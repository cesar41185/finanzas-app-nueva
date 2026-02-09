## Finanzas App API - .NET 8

### 🚀 Inicio Rápido

#### 1. Configurar PostgreSQL

```bash
# Instalar PostgreSQL 15+ y crear la base de datos
psql -U postgres
CREATE DATABASE finanzas_db_dev;
\q
```

#### 2. Configurar Connection String

Editar `appsettings.Development.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Database=finanzas_db_dev;Username=TU_USUARIO;Password=TU_PASSWORD;Port=5432"
}
```

#### 3. Aplicar Migraciones

```bash
cd src/FinanzasApp.Api
dotnet ef migrations add InitialCreate --project ../FinanzasApp.Infrastructure
dotnet ef database update
```

#### 4. Ejecutar la API

```bash
dotnet run
```

La API estará disponible en:

- **Swagger UI**: http://localhost:5000
- **API Base**: http://localhost:5000/api
- **Health Check**: http://localhost:5000/health

### 📋 Endpoints Disponibles

#### Transacciones (`/api/transactions`)

- `GET /api/transactions` - Lista todas las transacciones
- `GET /api/transactions/{id}` - Obtiene una transacción específica
- `POST /api/transactions` - Crea una nueva transacción
- `PUT /api/transactions/{id}` - Actualiza una transacción
- `DELETE /api/transactions/{id}` - Elimina una transacción (soft delete)
- `GET /api/transactions/by-date-range?startDate=2025-01-01&endDate=2025-12-31`
- `GET /api/transactions/summary` - Resumen por categoría

#### Categorías (`/api/categories`)

- `GET /api/categories` - Lista todas las categorías
- `GET /api/categories/{id}` - Obtiene una categoría específica
- `POST /api/categories` - Crea una nueva categoría
- `PUT /api/categories/{id}` - Actualiza una categoría
- `DELETE /api/categories/{id}` - Elimina una categoría

#### Tasas de Cambio (`/api/exchangerates`)

- `GET /api/exchangerates` - Lista todas las tasas
- `GET /api/exchangerates/latest?rateType=BCV` - Tasa más reciente
- `GET /api/exchangerates/by-date?date=2025-01-15&rateType=BCV`
- `POST /api/exchangerates` - Registra una nueva tasa
- `PUT /api/exchangerates/{id}` - Actualiza una tasa
- `DELETE /api/exchangerates/{id}` - Elimina una tasa

### 🧪 Ejemplo de Solicitud POST

**Crear Transacción:**

```json
POST /api/transactions
{
  "amountOriginal": 50000.00,
  "currency": "VES",
  "exchangeRate": 36.50,
  "rateType": "Paralelo",
  "type": "Expense",
  "description": "Compra de supermercado",
  "transactionDate": "2025-01-15T10:30:00Z",
  "categoryId": "guid-de-categoria-existente",
  "notes": "Pago con tarjeta de débito"
}
```

**Respuesta:**

```json
{
  "id": "nuevo-guid-generado",
  "amountOriginal": 50000.00,
  "currency": "VES",
  "exchangeRate": 36.50,
  "amountBase": 1369.86,  // ← Calculado automáticamente (50000 / 36.50)
  "rateType": "Paralelo",
  "type": "Expense",
  ...
}
```

### 🔐 Seguridad

La API incluye:

- ✅ Validaciones con Data Annotations
- ✅ Soft Delete (registros no se borran físicamente)
- ✅ CORS configurado para frontend React
- ✅ Logging estructurado
- ✅ Health checks para monitoreo

### 📊 Base de Datos

PostgreSQL con tablas:

- `transactions` - Transacciones con soporte bimonetario
- `categories` - Categorías de gastos/ingresos
- `exchange_rates` - Histórico de tasas USD/VES

Todas las fechas se almacenan en **UTC** (`timestamp with time zone`).
