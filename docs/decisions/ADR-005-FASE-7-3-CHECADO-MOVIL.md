# ADR-005 - Checado móvil por llave de dispositivo y QR dinámico

**Estado:** Aceptado
**Fecha:** 2026-12-15

## Contexto

La Fase 7.3 agrega una modalidad de checado sin instalar una app nativa:

- Cada empleado vincula una llave criptográfica única a su teléfono.
- El empleado escanea un QR dinámico mostrado en recepción.
- La marcación se registra desde la vista móvil de la aplicación Blazor.
- Recepción debe recibir una notificación en tiempo real en la app WinForms.

Se mantiene la arquitectura existente: Blazor, Services, ADO.NET y `Microsoft.Data.SqlClient`, sin Entity Framework Core.

## Decisión

1. **Dispositivos móviles:** se crea `DispositivosEmpleado` con `LlaveHash`, `TokenActivacion`, `TokenActivacionExpira`, `NombreDispositivo`, `FechaVinculacion` y `Activo`.
   - `LlaveHash` almacena únicamente el SHA-256 hexadecimal del secreto generado en el navegador.
   - Se permiten filas pendientes con `LlaveHash = NULL`; la unicidad se aplica con un índice único filtrado.
   - Un índice único filtrado sobre `EmpleadoId` (`WHERE Activo = 1`) garantiza un solo dispositivo activo por empleado.
   - Al vincular un dispositivo nuevo, los anteriores se desactivan en la misma transacción.
   - El token de activación es aleatorio de 32 bytes, de un solo uso y vence a los 15 minutos.

2. **Generación de llave en el teléfono:** la vista `/vincular-dispositivo/{token}` usa `window.crypto.getRandomValues` para generar 256 bits, guarda la llave en `localStorage` y envía al servidor únicamente su SHA-256 mediante `crypto.subtle`.

3. **QR dinámico anti-foto:** `QrDinamicoService` genera tokens HMAC-SHA256 sobre ventanas TOTP de 30 segundos. Se acepta la ventana actual y la anterior. El secreto vive únicamente en el servidor (`Checador:QrDinamicoSecret`).
   - La vista `/recepcion-qr` muestra el QR y requiere usuario autenticado de administración/RH/supervisión.
   - La app WinForms obtiene el QR mediante `GET /api/checador/qr-dinamico` usando `X-Api-Key`; nunca recibe el secreto.

4. **Registro móvil:** la vista pública `/checar-movil` invoca directamente a `ChecadorMovilService` mediante Blazor Interactive Server. El servicio valida el QR dinámico, el dispositivo activo y el empleado, y registra la marcación con `AsistenciaService`, `Origen = 'CelularQR'` y `DispositivoId = Celular-{IdDispositivo}`. No se crearon endpoints públicos adicionales para el checado móvil.

5. **Notificación en tiempo real:** el Hub `ChecadorHub` se expone en `/hubs/checador`. La app WinForms se conecta con `Microsoft.AspNetCore.SignalR.Client` usando la API key en la query string. Al registrarse una marcación móvil válida, el hub envía `MarcacionRegistrada` y WinForms muestra su ventana flotante `TopMost`.

6. **Lector QR móvil:** se reutiliza ZXing JS local, ya vendorizado para la WebView2 del checador, en lugar de jsQR/html5-qrcode. Esto evita dependencias de CDN o descargas externas y mantiene el mismo motor de lectura en ambos clientes.

7. **PWA:** se agregaron `manifest.json`, iconos y un service worker mínimo para permitir anclar `/checar-movil` a la pantalla de inicio. La aplicación sigue requiriendo conexión con el servidor.

8. **Red local:** `launchSettings.json` escucha en `0.0.0.0` para HTTP (5279) y HTTPS (7064). `Checador:UrlPublica` define la URL usada en los enlaces de activación. Los puertos se abren con `scripts/abrir-puertos-lan.ps1` para perfiles Private/Domain.

## Consecuencias

- El teléfono debe abrir la aplicación mediante HTTPS con un certificado confiable para poder usar cámara y `crypto.subtle`.
- La API key y el secreto del QR dinámico deben cambiarse en producción.
- Si el empleado cambia de teléfono, se debe revocar el dispositivo y generar un nuevo enlace de activación.
- El lector de huellas USB continúa siendo un módulo independiente pendiente de hardware/SDK.
- La marcación móvil no requiere usuario y contraseña, pero depende de la llave del dispositivo y de un QR de recepción vigente.

## Archivos y scripts

- `Database/Tables/12_DispositivosEmpleado.sql`
- `Database/Tables/13_EventosAsistencia_Origen_CelularQR.sql`
- `src/SistemaAsistencia.Web/Services/DispositivoEmpleadoService.cs`
- `src/SistemaAsistencia.Web/Services/QrDinamicoService.cs`
- `src/SistemaAsistencia.Web/Services/ChecadorMovilService.cs`
- `src/SistemaAsistencia.Web/Hubs/ChecadorHub.cs`
- `src/SistemaAsistencia.Web/Components/Pages/Movil/`
- `src/SistemaAsistencia.Web/Components/Pages/Recepcion/RecepcionQr.razor`
- `src/SistemaAsistencia.Checador/Services/ChecadorRealtimeClient.cs`
