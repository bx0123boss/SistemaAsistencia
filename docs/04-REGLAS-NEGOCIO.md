# 04 - Reglas de negocio

## 1. Objetivo

Documentar las reglas que deberá aplicar el sistema para calcular asistencia, incidencias y remuneraciones.

Las reglas deberán implementarse en Services y no directamente en los componentes Blazor.

Las reglas que dependan de legislación laboral deberán verificarse antes de implementarse.

## 2. Empleados y remuneraciones

### 2.1. Tipos de sueldo

Cada empleado tendrá uno de estos esquemas:

- Sueldo por día.
- Sueldo por hora.

El sistema deberá identificar el tipo de sueldo antes de realizar cualquier cálculo.

### 2.2. Historial de sueldo

Los cambios de sueldo deberán tener fecha de vigencia.

Cuando exista un cambio de sueldo dentro de un periodo de nómina, el sistema deberá utilizar el importe que correspondía a cada fecha.

Ejemplo:

Un empleado tiene un sueldo diario de $300 hasta el día 15 y a partir del día 16 recibe $350.

El cálculo del periodo deberá considerar ambos importes según sus respectivas vigencias.

No se deberán modificar cálculos históricos simplemente porque el sueldo actual haya cambiado.

## 3. Calendario de nómina

Todos los empleados compartirán un mismo calendario de nómina.

El calendario definirá:

- Periodicidad.
- Fecha de inicio de cada periodo.
- Fecha de fin.
- Fecha de pago.

La periodicidad deberá poder configurarse.

Los periodos deberán generarse a partir de ese calendario y no calcularse de manera independiente para cada empleado.

## 4. Horarios y jornadas

### 4.1. Horario fijo

Cada empleado tendrá una jornada laboral asignada.

La jornada definirá:

- Hora de entrada.
- Hora de salida.
- Hora de salida a comer.
- Hora de regreso de comida.
- Días laborables.
- Días de descanso.
- Tolerancia de retardos.

No se contempla inicialmente trabajar con horarios rotativos por producción.

### 4.2. Cambios de horario

Cuando se modifique la jornada de un empleado, se deberá registrar una nueva asignación con su fecha de inicio de vigencia.

El horario anterior deberá conservarse para consultar y calcular periodos anteriores.

El cambio solamente afectará las fechas posteriores a su entrada en vigor.

### 4.3. Días de descanso

Los días de descanso ordinarios se determinarán mediante la jornada asignada.

Los días de descanso obligatorio y los días adicionales otorgados por la empresa se administrarán por separado.

## 5. Registro de asistencia

Cada empleado podrá registrar cuatro eventos:

1. Entrada.
2. Salida a comer.
3. Entrada de comer.
4. Salida.

El sistema deberá relacionar cada evento con el horario vigente del empleado en la fecha correspondiente.

Las marcaciones deberán conservar su fecha y hora originales.

### 5.1. Validaciones

El sistema deberá identificar:

- Entradas duplicadas.
- Salidas sin entrada.
- Salidas a comer sin una entrada previa.
- Entradas de comida sin salida previa.
- Jornadas incompletas.
- Eventos fuera del orden esperado.

Los registros inconsistentes deberán señalarse para revisión.

No se deberá inventar una marcación faltante ni asumir automáticamente una hora de salida.

## 6. Retardos

El sistema calculará los minutos de retardo comparando la hora de entrada registrada con la hora de entrada programada.

Se aplicará la tolerancia configurada para el empleado mediante su horario vigente.

La regla de tolerancia deberá ser configurable.

El sistema deberá distinguir entre:

- Llegada dentro de la tolerancia.
- Llegada fuera de la tolerancia.
- Ausencia de marcación.
- Incidencia justificada.

Los descuentos por retardo se calcularán conforme a una regla de negocio configurable y previamente validada.

No se deberá asumir que cada minuto de retraso equivale automáticamente a un descuento proporcional.

