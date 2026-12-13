# 07 - Estado del desarrollo

**Última actualización:** 2026-12-12
**Fase actual:** Fases 1–6 completadas - Fase 7 en espera de hardware (lector USB U.are.U 4500)

---

## 1. Resumen ejecutivo

La arquitectura base y los módulos de Seguridad/Auditoría, Empleados y Sueldos, Horarios, Asistencia, Incidencias/Permisos/Días no laborados, Vacaciones, Horas Extras, Nómina Versionada y Reportes ya están implementados, compilan y se integran entre sí. Existe un proyecto de pruebas unitarias (`test/SistemaAsistencia.Tests`) que cubre el cálculo de asistencia y nómina. El acceso a datos se realiza exclusivamente con ADO.NET (`Microsoft.Data.SqlClient`) mediante Services.

Nota técnica: el proyecto compila actualmente contra `net9.0` (SDK disponible en el entorno). El retarget a .NET 10 LTS se documenta como pendiente de entorno cuando se instale el SDK correspondiente.

## 2. Decisiones confirmadas

1. **Nómina editable sin bloqueo duro:** La nómina permanece editable/recalculable mediante versionado. Cada recálculo o ajuste genera una nueva fila en `NominaEmpleados` por `(NominaId, EmpleadoId, VersionCalculo)` sin borrar el desglose anterior, y se registra en `HistorialNomina`. Los pagos ya registrados en `PagosNomina` no se alteran ni se reasignan.
2. **Horas extras:** Se calculan automáticamente a partir de la asistencia (`AsistenciaDiaria.MinutosExtra`) con `HorasExtras.Origen = 'Automatico'`, y pueden editarse manualmente (`Origen = 'Manual'`) desde la pantalla de horas extras o desde la nómina.
3. **Calendario compartido:** Todos los empleados comparten un mismo calendario de nómina (`CalendarioNomina`).
4. **Acceso a datos:** Exclusivamente ADO.NET (`Microsoft.Data.SqlClient`) sin Entity Framework Core.
5. **Estructura de carpetas real:** Scripts SQL en `Database/` (`Tables/`, `Seeds/`, `Views/`, `StoredProcedures/`) y pruebas en `test/`.

## 3. Estado por módulo

| Módulo | Base de datos | Service | UI Blazor | Estado |
| :--- | :---: | :---: | :---: | :--- |
| Base técnica (`Conexion.cs`, DI) | Lista | Listo (`Data/Conexion.cs`) | N/A | Completado |
| Seguridad y Auditoría | Listo (`01_Seguridad_Y_Auditoria.sql`) | Listo (`AuthService`, `UsuarioService`, `AuditoriaService`) | Listo (`Login`, `Usuarios`, `Auditoria`) | Completado |
| Empleados y Sueldos | Listo (`02_Empleados_Y_Horarios.sql`) | Listo (`EmpleadoService`) | Listo (`Empleados`, `EmpleadoDetalle`) | Completado |
| Horarios y Asignaciones | Listo (`02_Empleados_Y_Horarios.sql`) | Listo (`HorarioService`) | Listo (`Horarios`, `EmpleadoDetalle`) | Completado |
| Asistencia Manual | Listo (`03_Asistencia.sql`) | Listo (`AsistenciaService`) | Listo (`Asistencia`, `Inconsistencias`) | Completado |
| Incidencias / Permisos / Días no laborados | Listo (`04_Incidencias_Y_Vacaciones.sql`) | Listo (`IncidenciaService`) | Listo (`Incidencias`, `Permisos`, `DiasNoLaborados`) | Completado |
| Vacaciones | Listo (`04_Incidencias_Y_Vacaciones.sql`) | Listo (`VacacionesService`) | Listo (`Vacaciones`) | Completado |
| Horas Extras | Listo (`05_HorasExtras_Y_Nomina.sql`) | Listo (`HorasExtrasService`) | Listo (`HorasExtras`) | Completado |
| Nómina y Pagos | Listo (`05_HorasExtras_Y_Nomina.sql` + `06_Nomina_Versionado_Y_HorasExtras_Origen.sql`) | Listo (`NominaService`) | Listo (`Nomina`) | Completado |
| Dashboard y Reportes | Listo (consulta sobre tablas existentes) | Listo (`ReporteService`) | Listo (`Reportes`) | Completado |
| Pruebas unitarias | N/A | N/A | N/A | Listo (`test/SistemaAsistencia.Tests`, MSTest) |
| Lector USB (U.are.U 4500) | Pendiente | Pendiente | Pendiente | En espera de hardware |

## 4. Lo que se corrigió/cerró en Fase 5

