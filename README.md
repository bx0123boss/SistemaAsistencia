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

## Arquitectura

Aplicación basada en componentes Blazor, Services, Models, DTOs y acceso a datos mediante ADO.NET.

## Documentación

Consultar la carpeta `docs/` para conocer el alcance, arquitectura, modelo de datos, reglas de negocio y estado del desarrollo.

## Checador (Fase 7)

1. Aplicar las migraciones `10_Empleados_CodigoQrToken.sql` y `11_EventosAsistencia_Origen_WebcamQR.sql` (o ejecutar `Database/setup.ps1` en una instalación nueva).
2. Configurar la misma API key en `src/SistemaAsistencia.Web/appsettings.json` y `src/SistemaAsistencia.Checador/appsettings.json` (`Checador:ApiKey` / `ApiKey`).
3. Iniciar la aplicación web.
4. Ajustar `UrlBase` y `DispositivoId` en `src/SistemaAsistencia.Checador/appsettings.json` según el equipo de checado.
5. Ejecutar el proyecto `src/SistemaAsistencia.Checador` en Windows. Requiere el runtime de Microsoft Edge WebView2 y una webcam.

El lector DigitalPersona U.are.U 4500 queda como módulo modular (`ILectorBiometrico`) hasta contar con hardware y SDK. Su integración no cambia el flujo de confirmación ni la API de registro.

## Estado

Fases 1 a 8 completadas en la parte web, con la Fase 7 (credencial QR + checador WinForms con webcam QR) implementada. Queda pendiente integrar el SDK del lector USB U.are.U 4500 cuando se cuente con el hardware, y el retarget a .NET 10 LTS cuando se instale el SDK correspondiente.