## 7. Faltas y ausencias

El sistema deberá identificar las faltas a partir de la jornada programada y la ausencia de registros de asistencia.

Antes de generar un descuento deberá verificar:

- Si existe una incidencia registrada.
- Si existe un permiso.
- Si existe una incapacidad u otra justificación.
- Si se trata de un día de descanso.
- Si corresponde a un día no laborado.

Cuando se determine que existe una falta que afecta el sueldo, el sistema calculará automáticamente el descuento correspondiente.

El descuento deberá quedar registrado como concepto de deducción en el detalle de nómina.

El importe deberá poder rastrearse hasta la incidencia o falta que lo originó.

## 8. Permisos

Los permisos podrán clasificarse como:

- Con goce de sueldo.
- Sin goce de sueldo.

Los permisos con goce no deberán generar descuentos por el tiempo autorizado.

Los permisos sin goce deberán generar el descuento correspondiente conforme al esquema salarial del empleado y las reglas aplicables.

Los permisos parciales deberán considerar únicamente el tiempo autorizado.

## 9. Vacaciones

Los días de vacaciones autorizados no deberán contabilizarse como faltas.

El sistema deberá mantener el historial de días generados y utilizados.

El cálculo de vacaciones deberá considerar la antigüedad del empleado y las disposiciones laborales aplicables.

No se deberán descontar días de vacaciones sin un registro correspondiente.

## 10. Días no laborados

El sistema distinguirá:

- Días de descanso ordinarios.
- Días de descanso obligatorio.
- Días adicionales otorgados por la empresa.

El tratamiento salarial dependerá del tipo de día, del esquema salarial del empleado y de las reglas aplicables.

Si el empleado trabaja durante alguno de estos días, el sistema deberá identificarlo para calcular el concepto correspondiente.

No se deberán duplicar pagos por conceptos que ya estén contemplados en el sueldo ordinario.

## 11. Horas extras

Las horas extras podrán obtenerse comparando las horas trabajadas con la jornada asignada.

El sistema no requerirá autorización previa para incluirlas en el cálculo interno.

Deberá considerar:

- Tiempo ordinario de la jornada.
- Tiempo adicional trabajado.
- Reglas de clasificación.
- Factores de pago vigentes.
- Límites legales aplicables.

El cálculo deberá conservar el detalle de los minutos u horas considerados y la regla utilizada.

No se deberán aplicar factores de pago inventados o constantes directamente en el código.

Las reglas deberán ser configurables y tener vigencia.

## 12. Cálculo de sueldo por día

El empleado con sueldo diario deberá calcularse utilizando:

- Sueldo diario vigente.
- Días que correspondan como pagables.
- Incidencias que afecten el sueldo.
- Vacaciones.
- Días de descanso.
- Conceptos adicionales.
- Deducciones correspondientes.

Los días pagables y las deducciones deberán determinarse conforme al calendario, la jornada y las reglas aplicables.

## 13. Cálculo de sueldo por hora

El empleado con sueldo por hora deberá calcularse utilizando:

- Importe por hora vigente.
- Horas ordinarias trabajadas.
- Horas adicionales.
- Permisos.
- Ausencias.
- Incidencias.
- Bonificaciones.
- Deducciones correspondientes.

El cálculo deberá utilizar los minutos reales cuando sea necesario y aplicar el redondeo monetario de manera consistente.

## 14. Percepciones y deducciones

Los conceptos se dividirán en dos grupos:

### Percepciones

Ejemplos:

- Sueldo ordinario.
- Horas extras.
- Pago por descanso obligatorio trabajado.
- Bonificaciones.
- Ajustes positivos.

### Deducciones

Ejemplos:

- Faltas.
- Permisos sin goce.
- Retardos cuando corresponda.
- Ajustes negativos.

Cada concepto deberá tener una regla de cálculo identificable.

Los importes deberán almacenarse utilizando `decimal(18,2)`.

