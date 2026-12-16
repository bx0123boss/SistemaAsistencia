# ============================================================================
# Abre los puertos TCP 5279 (HTTP) y 7064 (HTTPS) para la red local.
# Ejecutar como Administrador:
#   powershell -ExecutionPolicy Bypass -File .\scripts\abrir-puertos-lan.ps1
# ============================================================================

$reglas = @(
    @{ Nombre = 'SistemaAsistencia Web HTTP 5279';  Puerto = 5279 },
    @{ Nombre = 'SistemaAsistencia Web HTTPS 7064'; Puerto = 7064 }
)

foreach ($regla in $reglas) {
    $existente = Get-NetFirewallRule -DisplayName $regla.Nombre -ErrorAction SilentlyContinue
    if ($null -eq $existente) {
        New-NetFirewallRule `
            -DisplayName $regla.Nombre `
            -Direction Inbound `
            -Protocol TCP `
            -LocalPort $regla.Puerto `
            -Action Allow `
            -Profile Private,Domain | Out-Null
        Write-Host "Regla creada: $($regla.Nombre)"
    }
    else {
        Write-Host "La regla ya existe: $($regla.Nombre)"
    }
}

Write-Host "Puertos 5279 y 7064 habilitados para perfiles Private y Domain."
