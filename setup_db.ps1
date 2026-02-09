# SETUP BASE DE DATOS - Contraseña: postgres
# Ejecutar como Administrador

$PG_HBA_FILE = "C:\Program Files\PostgreSQL\18\data\pg_hba.conf"
$PG_HBA_BACKUP = "C:\Program Files\PostgreSQL\18\data\pg_hba.conf.backup"
$SERVICE_NAME = "postgresql-x64-18"
$PROJECT_DIR = "C:\Finanzas app nueva"
$psqlPath = "C:\Program Files\PostgreSQL\18\bin\psql.exe"

Write-Host ""
Write-Host "==================================" -ForegroundColor Cyan
Write-Host "FINANZAS APP - Setup PostgreSQL" -ForegroundColor Cyan
Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""

# Verificar admin
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "ERROR: Ejecutar como Administrador" -ForegroundColor Red
    exit 1
}

# PASO 1: Backup y configurar trust temporalmente
Write-Host "[1/6] Configurando acceso temporal..." -ForegroundColor Yellow
Copy-Item -Path $PG_HBA_FILE -Destination $PG_HBA_BACKUP -Force

$content = Get-Content -Path $PG_HBA_FILE
$newContent = @()
foreach ($line in $content) {
    if ($line -match "^host\s+all\s+all\s+127\.0\.0\.1/32") {
        $newContent += "host    all             all             127.0.0.1/32            trust"
    }
    elseif ($line -match "^host\s+all\s+all\s+::1/128") {
        $newContent += "host    all             all             ::1/128                 trust"
    }
    else {
        $newContent += $line
    }
}
$newContent | Set-Content -Path $PG_HBA_FILE -Force
Write-Host "      OK" -ForegroundColor Green

# PASO 2: Reiniciar para aplicar trust
Write-Host "[2/6] Reiniciando PostgreSQL..." -ForegroundColor Yellow
Restart-Service -Name $SERVICE_NAME -Force
Start-Sleep -Seconds 5
Write-Host "      OK" -ForegroundColor Green

# PASO 3: Cambiar contraseña
Write-Host "[3/6] Estableciendo contraseña 'postgres'..." -ForegroundColor Yellow
& $psqlPath -U postgres -d postgres -c "ALTER USER postgres WITH PASSWORD 'postgres';" 2>&1 | Out-Null
Write-Host "      OK" -ForegroundColor Green

# PASO 4: Restaurar autenticación con contraseña
Write-Host "[4/6] Configurando autenticación..." -ForegroundColor Yellow
$content = Get-Content -Path $PG_HBA_FILE
$newContent = @()
foreach ($line in $content) {
    if ($line -match "^host\s+all\s+all\s+127\.0\.0\.1/32") {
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
Restart-Service -Name $SERVICE_NAME -Force
Start-Sleep -Seconds 5
Write-Host "      OK" -ForegroundColor Green

# PASO 5: Crear base de datos
Write-Host "[5/6] Creando base de datos..." -ForegroundColor Yellow
$env:PGPASSWORD = "postgres"
$dbExistsCmd = "SELECT 1 FROM pg_database WHERE datname='finanzas_db_dev';"
$result = & $psqlPath -U postgres -d postgres -c $dbExistsCmd 2>&1

if ($result -match "1") {
    Write-Host "      BD ya existe" -ForegroundColor Gray
}
else {
    & $psqlPath -U postgres -d postgres -c "CREATE DATABASE finanzas_db_dev;" 2>&1 | Out-Null
    Write-Host "      BD creada" -ForegroundColor Green
}

# PASO 6: Aplicar migraciones
Write-Host "[6/6] Aplicando migraciones..." -ForegroundColor Yellow
Set-Location -Path "$PROJECT_DIR\src\FinanzasApp.Api"
$efOutput = & dotnet ef database update --project ../FinanzasApp.Infrastructure 2>&1

if ($LASTEXITCODE -eq 0) {
    Write-Host "      OK" -ForegroundColor Green
    Write-Host ""
    Write-Host "==================================" -ForegroundColor Green
    Write-Host "CONFIGURACION COMPLETADA" -ForegroundColor Green
    Write-Host "==================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "Contraseña PostgreSQL: postgres" -ForegroundColor White
    Write-Host ""
    Write-Host "Para iniciar la API:" -ForegroundColor Cyan
    Write-Host "  cd '$PROJECT_DIR\src\FinanzasApp.Api'" -ForegroundColor White
    Write-Host "  dotnet run" -ForegroundColor White
    Write-Host ""
}
else {
    Write-Host "      ERROR" -ForegroundColor Red
    Write-Host $efOutput -ForegroundColor Gray
}

Write-Host ""
Read-Host "Presiona Enter para salir"