## 15. Cálculo de nómina

Para generar el cálculo de un periodo, el sistema deberá:

1. Obtener el periodo correspondiente.
2. Obtener todos los empleados activos que correspondan.
3. Consultar el historial de sueldos.
4. Consultar los horarios vigentes en cada fecha.
5. Obtener las marcaciones.
6. Obtener las incidencias.
7. Obtener los permisos.
8. Obtener las vacaciones.
9. Obtener los días no laborados.
10. Obtener las horas extras.
11. Calcular el sueldo ordinario.
12. Calcular percepciones adicionales.
13. Calcular deducciones.
14. Generar el detalle individual.
15. Calcular los totales del periodo.

El cálculo deberá generar un desglose que permita explicar cómo se obtuvo cada importe.

## 16. Modificación y recálculo de nómina

La nómina no tendrá un cierre definitivo que impida realizar modificaciones.

Se permitirá:

- Corregir incidencias.
- Modificar marcaciones mediante el mecanismo de corrección.
- Actualizar conceptos.
- Modificar importes cuando corresponda.
- Recalcular periodos anteriores.

Cuando se realice un recálculo, el sistema deberá conservar el resultado anterior y generar una nueva versión.

Para conservar el desglose histórico:

- Cada recálculo o ajuste genera una nueva fila en `NominaEmpleados` por `(NominaId, EmpleadoId, VersionCalculo)`; la fila anterior no se sobrescribe.
- `DetalleNomina` no se elimina al recalcular: cada versión conserva sus propios conceptos, de modo que cualquier importe pueda rastrearse hasta la versión en que se calculó.
- `HistorialNomina` registra versión, usuario, fecha, acción, motivo y el resumen anterior/nuevo.
- Los pagos en `PagosNomina` permanecen vinculados a la fila `NominaEmpleados` de la versión sobre la que se hicieron, por lo que un recálculo posterior no los altera ni los reasigna.

Se deberá identificar:

- Usuario que realizó el cambio.
- Fecha y hora.
- Motivo.
- Resultado anterior.
- Resultado nuevo.

El sistema distinguirá además:

- **Autorización:** una nómina calculada podrá autorizarse (`Nominas.Estado = 'Autorizada'`). Si posteriormente se recalcula o ajusta, la nómina vuelve a `Calculada` y deberá autorizarse de nuevo.
- **Periodo pagado:** solo una nómina autorizada podrá marcar su periodo como `Pagado`; este marcado no bloquea recálculos, pero un recálculo posterior devolverá el periodo a `Calculado` para revisión.

Si ya existen pagos registrados, el sistema deberá advertir sobre las diferencias entre lo pagado y el nuevo importe calculado.

Un recálculo no deberá modificar automáticamente los registros de pagos realizados.

## 17. Registro de pagos

Los pagos se registrarán asociados al cálculo individual del empleado.

Se deberá permitir consultar:

- Importe calculado.
- Importe pagado.
- Fecha de pago.
- Método de pago.
- Referencia.
- Diferencia pendiente, cuando exista.

Un cambio posterior en el cálculo no deberá alterar el historial de pagos.

## 18. Auditoría

Las operaciones importantes deberán registrar quién realizó la modificación y cuándo.

Se consideran operaciones importantes:

- Modificación de sueldo.
- Cambio de horario.
- Corrección de asistencia.
- Registro o modificación de incidencias.
- Modificación de vacaciones.
- Cambios en reglas de cálculo.
- Recálculo de nómina.
- Modificación de conceptos.
- Registro de pagos.

## 19. Reglas pendientes de definición

Las siguientes reglas deberán concretarse antes de implementar el cálculo definitivo:

- Minutos de tolerancia para retardos.
- Fórmula exacta de descuento por retardo.
- Tratamiento de retardos acumulados.
- Fórmula de descuento por falta.
- Tratamiento de jornadas incompletas.
- Redondeo de horas y minutos.
- Cálculo de horas extras conforme a la legislación mexicana.
- Pago de días de descanso obligatorio trabajados.
- Cálculo de vacaciones y prima vacacional.
- Tratamiento de cambios salariales durante un periodo.
- Reglas de sueldo por hora en días de descanso.

