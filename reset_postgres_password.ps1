# ===================================================================
# Script de Reseteo de Contraseña de PostgreSQL 18
# ===================================================================
# IMPORTANTE: Ejecutar como ADMINISTRADOR
# ===================================================================

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "PostgreSQL Password Reset - PostgreSQL 18" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

# Variables
$POSTGRES_VERSION = "18"
$PG_DATA_DIR = "C:\Program Files\PostgreSQL\$POSTGRES_VERSION\data"
$PG_BIN_DIR = "C:\Program Files\PostgreSQL\$POSTGRES_VERSION\bin"
$PG_HBA_FILE = "$PG_DATA_DIR\pg_hba.conf"
$PG_HBA_BACKUP = "$PG_DATA_DIR\pg_hba.conf.backup_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
$SERVICE_NAME = "postgresql-x64-$POSTGRES_VERSION"

# Verificar que se ejecuta como Administrador
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "ERROR: Este script debe ejecutarse como Administrador" -ForegroundColor Red
    Write-Host "Click derecho en PowerShell -> 'Ejecutar como administrador'" -ForegroundColor Yellow
    Read-Host "Presiona Enter para salir"
    exit 1
}

Write-Host "[1/6] Haciendo backup de pg_hba.conf..." -ForegroundColor Yellow
try {
    Copy-Item -Path $PG_HBA_FILE -Destination $PG_HBA_BACKUP -Force
    Write-Host "      Backup guardado en: $PG_HBA_BACKUP" -ForegroundColor Green
} catch {
    Write-Host "      ERROR: No se pudo hacer backup: $_" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "[2/6] Modificando pg_hba.conf para permitir acceso sin contraseña..." -ForegroundColor Yellow

# Leer el archivo y modificar las líneas de autenticación
$content = Get-Content -Path $PG_HBA_FILE
$newContent = $content | ForEach-Object {
    if ($_ -match "^host\s+all\s+all\s+127\.0\.0\.1/32\s+(md5|scram-sha-256)") {
        $_ -replace "(md5|scram-sha-256)", "trust"
    } elseif ($_ -match "^host\s+all\s+all\s+::1/128\s+(md5|scram-sha-256)") {
        $_ -replace "(md5|scram-sha-256)", "trust"
    } else {
        $_
    }
}

$newContent | Set-Content -Path $PG_HBA_FILE -Force
Write-Host "      pg_hba.conf modificado (autenticación: trust)" -ForegroundColor Green

Write-Host ""
Write-Host "[3/6] Reiniciando servicio PostgreSQL..." -ForegroundColor Yellow
try {
    Restart-Service -Name $SERVICE_NAME -Force
    Start-Sleep -Seconds 3
    Write-Host "      Servicio reiniciado correctamente" -ForegroundColor Green
} catch {
    Write-Host "      ERROR: No se pudo reiniciar el servicio: $_" -ForegroundColor Red
    # Restaurar backup
    Copy-Item -Path $PG_HBA_BACKUP -Destination $PG_HBA_FILE -Force
    exit 1
}

Write-Host ""
Write-Host "[4/6] Cambiando contraseña del usuario 'postgres'..." -ForegroundColor Yellow
Write-Host "      Ingresa la nueva contraseña que deseas usar:" -ForegroundColor Cyan
$newPassword = Read-Host "      Nueva contraseña"

if ([string]::IsNullOrWhiteSpace($newPassword)) {
    Write-Host "      ERROR: La contraseña no puede estar vacía" -ForegroundColor Red
    # Restaurar backup
    Copy-Item -Path $PG_HBA_BACKUP -Destination $PG_HBA_FILE -Force
    Restart-Service -Name $SERVICE_NAME -Force
    exit 1
}

# Cambiar la contraseña usando psql
try {
    $psqlPath = "$PG_BIN_DIR\psql.exe"
    $sqlCommand = "ALTER USER postgres WITH PASSWORD '$newPassword';"
    
    & $psqlPath -U postgres -d postgres -c $sqlCommand 2>&1 | Out-Null
    
    Write-Host "      Contraseña cambiada exitosamente" -ForegroundColor Green
} catch {
    Write-Host "      ERROR: No se pudo cambiar la contraseña: $_" -ForegroundColor Red
    # Restaurar backup
    Copy-Item -Path $PG_HBA_BACKUP -Destination $PG_HBA_FILE -Force
    Restart-Service -Name $SERVICE_NAME -Force
    exit 1
}

Write-Host ""
Write-Host "[5/6] Restaurando configuración segura de pg_hba.conf..." -ForegroundColor Yellow
try {
    Copy-Item -Path $PG_HBA_BACKUP -Destination $PG_HBA_FILE -Force
    Write-Host "      Configuración restaurada" -ForegroundColor Green
} catch {
    Write-Host "      ERROR: No se pudo restaurar pg_hba.conf: $_" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "[6/6] Reiniciando servicio PostgreSQL con configuración segura..." -ForegroundColor Yellow
try {
    Restart-Service -Name $SERVICE_NAME -Force
    Start-Sleep -Seconds 3
    Write-Host "      Servicio reiniciado correctamente" -ForegroundColor Green
} catch {
    Write-Host "      ERROR: No se pudo reiniciar el servicio: $_" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "=====================================" -ForegroundColor Green
Write-Host "PROCESO COMPLETADO EXITOSAMENTE" -ForegroundColor Green
Write-Host "=====================================" -ForegroundColor Green
Write-Host ""
Write-Host "Nueva contraseña: $newPassword" -ForegroundColor Cyan
Write-Host ""
Write-Host "Ahora actualiza el archivo appsettings.Development.json con esta contraseña:" -ForegroundColor Yellow
Write-Host 'Host=localhost;Database=finanzas_db_dev;Username=postgres;Password=' -NoNewline -ForegroundColor White
Write-Host $newPassword -ForegroundColor Cyan
Write-Host ";Port=5432" -ForegroundColor White
Write-Host ""
Write-Host "Backup del archivo original guardado en:" -ForegroundColor Gray
Write-Host "$PG_HBA_BACKUP" -ForegroundColor Gray
Write-Host ""

Read-Host "Presiona Enter para salir"
