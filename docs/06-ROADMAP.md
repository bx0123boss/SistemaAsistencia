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

## Fase 7 - Integración con lector de huellas USB
- [ ] Evaluar SDK y seguridad para **DigitalPersona U.are.U 4500**.
- [ ] Implementar aplicación cliente ligera en C# que capture el evento biométrico y registre en `EventosAsistencia` con `Origen = 'Biometrico'` y `DispositivoId`.
- [ ] Validar operación en entorno real.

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