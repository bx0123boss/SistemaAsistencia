# 07 - Estado del desarrollo

**Última actualización:** 2026-12-12  
**Fase actual:** Fase 3 completada - Listo para Fase 4 (Incidencias, Permisos, Días No Laborados y Vacaciones)

---

## 1. Resumen ejecutivo

El proyecto se encuentra en etapa de definición y arranque técnico. La arquitectura base (`.NET 10`, Blazor Interactive Server, SQL Server, ADO.NET con `Microsoft.Data.SqlClient` y capa de Services) y las reglas de negocio principales ya están documentadas.

## 2. Decisiones confirmadas

1. **Nómina editable sin bloqueo duro:** La nómina permanece editable/recalculable mediante versionado e historial en `HistorialNomina`. Los pagos ya registrados en `PagosNomina` no se alteran automáticamente.
2. **Horas extras:** Se calculan automáticamente a partir de la asistencia y la tarifa vigente del empleado, con opción de edición manual de cantidad o importe en la nómina.
3. **Calendario compartido:** Todos los empleados comparten un mismo calendario de nómina (`CalendarioNomina`).
4. **Acceso a datos:** Exclusivamente ADO.NET (`Microsoft.Data.SqlClient`) sin Entity Framework Core.
5. **Estructura de carpetas real:** Scripts SQL en `Database/` (`Tables/`, `Seeds/`, `Views/`, `StoredProcedures/`) y pruebas en `test/`.

## 3. Estado por módulo

| Módulo | Base de datos | Service | UI Blazor | Estado |
| :--- | :---: | :---: | :---: | :--- |
| Base técnica (`Conexion.cs`, DI) | Lista (`SistemaAsistenciaDB` limpia) | Listo (`Data/Conexion.cs`) | N/A | Completado |
| Seguridad y Auditoría | Listo (`01_Seguridad_Y_Auditoria.sql`) | Listo (`AuthService`, `UsuarioService`, `AuditoriaService`) | Listo (`Login`, `Usuarios`, `Auditoria`) | Completado |
| Empleados y Sueldos | Listo (`02_Empleados_Y_Horarios.sql`) | Listo (`EmpleadoService`) | Listo (`Empleados`, `EmpleadoDetalle`) | Completado |
| Horarios y Asignaciones | Listo (`02_Empleados_Y_Horarios.sql`) | Listo (`HorarioService`) | Listo (`Horarios`, `EmpleadoDetalle`) | Completado |
| Asistencia Manual | Listo (`03_Asistencia.sql`) | Listo (`AsistenciaService`) | Listo (`Asistencia`, `Inconsistencias`) | Completado |
| Incidencias / Permisos / Días no laborados | Pendiente | Pendiente | Pendiente | No iniciado |
| Vacaciones | Pendiente | Pendiente | Pendiente | No iniciado |
| Horas Extras | Pendiente | Pendiente | Pendiente | No iniciado |
| Nómina y Pagos | Pendiente | Pendiente | Pendiente | No iniciado |
| Dashboard y Reportes | Pendiente | Pendiente | Pendiente | No iniciado |
| Lector USB (U.are.U 4500) | Pendiente | Pendiente | Pendiente | Fase futura |

## 4. Próximos pasos inmediatos

1. Crear los scripts SQL de la **Fase 4 (Incidencias, Permisos, Días No Laborados y Vacaciones)** dentro de `Database/Tables/`.
2. Implementar `IncidenciaService` y `VacacionesService` junto con su integración en el cálculo de `AsistenciaDiaria` y pantallas Blazor.
3. Registrar el avance en este archivo después de cada implementación verificada.

## 5. Reglas pendientes de validar antes de Fase 5

- Minutos exactos de tolerancia por defecto para retardos.
- Fórmula exacta de descuento por retardo y tratamiento de retardos acumulados.
- Criterio de redondeo de minutos/horas y centavos.
- Tratamiento exacto de días de descanso obligatorio trabajados y prima vacacional conforme a LFT.