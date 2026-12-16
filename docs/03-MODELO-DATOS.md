# 03 - Modelo de datos

## 1. Objetivo

Definir la estructura inicial de la base de datos de SistemaAsistencia.

La base de datos utilizará SQL Server. Los nombres de tablas y campos deberán mantenerse consistentes y utilizarse en español.

El modelo debe permitir administrar empleados, jornadas laborales, asistencia, incidencias, vacaciones y cálculo interno de remuneraciones.

Se deberá conservar el historial de información que pueda afectar cálculos anteriores.

## 2. Consideraciones generales

1. Un empleado tendrá un esquema de remuneración por día o por hora.
2. Los sueldos tendrán historial y fechas de vigencia.
3. Todos los empleados compartirán un mismo calendario de nómina.
4. Los horarios serán fijos para cada empleado durante su vigencia.
5. Los cambios de horario tendrán una fecha de inicio de vigencia.
6. Las marcaciones originales de asistencia deberán conservarse.
7. Las correcciones de asistencia deberán quedar registradas.
8. Las nóminas podrán modificarse después de calcularse.
9. Se deberá conservar el historial de los cálculos y modificaciones.
10. Los importes monetarios utilizarán `decimal(18,2)`.

## 3. Tablas principales

### 3.1. Empleados

Tabla principal de empleados.

Campos propuestos:

- Id
- NumeroEmpleado
- Nombre
- ApellidoPaterno
- ApellidoMaterno
- Telefono
- Correo
- FechaIngreso
- FechaBaja
- Activo
- FechaRegistro
- FechaModificacion
- CodigoQrToken (UNIQUEIDENTIFIER, único y no nulo; token GUID para la credencial QR)

El número de empleado deberá ser único.

`CodigoQrToken` se genera automáticamente al registrar al empleado y se rellena para empleados existentes mediante migración. El QR no debe contener únicamente el Id o NumeroEmpleado: se construye con una combinación versionada de datos del empleado (`EmpleadoId`, `NumeroEmpleado`) y `CodigoQrToken`. Formato implementado: `SAQR|v1|{EmpleadoId}|{NumeroEmpleado}|{CodigoQrToken:N}`. Al regenerar el token, el QR anterior queda invalidado.

### 3.2. TiposSueldo

Catálogo de modalidades de remuneración.

Valores iniciales:

- Diario.
- PorHora.

Campos:

- Id
- Nombre
- Descripcion
- Activo

### 3.3. HistorialSueldos

Conservará los cambios de sueldo de cada empleado.

Campos:

- Id
- EmpleadoId
- TipoSueldoId
- Importe
- FechaInicioVigencia
- FechaFinVigencia
- FechaRegistro
- UsuarioRegistroId
- Observaciones

No se deberá sobrescribir el sueldo anterior cuando exista un incremento o modificación.

Las vigencias de un mismo empleado no deberán traslaparse.

### 3.4. Horarios

Catálogo de jornadas laborales.

Campos:

- Id
- Nombre
- Descripcion
- Activo

### 3.5. HorariosDias

Define las horas de trabajo correspondientes a cada día de la semana.

Campos:

- Id
- HorarioId
- DiaSemana
- HoraEntrada
- HoraSalida
- HoraSalidaComida
- HoraEntradaComida
- DiaLaborable
- ToleranciaRetardoMinutos

El diseño deberá permitir horarios que crucen la medianoche si posteriormente se requieren.

### 3.6. AsignacionesHorario

Relaciona empleados con horarios durante una vigencia determinada.

Campos:

- Id
- EmpleadoId
- HorarioId
- FechaInicioVigencia
- FechaFinVigencia
- FechaRegistro
- UsuarioRegistroId
- Observaciones


Un empleado tendrá una sola asignación de horario vigente para una misma fecha.

Cuando cambie su jornada, se registrará una nueva asignación. La anterior conservará su vigencia histórica.

### 3.7. EventosAsistencia

Almacena las marcaciones originales de los empleados.

Campos:

- Id
- EmpleadoId
- FechaHora
- TipoEvento
- Origen
- DispositivoId
- FechaRegistro

Tipos de evento:

- Entrada.
- SalidaComida.
- EntradaComida.
- Salida.

El origen distinguirá registros manuales, biométricos, de webcam QR y de celular: `Manual`, `Biometrico`, `CelularQR` y `WebcamQR`. La restricción `CK_EventosAsistencia_Origen` debe permitir los cuatro valores.

