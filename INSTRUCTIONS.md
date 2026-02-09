# INSTRUCTIONS.md - Gestor de Finanzas Personales (VZLA Edition)

## 📋 Descripción del Proyecto

Aplicación web para el control de gastos e ingresos personales, diseñada específicamente para el contexto venezolano con soporte nativo de bimonetarismo (USD/VES).

---

## 🏗️ Arquitectura del Proyecto

### Backend: .NET 8 Web API

- **Framework:** ASP.NET Core 8.0
- **Patrón:** Clean Architecture / Arquitectura en Capas
- **ORM:** Entity Framework Core
- **Base de Datos:** PostgreSQL

#### Estructura Backend Propuesta:

```
src/
├── FinanzasApp.Api/          # Capa de presentación (Controllers)
├── FinanzasApp.Core/         # Entidades de dominio y lógica de negocio
├── FinanzasApp.Application/  # Casos de uso y DTOs
├── FinanzasApp.Infrastructure/ # Acceso a datos (EF Core, Repositorios)
└── FinanzasApp.Tests/        # Pruebas unitarias
```

### Frontend: React + Vite

- **Framework:** React 18+
- **Build Tool:** Vite
- **Estilos:** Tailwind CSS
- **Gestión de Estado:** Context API / React Query (TBD)

#### Estructura Frontend Propuesta:

```
client/
├── src/
│   ├── components/       # Componentes reutilizables
│   ├── pages/           # Vistas principales
│   ├── services/        # Llamadas a API
│   ├── hooks/           # Custom hooks
│   └── utils/           # Funciones auxiliares (conversión de moneda, etc.)
└── public/
```

---

## 🎯 PRIORIDAD #1: Sistema Multimoneda (USD/VES)

### Requisitos Críticos del Manejo de Monedas

#### 1. Modelo de Datos para Transacciones

Cada transacción **DEBE** incluir:

| Campo             | Tipo       | Descripción                               |
| ----------------- | ---------- | ----------------------------------------- |
| `AmountOriginal`  | `decimal`  | Monto en la moneda original del pago      |
| `Currency`        | `enum`     | Moneda de origen: `USD` o `VES`           |
| `ExchangeRate`    | `decimal`  | Tasa de cambio usada en el momento        |
| `RateType`        | `enum`     | Tipo de tasa: `BCV`, `Paralelo`, `Manual` |
| `AmountBase`      | `decimal`  | Monto convertido a USD (moneda base)      |
| `TransactionDate` | `DateTime` | Fecha de la transacción                   |

#### 2. Tipos de Datos Obligatorios

- ✅ **USAR:** `decimal` para todos los montos monetarios
- ❌ **PROHIBIDO:** `float`, `double` (causan errores de redondeo)

**Ejemplo C#:**

```csharp
public class Transaction
{
    public decimal AmountOriginal { get; set; }
    public Currency Currency { get; set; }
    public decimal ExchangeRate { get; set; }
    public RateType RateType { get; set; }
    public decimal AmountBase { get; private set; } // Se calcula automáticamente
    public TransactionType Type { get; set; } // Income o Expense
}

public enum Currency
{
    USD,
    VES
}

public enum RateType
{
    BCV,      // Tasa oficial del Banco Central de Venezuela
    Paralelo, // Tasa del mercado paralelo (dólar blue)
    Manual    // Tasa personalizada ingresada manualmente
}

public enum TransactionType
{
    Income,   // Ingreso
    Expense   // Gasto
}
```

**⚙️ Cálculo Automático de AmountBase:**

- `AmountBase` se calcula **automáticamente** al establecer `AmountOriginal`, `Currency` o `ExchangeRate`
- Usa backing fields privados y recalcula en cada setter
- **Ventaja:** Elimina errores humanos al olvidar llamar métodos de cálculo
- **Seguridad:** Validación de `ExchangeRate > 0` antes de calcular

#### 3. Sistema de Tasas de Cambio

