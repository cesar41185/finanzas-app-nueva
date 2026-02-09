# SOLUCIÓN RÁPIDA: Habilitar acceso sin contraseña
# ===================================================
# EJECUTAR COMO ADMINISTRADOR

$PG_HBA_FILE = "C:\Program Files\PostgreSQL\18\data\pg_hba.conf"
$PG_HBA_BACKUP = "C:\Program Files\PostgreSQL\18\data\pg_hba.conf.backup"
$SERVICE_NAME = "postgresql-x64-18"

Write-Host "Haciendo backup..." -ForegroundColor Yellow
Copy-Item -Path $PG_HBA_FILE -Destination $PG_HBA_BACKUP -Force

Write-Host "Modificando pg_hba.conf..." -ForegroundColor Yellow
# Leer el archivo
$content = Get-Content -Path $PG_HBA_FILE

# Buscar y reemplazar las líneas de autenticación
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

Write-Host "Reiniciando PostgreSQL..." -ForegroundColor Yellow
Restart-Service -Name $SERVICE_NAME -Force
Start-Sleep -Seconds 5

Write-Host ""
Write-Host "LISTO! Ahora PostgreSQL acepta conexiones sin contraseña desde localhost" -ForegroundColor Green
Write-Host ""
Write-Host "Actualiza tu appsettings.Development.json y QUITA la contraseña:" -ForegroundColor Cyan
Write-Host 'Host=localhost;Database=finanzas_db_dev;Username=postgres;Port=5432' -ForegroundColor White
Write-Host ""
Write-Host "NOTA: Esto es SOLO para desarrollo. NO usar en producción." -ForegroundColor Yellow
Write-Host ""
Write-Host "Backup guardado en: $PG_HBA_BACKUP" -ForegroundColor Gray
Write-Host ""

Read-Host "Presiona Enter para salir"
