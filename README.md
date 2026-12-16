## 3. README.md

# Sistema de Asistencia y Nómina

Aplicación web desarrollada en C# y Blazor para administrar la asistencia de empleados y calcular sus remuneraciones.

## Tecnologías

- .NET 10 LTS
- ASP.NET Core Blazor Web App
- SQL Server
- ADO.NET
- Microsoft.Data.SqlClient

## Funcionalidades

- Empleados.
- Horarios laborales.
- Asistencia.
- Permisos.
- Vacaciones.
- Incidencias.
- Días no laborados.
- Horas extras.
- Cálculo interno de nómina.
- Reportes.
- Credencial QR única por empleado.
- App cliente WinForms de checado (webcam QR; lector USB modular).
- Checado móvil por llave de dispositivo y QR dinámico de recepción.

## Arquitectura

Aplicación basada en componentes Blazor, Services, Models, DTOs y acceso a datos mediante ADO.NET.

## Documentación

Consultar la carpeta `docs/` para conocer el alcance, arquitectura, modelo de datos, reglas de negocio y estado del desarrollo.

## Checador (Fase 7)

1. Aplicar las migraciones `10_Empleados_CodigoQrToken.sql`, `11_EventosAsistencia_Origen_WebcamQR.sql`, `12_DispositivosEmpleado.sql` y `13_EventosAsistencia_Origen_CelularQR.sql` (o ejecutar `Database/setup.ps1` en una instalación nueva).
2. Configurar la misma API key en `src/SistemaAsistencia.Web/appsettings.json` y `src/SistemaAsistencia.Checador/appsettings.json` (`Checador:ApiKey` / `ApiKey`).
3. Iniciar la aplicación web.
4. Ajustar `UrlBase` y `DispositivoId` en `src/SistemaAsistencia.Checador/appsettings.json` según el equipo de checado.
5. Ejecutar el proyecto `src/SistemaAsistencia.Checador` en Windows. Requiere el runtime de Microsoft Edge WebView2 y una webcam.

El lector DigitalPersona U.are.U 4500 queda como módulo modular (`ILectorBiometrico`) hasta contar con hardware y SDK. Su integración no cambia el flujo de confirmación ni la API de registro.

## Checado móvil y QR dinámico (Fase 7.3)

1. Aplicar las migraciones `12_DispositivosEmpleado.sql` y `13_EventosAsistencia_Origen_CelularQR.sql`.
2. Configurar `Checador:QrDinamicoSecret`, `Checador:ApiKey` y `Checador:UrlPublica` en `src/SistemaAsistencia.Web/appsettings.json`.
3. Abrir los puertos TCP 5279 y 7064. El script `scripts/abrir-puertos-lan.ps1` debe ejecutarse como administrador.
4. Iniciar la aplicación. Kestrel escucha en `0.0.0.0:5279` (HTTP) y `0.0.0.0:7064` (HTTPS). Para acceder desde la red local de forma directa usa `http://192.168.1.81:5279`; para las vistas móviles usa `https://192.168.1.81:7064`.
5. En `Empleados`, generar el enlace/QR de activación del dispositivo y abrirlo desde el celular usando la URL pública (HTTPS).
6. En `/checar-movil`, seleccionar el tipo de evento, abrir la cámara y escanear el QR que se muestra en `/recepcion-qr`. El escáner usa por defecto la cámara trasera principal, permite cambiar de cámara y admite zoom con gesto de pinza cuando el teléfono lo soporta.
7. La app WinForms conectada al hub SignalR muestra la ventana flotante con el nombre, evento y hora.

Las vistas móviles requieren HTTPS con un certificado confiable en el teléfono para habilitar la cámara y `crypto.subtle`. Ajustar `Checador:UrlPublica` si cambia la IP o el nombre del servidor.

## Estado

Fases 1 a 8 implementadas en la parte web, con la Fase 7.1/7.2 (credencial QR + checador WinForms con webcam QR) y la Fase 7.3 (checado móvil + QR dinámico + SignalR) implementadas. Queda pendiente integrar el SDK del lector USB U.are.U 4500 cuando se cuente con el hardware y realizar las pruebas físicas de cámara/teléfono, además del retarget a .NET 10 LTS cuando se instale el SDK correspondiente.