Las marcaciones originales no deberán eliminarse ni modificarse directamente.

### 3.8. CorreccionesAsistencia

Registra correcciones realizadas sobre las marcaciones.

Campos:

- Id
- EventoAsistenciaId
- EmpleadoId
- FechaHoraOriginal
- FechaHoraCorregida
- TipoEventoOriginal
- TipoEventoCorregido
- Motivo
- UsuarioRegistroId
- FechaRegistro

El historial deberá permitir identificar el valor original y el corregido.

### 3.9. AsistenciaDiaria

Contendrá el resumen calculado de asistencia por empleado y fecha.

Campos:

- Id
- EmpleadoId
- Fecha
- HoraEntrada
- HoraSalidaComida
- HoraEntradaComida
- HoraSalida
- MinutosRetardo
- MinutosTrabajados
- MinutosComida
- MinutosExtra
- EstadoAsistencia
- Observaciones
- FechaCalculo

Esta tabla será un resumen derivado de las marcaciones, horarios y correcciones.

Deberá poder recalcularse cuando se modifiquen registros relacionados.

### 3.10. TiposIncidencia

Catálogo de incidencias.

Ejemplos:

- Falta.
- Retardo.
- Ausencia justificada.
- Permiso con goce.
- Permiso sin goce.
- Incapacidad.
- Otras incidencias.

Campos:

- Id
- Nombre
- Descripcion
- AfectaAsistencia
- AfectaSueldo
- Activo

### 3.11. Incidencias

Registro de incidencias por empleado.

Campos:

- Id
- EmpleadoId
- TipoIncidenciaId
- FechaInicio
- FechaFin
- Motivo
- Observaciones
- Estado
- UsuarioRegistroId
- FechaRegistro

Se deberán contemplar incidencias de día completo y, cuando corresponda, por horas o minutos.

### 3.12. TiposPermiso

Catálogo de permisos.

Campos:

- Id
- Nombre
- ConGoce
- Activo

### 3.13. Permisos

Registra permisos solicitados o asignados a empleados.

Campos:

- Id
- EmpleadoId
- TipoPermisoId
- FechaInicio
- FechaFin
- HoraInicio
- HoraFin
- Motivo
- Estado
- UsuarioRegistroId
- FechaRegistro

El permiso deberá indicar si afecta o no el sueldo.

### 3.14. Vacaciones

Registra los periodos vacacionales de cada empleado.

Campos:

- Id
- EmpleadoId
- FechaSolicitud
- FechaInicio
- FechaFin
- DiasSolicitados
- DiasAutorizados
- Estado
- Observaciones
- UsuarioRegistroId

Se deberá conservar el historial de solicitudes y días disfrutados.

El saldo de vacaciones deberá poder calcularse a partir de los derechos generados y los días utilizados.

### 3.15. DiasNoLaborados

Permite administrar días no laborados.

Campos:

- Id
- Fecha
- Nombre
- Tipo
- Descripcion
- Activo

Tipos iniciales:

- Descanso obligatorio.
- Día adicional otorgado por la empresa.

El sistema también deberá considerar los días de descanso ordinarios definidos en los horarios.

### 3.16. ReglasHorasExtras

Catálogo de reglas para calcular horas extras.

Campos:

- Id
- Nombre
- Descripcion
- FactorPago
- LimiteHoras
- FechaInicioVigencia
- FechaFinVigencia
- Activo

Los límites, factores y condiciones deberán definirse conforme a las reglas laborales aplicables.

### 3.17. HorasExtras

Registro de horas extras detectadas o capturadas.

Campos:

- Id
- EmpleadoId
- Fecha
- Minutos
- Origen (`Automatico` calculado desde asistencia / `Manual` capturado o ajustado)
- ReglaHorasExtrasId
- ImporteCalculado
- Observaciones
- UsuarioRegistroId
- FechaRegistro

El sistema podrá obtener horas extras a partir de las marcaciones y la jornada asignada.

No se requerirá autorización previa para que las horas extras se consideren en el cálculo interno.

### 3.18. CalendarioNomina

Representa el calendario compartido por todos los empleados.

Campos:

- Id
- Nombre
- Activo
- Periodicidad (`Semanal` / `Quincenal` / `Mensual`)
- DiasPago (días después del fin del periodo para la fecha de pago)

Inicialmente existirá un calendario común para todos los empleados. La periodicidad y los días de pago permiten generar los periodos de nómina de forma automática.

### 3.19. PeriodosNomina

Define los periodos de pago del calendario.