No se deberán asumir valores legales ni fórmulas definitivas sin validación.

## 20. Responsabilidad de implementación

`AsistenciaService` será responsable del registro y procesamiento de marcaciones.

`HorarioService` será responsable de las jornadas y sus vigencias.

`IncidenciaService` será responsable de las incidencias y sus efectos.

`VacacionesService` será responsable de las vacaciones.

`HorasExtrasService` será responsable de la identificación y cálculo de horas extras.

`NominaService` será responsable de integrar la información y generar el cálculo final.

Los componentes Blazor solamente deberán presentar información y solicitar operaciones a estos servicios.

## Reglas adicionales y modificaciones

### Retardos

La tolerancia de retardos será configurable desde el sistema.

La configuración determinará cuántos minutos después de la hora de entrada programada puede llegar un empleado sin que se considere retardo.

El cálculo deberá comparar:

- Hora de entrada programada.
- Hora de entrada registrada.
- Tolerancia configurada.

Si el empleado supera la tolerancia, se registrará el retardo.

La tolerancia deberá poder modificarse sin alterar los registros históricos.

La regla exacta para determinar el descuento por retardos deberá mantenerse configurable y documentarse antes de implementarse.

### Descuentos por faltas

Cuando se determine que un empleado tiene una falta injustificada que afecta su remuneración, el sistema calculará automáticamente el descuento correspondiente a un día de sueldo.

Para empleados con sueldo diario:

Descuento = Sueldo diario vigente.

Para empleados con sueldo por hora, se deberá determinar el importe equivalente a su jornada ordinaria correspondiente a ese día.

El descuento deberá quedar registrado como concepto de deducción y vinculado con la falta que lo originó.

No se deberá generar el descuento si existe una justificación, permiso con goce u otra condición que corresponda.

### Horas extras

Las horas extras se calculan automáticamente comparando las horas trabajadas con la jornada asignada y aplicando la tarifa vigente del empleado, pero el usuario podrá editar manualmente la cantidad o el importe antes de guardar la nómina, conservando siempre el registro de la versión y del cambio.

El formulario de nómina deberá permitir:

- Seleccionar al empleado.
- Capturar la cantidad de horas extras.
- Consultar la tarifa configurada para ese empleado.
- Calcular el importe correspondiente.
- Modificar la cantidad antes de guardar el cálculo.

La tarifa se obtendrá de la configuración individual del empleado y deberá conservar su historial de vigencias.

Ejemplo:

| Empleado | Horas extras | Tarifa | Importe |
|---|---:|---:|---:|
| Empleado 1 | 5 | $10.00 | $50.00 |
| Empleado 2 | 3 | $15.00 | $45.00 |

Fórmula inicial:

Importe de horas extras = Cantidad de horas × Tarifa individual.

La tarifa configurada representa el importe monetario por hora que se utilizará como dato de entrada del cálculo interno. Su tratamiento legal y posibles factores adicionales deberán verificarse antes de implementar el cálculo definitivo.

El detalle de nómina deberá conservar la cantidad, tarifa e importe utilizados, de manera que los cambios posteriores en la configuración del empleado no modifiquen cálculos anteriores.

La distinción de origen se conserva en `HorasExtras.Origen`:

- `Automatico`: registros generados al sincronizar `AsistenciaDiaria` (`MinutosExtra`). Se crean o actualizan en cada cálculo; si el empleado deja de tener minutos extra, el registro automático se elimina.
- `Manual`: registros capturados o ajustados por un usuario, ya sea desde la pantalla de horas extras o desde la nómina. Nunca se sobrescriben por el cálculo automático; al editarlos, el registro pasa a `Manual`.