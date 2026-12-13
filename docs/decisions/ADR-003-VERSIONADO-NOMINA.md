# ADR-003 - Versionado de nómina por filas de versión

**Estado:** Aceptado
**Fecha:** 2026-12-12

## Contexto

La nómina no tiene bloqueo duro: debe poder recalcularse y ajustarse sin alterar
los pagos ya registrados, y debe conservar la evidencia de cómo se obtuvo cada
importe en cada versión.

La implementación inicial sobrescribía `NominaEmpleados` y borraba el
`DetalleNomina` anterior en cada recálculo, por lo que el desglose histórico se
perdía y el registro al que apuntaban los pagos cambiaba de importe.

## Decisión

1. Cada recálculo o ajuste manual inserta una **nueva fila** en `NominaEmpleados`
   con una `VersionCalculo` superior. La unicidad pasa de
   `(NominaId, EmpleadoId)` a `(NominaId, EmpleadoId, VersionCalculo)`.
2. `DetalleNomina` no se elimina; cada versión conserva sus propios conceptos.
3. `PagosNomina` permanece vinculado a la fila `NominaEmpleados` de la versión
   sobre la que se realizó el pago. Un recálculo posterior no altera ni reasigna
   esos pagos.
4. La consulta de la nómina selecciona, por empleado, la fila con la versión más
   reciente menor o igual a la versión consultada, lo que permite reconstruir
   cualquier snapshot histórico.
5. `HistorialNomina` sigue registrando versión, usuario, fecha, acción, motivo y
   resumen anterior/nuevo.
6. `HorasExtras.Origen` (`Automatico` / `Manual`) distingue los registros
   calculados desde asistencia de los capturados/ajustados manualmente; el
   cálculo automático nunca sobrescribe un registro manual.

## Consecuencias

- Se conserva el desglose de cualquier versión anterior.
- Los pagos históricos quedan estables frente a recálculos.
- Las tablas crecen con cada versión; se mitiga con el índice
  `IX_NominaEmpleados_Nomina_Version`.

## Scripts

- `Database/Tables/05_HorasExtras_Y_Nomina.sql` (instalación nueva).
- `Database/Tables/06_Nomina_Versionado_Y_HorasExtras_Origen.sql` (migración idempotente).