Campos:

- Id
- CalendarioNominaId
- FechaInicio
- FechaFin
- FechaPago
- Estado
- FechaRegistro

Los periodos deberán tener fechas concretas y no deberán traslaparse.

La periodicidad podrá configurarse en el calendario para generar los periodos correspondientes.

### 3.20. Nominas

Representa el cálculo general de un periodo.

Campos:

- Id
- PeriodoNominaId
- FechaCalculo
- TotalPercepciones
- TotalDeducciones
- TotalNeto
- Estado
- UsuarioCalculoId
- FechaModificacion

La nómina podrá recalcularse y modificarse.

No existirá un bloqueo definitivo que impida modificar una nómina calculada.

### 3.21. NominaEmpleados

Contendrá el resultado del cálculo individual de cada empleado.

Campos:

- Id
- NominaId
- EmpleadoId
- SueldoBase
- TotalPercepciones
- TotalDeducciones
- TotalNeto
- FechaCalculo
- VersionCalculo

Cada recálculo o ajuste manual genera una **nueva fila** por `(NominaId, EmpleadoId, VersionCalculo)`; la fila anterior y su desglose en `DetalleNomina` se conservan para poder consultar cualquier versión histórica. Los pagos en `PagosNomina` quedan vinculados a la fila de versión sobre la que se realizaron.

### 3.22. ConceptosNomina

Catálogo de conceptos que pueden participar en los cálculos.

Ejemplos:

- Sueldo ordinario.
- Horas extras.
- Pago por descanso obligatorio trabajado.
- Bonificación.
- Descuento por falta.
- Descuento por permiso sin goce.
- Ajuste positivo.
- Ajuste negativo.

Campos:

- Id
- Nombre
- TipoConcepto
- Descripcion
- Activo

Tipos:

- Percepción.
- Deducción.

### 3.23. DetalleNomina

Desglose de los conceptos calculados por empleado.

Campos:

- Id
- NominaEmpleadoId
- ConceptoNominaId
- Descripcion
- Cantidad
- ImporteUnitario
- ImporteTotal
- Origen
- ReferenciaId

Cada concepto deberá poder rastrearse hasta su origen cuando corresponda.

Por ejemplo, un descuento por falta deberá poder relacionarse con la incidencia que lo generó.

### 3.24. HistorialNomina

Conservará las modificaciones y recálculos de las nóminas.

Campos:

- Id
- NominaId
- Version
- Fecha
- UsuarioId
- Accion
- Motivo
- DatosAnteriores
- DatosNuevos

Se deberá conservar evidencia de los cálculos anteriores para poder consultar cómo se obtuvo un importe.

### 3.25. PagosNomina

Registra los pagos realizados a los empleados.

Campos:

- Id
- NominaEmpleadoId
- FechaPago
- Importe
- MetodoPago
- Referencia
- Observaciones
- UsuarioRegistroId

El sistema deberá permitir consultar los pagos realizados y sus posibles diferencias respecto al importe calculado.

### 3.26. Usuarios y permisos

Tablas propuestas:

- Usuarios.
- Roles.
- UsuarioRoles.
- PermisosSistema.
- RolPermisos.

Estas tablas permitirán controlar el acceso a las funcionalidades del sistema.

### 3.27. Auditoria

Registrará las operaciones relevantes.

Campos:

- Id
- UsuarioId
- Fecha
- TablaAfectada
- RegistroId
- Accion
- ValoresAnteriores
- ValoresNuevos

### 3.28. ConfiguracionEmpleados

Almacena configuraciones individuales que afectan el cálculo de remuneraciones de cada empleado.

Campos propuestos:

- Id
- EmpleadoId
- PrecioHoraExtra
- FechaInicioVigencia
- FechaFinVigencia
- FechaRegistro
- UsuarioRegistroId
- Observaciones

Cada empleado podrá tener una tarifa de hora extra diferente.

Ejemplo:

| Empleado | Precio por hora extra |
|---|---:|
| Empleado 1 | $10.00 |
| Empleado 2 | $15.00 |
| Empleado 3 | $20.00 |

Los cambios de tarifa deberán conservar su historial mediante fechas de vigencia.

La tarifa aplicable será la que corresponda a la fecha de la hora extra registrada.

La estructura podrá ampliarse posteriormente para incorporar otras configuraciones individuales sin modificar las reglas generales del sistema.

### 3.29. ConfiguracionSistema

Configuración general del sistema mediante pares clave-valor, para que las reglas de nómina y otros parámetros sean editables sin tocar código.

