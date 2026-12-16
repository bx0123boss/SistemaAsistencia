# 06 - Roadmap de desarrollo

## Estrategia general

El desarrollo se ejecutará por fases incrementales. Cada fase deberá compilar, tener sus scripts SQL versionados en `Database/` (`Tables/`, `Seeds/`, `Views/`, `StoredProcedures/`) y reflejar su avance en `07-ESTADO-DESARROLLO.md`.

---

## Fase 0 - Base técnica y documentación
- [x] Estructura inicial de solución (`src/SistemaAsistencia.Web`, `Database/`, `test/`, `docs/`).
- [x] Documentación inicial (`00` a `07`, `AGENTS.md`, `README.md`).
- [x] Configurar `Data/Conexion.cs`, `appsettings.json` y registro base de Services en `Program.cs`.
- [x] Crear scripts base de creación de base de datos en `Database/`.

## Fase 1 - Seguridad y Auditoría
- [x] Tablas `Usuarios`, `Roles`, `UsuarioRoles`, `PermisosSistema`, `RolPermisos`, `Auditoria`.
- [x] Autenticación en Blazor Interactive Server.
- [x] `AuditoriaService` reutilizable para registrar cambios sensibles.

## Fase 2 - Empleados y Horarios
- [x] Tablas `Empleados`, `TiposSueldo`, `HistorialSueldos`, `ConfiguracionEmpleados`.
- [x] `EmpleadoService` y pantallas de Empleados, historial de sueldos y tarifa de hora extra.
- [x] Tablas `Horarios`, `HorariosDias`, `AsignacionesHorario`.
- [x] `HorarioService` y pantallas de configuración de horarios fijos y asignaciones con vigencia.

## Fase 3 - Asistencia Manual
- [x] Tablas `EventosAsistencia`, `CorreccionesAsistencia`, `AsistenciaDiaria`.
- [x] `AsistenciaService`: registro de los 4 eventos, validaciones de orden/duplicados, correcciones auditadas y recálculo de `AsistenciaDiaria`.
- [x] Pantallas de registro manual, consulta diaria, inconsistencias y correcciones.

## Fase 4 - Incidencias, Permisos, Días No Laborados y Vacaciones
- [x] Tablas `TiposIncidencia`, `Incidencias`, `TiposPermiso`, `Permisos`, `DiasNoLaborados`, `Vacaciones`.
- [x] `IncidenciaService` y `VacacionesService`.
- [x] Integración de justificaciones, descansos obligatorios y días otorgados por la empresa en el cálculo de `AsistenciaDiaria`.

## Fase 5 - Horas Extras y Nómina Versionada
- [x] Tablas `ReglasHorasExtras`, `HorasExtras`, `CalendarioNomina`, `PeriodosNomina`, `Nominas`, `NominaEmpleados`, `ConceptosNomina`, `DetalleNomina`, `HistorialNomina`, `PagosNomina`.
- [x] `HorasExtrasService`: cálculo automático desde asistencia (con `Origen = 'Automatico'`) + soporte para edición manual (`Origen = 'Manual'`).
- [x] `NominaService`: cálculo sobre calendario compartido, edición/recálculo sin bloqueo duro, versionado por `(NominaId, EmpleadoId, VersionCalculo)` sin borrar el desglose anterior, autorización, advertencia de diferencias cuando ya existan pagos y registro de `PagosNomina`.

## Fase 6 - Dashboard, Reportes y Pruebas
- [x] `ReporteService` y vistas de reportes operativos (resumen de asistencia) y de nómina (historial de pagos).
- [ ] Pruebas unitarias en `test/` para retardos, faltas, cambios salariales dentro del periodo, horas extras y recálculo versionado. **Omitidas por ahora: la validación se hará manualmente.**
## Fase 7 - Credencial QR, app cliente Checador y Checado Móvil
> Fase dividida en dos entregables: **7.1** generación/descarga de QR único en la web y **7.2** app cliente WinForms. El escaneo QR por webcam quedó implementado; el lector USB DigitalPersona U.are.U 4500 sigue modular y pendiente de hardware/SDK. No se usa Entity Framework Core.

