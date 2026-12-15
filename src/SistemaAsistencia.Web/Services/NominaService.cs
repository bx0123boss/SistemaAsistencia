using System.Text.Json;
using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Servicio de periodos de nómina, cálculo versionado sin bloqueo duro,
/// historial de versiones, autorización y registro de pagos.
///
/// Modelo de versionado:
/// - Cada recálculo o ajuste manual crea una nueva fila en NominaEmpleados
///   (por NominaId, EmpleadoId, VersionCalculo) sin borrar la anterior.
/// - DetalleNomina conserva el desglose de cada versión.
/// - PagosNomina queda vinculado a la fila NominaEmpleados sobre la que se
///   realizó el pago, por lo que un recálculo nunca altera pagos históricos.
/// </summary>
public class NominaService
{
    private readonly Conexion _conexion;
    private readonly AuditoriaService _auditoria;
    private readonly HorasExtrasService _horasExtras;
    private readonly ConfiguracionService _configuracion;

    private static readonly string[] PeriodicidadesValidas = ["Semanal", "Quincenal", "Mensual"];

    public NominaService(Conexion conexion, AuditoriaService auditoria, HorasExtrasService horasExtras, ConfiguracionService configuracion)
    {
        _conexion = conexion;
        _auditoria = auditoria;
        _horasExtras = horasExtras;
        _configuracion = configuracion;
    }

