# ADR-004 - Credencial QR y app cliente del checador

**Estado:** Aceptado
**Fecha:** 2026-12-15

## Contexto

La Fase 7 requiere:

1. Generar y descargar un código QR único por empleado desde la web.
2. Contar con una aplicación cliente WinForms instalada en la PC de checado que
   registre marcaciones mediante webcam QR y, de forma opcional, mediante un
   lector de huellas USB DigitalPersona U.are.U 4500.

El QR no puede contener solo el Id o Número de empleado porque sería trivial
falsificarlo. La app cliente no debe duplicar las reglas de asistencia
(validaciones de secuencia, duplicados, recálculo de `AsistenciaDiaria`).

## Decisión

1. **Token QR en base de datos:** `Empleados.CodigoQrToken` es un
   `UNIQUEIDENTIFIER NOT NULL UNIQUE`, generado con `Guid.NewGuid()` al crear al
   empleado y rellenado con `NEWID()` para los existentes. Regenerarlo invalida
   el QR anterior.
2. **Payload versionado:** el QR contiene
   `SAQR|v1|{EmpleadoId}|{NumeroEmpleado}|{CodigoQrToken:N}`. El servidor valida
   el número y el token contra la base de datos; no confía únicamente en el Id.
3. **Generación de imagen:** `CredencialQrService` construye el payload con
   `QRCoder` y devuelve un PNG. La UI muestra la imagen, permite descargarla y
   regenerar el token con auditoría.
4. **API interna de checador:** el cliente WinForms se comunica con
   `POST /api/checador/registrar` y `GET /api/checador/estado`, protegidos con la
   clave compartida `X-Api-Key` (`Checador:ApiKey`). La API valida la credencial y
   registra la marcación reutilizando `AsistenciaService`; no se conecta
   directamente a SQL ni duplica reglas.
5. **Origen de la marcación:** `EventosAsistencia.Origen` admite `Manual`,
   `Biometrico` y `WebcamQR`. La restricción se amplió mediante migración.
6. **Cliente WinForms:** el proyecto `SistemaAsistencia.Checador` usa WinForms y
   embebe WebView2 para la captura de cámara y la decodificación con ZXing JS.
   El host WinForms recibe el texto del QR por `WebMessageReceived`, llama a la
   API y muestra una ventana flotante `TopMost` con confirmación visual y sonora.
   Se eligió WebView2 + ZXing JS porque el entorno de desarrollo no tiene acceso
   a NuGet para restaurar OpenCvSharp4/ZXing.Net; la lógica de escaneo queda
   aislada tras la página local del escáner y puede reemplazarse posteriormente.
7. **Lector USB modular:** `ILectorBiometrico` desacopla el lector. La
   implementación `LectorBiometricoUareU` queda como adaptador/stub desconectado
   hasta contar con el hardware y el SDK de DigitalPersona. El flujo de
   confirmación y registro es el mismo; el origen sería `Biometrico`.

## Consecuencias

- El QR generado es único por empleado y puede invalidarse regenerando el token.
- La app cliente requiere el runtime de Microsoft Edge WebView2 y una webcam.
- La API key es un secreto compartido: debe cambiarse en producción y mantenerse
  sincronizada entre `appsettings.json` de la web y del checador.
- El lector USB aún no identifica huellas por sí solo; falta definir/incorporar
  el enrolamiento y la correspondencia huella-empleado cuando se integre el SDK.
- El proyecto WinForms se creó para `net9.0-windows` por el SDK disponible; el
  retarget a .NET 10 LTS sigue pendiente de entorno.

## Archivos y scripts

- `Database/Tables/10_Empleados_CodigoQrToken.sql`
- `Database/Tables/11_EventosAsistencia_Origen_WebcamQR.sql`
- `src/SistemaAsistencia.Web/Services/EmpleadoService.cs`
- `src/SistemaAsistencia.Web/Services/CredencialQrService.cs`
- `src/SistemaAsistencia.Web/Services/ChecadorService.cs`
- `src/SistemaAsistencia.Web/Api/ChecadorEndpoints.cs`
- `src/SistemaAsistencia.Web/Components/Shared/EmpleadoQrCard.razor`
- `src/SistemaAsistencia.Checador/`