### 7.1. Generación y descarga de QR único en `SistemaAsistencia.Web`
- [x] Migración SQL `Database/Tables/10_Empleados_CodigoQrToken.sql`: agrega `CodigoQrToken UNIQUEIDENTIFIER UNIQUE NOT NULL` a `Empleados`, backfill de existentes con `NEWID()` y default `NEWID()`; `Database/Tables/02_Empleados_Y_Horarios.sql` actualizado para instalaciones nuevas.
- [x] Migración SQL `Database/Tables/11_EventosAsistencia_Origen_WebcamQR.sql`: amplía `CK_EventosAsistencia_Origen` para `Manual`, `Biometrico` y `WebcamQR`; `Database/Tables/03_Asistencia.sql` actualizado para instalaciones nuevas.
- [x] `EmpleadoService`: genera automáticamente el token GUID al registrar; conserva el token en ediciones; agrega regeneración auditada que invalida el QR anterior.
- [x] Generación de imagen QR (`QRCoder`) con payload versionado de datos del empleado + `CodigoQrToken`; no contiene solo Id o NumeroEmpleado.
- [x] UI en `Pages/Empleados/` (registro y detalle/edición): muestra QR automáticamente, descarga PNG y regenera token.
- [x] API interna de checador (`X-Api-Key` configurable): valida QR contra `CodigoQrToken` y registra eventos reutilizando `AsistenciaService` con `Origen = 'WebcamQR'` o `'Biometrico'` y `DispositivoId`.
- [x] Decisión de integración registrada en `docs/decisions/ADR-004-FASE-7-CHECADOR.md`.

### 7.2. App cliente WinForms (`src/SistemaAsistencia.Checador/`)
- [x] Proyecto WinForms `src/SistemaAsistencia.Checador/` dentro de `SistemaAsistencia.sln` (`net9.0-windows` por SDK disponible; retarget a .NET 10 LTS pendiente de entorno).
- [x] Configuración local: URL de la API, API key, `DispositivoId`, método de entrada (`Webcam QR`, `Lector USB` o `Ambos`) y tipo de evento (`Entrada`, `SalidaComida`, `EntradaComida`, `Salida`).
- [x] Modo bandeja del sistema (*System Tray*) y **ventana flotante (`TopMost`)** de confirmación visual y sonora (verde = éxito con nombre, tipo de evento y hora; ámbar = advertencia/duplicado; rojo = QR/huella no reconocido).
- [x] **Módulo Webcam QR (activo por defecto):** captura y decodificación embebidas con WebView2 + ZXing JS local. El host WinForms recibe el QR por `WebMessageReceived`, lo envía a la API y registra en `EventosAsistencia` con `Origen = 'WebcamQR'` y `DispositivoId`.
  > Nota: se usó WebView2 + ZXing JS porque el entorno de desarrollo no tenía acceso a NuGet para restaurar OpenCvSharp4/ZXing.Net. La app requiere el runtime de WebView2 en la PC de checado.
- [x] **Módulo Lector Biométrico USB (opcional / modular):** contrato `ILectorBiometrico` desacoplado y adaptador/stub `LectorBiometricoUareU`; queda listo para integrar el SDK de **DigitalPersona U.are.U 4500**.
- [ ] Integrar el SDK real y el enrolamiento/correspondencia huella-empleado cuando se conecte el hardware; registrará con `Origen = 'Biometrico'`.

### 7.3. Checado Móvil por Llave Única de Dispositivo + QR Dinámico en Recepción — implementada
> Modalidad inversa sin instalar app nativa: cada empleado vincula una llave criptográfica única a su teléfono y escanea un QR dinámico mostrado en recepción. Las vistas móviles se sirven desde la misma aplicación Blazor; no se usa Entity Framework Core.

- [x] **Base de datos y seguridad de dispositivo:**
  - [x] Crear `Database/Tables/12_DispositivosEmpleado.sql` con `Id`, `EmpleadoId`, `LlaveHash NVARCHAR(128) NULL`, `TokenActivacion NVARCHAR(100) NULL`, `TokenActivacionExpira DATETIME2 NULL`, `NombreDispositivo NVARCHAR(150) NULL`, `FechaVinculacion DATETIME2 NULL` y `Activo BIT`. Índice único filtrado de `LlaveHash` (`WHERE LlaveHash IS NOT NULL`) e índice único filtrado `(EmpleadoId) WHERE Activo = 1`; la vinculación desactiva los dispositivos anteriores del empleado.
  - [x] Crear `Database/Tables/13_EventosAsistencia_Origen_CelularQR.sql` para ampliar `CK_EventosAsistencia_Origen` a `Manual`, `Biometrico`, `CelularQR` y `WebcamQR`; actualizar `Database/Tables/03_Asistencia.sql`, `Database/setup.ps1` y `docs/database/SCRIPTS.md`.