    public async Task<List<CalendarioNomina>> ObtenerCalendariosAsync()
    {
        var lista = new List<CalendarioNomina>();
        const string sql = "SELECT Id, Nombre, Activo, Periodicidad, DiasPago FROM dbo.CalendarioNomina WHERE Activo = 1 ORDER BY Id;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new CalendarioNomina
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Activo = reader.GetBoolean(2),
                Periodicidad = reader.GetString(3),
                DiasPago = reader.GetInt32(4)
            });
        }

        return lista;
    }

    public async Task<List<PeriodoNomina>> ObtenerPeriodosAsync()
    {
        var lista = new List<PeriodoNomina>();
        const string sql = @"
            SELECT Id, CalendarioNominaId, FechaInicio, FechaFin, FechaPago, Estado, FechaRegistro
            FROM dbo.PeriodosNomina
            ORDER BY FechaInicio DESC, Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new PeriodoNomina
            {
                Id = reader.GetInt32(0),
                CalendarioNominaId = reader.GetInt32(1),
                FechaInicio = reader.GetDateTime(2),
                FechaFin = reader.GetDateTime(3),
                FechaPago = reader.GetDateTime(4),
                Estado = reader.GetString(5),
                FechaRegistro = reader.GetDateTime(6)
            });
        }

        return lista;
    }

    public async Task<List<ConceptoNomina>> ObtenerConceptosActivosAsync()
    {
        var lista = new List<ConceptoNomina>();
        const string sql = "SELECT Id, Nombre, TipoConcepto, Descripcion, Activo FROM dbo.ConceptosNomina WHERE Activo = 1 ORDER BY TipoConcepto, Nombre;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new ConceptoNomina
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                TipoConcepto = reader.GetString(2),
                Descripcion = reader.IsDBNull(3) ? null : reader.GetString(3),
                Activo = reader.GetBoolean(4)
            });
        }

        return lista;
    }

    public async Task<int> CrearPeriodoAsync(PeriodoNominaCrearDto dto, int? operadorId)
    {
        DateTime inicio = dto.FechaInicio.Date;
        DateTime fin = dto.FechaFin.Date;
        if (fin < inicio)
            throw new InvalidOperationException("La fecha fin del periodo no puede ser menor a la fecha inicio.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sqlTraslape = @"
                SELECT COUNT(1)
                FROM dbo.PeriodosNomina
                WHERE CalendarioNominaId = @CalId
                  AND FechaInicio <= @Fin
                  AND FechaFin >= @Inicio;";

            await using (var cmdT = new SqlCommand(sqlTraslape, con, tx))
            {
                cmdT.Parameters.AddWithValue("@CalId", dto.CalendarioNominaId);
                cmdT.Parameters.AddWithValue("@Inicio", inicio);
                cmdT.Parameters.AddWithValue("@Fin", fin);
                if (Convert.ToInt32(await cmdT.ExecuteScalarAsync()) > 0)
                    throw new InvalidOperationException("Las fechas del periodo se traslapan con otro periodo del mismo calendario.");
            }

            const string sqlIns = @"
                INSERT INTO dbo.PeriodosNomina (CalendarioNominaId, FechaInicio, FechaFin, FechaPago, Estado)
                OUTPUT INSERTED.Id
                VALUES (@CalId, @Inicio, @Fin, @Pago, N'Abierto');";

            int nuevoId;
            await using (var cmd = new SqlCommand(sqlIns, con, tx))
            {
                cmd.Parameters.AddWithValue("@CalId", dto.CalendarioNominaId);
                cmd.Parameters.AddWithValue("@Inicio", inicio);
                cmd.Parameters.AddWithValue("@Fin", fin);
                cmd.Parameters.AddWithValue("@Pago", dto.FechaPago.Date);
                nuevoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "PeriodosNomina", nuevoId.ToString(), "CREAR",
                null, new { dto.CalendarioNominaId, inicio, fin, dto.FechaPago });

            await tx.CommitAsync();
            return nuevoId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// Configura la periodicidad y días de pago del calendario y genera periodos
    /// de nómina hacia adelante, omitiendo los que se traslapen con periodos ya
    /// existentes. Devuelve la cantidad de periodos creados.
    /// </summary>
    public async Task<int> GenerarPeriodosAsync(PeriodoGenerarDto dto, int? operadorId)
    {
        string periodicidad = dto.Periodicidad.Trim();
        if (!PeriodicidadesValidas.Contains(periodicidad))
            throw new InvalidOperationException("Periodicidad no válida. Use Semanal, Quincenal o Mensual.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sqlCal = @"
                UPDATE dbo.CalendarioNomina
                SET Periodicidad = @Periodicidad, DiasPago = @DiasPago
                WHERE Id = @CalendarioId;";

            await using (var cmdCal = new SqlCommand(sqlCal, con, tx))
            {
                cmdCal.Parameters.AddWithValue("@Periodicidad", periodicidad);
                cmdCal.Parameters.AddWithValue("@DiasPago", dto.DiasPago);
                cmdCal.Parameters.AddWithValue("@CalendarioId", dto.CalendarioNominaId);
                await cmdCal.ExecuteNonQueryAsync();
            }

            const string sqlTraslape = @"
                SELECT COUNT(1)
                FROM dbo.PeriodosNomina
                WHERE CalendarioNominaId = @CalId
                  AND FechaInicio <= @Fin
                  AND FechaFin >= @Inicio;";

            const string sqlIns = @"
                INSERT INTO dbo.PeriodosNomina (CalendarioNominaId, FechaInicio, FechaFin, FechaPago, Estado)
                VALUES (@CalId, @Inicio, @Fin, @Pago, N'Abierto');";

            int creados = 0;
            DateTime referencia = dto.Desde.Date;
            for (int i = 0; i < dto.Cantidad; i++)
            {
                var (inicio, fin, siguiente) = CalcularPeriodo(periodicidad, referencia);

                await using (var cmdT = new SqlCommand(sqlTraslape, con, tx))
                {
                    cmdT.Parameters.AddWithValue("@CalId", dto.CalendarioNominaId);
                    cmdT.Parameters.AddWithValue("@Inicio", inicio);
                    cmdT.Parameters.AddWithValue("@Fin", fin);
                    if (Convert.ToInt32(await cmdT.ExecuteScalarAsync()) == 0)
                    {
                        await using var cmdIns = new SqlCommand(sqlIns, con, tx);
                        cmdIns.Parameters.AddWithValue("@CalId", dto.CalendarioNominaId);
                        cmdIns.Parameters.AddWithValue("@Inicio", inicio);
                        cmdIns.Parameters.AddWithValue("@Fin", fin);
                        cmdIns.Parameters.AddWithValue("@Pago", fin.AddDays(dto.DiasPago));
                        await cmdIns.ExecuteNonQueryAsync();
                        creados++;
                    }
                }

                referencia = siguiente;
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "PeriodosNomina", dto.CalendarioNominaId.ToString(), "GENERAR_PERIODOS",
                null, new { dto.Periodicidad, dto.DiasPago, dto.Cantidad, dto.Desde, Creados = creados });

            await tx.CommitAsync();
            return creados;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<int> CalcularORecalcularNominaAsync(int periodoId, string motivo, int? operadorId)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            motivo = "Cálculo de nómina del periodo";

        // 1. Sincroniza las horas extras automáticas desde AsistenciaDiaria.
        var periodoParaHe = await ObtenerPeriodoAsync(periodoId);
        await _horasExtras.CalcularDesdeAsistenciaAsync(periodoParaHe.FechaInicio, periodoParaHe.FechaFin, operadorId);

        // 2. Lee la configuración de nómina (redondeo y descuento por retardo).
        string redondeoCentavos = await _configuracion.ObtenerTextoAsync("Nomina.RedondeoCentavos") ?? "Round";
        string descuentoRetardoTipo = await _configuracion.ObtenerTextoAsync("Nomina.DescuentoRetardoTipo") ?? "Ninguno";
        int jornadaMinutos = await _configuracion.ObtenerEnteroAsync("Nomina.JornadaMinutos", 480);
        decimal primaDominical = await _configuracion.ObtenerDecimalAsync("Nomina.PrimaDominical", 0.25m);
        decimal primaVacacional = await _configuracion.ObtenerDecimalAsync("Nomina.PrimaVacacional", 0.25m);
        var redondeo = ResolverRedondeo(redondeoCentavos);

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            var periodo = await ObtenerPeriodoInternoAsync(con, tx, periodoId);
            var conceptos = await ObtenerMapaConceptosAsync(con, tx);
            var (nominaId, versionSiguiente, snapshotAnterior) = await PrepararCabeceraNominaAsync(con, tx, periodoId, operadorId);

            var empleados = await ObtenerEmpleadosParaNominaAsync(con, tx);

            foreach (var emp in empleados)
            {
                var (sueldoBase, tipoSueldo) = await ObtenerSueldoVigenteAsync(con, tx, emp.Id, periodo.FechaFin);
                if (sueldoBase <= 0)
                    continue;

                var tramos = await ObtenerTramosSueldoAsync(con, tx, emp.Id, periodo.FechaInicio, periodo.FechaFin);
                var asistencias = await ObtenerAsistenciasPeriodoAsync(con, tx, emp.Id, periodo.FechaInicio, periodo.FechaFin);
                var horasExtras = await ObtenerHorasExtrasPeriodoAsync(con, tx, emp.Id, periodo.FechaInicio, periodo.FechaFin);

                var renglones = ConstruirRenglonesCalculo(
                    tipoSueldo, sueldoBase, periodo, tramos, asistencias, horasExtras, conceptos,
                    redondeo, descuentoRetardoTipo, jornadaMinutos, primaDominical, primaVacacional);

                decimal perc = renglones.Where(r => r.EsPercepcion).Sum(r => r.ImporteTotal);
                decimal ded = renglones.Where(r => !r.EsPercepcion).Sum(r => r.ImporteTotal);
                decimal neto = perc - ded;

                long nomEmpId = await InsertarNominaEmpleadoAsync(
                    con, tx, nominaId, emp.Id, sueldoBase, perc, ded, neto, versionSiguiente);

                await InsertarDetalleNominaAsync(con, tx, nomEmpId, renglones);
            }

            // Los totales de la nómina se derivan de la versión más reciente de
            // cada empleado, para que coincidan con la consulta de cualquier
            // versión histórica (incluye empleados que luego dejaron de estar activos).
            await ActualizarTotalesNominaDesdeVersionesAsync(con, tx, nominaId, operadorId);
            var totales = await ObtenerTotalesNominaInternoAsync(con, tx, nominaId);

            var snapshotNuevo = new
            {
                totales.TotalPercepciones,
                totales.TotalDeducciones,
                totales.TotalNeto,
                Version = versionSiguiente
            };

            await RegistrarHistorialNominaAsync(
                con, tx, nominaId, versionSiguiente, operadorId,
                versionSiguiente == 1 ? "CALCULO" : "RECALCULO",
                motivo.Trim(),
                snapshotAnterior,
                JsonSerializer.Serialize(snapshotNuevo));

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "Nominas", nominaId.ToString(),
                versionSiguiente == 1 ? "CALCULAR" : "RECALCULAR",
                snapshotAnterior, snapshotNuevo);

            await tx.CommitAsync();
            return nominaId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task AgregarConceptoManualAsync(AjusteDetalleNominaDto dto, int? operadorId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            long nomEmpAnteriorId = dto.NominaEmpleadoId;
            int nominaId;
            int empleadoId;
            decimal sueldoBase;
            decimal prevPercepciones;
            decimal prevDeducciones;
            decimal prevNeto;

            const string sqlNomEmp = @"
                SELECT ne.NominaId, ne.EmpleadoId, ne.SueldoBase,
                       n.TotalPercepciones, n.TotalDeducciones, n.TotalNeto
                FROM dbo.NominaEmpleados ne
                INNER JOIN dbo.Nominas n ON n.Id = ne.NominaId
                WHERE ne.Id = @Id;";

            await using (var cmd = new SqlCommand(sqlNomEmp, con, tx))
            {
                cmd.Parameters.AddWithValue("@Id", nomEmpAnteriorId);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    throw new InvalidOperationException("No se encontró el registro de nómina del empleado.");

                nominaId = reader.GetInt32(0);
                empleadoId = reader.GetInt32(1);
                sueldoBase = reader.GetDecimal(2);
                prevPercepciones = reader.GetDecimal(3);
                prevDeducciones = reader.GetDecimal(4);
                prevNeto = reader.GetDecimal(5);
            }

            int nuevaVersion = await ObtenerSiguienteVersionAsync(con, tx, nominaId);

            // Copia la fila actual a una nueva versión sin tocar la anterior.
            const string sqlCopiaEmp = @"
                INSERT INTO dbo.NominaEmpleados
                    (NominaId, EmpleadoId, SueldoBase, TotalPercepciones, TotalDeducciones, TotalNeto, VersionCalculo)
                OUTPUT INSERTED.Id
                SELECT NominaId, EmpleadoId, SueldoBase, TotalPercepciones, TotalDeducciones, TotalNeto, @NuevaVersion
                FROM dbo.NominaEmpleados
                WHERE Id = @IdAnterior;";

            long nomEmpNuevoId;
            await using (var cmdCopia = new SqlCommand(sqlCopiaEmp, con, tx))
            {
                cmdCopia.Parameters.AddWithValue("@NuevaVersion", nuevaVersion);
                cmdCopia.Parameters.AddWithValue("@IdAnterior", nomEmpAnteriorId);
                nomEmpNuevoId = Convert.ToInt64(await cmdCopia.ExecuteScalarAsync());
            }

            const string sqlCopiaDet = @"
                INSERT INTO dbo.DetalleNomina
                    (NominaEmpleadoId, ConceptoNominaId, Descripcion, Cantidad, ImporteUnitario, ImporteTotal, Origen, ReferenciaId)
                SELECT @NuevoId, ConceptoNominaId, Descripcion, Cantidad, ImporteUnitario, ImporteTotal, Origen, ReferenciaId
                FROM dbo.DetalleNomina
                WHERE NominaEmpleadoId = @IdAnterior;";

            await using (var cmdDet = new SqlCommand(sqlCopiaDet, con, tx))
            {
                cmdDet.Parameters.AddWithValue("@NuevoId", nomEmpNuevoId);
                cmdDet.Parameters.AddWithValue("@IdAnterior", nomEmpAnteriorId);
                await cmdDet.ExecuteNonQueryAsync();
            }

            decimal total = Math.Round(dto.Cantidad * dto.ImporteUnitario, 2, MidpointRounding.AwayFromZero);

            const string sqlInsDet = @"
                INSERT INTO dbo.DetalleNomina
                    (NominaEmpleadoId, ConceptoNominaId, Descripcion, Cantidad, ImporteUnitario, ImporteTotal, Origen, ReferenciaId)
                VALUES
                    (@NomEmpId, @ConceptoId, @Desc, @Cant, @Unit, @Total, N'Manual', NULL);";

            await using (var cmdInsDet = new SqlCommand(sqlInsDet, con, tx))
            {
                cmdInsDet.Parameters.AddWithValue("@NomEmpId", nomEmpNuevoId);
                cmdInsDet.Parameters.AddWithValue("@ConceptoId", dto.ConceptoNominaId);
                cmdInsDet.Parameters.AddWithValue("@Desc", dto.Descripcion.Trim());
                cmdInsDet.Parameters.AddWithValue("@Cant", dto.Cantidad);
                cmdInsDet.Parameters.AddWithValue("@Unit", dto.ImporteUnitario);
                cmdInsDet.Parameters.AddWithValue("@Total", total);
                await cmdInsDet.ExecuteNonQueryAsync();
            }

            await RecalcularTotalesEmpleadoAsync(con, tx, nomEmpNuevoId);
            await ActualizarTotalesNominaDesdeVersionesAsync(con, tx, nominaId, operadorId);

            var resumenNuevo = await ObtenerTotalesNominaInternoAsync(con, tx, nominaId);
            await RegistrarHistorialNominaAsync(
                con, tx, nominaId, nuevaVersion, operadorId, "AJUSTE_MANUAL", dto.Motivo.Trim(),
                JsonSerializer.Serialize(new
                {
                    TotalPercepciones = prevPercepciones,
                    TotalDeducciones = prevDeducciones,
                    TotalNeto = prevNeto
                }),
                JsonSerializer.Serialize(resumenNuevo));

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "DetalleNomina", empleadoId.ToString(), "AJUSTE_MANUAL",
                null, new { dto.ConceptoNominaId, dto.Descripcion, dto.Cantidad, dto.ImporteUnitario, Total = total, dto.Motivo });

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task AutorizarNominaAsync(int nominaId, int? operadorId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            string estado;
            decimal totalPercepciones;
            decimal totalDeducciones;
            decimal totalNeto;
            int version;

            const string sqlNom = @"
                SELECT Estado, TotalPercepciones, TotalDeducciones, TotalNeto,
                       ISNULL((SELECT MAX(h.Version) FROM dbo.HistorialNomina h WHERE h.NominaId = n.Id),
                              ISNULL((SELECT MAX(ne.VersionCalculo) FROM dbo.NominaEmpleados ne WHERE ne.NominaId = n.Id), 0))
                FROM dbo.Nominas n
                WHERE n.Id = @Id;";

            await using (var cmd = new SqlCommand(sqlNom, con, tx))
            {
                cmd.Parameters.AddWithValue("@Id", nominaId);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    throw new InvalidOperationException("No se encontró la nómina.");

                estado = reader.GetString(0);
                totalPercepciones = reader.GetDecimal(1);
                totalDeducciones = reader.GetDecimal(2);
                totalNeto = reader.GetDecimal(3);
                version = reader.GetInt32(4);
            }

            if (version <= 0)
                throw new InvalidOperationException("Primero debes calcular la nómina antes de autorizarla.");

            if (estado == "Autorizada")
            {
                await tx.CommitAsync();
                return;
            }

            const string sqlUpd = @"
                UPDATE dbo.Nominas
                SET Estado = N'Autorizada', FechaModificacion = SYSUTCDATETIME()
                WHERE Id = @Id;";

            await using (var cmdUpd = new SqlCommand(sqlUpd, con, tx))
            {
                cmdUpd.Parameters.AddWithValue("@Id", nominaId);
                await cmdUpd.ExecuteNonQueryAsync();
            }

            var snapshotAnterior = JsonSerializer.Serialize(new
            {
                TotalPercepciones = totalPercepciones,
                TotalDeducciones = totalDeducciones,
                TotalNeto = totalNeto,
                Estado = "Calculada"
            });

            await RegistrarHistorialNominaAsync(
                con, tx, nominaId, version, operadorId, "AUTORIZACION", "Autorización de la nómina",
                snapshotAnterior, JsonSerializer.Serialize(new { Estado = "Autorizada" }));

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "Nominas", nominaId.ToString(), "AUTORIZAR",
                snapshotAnterior, new { Estado = "Autorizada" });

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task MarcarPeriodoPagadoAsync(int periodoId, int? operadorId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            int nominaId;
            string estado;
            int version;

            const string sqlNom = @"
                SELECT n.Id, n.Estado,
                       ISNULL((SELECT MAX(h.Version) FROM dbo.HistorialNomina h WHERE h.NominaId = n.Id), 0)
                FROM dbo.Nominas n
                WHERE n.PeriodoNominaId = @PeriodoId;";

            await using (var cmd = new SqlCommand(sqlNom, con, tx))
            {
                cmd.Parameters.AddWithValue("@PeriodoId", periodoId);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    throw new InvalidOperationException("No existe una nómina calculada para este periodo.");

                nominaId = reader.GetInt32(0);
                estado = reader.GetString(1);
                version = reader.GetInt32(2);
            }

            if (estado != "Autorizada")
                throw new InvalidOperationException("La nómina debe estar autorizada antes de marcar el periodo como pagado.");

            const string sqlUpd = "UPDATE dbo.PeriodosNomina SET Estado = N'Pagado' WHERE Id = @Id;";
            await using (var cmdUpd = new SqlCommand(sqlUpd, con, tx))
            {
                cmdUpd.Parameters.AddWithValue("@Id", periodoId);
                await cmdUpd.ExecuteNonQueryAsync();
            }

            await RegistrarHistorialNominaAsync(
                con, tx, nominaId, version, operadorId, "PERIODO_PAGADO", "Periodo marcado como pagado",
                null, JsonSerializer.Serialize(new { PeriodoId = periodoId, EstadoPeriodo = "Pagado" }));

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "PeriodosNomina", periodoId.ToString(), "MARCAR_PAGADO",
                null, new { Estado = "Pagado" });

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<NominaResumenDto?> ObtenerResumenPorPeriodoAsync(int periodoId)
    {
        const string sql = @"
            SELECT n.Id, n.PeriodoNominaId, p.FechaInicio, p.FechaFin, p.FechaPago,
                   n.FechaCalculo, n.FechaModificacion, n.TotalPercepciones, n.TotalDeducciones,
                   n.TotalNeto, n.Estado, p.Estado,
                   ISNULL((SELECT MAX(h.Version) FROM dbo.HistorialNomina h WHERE h.NominaId = n.Id),
                          ISNULL((SELECT MAX(ne.VersionCalculo) FROM dbo.NominaEmpleados ne WHERE ne.NominaId = n.Id), 1))
            FROM dbo.Nominas n
            INNER JOIN dbo.PeriodosNomina p ON p.Id = n.PeriodoNominaId
            WHERE n.PeriodoNominaId = @PeriodoId;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@PeriodoId", periodoId);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new NominaResumenDto
        {
            Id = reader.GetInt32(0),
            PeriodoNominaId = reader.GetInt32(1),
            FechaInicio = reader.GetDateTime(2),
            FechaFin = reader.GetDateTime(3),
            FechaPago = reader.GetDateTime(4),
            FechaCalculo = reader.GetDateTime(5),
            FechaModificacion = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            TotalPercepciones = reader.GetDecimal(7),
            TotalDeducciones = reader.GetDecimal(8),
            TotalNeto = reader.GetDecimal(9),
            Estado = reader.GetString(10),
            EstadoPeriodo = reader.GetString(11),
            VersionActual = reader.GetInt32(12)
        };
    }

    public async Task<List<NominaEmpleadoListadoDto>> ObtenerEmpleadosNominaAsync(int nominaId, int? version = null)
    {
        var lista = new List<NominaEmpleadoListadoDto>();
        await using var con = await _conexion.AbrirConexionAsync();

        int versionConsulta = version ?? await ObtenerVersionActualAsync(con, nominaId);

        const string sql = @"
            ;WITH versionada AS (
                SELECT
                    ne.Id, ne.NominaId, ne.EmpleadoId, ne.SueldoBase,
                    ne.TotalPercepciones, ne.TotalDeducciones, ne.TotalNeto, ne.VersionCalculo,
                    ROW_NUMBER() OVER (PARTITION BY ne.EmpleadoId ORDER BY ne.VersionCalculo DESC) AS rn
                FROM dbo.NominaEmpleados ne
                WHERE ne.NominaId = @NominaId AND ne.VersionCalculo <= @Version
            )
            SELECT
                v.Id,
                v.NominaId,
                v.EmpleadoId,
                emp.NumeroEmpleado,
                LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))) AS NombreEmpleado,
                v.SueldoBase,
                v.TotalPercepciones,
                v.TotalDeducciones,
                v.TotalNeto,
                ISNULL((SELECT SUM(pg.Importe)
                        FROM dbo.PagosNomina pg
                        INNER JOIN dbo.NominaEmpleados nx ON nx.Id = pg.NominaEmpleadoId
                        WHERE nx.NominaId = v.NominaId AND nx.EmpleadoId = v.EmpleadoId), 0) AS TotalPagado,
                v.VersionCalculo
            FROM versionada v
            INNER JOIN dbo.Empleados emp ON emp.Id = v.EmpleadoId
            WHERE v.rn = 1
            ORDER BY emp.NumeroEmpleado;";

        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@NominaId", nominaId);
        cmd.Parameters.AddWithValue("@Version", versionConsulta);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new NominaEmpleadoListadoDto
            {
                Id = reader.GetInt64(0),
                NominaId = reader.GetInt32(1),
                EmpleadoId = reader.GetInt32(2),
                NumeroEmpleado = reader.GetString(3),
                NombreEmpleado = reader.GetString(4),
                SueldoBase = reader.GetDecimal(5),
                TotalPercepciones = reader.GetDecimal(6),
                TotalDeducciones = reader.GetDecimal(7),
                TotalNeto = reader.GetDecimal(8),
                TotalPagado = reader.GetDecimal(9),
                VersionCalculo = reader.GetInt32(10)
            });
        }

        return lista;
    }

    public async Task<List<DetalleNominaDto>> ObtenerDetalleEmpleadoAsync(long nominaEmpleadoId)
    {
        var lista = new List<DetalleNominaDto>();
        const string sql = @"
            SELECT d.Id, d.NominaEmpleadoId, d.ConceptoNominaId, c.Nombre, c.TipoConcepto,
                   d.Descripcion, d.Cantidad, d.ImporteUnitario, d.ImporteTotal, d.Origen, d.ReferenciaId
            FROM dbo.DetalleNomina d
            INNER JOIN dbo.ConceptosNomina c ON c.Id = d.ConceptoNominaId
            WHERE d.NominaEmpleadoId = @NomEmpId
            ORDER BY c.TipoConcepto DESC, d.Id;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@NomEmpId", nominaEmpleadoId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new DetalleNominaDto
            {
                Id = reader.GetInt64(0),
                NominaEmpleadoId = reader.GetInt64(1),
                ConceptoNominaId = reader.GetInt32(2),
                ConceptoNombre = reader.GetString(3),
                TipoConcepto = reader.GetString(4),
                Descripcion = reader.GetString(5),
                Cantidad = reader.GetDecimal(6),
                ImporteUnitario = reader.GetDecimal(7),
                ImporteTotal = reader.GetDecimal(8),
                Origen = reader.IsDBNull(9) ? null : reader.GetString(9),
                ReferenciaId = reader.IsDBNull(10) ? null : reader.GetString(10)
            });
        }

        return lista;
    }

    public async Task<List<HistorialNominaRegistro>> ObtenerHistorialNominaAsync(int nominaId)
    {
        var lista = new List<HistorialNominaRegistro>();
        const string sql = @"
            SELECT h.Id, h.NominaId, h.Version, h.Fecha, u.NombreUsuario,
                   h.Accion, h.Motivo, h.DatosAnteriores, h.DatosNuevos
            FROM dbo.HistorialNomina h
            LEFT JOIN dbo.Usuarios u ON u.Id = h.UsuarioId
            WHERE h.NominaId = @NominaId
            ORDER BY h.Version DESC, h.Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@NominaId", nominaId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new HistorialNominaRegistro
            {
                Id = reader.GetInt64(0),
                NominaId = reader.GetInt32(1),
                Version = reader.GetInt32(2),
                Fecha = reader.GetDateTime(3),
                UsuarioNombre = reader.IsDBNull(4) ? null : reader.GetString(4),
                Accion = reader.GetString(5),
                Motivo = reader.GetString(6),
                DatosAnteriores = reader.IsDBNull(7) ? null : reader.GetString(7),
                DatosNuevos = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }

        return lista;
    }

    public async Task<List<PagoNominaListadoDto>> ObtenerPagosAsync(int nominaId)
    {
        var lista = new List<PagoNominaListadoDto>();
        const string sql = @"
            SELECT p.Id, p.NominaEmpleadoId, emp.NumeroEmpleado,
                   LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))) AS NombreEmpleado,
                   p.FechaPago, p.Importe, p.MetodoPago, p.Referencia, p.Observaciones
            FROM dbo.PagosNomina p
            INNER JOIN dbo.NominaEmpleados ne ON ne.Id = p.NominaEmpleadoId
            INNER JOIN dbo.Empleados emp ON emp.Id = ne.EmpleadoId
            WHERE ne.NominaId = @NominaId
            ORDER BY p.FechaPago DESC, p.Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@NominaId", nominaId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new PagoNominaListadoDto
            {
                Id = reader.GetInt64(0),
                NominaEmpleadoId = reader.GetInt64(1),
                NumeroEmpleado = reader.GetString(2),
                NombreEmpleado = reader.GetString(3),
                FechaPago = reader.GetDateTime(4),
                Importe = reader.GetDecimal(5),
                MetodoPago = reader.GetString(6),
                Referencia = reader.IsDBNull(7) ? null : reader.GetString(7),
                Observaciones = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }

        return lista;
    }

    public async Task RegistrarPagoAsync(PagoNominaCrearDto dto, int? operadorId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sqlIns = @"
                INSERT INTO dbo.PagosNomina
                    (NominaEmpleadoId, FechaPago, Importe, MetodoPago, Referencia, Observaciones, UsuarioRegistroId)
                OUTPUT INSERTED.Id
                VALUES
                    (@NomEmpId, @FechaPago, @Importe, @MetodoPago, @Referencia, @Obs, @UsuarioId);";

            long pagoId;
            await using (var cmd = new SqlCommand(sqlIns, con, tx))
            {
                cmd.Parameters.AddWithValue("@NomEmpId", dto.NominaEmpleadoId);
                cmd.Parameters.AddWithValue("@FechaPago", dto.FechaPago.Date);
                cmd.Parameters.AddWithValue("@Importe", Math.Round(dto.Importe, 2, MidpointRounding.AwayFromZero));
                cmd.Parameters.AddWithValue("@MetodoPago", dto.MetodoPago.Trim());
                cmd.Parameters.AddWithValue("@Referencia", string.IsNullOrWhiteSpace(dto.Referencia) ? DBNull.Value : dto.Referencia.Trim());
                cmd.Parameters.AddWithValue("@Obs", string.IsNullOrWhiteSpace(dto.Observaciones) ? DBNull.Value : dto.Observaciones.Trim());
                cmd.Parameters.AddWithValue("@UsuarioId", (object?)operadorId ?? DBNull.Value);
                pagoId = Convert.ToInt64(await cmd.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "PagosNomina", pagoId.ToString(), "REGISTRAR_PAGO",
                null, new { dto.NominaEmpleadoId, dto.FechaPago, dto.Importe, dto.MetodoPago, dto.Referencia });

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private sealed record ConceptoInfo(int Id, string Nombre, bool EsPercepcion);
    private sealed record RenglonCalculo(int ConceptoId, bool EsPercepcion, string Descripcion, decimal Cantidad, decimal ImporteUnitario, decimal ImporteTotal, string? Origen, string? ReferenciaId);
    private sealed record AsistenciaRow(long Id, DateTime Fecha, int MinutosTrabajados, int MinutosExtra, int MinutosRetardo, string Estado, bool TrabajoDescansoObligatorio);
    private sealed record TramoSueldo(DateTime Inicio, DateTime Fin, decimal Importe, string Tipo);
    private sealed record TotalesNomina(decimal TotalPercepciones, decimal TotalDeducciones, decimal TotalNeto);

    private static List<RenglonCalculo> ConstruirRenglonesCalculo(
        string tipoSueldo,
        decimal sueldoBase,
        PeriodoNomina periodo,
        List<TramoSueldo> tramos,
        List<AsistenciaRow> asistencias,
        List<(long Id, DateTime Fecha, int Minutos, decimal Importe)> horasExtras,
        Dictionary<string, ConceptoInfo> conceptos,
        MidpointRounding redondeo = MidpointRounding.AwayFromZero,
        string descuentoRetardoTipo = "Ninguno",
        int jornadaMinutos = 480,
        decimal primaDominical = 0.25m,
        decimal primaVacacional = 0.25m)
    {
        var renglones = new List<RenglonCalculo>();

        var faltas = asistencias.Where(a => a.Estado == "Falta").ToList();
        var permisosSinGoce = asistencias.Where(a => a.Estado == "PermisoSinGoce").ToList();

        if (tipoSueldo == "PorHora")
        {
            // Agrupa las horas ordinarias trabajadas por tarifa vigente en cada fecha.
            var porTarifa = new Dictionary<decimal, decimal>();
            foreach (var a in asistencias)
            {
                int minutosOrdinarios = Math.Max(0, a.MinutosTrabajados - a.MinutosExtra);
                if (minutosOrdinarios <= 0)
                    continue;

                decimal tarifa = TasaEnFecha(tramos, a.Fecha, sueldoBase);
                decimal horas = Math.Round(minutosOrdinarios / 60m, 4, MidpointRounding.AwayFromZero);
                porTarifa[tarifa] = porTarifa.GetValueOrDefault(tarifa) + horas;
            }

            if (conceptos.TryGetValue("Sueldo ordinario", out var cOrd))
            {
                foreach (var kv in porTarifa.OrderBy(x => x.Key))
                {
                    decimal total = Math.Round(kv.Value * kv.Key, 2, redondeo);
                    renglones.Add(new RenglonCalculo(
                        cOrd.Id, true, $"Horas ordinarias trabajadas ({kv.Value:0.##} hrs)",
                        kv.Value, kv.Key, total, "AsistenciaDiaria", null));
                }
            }
        }
        else
        {
            if (conceptos.TryGetValue("Sueldo ordinario", out var cOrd))
            {
                // Construye tramos contiguos de días con el mismo sueldo diario
                // para reflejar cambios salariales dentro del periodo.
                foreach (var segmento in ConstruirSegmentosDiarios(periodo, tramos, sueldoBase))
                {
                    decimal total = Math.Round(segmento.Dias * segmento.Importe, 2, redondeo);
                    string descripcion = segmento.Dias == 1
                        ? $"Sueldo ordinario del {segmento.Inicio:yyyy-MM-dd} (1 día)"
                        : $"Sueldo ordinario del {segmento.Inicio:yyyy-MM-dd} al {segmento.Fin:yyyy-MM-dd} ({segmento.Dias} días)";

                    renglones.Add(new RenglonCalculo(
                        cOrd.Id, true, descripcion, segmento.Dias, segmento.Importe, total,
                        "PeriodoNomina", periodo.Id.ToString()));
                }
            }

            if (faltas.Count > 0 && conceptos.TryGetValue("Descuento por falta", out var cFalta))
            {
                foreach (var f in faltas)
                {
                    decimal importeDia = TasaEnFecha(tramos, f.Fecha, sueldoBase);
                    renglones.Add(new RenglonCalculo(
                        cFalta.Id, false, $"Falta del {f.Fecha:yyyy-MM-dd}",
                        1m, importeDia, importeDia, "AsistenciaDiaria", f.Id.ToString()));
                }
            }

            if (permisosSinGoce.Count > 0 && conceptos.TryGetValue("Descuento por permiso sin goce", out var cPerm))
            {
                foreach (var p in permisosSinGoce)
                {
                    decimal importeDia = TasaEnFecha(tramos, p.Fecha, sueldoBase);
                    renglones.Add(new RenglonCalculo(
                        cPerm.Id, false, $"Permiso sin goce del {p.Fecha:yyyy-MM-dd}",
                        1m, importeDia, importeDia, "AsistenciaDiaria", p.Id.ToString()));
                }
            }

            if (descuentoRetardoTipo != "Ninguno" && conceptos.TryGetValue("Descuento por retardo", out var cRetardo))
            {
                foreach (var r in asistencias.Where(a => a.MinutosRetardo > 0))
                {
                    decimal importeDia = TasaEnFecha(tramos, r.Fecha, sueldoBase);
                    decimal importe = descuentoRetardoTipo == "DiaCompleto"
                        ? importeDia
                        : Math.Round(importeDia * (r.MinutosRetardo / (decimal)Math.Max(1, jornadaMinutos)), 2, redondeo);

                    renglones.Add(new RenglonCalculo(
                        cRetardo.Id, false, $"Retardo del {r.Fecha:yyyy-MM-dd} ({r.MinutosRetardo} min)",
                        1m, importe, importe, "AsistenciaDiaria", r.Id.ToString()));
                }
            }

            if (primaVacacional > 0 && conceptos.TryGetValue("Prima vacacional", out var cVac))
            {
                var diasVacaciones = asistencias.Where(a => a.Estado == "Vacaciones").ToList();
                if (diasVacaciones.Count > 0)
                {
                    decimal totalPrima = diasVacaciones.Sum(v => TasaEnFecha(tramos, v.Fecha, sueldoBase));
                    totalPrima = Math.Round(totalPrima * primaVacacional, 2, redondeo);

                    renglones.Add(new RenglonCalculo(
                        cVac.Id, true, $"Prima vacacional ({diasVacaciones.Count} días)",
                        diasVacaciones.Count, totalPrima, totalPrima, "AsistenciaDiaria", null));
                }
            }
        }

        var horasExtrasPositivas = horasExtras.Where(h => h.Minutos > 0).ToList();
        if (horasExtrasPositivas.Count > 0 && conceptos.TryGetValue("Horas extras", out var cHe))
        {
            decimal totalHoras = Math.Round(horasExtrasPositivas.Sum(h => h.Minutos) / 60m, 4, MidpointRounding.AwayFromZero);
            decimal totalImporte = horasExtrasPositivas.Sum(h => h.Importe);
            decimal unitario = totalHoras > 0 ? Math.Round(totalImporte / totalHoras, 2, redondeo) : 0m;

            renglones.Add(new RenglonCalculo(
                cHe.Id, true, $"Horas extras del periodo ({totalHoras:0.##} hrs)",
                totalHoras, unitario, totalImporte, "HorasExtras", null));
        }

        // Prima por trabajar en día de descanso obligatorio.
        if (primaDominical > 0 && conceptos.TryGetValue("Pago por descanso obligatorio trabajado", out var cDescanso))
        {
            foreach (var d in asistencias.Where(a => a.TrabajoDescansoObligatorio))
            {
                decimal importeBase = tipoSueldo == "PorHora"
                    ? Math.Round((Math.Max(0, d.MinutosTrabajados) / 60m) * TasaEnFecha(tramos, d.Fecha, sueldoBase), 2, redondeo)
                    : TasaEnFecha(tramos, d.Fecha, sueldoBase);
                decimal extra = Math.Round(importeBase * primaDominical, 2, redondeo);

                renglones.Add(new RenglonCalculo(
                    cDescanso.Id, true, $"Descanso obligatorio trabajado del {d.Fecha:yyyy-MM-dd}",
                    1m, extra, extra, "AsistenciaDiaria", d.Id.ToString()));
            }
        }

        return renglones;
    }

    private sealed record SegmentoDiario(DateTime Inicio, DateTime Fin, int Dias, decimal Importe);

    private static List<SegmentoDiario> ConstruirSegmentosDiarios(
        PeriodoNomina periodo,
        List<TramoSueldo> tramos,
        decimal sueldoBase)
    {
        var segmentos = new List<SegmentoDiario>();
        DateTime dia = periodo.FechaInicio.Date;
        DateTime fin = periodo.FechaFin.Date;

        while (dia <= fin)
        {
            decimal importe = TasaEnFecha(tramos, dia, sueldoBase);
            DateTime inicioSegmento = dia;
            DateTime finSegmento = dia;

            DateTime siguiente = dia.AddDays(1);
            while (siguiente <= fin && TasaEnFecha(tramos, siguiente, sueldoBase) == importe)
            {
                finSegmento = siguiente;
                siguiente = siguiente.AddDays(1);
            }

            int dias = (finSegmento - inicioSegmento).Days + 1;
            segmentos.Add(new SegmentoDiario(inicioSegmento, finSegmento, dias, importe));
            dia = finSegmento.AddDays(1);
        }

        return segmentos;
    }

    private static decimal TasaEnFecha(List<TramoSueldo> tramos, DateTime fecha, decimal fallback)
    {
        var tramo = tramos.LastOrDefault(t => t.Inicio <= fecha.Date && (t.Fin == DateTime.MaxValue.Date || t.Fin >= fecha.Date));
        return tramo?.Importe ?? fallback;
    }

    /// <summary>
    /// Convierte el modo de redondeo configurado (Floor/Round/Ceil) al
    /// MidpointRounding correspondiente para importes monetarios.
    /// </summary>
    private static MidpointRounding ResolverRedondeo(string? modo) => modo?.Trim() switch
    {
        "Floor" => MidpointRounding.ToNegativeInfinity,
        "Ceil" => MidpointRounding.ToPositiveInfinity,
        _ => MidpointRounding.AwayFromZero
    };

    /// <summary>
    /// Calcula el periodo (inicio, fin) que contiene a la fecha de referencia según
    /// la periodicidad, y la referencia del periodo siguiente.
    /// </summary>
    private static (DateTime Inicio, DateTime Fin, DateTime Siguiente) CalcularPeriodo(string periodicidad, DateTime referencia)
    {
        DateTime d = referencia.Date;
        switch (periodicidad)
        {
            case "Semanal":
                return (d, d.AddDays(6), d.AddDays(7));

            case "Quincenal":
                if (d.Day <= 15)
                    return (new DateTime(d.Year, d.Month, 1), new DateTime(d.Year, d.Month, 15), new DateTime(d.Year, d.Month, 16));

                return (
                    new DateTime(d.Year, d.Month, 16),
                    new DateTime(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month)),
                    new DateTime(d.Year, d.Month, 1).AddMonths(1));

            default: // Mensual
                return (
                    new DateTime(d.Year, d.Month, 1),
                    new DateTime(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month)),
                    new DateTime(d.Year, d.Month, 1).AddMonths(1));
        }
    }

    private async Task<PeriodoNomina> ObtenerPeriodoAsync(int periodoId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        const string sql = "SELECT Id, CalendarioNominaId, FechaInicio, FechaFin, FechaPago, Estado FROM dbo.PeriodosNomina WHERE Id = @Id;";
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Id", periodoId);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            throw new InvalidOperationException("Periodo de nómina no encontrado.");

        return new PeriodoNomina
        {
            Id = reader.GetInt32(0),
            CalendarioNominaId = reader.GetInt32(1),
            FechaInicio = reader.GetDateTime(2),
            FechaFin = reader.GetDateTime(3),
            FechaPago = reader.GetDateTime(4),
            Estado = reader.GetString(5)
        };
    }

    private static async Task<PeriodoNomina> ObtenerPeriodoInternoAsync(SqlConnection con, SqlTransaction tx, int periodoId)
    {
        const string sql = "SELECT Id, CalendarioNominaId, FechaInicio, FechaFin, FechaPago, Estado FROM dbo.PeriodosNomina WHERE Id = @Id;";
        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@Id", periodoId);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            throw new InvalidOperationException("Periodo de nómina no encontrado.");

        return new PeriodoNomina
        {
            Id = reader.GetInt32(0),
            CalendarioNominaId = reader.GetInt32(1),
            FechaInicio = reader.GetDateTime(2),
            FechaFin = reader.GetDateTime(3),
            FechaPago = reader.GetDateTime(4),
            Estado = reader.GetString(5)
        };
    }

    private static async Task<Dictionary<string, ConceptoInfo>> ObtenerMapaConceptosAsync(SqlConnection con, SqlTransaction tx)
    {
        var map = new Dictionary<string, ConceptoInfo>(StringComparer.OrdinalIgnoreCase);
        const string sql = "SELECT Id, Nombre, TipoConcepto FROM dbo.ConceptosNomina WHERE Activo = 1;";
        await using var cmd = new SqlCommand(sql, con, tx);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            string nombre = reader.GetString(1);
            map[nombre] = new ConceptoInfo(reader.GetInt32(0), nombre, reader.GetString(2) == "Percepcion");
        }
        return map;
    }

    private static async Task<(int NominaId, int VersionSiguiente, string? SnapshotAnterior)> PrepararCabeceraNominaAsync(
        SqlConnection con,
        SqlTransaction tx,
        int periodoId,
        int? operadorId)
    {
        const string sqlExist = @"
            SELECT n.Id, n.TotalPercepciones, n.TotalDeducciones, n.TotalNeto,
                   ISNULL((SELECT MAX(h.Version) FROM dbo.HistorialNomina h WHERE h.NominaId = n.Id), 0) AS MaxHist,
                   ISNULL((SELECT MAX(ne.VersionCalculo) FROM dbo.NominaEmpleados ne WHERE ne.NominaId = n.Id), 0) AS MaxEmp
            FROM dbo.Nominas n
            WHERE n.PeriodoNominaId = @PeriodoId;";

        await using (var cmd = new SqlCommand(sqlExist, con, tx))
        {
            cmd.Parameters.AddWithValue("@PeriodoId", periodoId);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                int nomId = reader.GetInt32(0);
                int maxVersion = Math.Max(reader.GetInt32(4), reader.GetInt32(5));
                string snap = JsonSerializer.Serialize(new
                {
                    TotalPercepciones = reader.GetDecimal(1),
                    TotalDeducciones = reader.GetDecimal(2),
                    TotalNeto = reader.GetDecimal(3),
                    Version = maxVersion
                });
                return (nomId, maxVersion + 1, snap);
            }
        }

        const string sqlIns = @"
            INSERT INTO dbo.Nominas (PeriodoNominaId, UsuarioCalculoId)
            OUTPUT INSERTED.Id
            VALUES (@PeriodoId, @UsuarioId);";

        await using var cmdIns = new SqlCommand(sqlIns, con, tx);
        cmdIns.Parameters.AddWithValue("@PeriodoId", periodoId);
        cmdIns.Parameters.AddWithValue("@UsuarioId", (object?)operadorId ?? DBNull.Value);
        int nuevoId = Convert.ToInt32(await cmdIns.ExecuteScalarAsync());
        return (nuevoId, 1, null);
    }

    private static async Task<List<(int Id, string Numero)>> ObtenerEmpleadosParaNominaAsync(SqlConnection con, SqlTransaction tx)
    {
        var list = new List<(int, string)>();
        const string sql = "SELECT Id, NumeroEmpleado FROM dbo.Empleados WHERE Activo = 1 ORDER BY NumeroEmpleado;";
        await using var cmd = new SqlCommand(sql, con, tx);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            list.Add((reader.GetInt32(0), reader.GetString(1)));
        return list;
    }

    private static async Task<(decimal Importe, string Tipo)> ObtenerSueldoVigenteAsync(
        SqlConnection con, SqlTransaction tx, int empleadoId, DateTime fecha)
    {
        const string sql = @"
            SELECT TOP (1) hs.Importe, ts.Nombre
            FROM dbo.HistorialSueldos hs
            INNER JOIN dbo.TiposSueldo ts ON ts.Id = hs.TipoSueldoId
            WHERE hs.EmpleadoId = @EmpleadoId
              AND hs.FechaInicioVigencia <= @Fecha
              AND (hs.FechaFinVigencia IS NULL OR hs.FechaFinVigencia >= @Fecha)
            ORDER BY hs.FechaInicioVigencia DESC, hs.Id DESC;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
        cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
            return (reader.GetDecimal(0), reader.GetString(1));
        return (0m, "Diario");
    }

    private static async Task<List<TramoSueldo>> ObtenerTramosSueldoAsync(
        SqlConnection con, SqlTransaction tx, int empleadoId, DateTime inicio, DateTime fin)
    {
        var lista = new List<TramoSueldo>();
        const string sql = @"
            SELECT hs.Importe, ts.Nombre, hs.FechaInicioVigencia, hs.FechaFinVigencia
            FROM dbo.HistorialSueldos hs
            INNER JOIN dbo.TiposSueldo ts ON ts.Id = hs.TipoSueldoId
            WHERE hs.EmpleadoId = @EmpleadoId
              AND hs.FechaInicioVigencia <= @Fin
              AND (hs.FechaFinVigencia IS NULL OR hs.FechaFinVigencia >= @Inicio)
            ORDER BY hs.FechaInicioVigencia, hs.Id;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
        cmd.Parameters.AddWithValue("@Inicio", inicio.Date);
        cmd.Parameters.AddWithValue("@Fin", fin.Date);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            DateTime iniTramo = reader.GetDateTime(2) < inicio.Date ? inicio.Date : reader.GetDateTime(2);
            DateTime finTramo = reader.IsDBNull(3) || reader.GetDateTime(3) > fin.Date ? fin.Date : reader.GetDateTime(3);
            lista.Add(new TramoSueldo(iniTramo, finTramo, reader.GetDecimal(0), reader.GetString(1)));
        }
        return lista;
    }

    private static async Task<List<AsistenciaRow>> ObtenerAsistenciasPeriodoAsync(
        SqlConnection con, SqlTransaction tx, int empleadoId, DateTime inicio, DateTime fin)
    {
        var list = new List<AsistenciaRow>();
        const string sql = @"
            SELECT Id, Fecha, MinutosTrabajados, MinutosExtra, MinutosRetardo, EstadoAsistencia, TrabajoDescansoObligatorio
            FROM dbo.AsistenciaDiaria
            WHERE EmpleadoId = @EmpleadoId AND Fecha BETWEEN @Inicio AND @Fin;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
        cmd.Parameters.AddWithValue("@Inicio", inicio.Date);
        cmd.Parameters.AddWithValue("@Fin", fin.Date);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new AsistenciaRow(
                reader.GetInt64(0), reader.GetDateTime(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4), reader.GetString(5), reader.GetBoolean(6)));
        }
        return list;
    }

    private static async Task<List<(long Id, DateTime Fecha, int Minutos, decimal Importe)>> ObtenerHorasExtrasPeriodoAsync(
        SqlConnection con, SqlTransaction tx, int empleadoId, DateTime inicio, DateTime fin)
    {
        var list = new List<(long, DateTime, int, decimal)>();
        const string sql = @"
            SELECT Id, Fecha, Minutos, ImporteCalculado
            FROM dbo.HorasExtras
            WHERE EmpleadoId = @EmpleadoId AND Fecha BETWEEN @Inicio AND @Fin;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
        cmd.Parameters.AddWithValue("@Inicio", inicio.Date);
        cmd.Parameters.AddWithValue("@Fin", fin.Date);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            list.Add((reader.GetInt64(0), reader.GetDateTime(1), reader.GetInt32(2), reader.GetDecimal(3)));
        return list;
    }

    private static async Task<long> InsertarNominaEmpleadoAsync(
        SqlConnection con, SqlTransaction tx, int nominaId, int empleadoId,
        decimal sueldoBase, decimal perc, decimal ded, decimal neto, int version)
    {
        const string sql = @"
            INSERT INTO dbo.NominaEmpleados
                (NominaId, EmpleadoId, SueldoBase, TotalPercepciones, TotalDeducciones, TotalNeto, VersionCalculo)
            OUTPUT INSERTED.Id
            VALUES
                (@NominaId, @EmpleadoId, @SueldoBase, @Perc, @Ded, @Neto, @Version);";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@NominaId", nominaId);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
        cmd.Parameters.AddWithValue("@SueldoBase", sueldoBase);
        cmd.Parameters.AddWithValue("@Perc", perc);
        cmd.Parameters.AddWithValue("@Ded", ded);
        cmd.Parameters.AddWithValue("@Neto", neto);
        cmd.Parameters.AddWithValue("@Version", version);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private static async Task InsertarDetalleNominaAsync(
        SqlConnection con, SqlTransaction tx, long nomEmpId, List<RenglonCalculo> renglones)
    {
        const string sqlIns = @"
            INSERT INTO dbo.DetalleNomina
                (NominaEmpleadoId, ConceptoNominaId, Descripcion, Cantidad, ImporteUnitario, ImporteTotal, Origen, ReferenciaId)
            VALUES
                (@NomEmpId, @ConceptoId, @Desc, @Cant, @Unit, @Total, @Origen, @RefId);";

        foreach (var r in renglones)
        {
            await using var cmd = new SqlCommand(sqlIns, con, tx);
            cmd.Parameters.AddWithValue("@NomEmpId", nomEmpId);
            cmd.Parameters.AddWithValue("@ConceptoId", r.ConceptoId);
            cmd.Parameters.AddWithValue("@Desc", r.Descripcion);
            cmd.Parameters.AddWithValue("@Cant", r.Cantidad);
            cmd.Parameters.AddWithValue("@Unit", r.ImporteUnitario);
            cmd.Parameters.AddWithValue("@Total", r.ImporteTotal);
            cmd.Parameters.AddWithValue("@Origen", (object?)r.Origen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@RefId", (object?)r.ReferenciaId ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private static async Task RecalcularTotalesEmpleadoAsync(SqlConnection con, SqlTransaction tx, long nomEmpId)
    {
        const string sql = @"
            UPDATE ne
            SET TotalPercepciones = ISNULL((
                    SELECT SUM(d.ImporteTotal)
                    FROM dbo.DetalleNomina d
                    INNER JOIN dbo.ConceptosNomina c ON c.Id = d.ConceptoNominaId
                    WHERE d.NominaEmpleadoId = ne.Id AND c.TipoConcepto = N'Percepcion'
                ), 0),
                TotalDeducciones = ISNULL((
                    SELECT SUM(d.ImporteTotal)
                    FROM dbo.DetalleNomina d
                    INNER JOIN dbo.ConceptosNomina c ON c.Id = d.ConceptoNominaId
                    WHERE d.NominaEmpleadoId = ne.Id AND c.TipoConcepto = N'Deduccion'
                ), 0),
                TotalNeto = ISNULL((
                    SELECT SUM(CASE WHEN c.TipoConcepto = N'Percepcion' THEN d.ImporteTotal ELSE -d.ImporteTotal END)
                    FROM dbo.DetalleNomina d
                    INNER JOIN dbo.ConceptosNomina c ON c.Id = d.ConceptoNominaId
                    WHERE d.NominaEmpleadoId = ne.Id
                ), 0),
                FechaCalculo = SYSUTCDATETIME()
            FROM dbo.NominaEmpleados ne
            WHERE ne.Id = @NomEmpId;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@NomEmpId", nomEmpId);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task ActualizarTotalesNominaDesdeVersionesAsync(
        SqlConnection con, SqlTransaction tx, int nominaId, int? operadorId)
    {
        const string sql = @"
            ;WITH ult AS (
                SELECT NominaId, EmpleadoId, MAX(VersionCalculo) AS Version
                FROM dbo.NominaEmpleados
                WHERE NominaId = @NominaId
                GROUP BY NominaId, EmpleadoId
            )
            UPDATE n
            SET TotalPercepciones = ISNULL((SELECT SUM(ne.TotalPercepciones)
                                            FROM dbo.NominaEmpleados ne
                                            INNER JOIN ult ON ult.NominaId = ne.NominaId
                                                          AND ult.EmpleadoId = ne.EmpleadoId
                                                          AND ult.Version = ne.VersionCalculo), 0),
                TotalDeducciones = ISNULL((SELECT SUM(ne.TotalDeducciones)
                                           FROM dbo.NominaEmpleados ne
                                           INNER JOIN ult ON ult.NominaId = ne.NominaId
                                                         AND ult.EmpleadoId = ne.EmpleadoId
                                                         AND ult.Version = ne.VersionCalculo), 0),
                TotalNeto = ISNULL((SELECT SUM(ne.TotalNeto)
                                    FROM dbo.NominaEmpleados ne
                                    INNER JOIN ult ON ult.NominaId = ne.NominaId
                                                  AND ult.EmpleadoId = ne.EmpleadoId
                                                  AND ult.Version = ne.VersionCalculo), 0),
                Estado = N'Calculada',
                UsuarioCalculoId = @UsuarioId,
                FechaModificacion = SYSUTCDATETIME()
            FROM dbo.Nominas n
            WHERE n.Id = @NominaId;

            UPDATE p
            SET Estado = N'Calculado'
            FROM dbo.PeriodosNomina p
            INNER JOIN dbo.Nominas n ON n.PeriodoNominaId = p.Id
            WHERE n.Id = @NominaId;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@NominaId", nominaId);
        cmd.Parameters.AddWithValue("@UsuarioId", (object?)operadorId ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<int> ObtenerSiguienteVersionAsync(SqlConnection con, SqlTransaction tx, int nominaId)
    {
        const string sql = @"
            SELECT MAX(v)
            FROM (
                SELECT MAX(Version) AS v FROM dbo.HistorialNomina WHERE NominaId = @NominaId
                UNION ALL
                SELECT MAX(VersionCalculo) AS v FROM dbo.NominaEmpleados WHERE NominaId = @NominaId
            ) t;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@NominaId", nominaId);
        object? max = await cmd.ExecuteScalarAsync();
        int actual = max is null or DBNull ? 0 : Convert.ToInt32(max);
        return actual + 1;
    }

    private static async Task<int> ObtenerVersionActualAsync(SqlConnection con, int nominaId)
    {
        const string sql = @"
            SELECT ISNULL(
                (SELECT MAX(h.Version) FROM dbo.HistorialNomina h WHERE h.NominaId = @NominaId),
                ISNULL((SELECT MAX(ne.VersionCalculo) FROM dbo.NominaEmpleados ne WHERE ne.NominaId = @NominaId), 0));";

        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@NominaId", nominaId);
        object? val = await cmd.ExecuteScalarAsync();
        return val is null or DBNull ? 0 : Convert.ToInt32(val);
    }

    private static async Task<TotalesNomina> ObtenerTotalesNominaInternoAsync(SqlConnection con, SqlTransaction tx, int nominaId)
    {
        const string sql = "SELECT TotalPercepciones, TotalDeducciones, TotalNeto FROM dbo.Nominas WHERE Id = @Id;";
        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@Id", nominaId);
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        return new TotalesNomina(reader.GetDecimal(0), reader.GetDecimal(1), reader.GetDecimal(2));
    }

    private static async Task RegistrarHistorialNominaAsync(
        SqlConnection con, SqlTransaction tx, int nominaId, int version, int? usuarioId,
        string accion, string motivo, string? datosAnteriores, string? datosNuevos)
    {
        const string sql = @"
            INSERT INTO dbo.HistorialNomina
                (NominaId, Version, UsuarioId, Accion, Motivo, DatosAnteriores, DatosNuevos)
            VALUES
                (@NominaId, @Version, @UsuarioId, @Accion, @Motivo, @DatosAnt, @DatosNuev);";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@NominaId", nominaId);
        cmd.Parameters.AddWithValue("@Version", version);
        cmd.Parameters.AddWithValue("@UsuarioId", (object?)usuarioId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Accion", accion);
        cmd.Parameters.AddWithValue("@Motivo", motivo);
        cmd.Parameters.AddWithValue("@DatosAnt", (object?)datosAnteriores ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DatosNuev", (object?)datosNuevos ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }
}
