# 05 - Módulos del sistema

## 1. Objetivo

Definir los módulos funcionales de `SistemaAsistencia`, sus responsabilidades, componentes Blazor, Services, DTOs y tablas de SQL Server.

Todos los módulos seguirán la arquitectura de `02-ARQUITECTURA.md`: Blazor para UI, Services para lógica de negocio y ADO.NET (`Microsoft.Data.SqlClient`) para acceso a datos.

---

## 2. Catálogo de módulos

### 2.1. Seguridad y Auditoría
- **Responsabilidad:** Inicio de sesión, gestión de usuarios, roles, permisos y bitácora de operaciones sensibles.
- **Páginas Blazor:** `Components/Pages/Seguridad/` (Login, Usuarios, Roles, Auditoria).
- **Services:** `AuthService`, `UsuarioService`, `AuditoriaService`.
- **Tablas:** `Usuarios`, `Roles`, `UsuarioRoles`, `PermisosSistema`, `RolPermisos`, `Auditoria`.

### 2.2. Empleados y Configuración Salarial
- **Responsabilidad:** Alta, edición, baja lógica de empleados, historial de sueldos (Diario / PorHora) y tarifa individual de hora extra con vigencias.
- **Páginas Blazor:** `Components/Pages/Empleados/` (Listado, Formulario, HistorialSueldos, Configuracion).
- **Services:** `EmpleadoService`.
- **Tablas:** `Empleados`, `TiposSueldo`, `HistorialSueldos`, `ConfiguracionEmpleados`.

### 2.3. Horarios y Jornadas
- **Responsabilidad:** Catálogo de horarios fijos (4 eventos diarios y tolerancia de retardo) y asignaciones con fechas de vigencia por empleado.
- **Páginas Blazor:** `Components/Pages/Horarios/` (Catalogo, ConfigurarDias, Asignaciones).
- **Services:** `HorarioService`.
- **Tablas:** `Horarios`, `HorariosDias`, `AsignacionesHorario`.

### 2.4. Asistencia
- **Responsabilidad:** Registro de marcaciones originales (manuales inicialmente; biométricas USB en fase futura), correcciones auditadas y cálculo de `AsistenciaDiaria`.
- **Páginas Blazor:** `Components/Pages/Asistencia/` (RegistroManual, ConsultaDiaria, Correcciones, Inconsistencias).
- **Services:** `AsistenciaService`.
- **Tablas:** `EventosAsistencia`, `CorreccionesAsistencia`, `AsistenciaDiaria`.

### 2.5. Incidencias, Permisos y Días No Laborados
- **Responsabilidad:** Registro de faltas, retardos, permisos (con/sin goce), incapacidades y calendario de días no laborados (obligatorios de ley y otorgados por empresa).
- **Páginas Blazor:** `Components/Pages/Incidencias/` (Incidencias, Permisos, DiasNoLaborados).
- **Services:** `IncidenciaService`.
- **Tablas:** `TiposIncidencia`, `Incidencias`, `TiposPermiso`, `Permisos`, `DiasNoLaborados`.

### 2.6. Vacaciones
- **Responsabilidad:** Solicitudes, autorizaciones, historial de días disfrutados y cálculo de saldo disponible.
- **Páginas Blazor:** `Components/Pages/Vacaciones/` (Solicitudes, Saldos, Historial).
- **Services:** `VacacionesService`.
- **Tablas:** `Vacaciones`.

### 2.7. Horas Extras
- **Responsabilidad:** Cálculo automático de horas extras a partir de las marcaciones y jornada asignada, con opción de edición manual de cantidad o importe en nómina y conservación de tarifa vigente aplicada. Distingue registros `Automatico` y `Manual` mediante `HorasExtras.Origen`.
- **Páginas Blazor:** `Components/Pages/HorasExtras/` (Consulta, ConfiguracionReglas).
- **Services:** `HorasExtrasService`.
- **Tablas:** `ReglasHorasExtras`, `HorasExtras`, `ConfiguracionEmpleados`.

### 2.8. Nómina y Pagos
- **Responsabilidad:** Administración del calendario compartido de nómina, generación de periodos, cálculo de percepciones y deducciones por vigencia salarial, edición/recálculo versionado sin bloqueo duro (nueva fila por `(NominaId, EmpleadoId, VersionCalculo)`), autorización, historial y registro de pagos.
- **Páginas Blazor:** `Components/Pages/Nomina/` (Calendario, Periodos, CalculoNomina, DetalleEmpleado, HistorialVersiones, Pagos).
- **Services:** `NominaService`.
- **Tablas:** `CalendarioNomina`, `PeriodosNomina`, `Nominas`, `NominaEmpleados`, `ConceptosNomina`, `DetalleNomina`, `HistorialNomina`, `PagosNomina`.

### 2.9. Dashboard y Reportes
- **Responsabilidad:** Resumen operativo y exportación/consulta de asistencia, retardos, faltas, incidencias, vacaciones, horas extras, desglose de nómina e historial de pagos.
- **Páginas Blazor:** `Components/Pages/Dashboard/` y `Components/Pages/Reportes/`.
- **Services:** `ReporteService`.
- **Tablas:** Consultas sobre vistas y tablas de los módulos anteriores.

### 2.10. Credencial QR y Checador
- **Responsabilidad:** Generar una credencial QR única por empleado, mostrar/descargar/regenerar el QR desde la web y registrar marcaciones desde una app cliente WinForms mediante webcam QR (activa) o lector de huellas USB DigitalPersona U.are.U 4500 (modular, pendiente de hardware/SDK).
- **Páginas/componentes Blazor:** `Empleados`, `EmpleadoDetalle`, `Components/Shared/EmpleadoQrCard.razor`.
- **App cliente:** `src/SistemaAsistencia.Checador/` (WinForms + WebView2/ZXing JS).
- **Services:** `EmpleadoService` (token), `CredencialQrService` (QR/validación), `ChecadorService` (registro), `AsistenciaService` (reglas de marcación).
- **API:** `POST /api/checador/registrar`, `GET /api/checador/estado` (clave `X-Api-Key`).
- **Tablas:** `Empleados.CodigoQrToken`; `EventosAsistencia.Origen` con `WebcamQR` y `Biometrico`.

### 2.11. Checado móvil y QR dinámico (Fase 7.3)
- **Responsabilidad:** Vincular una llave única al teléfono del empleado, mostrar un QR dinámico anti-foto en recepción, registrar la marcación desde el celular con `Origen = 'CelularQR'` y notificar en tiempo real a la app WinForms.
- **Páginas/componentes Blazor:** `DispositivoMovilCard`, `/vincular-dispositivo/{token}`, `/checar-movil`, `/recepcion-qr`.
- **App cliente:** pestaña de QR dinámico y cliente SignalR en `SistemaAsistencia.Checador`.
- **Services:** `DispositivoEmpleadoService`, `QrDinamicoService`, `ChecadorMovilService`, `AsistenciaService`.
- **Hub:** `ChecadorHub` en `/hubs/checador` (API key para WinForms).
- **Tablas:** `DispositivosEmpleado`; `EventosAsistencia.Origen` con `CelularQR`.