Campos:

- Clave
- Valor
- Tipo (`entero` / `decimal` / `texto` / `booleano` / `json`)
- Descripcion
- Activo

Claves iniciales (con valores por defecto conforme a LFT, editables por cada empresa):

- `Nomina.DescuentoRetardoTipo` (`Ninguno` / `Proporcional` / `DiaCompleto`)
- `Nomina.PrimaDominical` (0.25)
- `Nomina.PrimaVacacional` (0.25)
- `Nomina.RedondeoMinutos` (`Floor` / `Round` / `Ceil`)
- `Nomina.RedondeoCentavos` (`Floor` / `Round` / `Ceil`)
- `Nomina.ToleranciaRetardoDefault` (minutos)

### 3.30. DispositivosEmpleado

Almacena la llave criptográfica única vinculada al teléfono celular de cada empleado para el checado móvil mediante escaneo del QR dinámico de recepción (`Origen = 'CelularQR'`).

Campos:

- Id
- EmpleadoId
- LlaveHash
- TokenActivacion
- TokenActivacionExpira
- NombreDispositivo
- FechaVinculacion
- Activo

Reglas de integridad:

- `LlaveHash` deberá ser único (`UNIQUE`) y almacenar el hash SHA-256 en hexadecimal del secreto de 256 bits generado en el navegador móvil del empleado, nunca el secreto en texto plano. La unicidad se implementa con un índice único filtrado (`WHERE LlaveHash IS NOT NULL`) para permitir filas pendientes de activación con `LlaveHash = NULL`.
- Un empleado podrá tener únicamente un dispositivo con `Activo = 1` a la vez. Se refuerza con un índice único filtrado sobre `EmpleadoId` (`WHERE Activo = 1`); al vincular un dispositivo nuevo, los registros anteriores del mismo empleado pasarán a `Activo = 0` en la misma transacción.
- Las filas pendientes de activación usan `Activo = 0`, `LlaveHash = NULL`, `TokenActivacion` y `TokenActivacionExpira`. Al abrir el enlace y vincular el teléfono, la fila se actualiza con el hash, `FechaVinculacion`, `NombreDispositivo` y `Activo = 1`.
- `TokenActivacion` será de un solo uso y caducará automáticamente al cumplirse `TokenActivacionExpira` (vigencia de 15 minutos). Al consumirse se limpian ambos campos.
- El registro de la marcación desde el celular usará `Origen = 'CelularQR'` en `EventosAsistencia`.

Scripts: `Database/Tables/12_DispositivosEmpleado.sql` para la tabla y `Database/Tables/13_EventosAsistencia_Origen_CelularQR.sql` para ampliar el origen de asistencia.

## 4. Relaciones principales

- Un empleado puede tener múltiples registros de sueldo.
- Un empleado puede tener múltiples asignaciones de horario.
- Un horario contiene varios días configurados.
- Un empleado puede tener múltiples eventos de asistencia.
- Un empleado puede tener múltiples dispositivos históricos, pero solo uno activo.
- Un empleado puede tener múltiples incidencias.
- Un empleado puede tener múltiples permisos y vacaciones.
- Un empleado puede tener múltiples registros de horas extras.
- Un calendario contiene múltiples periodos de nómina.
- Un periodo puede generar una nómina.
- Una nómina contiene múltiples registros de empleados.
- Cada registro de empleado contiene múltiples conceptos de nómina.
- Cada registro de nómina puede tener uno o varios pagos.
- Cada nómina puede tener múltiples versiones e historiales de modificación.

## 5. Integridad y restricciones

Se deberán implementar:

- Claves primarias.
- Claves foráneas.
- Restricciones de unicidad.
- Índices para consultas frecuentes.
- Validaciones de vigencias.
- Restricciones para evitar periodos duplicados o traslapados cuando corresponda.

Las operaciones que modifiquen información relacionada deberán utilizar transacciones.

## 6. Consideraciones para el desarrollo

Este documento representa un modelo inicial, no un script SQL definitivo.

Antes de crear las tablas se deberá revisar:

1. Las relaciones entre entidades.
2. Las restricciones de vigencias.
3. Los campos obligatorios.
4. Los tipos de datos.
5. Los índices.
6. La estrategia de recálculo de asistencia y nómina.
7. La conservación de versiones anteriores de los cálculos.

No crear todas las tablas de manera indiscriminada en una sola operación. Implementar el modelo por módulos y validar sus relaciones.