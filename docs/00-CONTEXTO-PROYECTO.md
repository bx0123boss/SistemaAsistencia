## 2. docs/00-CONTEXTO-PROYECTO.md

# Contexto general del proyecto

## Nombre

Sistema de Asistencia y Nómina.

## Objetivo

Desarrollar una aplicación web para administrar la asistencia de empleados, sus incidencias laborales y el cálculo interno de las remuneraciones correspondientes a cada periodo de pago.

El sistema permitirá registrar entradas y salidas, administrar horarios, vacaciones, permisos, días no laborados y horas extras.

A partir de esta información y del sueldo configurado para cada empleado, el sistema calculará cuánto corresponde pagarle.

## Alcance general

El sistema contempla:

- Administración de empleados.
- Administración de sueldos.
- Sueldo por día o por hora.
- Las nóminas permanecen editables mediante versionado e historial; los pagos ya registrados no se alteran al recalcular.
- Configuración de horarios laborales.
- Registro de entrada.
- Registro de salida a comer.
- Registro de entrada de comer.
- Registro de salida.
- Control de retardos.
- Control de faltas.
- Permisos laborales.
- Vacaciones.
- Incidencias.
- Días de descanso obligatorios.
- Días adicionales otorgados por la empresa.
- Configuración y cálculo de horas extras.
- Cálculo interno de remuneraciones.
- Generación de periodos de nómina.
- Reportes de asistencia y nómina.
- Historial de pagos.

## Alcance de nómina

La primera versión realizará cálculos internos de remuneraciones.

El sistema debe determinar el importe que corresponde pagar al empleado tomando en cuenta:

- Sueldo vigente.
- Tipo de remuneración.
- Periodo de pago.
- Asistencia.
- Faltas.
- Retardos, conforme a las reglas configuradas.
- Permisos.
- Vacaciones.
- Descansos.
- Días festivos.
- Horas extras.
- Bonificaciones.
- Deducciones autorizadas.

No se contempla inicialmente:

- Timbrado de CFDI.
- Generación de recibos fiscales.
- Cálculo fiscal completo de ISR.
- Cálculo de cuotas IMSS.
- Administración fiscal de nómina.

El sistema deberá considerar las disposiciones laborales mexicanas aplicables a los conceptos que calcule.

## Tipos de empleados

Se contemplan dos esquemas de remuneración:

### Sueldo por día

El importe se establece por cada día de remuneración aplicable.

### Sueldo por hora

El importe se establece por cada hora remunerable.

Ambos esquemas deben ser compatibles con las distintas periodicidades de pago.

## Periodicidad de pago

La periodicidad será configurable por empleado.

Se contemplan inicialmente:

- Semanal.
- Quincenal.
- Mensual.
- Otras periodicidades que puedan configurarse posteriormente.

Los periodos deben tener fechas concretas de inicio, fin y pago.

## Usuarios del sistema

Se contemplan inicialmente los siguientes perfiles:

- Administrador.
- Recursos Humanos.
- Supervisor.
- Empleado.

Los permisos específicos de cada perfil se definirán durante el desarrollo del módulo de seguridad.

## Registro de asistencia

El sistema tendrá cuatro tipos principales de marcación:

1. Entrada.
2. Salida a comer.
3. Entrada de comer.
4. Salida.

Las marcaciones podrán tener diferentes fuentes de registro.

Inicialmente se contempla la integración con un lector de huellas USB.

La integración del dispositivo se desarrollará después de tener funcionando el registro de asistencia.

## Consideraciones históricas

El sistema debe conservar:

- Historial de sueldos.
- Historial de horarios.
- Historial de asistencias.
- Historial de incidencias.
- Historial de autorizaciones.
- Historial de nóminas.
- Desglose de cada cálculo realizado.

Las nóminas cerradas no deben modificarse automáticamente cuando cambien las asistencias o configuraciones posteriores.

## Tecnologías

- C#.
- .NET 10 LTS.
- ASP.NET Core Blazor Web App.
- Blazor Interactive Server.
- SQL Server.
- ADO.NET.
- Microsoft.Data.SqlClient.

## Filosofía de desarrollo

Se busca una aplicación sencilla de mantener, fácil de integrar con otros sistemas y que utilice patrones de desarrollo conocidos dentro del entorno JaegerSoft.

La lógica de negocio se implementará mediante Services.

El acceso a datos se realizará mediante ADO.NET y SQL Server.

Se evitará introducir complejidad arquitectónica que no aporte un beneficio concreto al proyecto.

---