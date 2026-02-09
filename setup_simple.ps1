# SETUP SIMPLE - PostgreSQL con Trust Auth
# Ejecutar como Administrador

$PG_HBA_FILE = "C:\Program Files\PostgreSQL\18\data\pg_hba.conf"
$PG_HBA_BACKUP = "C:\Program Files\PostgreSQL\18\data\pg_hba.conf.backup"
$SERVICE_NAME = "postgresql-x64-18"
$PROJECT_DIR = "C:\Finanzas app nueva"
$psqlPath = "C:\Program Files\PostgreSQL\18\bin\psql.exe"

Write-Host ""
Write-Host "==================================" -ForegroundColor Cyan
Write-Host "SETUP FINANZAS APP" -ForegroundColor Cyan
Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""

# Verificar admin
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "ERROR: Debes ejecutar como Administrador" -ForegroundColor Red
    exit 1
}

# PASO 1: Detener servicio
Write-Host "[1/5] Deteniendo PostgreSQL..." -ForegroundColor Yellow
Stop-Service -Name $SERVICE_NAME -Force
Start-Sleep -Seconds 3
Write-Host "      OK" -ForegroundColor Green

# PASO 2: Backup y cambiar a trust
Write-Host "[2/5] Configurando pg_hba.conf..." -ForegroundColor Yellow
Copy-Item -Path $PG_HBA_FILE -Destination $PG_HBA_BACKUP -Force
$content = Get-Content -Path $PG_HBA_FILE
$newContent = @()
foreach ($line in $content) {
    if ($line -match "^host") {
        if ($line -match "127\.0\.0\.1/32|::1/128") {
            $newContent += $line -replace "\s+\w+$", " trust"
        } else {
            $newContent += $line
        }
    } else {
        $newContent += $line
    }
}
$newContent | Set-Content -Path $PG_HBA_FILE -Force
Write-Host "      OK" -ForegroundColor Green

# PASO 3: Iniciar servicio
Write-Host "[3/5] Iniciando PostgreSQL..." -ForegroundColor Yellow
Start-Service -Name $SERVICE_NAME
Start-Sleep -Seconds 5
Write-Host "      OK" -ForegroundColor Green

# PASO 4: Crear base de datos
Write-Host "[4/5] Creando base de datos..." -ForegroundColor Yellow
$result = & $psqlPath -U postgres -d postgres -t -c "SELECT 1 FROM pg_database WHERE datname='finanzas_db_dev';" 2>&1
if ($result -match "1") {
    Write-Host "      BD ya existe" -ForegroundColor Gray
} else {
    & $psqlPath -U postgres -d postgres -c "CREATE DATABASE finanzas_db_dev;" 2>&1 | Out-Null
    Write-Host "      BD creada" -ForegroundColor Green
}

# PASO 5: Aplicar migraciones
Write-Host "[5/5] Aplicando migraciones..." -ForegroundColor Yellow
Set-Location -Path "$PROJECT_DIR\src\FinanzasApp.Api"
& dotnet ef database update --project ../FinanzasApp.Infrastructure 2>&1 | Out-Null

if ($LASTEXITCODE -eq 0) {
    Write-Host "      OK" -ForegroundColor Green
    Write-Host ""
    Write-Host "==================================" -ForegroundColor Green
    Write-Host "COMPLETADO" -ForegroundColor Green
    Write-Host "==================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "Base de datos: finanzas_db_dev" -ForegroundColor White
    Write-Host "Usuario: postgres" -ForegroundColor White
    Write-Host "Autenticación: trust (sin contraseña)" -ForegroundColor White
    Write-Host ""
    Write-Host "Para iniciar la API:" -ForegroundColor Cyan
    Write-Host "  cd '$PROJECT_DIR\src\FinanzasApp.Api'" -ForegroundColor White
    Write-Host "  dotnet run" -ForegroundColor White
    Write-Host ""
} else {
    Write-Host "      ERROR" -ForegroundColor Red
}

Read-Host "Presiona Enter para salir"
