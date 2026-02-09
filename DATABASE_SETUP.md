# 🔧 Guía de Configuración de PostgreSQL

## Problema Detectado
**Error:** `la autentificación password falló para el usuario "postgres"`

La contraseña configurada en `appsettings.Development.json` no coincide con la contraseña de PostgreSQL.

---

## 📋 Soluciones

### **Opción 1: Actualizar la Connection String**

1. Abre: `src/FinanzasApp.Api/appsettings.Development.json`

2. Cambia la contraseña en la connection string:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Host=localhost;Database=finanzas_db_dev;Username=postgres;Password=TU_CONTRASEÑA_REAL;Port=5432"
   }
   ```

3. Guarda el archivo y vuelve a intentar.

---

### **Opción 2: Resetear la contraseña de PostgreSQL en Windows**

#### A. Usando pgAdmin (GUI)
1. Abre **pgAdmin 4** (busca en el menú inicio)
2. Click derecho en `PostgreSQL` → `Properties`
3. Ve a la pestaña `Connection`
4. Cambia la contraseña a `postgres` (o la que prefieras)

#### B. Usando línea de comandos
1. Abre **PowerShell como Administrador**
2. Navega a la carpeta de PostgreSQL (usualmente):
   ```powershell
   cd "C:\Program Files\PostgreSQL\15\bin"
   # o
   cd "C:\Program Files\PostgreSQL\16\bin"
   ```

3. Ejecuta:
   ```powershell
   .\psql.exe -U postgres
   ```

4. Si pide contraseña y no la recuerdas, edita `pg_hba.conf`:
   - Ubicación: `C:\Program Files\PostgreSQL\15\data\pg_hba.conf`
   - Cambia la línea:
     ```
     # IPv4 local connections:
     host    all             all             127.0.0.1/32            md5
     ```
   - Por:
     ```
     host    all             all             127.0.0.1/32            trust
     ```
   - Reinicia el servicio PostgreSQL:
     ```powershell
     Restart-Service postgresql-x64-15  # Ajusta el nombre según tu versión
     ```

5. Ahora conecta sin contraseña y cambia la contraseña:
   ```powershell
   .\psql.exe -U postgres
   ```
   ```sql
   ALTER USER postgres WITH PASSWORD 'postgres';
   \q
   ```

6. **IMPORTANTE:** Vuelve a cambiar `pg_hba.conf` de `trust` a `md5` y reinicia el servicio.

---

### **Opción 3: Crear un nuevo usuario PostgreSQL**

Si no quieres usar el usuario `postgres`, crea uno nuevo:

```sql
-- Conecta a PostgreSQL como superusuario
CREATE USER finanzas_user WITH PASSWORD 'finanzas123';
CREATE DATABASE finanzas_db_dev OWNER finanzas_user;
GRANT ALL PRIVILEGES ON DATABASE finanzas_db_dev TO finanzas_user;
```

Luego actualiza `appsettings.Development.json`:
```json
"DefaultConnection": "Host=localhost;Database=finanzas_db_dev;Username=finanzas_user;Password=finanzas123;Port=5432"
```

---

## ✅ Verificar la Configuración

Una vez corregida la contraseña, ejecuta:

```bash
cd "c:\Finanzas app nueva\src\FinanzasApp.Api"
dotnet ef database update --project ../FinanzasApp.Infrastructure
```

Deberías ver algo como:
```
Build started...
Build succeeded.
Applying migration '20260206151256_InitialCreate'.
Done.
```

---

## 🎯 Próximos Pasos

1. **Corregir la contraseña** (elige una de las opciones)
2. **Aplicar migraciones**: `dotnet ef database update`
3. **Ejecutar la API**: `dotnet run`
4. **Abrir Swagger**: http://localhost:5000

---

## 📞 ¿Necesitas Ayuda?

Dime cuál opción elegiste o si encontraste otro error.
