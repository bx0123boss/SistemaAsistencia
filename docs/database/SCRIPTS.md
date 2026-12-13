# Scripts de base de datos

Orden de ejecución para crear la base `SistemaAsistencia` desde cero:

| # | Script | Contenido |
| :---: | :--- | :--- |
| 1 | `Tables/01_Seguridad_Y_Auditoria.sql` | Usuarios, Roles, permisos y auditoría. |
| 2 | `Tables/02_Empleados_Y_Horarios.sql` | Empleados, sueldos, horarios y asignaciones. |
| 3 | `Tables/03_Asistencia.sql` | Eventos, correcciones y asistencia diaria. |
| 4 | `Tables/04_Incidencias_Y_Vacaciones.sql` | Incidencias, permisos, días no laborados y vacaciones. |
| 5 | `Tables/05_HorasExtras_Y_Nomina.sql` | Horas extras y nómina versionada. |
| 6 | `Tables/06_Nomina_Versionado_Y_HorasExtras_Origen.sql` | Ajuste: origen de horas extras y versionado real. |
| 7 | `Tables/07_CalendarioNomina_Periodicidad.sql` | Periodicidad y días de pago del calendario de nómina. |
| 8 | `Tables/08_ConfiguracionSistema.sql` | Configuración clave-valor (reglas de nómina y otros parámetros). |

Semillas:

| # | Script | Contenido |
| :---: | :--- | :--- |
| 1 | `Seeds/01_Seguridad_Inicial.sql` | Usuario administrador inicial. |
| 2 | `Seeds/02_Empleados_Y_Horarios_Inicial.sql` | Catálogos de sueldos y horarios. |
| 3 | `Seeds/04_Incidencias_Y_Vacaciones_Inicial.sql` | Catálogos de incidencias y permisos. |
| 4 | `Seeds/05_HorasExtras_Y_Nomina_Inicial.sql` | Reglas de horas extras, calendario y conceptos. |

Para bases existentes, ejecutar las migraciones pendientes
(`Tables/06_...sql` y `Tables/07_...sql`) de forma idempotente.