- El sistema debe permitir registrar la "Tasa del Día" (referencia BCV).
- Cada transacción debe poder usar:
  - Tasa automática del día (BCV o Paralelo)
  - Tasa personalizada (para casos específicos)

**Tipo de Tasa (RateType):**

- `BCV`: Tasa oficial del Banco Central de Venezuela
- `Paralelo`: Tasa del mercado paralelo (dólar blue/monitor dólar)
- `Manual`: Tasa personalizada para casos específicos

**Propósito:** Permite generar reportes de análisis financiero, como "Cuánto perdí por pagar a tasa paralela en lugar de BCV" o comparar el impacto de diferentes tipos de tasa en el presupuesto.

**⚠️ Validación Crítica de Tasa:**

```csharp
// El ExchangeRate NUNCA puede ser 0 o menor
if (ExchangeRate <= 0)
{
    throw new ValidationException("La tasa de cambio debe ser mayor a cero");
}
```

**Conversión:**

```csharp
AmountBase = Currency == Currency.USD
    ? AmountOriginal
    : AmountOriginal / ExchangeRate;
```

---

## 📐 Principios de Desarrollo

### Para la IA (GitHub Copilot)

1. **Proponer antes de generar:** Describe la lógica o arquitectura antes de escribir código.
2. **Modularidad:** Un archivo por clase/componente.
3. **Explicaciones:** Cada código debe incluir comentarios explicando el "por qué".
4. **Validaciones estrictas:** Usar Data Annotations o FluentValidation en C#.

### Convenciones de Código

**Backend (C#):**

- PascalCase para clases, métodos y propiedades
- Async/await para operaciones de I/O
- Inyección de dependencias para servicios
- Validaciones en DTOs (ExchangeRate > 0, campos requeridos, etc.)
- FluentValidation o Data Annotations para reglas de negocio

**Frontend (React):**

- Componentes funcionales con hooks
- camelCase para variables/funciones
- PascalCase para componentes
- Comentarios JSDoc para componentes principales

---

## 🚀 Roadmap de Implementación

### Fase 1: Backend Base

- [ ] Configurar proyecto .NET 8 con Clean Architecture
- [ ] Crear modelos de entidad con soporte multimoneda
- [ ] Configurar PostgreSQL con Entity Framework Core
- [ ] Implementar endpoints básicos: Transacciones, Categorías, Tasas

### Fase 2: Frontend Base

- [ ] Configurar proyecto React + Vite + Tailwind
- [ ] Crear componentes para registro de transacciones
- [ ] Implementar selector de moneda (USD/VES)
- [ ] Integrar API de backend

### Fase 3: Features Multimoneda

- [ ] Panel de gestión de tasas de cambio
- [ ] Conversión automática en reportes
- [ ] Dashboard con gráficos en ambas monedas
- [ ] Filtros por moneda y periodo

---

## 🔧 Configuración Inicial

### Requisitos Previos

- .NET SDK 8.0+
- Node.js 18+
- PostgreSQL 15+
- Visual Studio Code / Visual Studio 2022

### Variables de Entorno (Backend)

```env
DATABASE_CONNECTION_STRING=Host=localhost;Database=finanzas_db;Username=postgres;Password=yourpassword
DEFAULT_EXCHANGE_RATE=36.50
BASE_CURRENCY=USD
```

### Scripts de Inicio

```bash
# Backend
cd src/FinanzasApp.Api
dotnet run

# Frontend
cd client
npm run dev
```

---

## 📝 Notas Finales

- **Fecha de Creación:** 2025
- **Contexto:** Aplicación diseñada para usuarios venezolanos que manejan USD y VES diariamente.
- **Filosofía:** Código limpio, modular y con precisión decimal absoluta en cálculos financieros.

---

**🔗 Referencias:**

- [Documentación .NET](https://docs.microsoft.com/dotnet/)
- [React Docs](https://react.dev/)
- [PostgreSQL decimal](https://www.postgresql.org/docs/current/datatype-numeric.html)
- [BCV - Tasa de Cambio Oficial](http://www.bcv.org.ve/)