- [x] **Enrolamiento único del celular (una llave activa por empleado):**
  - [x] Agregar la sección **Dispositivo Móvil** en `Pages/Empleados/` (registro y detalle/edición): estado del dispositivo, generar enlace/QR de activación de un solo uso con vigencia de 15 minutos y botón **Revocar dispositivo**.
  - [x] Crear la vista pública `/vincular-dispositivo/{token}`. Generar en JS un secreto de 256 bits con `crypto.getRandomValues`, guardarlo en `localStorage`, calcular su SHA-256 con `crypto.subtle` y enviarlo al servidor para registrarlo en `LlaveHash`; invalidar `TokenActivacion`, desactivar dispositivos previos y confirmar la vinculación.
  - [x] Configurar `Checador:UrlPublica` para que el enlace/QR de activación use la URL LAN/HTTPS accesible desde el celular.
- [x] **QR dinámico anti-foto en recepción:**
  - [x] Implementar `QrDinamicoService` con HMAC-SHA256 y ventanas TOTP de 30 segundos (ventana actual y anterior), usando el secreto `Checador:QrDinamicoSecret`.
  - [x] Mostrar el QR dinámico en la vista web `/recepcion-qr` (requiere usuario autenticado de administración/RH/supervisión) y en una pestaña de `SistemaAsistencia.Checador` (consulta el QR por API con `X-Api-Key`).
- [x] **Escaneo, registro y notificación en tiempo real:**
  - [x] Crear `/checar-movil` (con `manifest.json` e iconos para anclar a pantalla de inicio), layout móvil limpio y lectura de cámara trasera por JS Interop. Se reutilizó ZXing JS local ya vendorizado en el proyecto.
  - [x] La vista móvil permite elegir `Entrada`, `SalidaComida`, `EntradaComida` o `Salida`, verifica la llave en `localStorage`, escanea el QR de recepción y llama a `ChecadorMovilService`, que valida el dispositivo activo y el token dinámico y registra en `EventosAsistencia` mediante `AsistenciaService` con `Origen = 'CelularQR'` y `DispositivoId = Celular-{IdDispositivo}`.
  - [x] Crear el Hub de SignalR `/hubs/checador` (protegido con la API key para el cliente WinForms). Al registrar un checado móvil válido se envía la notificación a `SistemaAsistencia.Checador`, que muestra su ventana flotante `TopMost` con nombre, evento y hora.
  - [x] Documentar que las vistas móviles requieren HTTPS para cámara y `crypto.subtle`, y registrar la decisión de arquitectura en `docs/decisions/ADR-005-FASE-7-3-CHECADO-MOVIL.md`.

## Pendientes (mejoras post-Fase 6)
- [x] Dashboard operativo: indicadores de empleados activos, asistencia/retardos/faltas del día, periodos de nómina y pagos recientes.
- [x] Ampliar reportes: desglose de nómina por periodo (reutilizando `NominaService`) y exportación a CSV.
- [x] Revisar el cálculo de vacaciones por antigüedad (días conforme a LFT, no acumulables) y su integración con la prima vacacional.

## Fase 8 - Rediseño visual (UI/UX) — completada
> Alcance exclusivamente visual. No se modifican `Services`, `Models` ni `DTOs`; se conservan las llamadas y reglas de negocio existentes.
- [x] Header superior unificado: marca, navegación horizontal con iconos, perfil del usuario y cierre de sesión.
- [x] Sistema de diseño en `wwwroot/app.css`: fondo `#F4F7FB`, tarjetas con bordes suaves y sombra, tipografía Inter/Segoe UI, botones, badges y tablas.
- [x] Dashboard de 3 columnas estilo HR Service Desk: selector/listado de empleados, perfil, detalles laborales, línea de tiempo, pestañas, métricas, vacaciones y próxima nómina.
- [x] Modernizar `Pages/Empleados/`: búsqueda, tarjeta de listado, badges de estado y acciones compactas.
- [x] Verificar compilación y revisar que no cambien Services ni la lógica de negocio.