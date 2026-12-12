# 01 - Alcance funcional

## 1. Objetivo

Desarrollar un sistema web para administrar la asistencia de empleados, controlar incidencias laborales y calcular internamente los sueldos correspondientes a cada periodo de pago.

El sistema permitirá consultar las jornadas trabajadas, registrar permisos, vacaciones, retardos, faltas, horas extras y otros conceptos que afecten el cálculo del sueldo.

El objetivo inicial es contar con un sistema funcional de control de asistencia y cálculo interno de remuneraciones. No se busca implementar una solución completa de nómina fiscal mexicana en esta primera etapa.

## 2. Tipos de remuneración

El sistema debe permitir configurar el esquema de pago de cada empleado:

- Sueldo por día.
- Sueldo por hora.

Cada empleado tendrá un historial de sueldos con fechas de vigencia. Un cambio de sueldo no deberá modificar los cálculos de periodos anteriores.

La periodicidad de pago será configurable por empresa (en general) todos comparten el mismo calendario de nómina, ya sea:

- Semanal.
- Quincenal.
- Mensual.
- Periodicidades adicionales configurables.

Los periodos deberán tener fechas de inicio y fin definidas.

## 3. Administración de empleados

El sistema permitirá:

- Registrar empleados.
- Modificar sus datos generales.
- Activar o desactivar empleados.
- Registrar fecha de ingreso y, cuando corresponda, fecha de baja.
- Configurar sueldo y tipo de remuneración.
- Asignar horario y jornada laboral.
- Asignar periodicidad de pago.
- Consultar historial laboral y de sueldos.

Los cambios importantes deberán conservar su historial cuando afecten cálculos anteriores o futuros.

## 4. Control de asistencia

El sistema deberá permitir registrar los siguientes eventos:

1. Entrada.
2. Salida a comer.
3. Entrada de comer.
4. Salida.

Cada registro deberá almacenar:

- Empleado.
- Fecha y hora del evento.
- Tipo de evento.
- Origen del registro.
- Dispositivo utilizado, cuando corresponda.

Se deberán contemplar registros manuales y, posteriormente, registros mediante lector de huella digital USB.

Las marcaciones originales deberán conservarse. Si un registro necesita corregirse, se deberá generar una corrección identificando al usuario que la realizó y su motivo.

## 5. Horarios y jornadas

Se podrán configurar horarios de trabajo por empleado o grupo de empleados.

Los horarios deberán contemplar:

- Hora de entrada.
- Hora de salida.
- Inicio de comida.
- Fin de comida.
- Días laborables.
- Días de descanso.
- Tolerancia de retardos, cuando aplique.
- Duración de la jornada.

Se deberá permitir asignar horarios diferentes según el día de la semana y conservar el historial de asignaciones.

## 6. Incidencias y permisos

El sistema deberá permitir registrar y administrar:

- Retardos.
- Faltas.
- Ausencias justificadas.
- Permisos con goce de sueldo.
- Permisos sin goce de sueldo.
- Incapacidades u otras incidencias.
- Ajustes de asistencia.

Las incidencias podrán tener fechas, observaciones, documentos de respaldo y estado de autorización.

Una incidencia no deberá generar automáticamente una deducción sin que exista una regla de negocio definida.

## 7. Vacaciones

Se deberá permitir:

- Registrar solicitudes de vacaciones.
- Autorizar o rechazar solicitudes.
- Registrar días disfrutados.
- Consultar el saldo disponible.
- Consultar el historial de vacaciones.

El cálculo y administración de vacaciones deberán considerar las reglas laborales aplicables en México.

## 8. Días no laborados

El sistema deberá distinguir entre:

- Días de descanso obligatorio establecidos por la legislación.
- Días adicionales otorgados por la empresa.
- Días de descanso ordinarios según el horario del empleado.

También deberá permitir registrar si un empleado trabajó durante alguno de estos días, para determinar el tratamiento correspondiente en el cálculo interno.

## 9. Horas extras

Se deberá implementar un módulo configurable para administrar horas extras.

Deberá contemplar:

- Registro de horas extras.
- Fecha y duración.
- Empleado.
- Motivo.
- Autorización.
- Reglas de cálculo.
- Clasificación de horas extras según las reglas vigentes.

Las reglas deberán poder configurarse y mantenerse separadas de la interfaz.
Cálculo automático desde asistencia con opción de edición manual en la nómina.

No se deberán asumir porcentajes o límites legales sin verificar previamente la legislación laboral aplicable.

## 10. Cálculo interno de sueldos

El sistema deberá generar un cálculo por empleado y periodo de pago.

El cálculo deberá considerar:

- Tipo de sueldo: diario u horario.
- Sueldo vigente durante el periodo.
- Días u horas trabajadas.
- Retardos y faltas, conforme a las reglas configuradas.
- Permisos con y sin goce.
- Vacaciones.
- Días de descanso obligatorio.
- Días adicionales otorgados por la empresa.
- Horas extras autorizadas.
- Bonificaciones.
- Deducciones autorizadas.
- Ajustes manuales autorizados.

El resultado deberá mostrar:

- Percepciones.
- Deducciones.
- Total bruto.
- Total neto a pagar.

El cálculo deberá conservar el desglose de conceptos utilizados.

## 11. Administración de nóminas

El sistema deberá permitir:

1. Crear un periodo de pago.
2. Calcular los importes por empleado.
3. Consultar una vista previa.
4. Revisar incidencias y conceptos.
5. Autorizar el cálculo.
6. Cerrar el periodo, pero cualquier ajuste genera una nueva versión en historial.
7. Registrar pagos.
8. Consultar el historial de periodos anteriores.

Una nómina cerrada no deberá modificarse automáticamente cuando cambien los sueldos, horarios o reglas. Los ajustes posteriores deberán registrarse explícitamente y conservar su historial.

## 12. Reportes

Se contemplan inicialmente:

- Asistencia diaria.
- Entradas y salidas.
- Retardos.
- Faltas.
- Incidencias.
- Vacaciones.
- Horas extras.
- Resumen de asistencia por empleado.
- Cálculo de sueldo por periodo.
- Desglose de percepciones y deducciones.
- Historial de pagos.

## 13. Seguridad y auditoría

El sistema deberá contemplar:

- Inicio de sesión.
- Usuarios y roles.
- Permisos por módulo o funcionalidad.
- Registro de modificaciones importantes.
- Identificación del usuario que realiza cada operación.
- Historial de autorizaciones.
- Protección de información personal y salarial.

## 14. Fuera del alcance inicial

No se contempla inicialmente:

- Generación de CFDI de nómina.
- Timbrado de recibos.
- Cálculo fiscal completo de ISR.
- Cálculo completo de cuotas IMSS.
- Declaraciones fiscales.
- Integración con proveedores de timbrado.

El sistema será de cálculo interno. Los conceptos laborales que sí se implementen deberán respetar las disposiciones mexicanas aplicables.

## 15. Integraciones futuras

Se contempla incorporar un lector de huella digital USB para registrar entradas y salidas.

La integración se realizará después de implementar y validar el módulo de asistencia manual.

Se deberá evaluar el SDK del fabricante y el manejo seguro de información biométrica. La base de datos deberá almacenar los eventos de asistencia y la identificación del empleado; no se deberán almacenar plantillas biométricas sin una evaluación previa de seguridad y viabilidad.