1. **Versionado real:** `NominaEmpleados` ya no se sobrescribe. Cada cálculo/ajuste inserta una nueva fila por versión y `DetalleNomina` conserva el desglose de cada versión. Se puede consultar cualquier versión histórica desde la pantalla de Nómina.
2. **Horas extras automáticas integradas al cálculo:** `NominaService` sincroniza `HorasExtrasService.CalcularDesdeAsistenciaAsync` antes de calcular, y distingue registros automáticos de manuales (`HorasExtras.Origen`).
3. **Edición manual de horas extras desde la nómina:** en el desglose del empleado se pueden agregar o editar horas extras; el guardado genera una nueva versión de nómina.
4. **Cambios salariales dentro del periodo:** el sueldo ordinario se calcula por tramos de vigencia de `HistorialSueldos`, tanto para sueldo diario como por hora.
5. **Autorización y cierre:** `AutorizarNominaAsync` marca la nómina como `Autorizada`; `MarcarPeriodoPagadoAsync` marca el periodo como `Pagado` (requiere nómina autorizada). Un recálculo posterior devuelve la nómina a `Calculada` y el periodo a `Calculado` para revisión.
6. **Advertencia de diferencias:** la lista de empleados muestra lo pagado y la diferencia frente al neto de la versión consultada, incluyendo pagos hechos sobre versiones anteriores.

## 5. Lo que se cerró en Fase 6

1. **Pruebas unitarias (`test/SistemaAsistencia.Tests`, MSTest):** se hizo testeable la lógica pura de cálculo (`EvaluarAsistenciaDia`, `ConstruirRenglonesCalculo`, `ConstruirSegmentosDiarios`, `TasaEnFecha`, `CalcularPeriodo` se marcaron `internal` + `InternalsVisibleTo`). Cubren retardos, faltas, descanso, horas extras, sueldo diario con cambio salarial dentro del periodo, descuento por falta/permiso sin goce, sueldo por hora, horas extras y el cálculo de fechas de periodos.
2. **`ReporteService`:** `ObtenerResumenAsistenciaAsync` (resumen por empleado: días, faltas, retardos, horas trabajadas/extra) y `ObtenerHistorialPagosAsync` (historial de pagos por rango de fechas).
3. **Pantalla `Reportes`:** selector de rango de fechas con resumen de asistencia e historial de pagos.
4. **Generación automática de periodos:** `NominaService.GenerarPeriodosAsync` genera periodos (Semanal/Quincenal/Mensual) a partir de la periodicidad y días de pago del `CalendarioNomina`, omitiendo traslapes. Migración `07_CalendarioNomina_Periodicidad.sql`.
5. **Configuración clave-valor:** tabla `ConfiguracionSistema` + `ConfiguracionService` (lectura/escritura tipada) + pantalla `Configuración`. Claves iniciales: descuento por retardo, prima dominical, prima vacacional, redondeo de minutos/centavos y tolerancia por defecto. Migración `08_ConfiguracionSistema.sql`.
6. **UI de reglas de horas extras:** CRUD de `ReglasHorasExtras` (nombre, factor, límite, vigencia, activo) dentro de la pantalla de horas extras.

## 6. Próximos pasos inmediatos

1. **Fase 7 (en espera de hardware):** cuando tengas el lector **DigitalPersona U.are.U 4500**, evaluar su SDK e implementar la app cliente en C# (bandeja del sistema + popup) que registre en `EventosAsistencia` con `Origen = 'Biometrico'`.
2. **Cablear las reglas de nómina en el cálculo** (ver sección 7): los parámetros ya son configurables desde la UI; falta que `NominaService`/`VacacionesService`/`AsistenciaService` los lean y apliquen (descuento por retardo, prima dominical, prima vacacional, redondeo).
3. Aplicar el retarget a .NET 10 LTS cuando se instale el SDK correspondiente.
4. (Opcional) Dashboard con indicadores operativos y reportes de nómina por periodo.

## 7. Reglas configuradas pero aún no cableadas al cálculo

La infraestructura ya está (tabla + UI + service), pero el cálculo aún no las aplica:

- Descuento por retardo (`Nomina.DescuentoRetardoTipo`: Ninguno/Proporcional/DiaCompleto).
- Prima dominical (`Nomina.PrimaDominical`).
- Prima vacacional (`Nomina.PrimaVacacional`).
- Redondeo de minutos y centavos (`Nomina.RedondeoMinutos` / `Nomina.RedondeoCentavos`).
- Tolerancia por defecto (`Nomina.ToleranciaRetardoDefault`, aún se usa la del horario).
