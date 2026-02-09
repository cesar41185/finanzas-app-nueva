# FINANZAS APP - Setup Base de Datos PostgreSQL
# Ejecutar como Administrador

# Configuración
$PG_HBA_FILE = "C:\Program Files\PostgreSQL\18\data\pg_hba.conf"
$PG_HBA_BACKUP = "C:\Program Files\PostgreSQL\18\data\pg_hba.conf.backup"
$SERVICE_NAME = "postgresql-x64-18"
$PROJECT_DIR = "C:\Finanzas app nueva"

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "FINANZAS APP - Setup PostgreSQL" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Verificar permisos de administrador
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "ERROR: Ejecutar como Administrador" -ForegroundColor Red
    Read-Host "Presiona Enter para salir"
    exit 1
}

# PASO 1: Backup
Write-Host "[1/5] Backup de pg_hba.conf..." -ForegroundColor Yellow
Copy-Item -Path $PG_HBA_FILE -Destination $PG_HBA_BACKUP -Force
Write-Host "      OK" -ForegroundColor Green
Write-Host ""

# PASO 2: Cambiar a trust temporal para configurar contraseña
Write-Host "[2/6] Configurando pg_hba.conf..." -ForegroundColor Yellow
$content = Get-Content -Path $PG_HBA_FILE
$newContent = @()

foreach ($line in $content) {
    # Cambiar local a trust
    if ($line -match "^local\s+all\s+all") {
        $newContent += "local   all             all                                     trust"
    }
    # Mantener host como scram-sha-256
    elseif ($line -match "^host\s+all\s+all\s+127\.0\.0\.1/32") {
        $newContent += "host    all             all             127.0.0.1/32            scram-sha-256"
    }
    elseif ($line -match "^host\s+all\s+all\s+::1/128") {
        $newContent += "host    all             all             ::1/128                 scram-sha-256"
    }
    else {
        $newContent += $line
    }
}

$newContent | Set-Content -Path $PG_HBA_FILE -Force
Write-Host "      OK" -ForegroundColor Green

# PASO 3: Iniciar servicio
Write-Host "[3/6] Iniciando PostgreSQL..." -ForegroundColor Yellow
Start-Service -Name $SERVICE_NAME 2>&1 | Out-Null
Start-Sleep -Seconds 5
Write-Host "      OK" -ForegroundColor Green

# PASO 4: Establecer contraseña
Write-Host "[4/6] Estableciendo contraseña 'postgres'..." -ForegroundColor Yellow
$psqlPath = "C:\Program Files\PostgreSQL\18\bin\psql.exe"
& $psqlPath -U postgres -d postgres -c "ALTER USER postgres WITH PASSWORD 'postgres';" 2>&1 | Out-Null
Write-Host "      OK" -ForegroundColor Green

# PASO 5: Restaurar autenticación scram-sha-256
Write-Host "[5/6] Restaurando configuración segura..." -ForegroundColor Yellow
$content = Get-Content -Path $PG_HBA_FILE
$newContent = @()

foreach ($line in $content) {
    if ($line -match "^local\s+all\s+all") {
        $newContent += "local   all             all                                     scram-sha-256"
    }
    else {
        $newContent += $line
    }
}
$newContent | Set-Content -Path $PG_HBA_FILE -Force

Restart-Service -Name $SERVICE_NAME -Force 2>&1 | Out-Null
Start-Sleep -Seconds 5
Write-Host "      OK" -ForegroundColor Green

# PASO 6: Crear BD y aplicar migraciones
Write-Host "[6/6] Aplicando migraciones..." -ForegroundColor Yellow
$env:PGPASSWORD = "postgres"
# Crear BD
$result = & $psqlPath -U postgres -d postgres -c "SELECT 1 FROM pg_database WHERE datname='finanzas_db_dev';" 2>&1
if ($result -match "1") {
    Write-Host "      BD ya existe" -ForegroundColor Gray
}
else {
    & $psqlPath -U postgres -d postgres -c "CREATE DATABASE finanzas_db_dev;" 2>&1 | Out-Null
    Write-Host "      BD creada" -ForegroundColor Green
}

# Aplicar migraciones
Set-Location -Path "$PROJECT_DIR\src\FinanzasApp.Api"
& dotnet ef database update --project ../FinanzasApp.Infrastructure 2>&1 | Out-Null

if ($LASTEXITCODE -eq 0) {
    Write-Host "      OK" -ForegroundColor Green
    Write-Host ""
    Write-Host "==================================" -ForegroundColor Green
    Write-Host "SETUP COMPLETADO" -ForegroundColor Green
    Write-Host "==================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "Usuario: postgres" -ForegroundColor White
    Write-Host "Contraseña: postgres" -ForegroundColor White
    Write-Host "BD: finanzas_db_dev" -ForegroundColor White
    Write-Host "Host: localhost:5432" -ForegroundColor White
    Write-Host ""
    Write-Host "Para iniciar la API:" -ForegroundColor Cyan
    Write-Host "  cd '$PROJECT_DIR\src\FinanzasApp.Api'" -ForegroundColor White
    Write-Host "  dotnet run" -ForegroundColor White
    Write-Host ""
}
else {
    Write-Host "      ERROR en migraciones" -ForegroundColor Red
}

Write-Host ""
Read-Host "Presiona Enter para salir"
