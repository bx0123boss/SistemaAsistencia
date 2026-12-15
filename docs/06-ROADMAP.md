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
## Fase 7 - Credencial QR y app cliente Checador (WinForms: QR por Webcam y Lector USB) — implementada (lector USB modular pendiente)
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