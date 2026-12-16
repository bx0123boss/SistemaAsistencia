# ============================================================================
# Script de configuración inicial de la base de datos.
#
# Crea la base SistemaAsistenciaDB (si no existe) y aplica, en orden, todos
# los scripts de tablas y semillas versionados en Database/.
#
# Se conecta por NAMED PIPE (igual que la app) porque SQL Server Browser está
# detenido/deshabilitado en esta máquina y la instancia usa puerto dinámico.
#
# Uso (desde PowerShell, en la raíz del repositorio):
#   powershell -ExecutionPolicy Bypass -File .\Database\setup.ps1
#
# Parámetros opcionales:
#   powershell -ExecutionPolicy Bypass -File .\Database\setup.ps1 -Server ".\SQLEXPRESS" -Database "SistemaAsistenciaDB"
# ============================================================================

param(
    [string]$Server   = 'np:\\.\pipe\MSSQL$SQLEXPRESS\sql\query',
    [string]$Database = "SistemaAsistenciaDB"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

$tablas = @(
    "01_Seguridad_Y_Auditoria",
    "02_Empleados_Y_Horarios",
    "03_Asistencia",
    "04_Incidencias_Y_Vacaciones",
    "05_HorasExtras_Y_Nomina",
    "06_Nomina_Versionado_Y_HorasExtras_Origen",
    "07_CalendarioNomina_Periodicidad",
    "08_ConfiguracionSistema",
    "09_AsistenciaDiaria_TrabajoDescansoObligatorio",
    "10_Empleados_CodigoQrToken",
    "11_EventosAsistencia_Origen_WebcamQR",
    "12_DispositivosEmpleado",
    "13_EventosAsistencia_Origen_CelularQR"
)

$semillas = @(
    "01_Seguridad_Inicial",
    "02_Empleados_Y_Horarios_Inicial",
    "04_Incidencias_Y_Vacaciones_Inicial",
    "05_HorasExtras_Y_Nomina_Inicial"
)

Write-Host "1/3 Creando o verificando la base [$Database] ..."
sqlcmd -S $Server -E -C -b -d master -Q "IF DB_ID(N'$Database') IS NULL BEGIN CREATE DATABASE [$Database]; END;"

Write-Host "2/3 Aplicando tablas ..."
foreach ($f in $tablas) {
    $path = Join-Path $root "Tables\$f.sql"
    Write-Host "  - $f.sql"
    sqlcmd -S $Server -E -C -b -d $Database -i $path
}

Write-Host "3/3 Aplicando semillas ..."
foreach ($f in $semillas) {
    $path = Join-Path $root "Seeds\$f.sql"
    Write-Host "  - $f.sql"
    sqlcmd -S $Server -E -C -b -d $Database -i $path
}

Write-Host ""
Write-Host "Base [$Database] lista. Abre la aplicación y crea el primer administrador desde /login."
