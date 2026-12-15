using System.Globalization;
using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Servicio de registro de marcaciones, correcciones auditadas y cálculo de AsistenciaDiaria.
/// </summary>
public class AsistenciaService
{
    private readonly Conexion _conexion;
    private readonly AuditoriaService _auditoria;
    private readonly ConfiguracionService _configuracion;

    public AsistenciaService(Conexion conexion, AuditoriaService auditoria, ConfiguracionService configuracion)
    {
        _conexion = conexion;
        _auditoria = auditoria;
        _configuracion = configuracion;
    }

    private async Task<MidpointRounding> ObtenerRedondeoMinutosAsync()
    {
        string? modo = await _configuracion.ObtenerTextoAsync("Nomina.RedondeoMinutos");
        return ResolverRedondeoMinutos(modo);
    }

    private static MidpointRounding ResolverRedondeoMinutos(string? modo) => modo?.Trim() switch
    {
        "Floor" => MidpointRounding.ToNegativeInfinity,
        "Ceil" => MidpointRounding.ToPositiveInfinity,
        _ => MidpointRounding.ToEven
    };

    public async Task<long> RegistrarEventoAsync(RegistrarEventoAsistenciaDto dto, int? operadorUsuarioId)
    {
        if (!TipoEventoAsistencia.Todos.Contains(dto.TipoEvento))
            throw new InvalidOperationException("Tipo de evento de asistencia no válido.");

        DateTime fechaHora = CombinarFechaHora(dto.Fecha, dto.HoraTexto);

        var redondeoMinutos = await ObtenerRedondeoMinutosAsync();

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sqlDup = @"
                SELECT COUNT(1)
                FROM dbo.EventosAsistencia
                WHERE EmpleadoId = @EmpleadoId
                  AND FechaHora = @FechaHora
                  AND TipoEvento = @TipoEvento;";

            await using (var cmdDup = new SqlCommand(sqlDup, con, tx))
            {
                cmdDup.Parameters.AddWithValue("@EmpleadoId", dto.EmpleadoId);
                cmdDup.Parameters.AddWithValue("@FechaHora", fechaHora);
                cmdDup.Parameters.AddWithValue("@TipoEvento", dto.TipoEvento);
                if (Convert.ToInt32(await cmdDup.ExecuteScalarAsync()) > 0)
                    throw new InvalidOperationException("Ya existe una marcación idéntica para este empleado en esa fecha y hora.");
            }

            const string sqlInsert = @"
                INSERT INTO dbo.EventosAsistencia (EmpleadoId, FechaHora, TipoEvento, Origen, DispositivoId)
                OUTPUT INSERTED.Id
                VALUES (@EmpleadoId, @FechaHora, @TipoEvento, @Origen, @DispositivoId);";

            long nuevoId;
            await using (var cmd = new SqlCommand(sqlInsert, con, tx))
            {
                cmd.Parameters.AddWithValue("@EmpleadoId", dto.EmpleadoId);
                cmd.Parameters.AddWithValue("@FechaHora", fechaHora);
                cmd.Parameters.AddWithValue("@TipoEvento", dto.TipoEvento);
                cmd.Parameters.AddWithValue("@Origen", string.IsNullOrWhiteSpace(dto.Origen) ? "Manual" : dto.Origen.Trim());
                cmd.Parameters.AddWithValue("@DispositivoId",
                    string.IsNullOrWhiteSpace(dto.DispositivoId) ? DBNull.Value : dto.DispositivoId.Trim());
                nuevoId = Convert.ToInt64(await cmd.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "EventosAsistencia", nuevoId.ToString(), "CREAR",
                null, new { dto.EmpleadoId, FechaHora = fechaHora, dto.TipoEvento, dto.Origen });

            await RecalcularDiaEmpleadoAsync(con, tx, dto.EmpleadoId, fechaHora.Date, redondeoMinutos);

            await tx.CommitAsync();
            return nuevoId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task CorregirEventoAsync(CorregirEventoAsistenciaDto dto, int? operadorUsuarioId)
    {
        if (!TipoEventoAsistencia.Todos.Contains(dto.TipoEventoCorregido))
            throw new InvalidOperationException("Tipo de evento corregido no válido.");

        DateTime fechaHoraCorregida = CombinarFechaHora(dto.FechaCorregida, dto.HoraCorregidaTexto);

        var redondeoMinutos = await ObtenerRedondeoMinutosAsync();

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            int empleadoId;
            DateTime fechaHoraOriginal;
            string tipoOriginal;
            DateTime? fechaEfectivaPrevia = null;

            const string sqlOrig = @"
                SELECT e.EmpleadoId, e.FechaHora, e.TipoEvento,
                       (SELECT TOP (1) c.FechaHoraCorregida
                        FROM dbo.CorreccionesAsistencia c
                        WHERE c.EventoAsistenciaId = e.Id
                        ORDER BY c.Id DESC) AS FechaPrevia
                FROM dbo.EventosAsistencia e
                WHERE e.Id = @Id;";

            await using (var cmdOrig = new SqlCommand(sqlOrig, con, tx))
            {
                cmdOrig.Parameters.AddWithValue("@Id", dto.EventoAsistenciaId);
                await using var reader = await cmdOrig.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    throw new InvalidOperationException("No se encontró el evento de asistencia.");

                empleadoId = reader.GetInt32(0);
                fechaHoraOriginal = reader.GetDateTime(1);
                tipoOriginal = reader.GetString(2);
                fechaEfectivaPrevia = reader.IsDBNull(3) ? fechaHoraOriginal : reader.GetDateTime(3);
            }

            const string sqlInsert = @"
                INSERT INTO dbo.CorreccionesAsistencia
                    (EventoAsistenciaId, EmpleadoId, FechaHoraOriginal, FechaHoraCorregida,
                     TipoEventoOriginal, TipoEventoCorregido, Motivo, UsuarioRegistroId)
                OUTPUT INSERTED.Id
                VALUES
                    (@EventoAsistenciaId, @EmpleadoId, @FechaHoraOriginal, @FechaHoraCorregida,
                     @TipoEventoOriginal, @TipoEventoCorregido, @Motivo, @UsuarioRegistroId);";

            long corrId;
            await using (var cmdIns = new SqlCommand(sqlInsert, con, tx))
            {
                cmdIns.Parameters.AddWithValue("@EventoAsistenciaId", dto.EventoAsistenciaId);
                cmdIns.Parameters.AddWithValue("@EmpleadoId", empleadoId);
                cmdIns.Parameters.AddWithValue("@FechaHoraOriginal", fechaHoraOriginal);
                cmdIns.Parameters.AddWithValue("@FechaHoraCorregida", fechaHoraCorregida);
                cmdIns.Parameters.AddWithValue("@TipoEventoOriginal", tipoOriginal);
                cmdIns.Parameters.AddWithValue("@TipoEventoCorregido", dto.TipoEventoCorregido);
                cmdIns.Parameters.AddWithValue("@Motivo", dto.Motivo.Trim());
                cmdIns.Parameters.AddWithValue("@UsuarioRegistroId", (object?)operadorUsuarioId ?? DBNull.Value);
                corrId = Convert.ToInt64(await cmdIns.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "CorreccionesAsistencia", corrId.ToString(), "CORREGIR",
                new { FechaHora = fechaEfectivaPrevia, TipoEvento = tipoOriginal },
                new { FechaHora = fechaHoraCorregida, TipoEvento = dto.TipoEventoCorregido, dto.Motivo });

            await RecalcularDiaEmpleadoAsync(con, tx, empleadoId, fechaHoraCorregida.Date, redondeoMinutos);
            if (fechaEfectivaPrevia.HasValue && fechaEfectivaPrevia.Value.Date != fechaHoraCorregida.Date)
            {
                await RecalcularDiaEmpleadoAsync(con, tx, empleadoId, fechaEfectivaPrevia.Value.Date, redondeoMinutos);
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task RecalcularDiaTodosAsync(DateTime fecha)
    {
        DateTime dia = fecha.Date;
        var empleadosIds = new List<int>();

        var redondeoMinutos = await ObtenerRedondeoMinutosAsync();

        await using var con = await _conexion.AbrirConexionAsync();
        const string sqlEmps = "SELECT Id FROM dbo.Empleados WHERE Activo = 1;";
        await using (var cmd = new SqlCommand(sqlEmps, con))
        await using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                empleadosIds.Add(reader.GetInt32(0));
        }

        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();
        try
        {
            foreach (int empId in empleadosIds)
                await RecalcularDiaEmpleadoAsync(con, tx, empId, dia, redondeoMinutos);

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<List<EventoAsistenciaDto>> ObtenerEventosPorFechaAsync(DateTime fecha, int? empleadoId = null)
    {
        var lista = new List<EventoAsistenciaDto>();
        DateTime inicio = fecha.Date;
        DateTime fin = inicio.AddDays(1);

        const string sql = @"
            SELECT
                e.Id,
                e.EmpleadoId,
                emp.NumeroEmpleado,
                LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))) AS NombreEmpleado,
                e.FechaHora AS FechaHoraOriginal,
                e.TipoEvento AS TipoEventoOriginal,
                ISNULL(corr.FechaHoraCorregida, e.FechaHora) AS FechaHoraEfectiva,
                ISNULL(corr.TipoEventoCorregido, e.TipoEvento) AS TipoEventoEfectivo,
                CASE WHEN corr.Id IS NULL THEN CAST(0 AS BIT) ELSE CAST(1 AS BIT) END AS FueCorregido,
                e.Origen,
                e.DispositivoId
            FROM dbo.EventosAsistencia e
            INNER JOIN dbo.Empleados emp ON emp.Id = e.EmpleadoId
            OUTER APPLY (
                SELECT TOP (1) c.Id, c.FechaHoraCorregida, c.TipoEventoCorregido
                FROM dbo.CorreccionesAsistencia c
                WHERE c.EventoAsistenciaId = e.Id
                ORDER BY c.Id DESC
            ) corr
            WHERE ISNULL(corr.FechaHoraCorregida, e.FechaHora) >= @Inicio
              AND ISNULL(corr.FechaHoraCorregida, e.FechaHora) < @Fin
              AND (@EmpleadoId IS NULL OR e.EmpleadoId = @EmpleadoId)
            ORDER BY ISNULL(corr.FechaHoraCorregida, e.FechaHora), emp.NumeroEmpleado;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Inicio", inicio);
        cmd.Parameters.AddWithValue("@Fin", fin);
        cmd.Parameters.AddWithValue("@EmpleadoId", (object?)empleadoId ?? DBNull.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new EventoAsistenciaDto
            {
                Id = reader.GetInt64(0),
                EmpleadoId = reader.GetInt32(1),
                NumeroEmpleado = reader.GetString(2),
                NombreEmpleado = reader.GetString(3),
                FechaHoraOriginal = reader.GetDateTime(4),
                TipoEventoOriginal = reader.GetString(5),
                FechaHoraEfectiva = reader.GetDateTime(6),
                TipoEventoEfectivo = reader.GetString(7),
                FueCorregido = reader.GetBoolean(8),
                Origen = reader.GetString(9),
                DispositivoId = reader.IsDBNull(10) ? null : reader.GetString(10)
            });
        }

        return lista;
    }

    public async Task<List<AsistenciaDiariaDto>> ObtenerAsistenciaDiariaAsync(
        DateTime fecha,
        int? empleadoId = null,
        bool soloInconsistencias = false)
    {
        var lista = new List<AsistenciaDiariaDto>();
        const string sql = @"
            SELECT
                a.Id,
                a.EmpleadoId,
                emp.NumeroEmpleado,
                LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))) AS NombreEmpleado,
                a.Fecha,
                a.HoraEntrada,
                a.HoraSalidaComida,
                a.HoraEntradaComida,
                a.HoraSalida,
                a.MinutosRetardo,
                a.MinutosTrabajados,
                a.MinutosComida,
                a.MinutosExtra,
                a.EstadoAsistencia,
                a.Observaciones,
                a.FechaCalculo
            FROM dbo.AsistenciaDiaria a
            INNER JOIN dbo.Empleados emp ON emp.Id = a.EmpleadoId
            WHERE a.Fecha = @Fecha
              AND (@EmpleadoId IS NULL OR a.EmpleadoId = @EmpleadoId)
              AND (@SoloInconsistencias = 0 OR a.EstadoAsistencia IN (N'Inconsistente', N'Incompleta'))
            ORDER BY emp.NumeroEmpleado;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
        cmd.Parameters.AddWithValue("@EmpleadoId", (object?)empleadoId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@SoloInconsistencias", soloInconsistencias ? 1 : 0);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new AsistenciaDiariaDto
            {
                Id = reader.GetInt64(0),
                EmpleadoId = reader.GetInt32(1),
                NumeroEmpleado = reader.GetString(2),
                NombreEmpleado = reader.GetString(3),
                Fecha = reader.GetDateTime(4),
                HoraEntrada = reader.IsDBNull(5) ? null : reader.GetTimeSpan(5),
                HoraSalidaComida = reader.IsDBNull(6) ? null : reader.GetTimeSpan(6),
                HoraEntradaComida = reader.IsDBNull(7) ? null : reader.GetTimeSpan(7),
                HoraSalida = reader.IsDBNull(8) ? null : reader.GetTimeSpan(8),
                MinutosRetardo = reader.GetInt32(9),
                MinutosTrabajados = reader.GetInt32(10),
                MinutosComida = reader.GetInt32(11),
                MinutosExtra = reader.GetInt32(12),
                EstadoAsistencia = reader.GetString(13),
                Observaciones = reader.IsDBNull(14) ? null : reader.GetString(14),
                FechaCalculo = reader.GetDateTime(15)
            });
        }

        return lista;
    }

    public async Task<List<CorreccionAsistenciaListadoDto>> ObtenerCorreccionesPorFechaAsync(DateTime fecha)
    {
        var lista = new List<CorreccionAsistenciaListadoDto>();
        const string sql = @"
            SELECT
                c.Id,
                c.EventoAsistenciaId,
                emp.NumeroEmpleado,
                LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))) AS NombreEmpleado,
                c.FechaHoraOriginal,
                c.FechaHoraCorregida,
                c.TipoEventoOriginal,
                c.TipoEventoCorregido,
                c.Motivo,
                u.NombreUsuario,
                c.FechaRegistro
            FROM dbo.CorreccionesAsistencia c
            INNER JOIN dbo.Empleados emp ON emp.Id = c.EmpleadoId
            LEFT JOIN dbo.Usuarios u ON u.Id = c.UsuarioRegistroId
            WHERE CAST(c.FechaHoraCorregida AS DATE) = @Fecha
               OR CAST(c.FechaHoraOriginal AS DATE) = @Fecha
            ORDER BY c.FechaRegistro DESC, c.Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Fecha", fecha.Date);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new CorreccionAsistenciaListadoDto
            {
                Id = reader.GetInt64(0),
                EventoAsistenciaId = reader.GetInt64(1),
                NumeroEmpleado = reader.GetString(2),
                NombreEmpleado = reader.GetString(3),
                FechaHoraOriginal = reader.GetDateTime(4),
                FechaHoraCorregida = reader.GetDateTime(5),
                TipoEventoOriginal = reader.GetString(6),
                TipoEventoCorregido = reader.GetString(7),
                Motivo = reader.GetString(8),
                UsuarioNombre = reader.IsDBNull(9) ? null : reader.GetString(9),
                FechaRegistro = reader.GetDateTime(10)
            });
        }

        return lista;
    }

    private static async Task RecalcularDiaEmpleadoAsync(
        SqlConnection con,
        SqlTransaction tx,
        int empleadoId,
        DateTime fecha,
        MidpointRounding redondeoMinutos)
    {
        DateTime dia = fecha.Date;
        byte diaSemana = dia.DayOfWeek == DayOfWeek.Sunday ? (byte)7 : (byte)dia.DayOfWeek;

        var horario = await ObtenerHorarioProgramadoAsync(con, tx, empleadoId, dia, diaSemana);
        var eventos = await ObtenerEventosEfectivosDiaAsync(con, tx, empleadoId, dia);

        var resumen = EvaluarAsistenciaDia(dia, horario, eventos, redondeoMinutos);
        await AplicarJustificacionesYDescansosAsync(con, tx, empleadoId, dia, eventos.Count > 0, resumen);

        const string sqlUpsert = @"
            IF EXISTS (SELECT 1 FROM dbo.AsistenciaDiaria WHERE EmpleadoId = @EmpleadoId AND Fecha = @Fecha)
            BEGIN
                UPDATE dbo.AsistenciaDiaria
                SET HoraEntrada       = @HoraEntrada,
                    HoraSalidaComida  = @HoraSalidaComida,
                    HoraEntradaComida = @HoraEntradaComida,
                    HoraSalida        = @HoraSalida,
                    MinutosRetardo    = @MinutosRetardo,
                    MinutosTrabajados = @MinutosTrabajados,
                    MinutosComida     = @MinutosComida,
                    MinutosExtra      = @MinutosExtra,
                    TrabajoDescansoObligatorio = @TrabajoDescansoObligatorio,
                    EstadoAsistencia  = @EstadoAsistencia,
                    Observaciones     = @Observaciones,
                    FechaCalculo      = SYSUTCDATETIME()
                WHERE EmpleadoId = @EmpleadoId AND Fecha = @Fecha;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.AsistenciaDiaria
                    (EmpleadoId, Fecha, HoraEntrada, HoraSalidaComida, HoraEntradaComida, HoraSalida,
                     MinutosRetardo, MinutosTrabajados, MinutosComida, MinutosExtra, TrabajoDescansoObligatorio, EstadoAsistencia, Observaciones)
                VALUES
                    (@EmpleadoId, @Fecha, @HoraEntrada, @HoraSalidaComida, @HoraEntradaComida, @HoraSalida,
                     @MinutosRetardo, @MinutosTrabajados, @MinutosComida, @MinutosExtra, @TrabajoDescansoObligatorio, @EstadoAsistencia, @Observaciones);
            END;";

        await using var cmd = new SqlCommand(sqlUpsert, con, tx);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
        cmd.Parameters.AddWithValue("@Fecha", dia);
        cmd.Parameters.AddWithValue("@HoraEntrada", (object?)resumen.HoraEntrada ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@HoraSalidaComida", (object?)resumen.HoraSalidaComida ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@HoraEntradaComida", (object?)resumen.HoraEntradaComida ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@HoraSalida", (object?)resumen.HoraSalida ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@MinutosRetardo", resumen.MinutosRetardo);
        cmd.Parameters.AddWithValue("@MinutosTrabajados", resumen.MinutosTrabajados);
        cmd.Parameters.AddWithValue("@MinutosComida", resumen.MinutosComida);
        cmd.Parameters.AddWithValue("@MinutosExtra", resumen.MinutosExtra);
        cmd.Parameters.AddWithValue("@TrabajoDescansoObligatorio", resumen.TrabajoDescansoObligatorio);
        cmd.Parameters.AddWithValue("@EstadoAsistencia", resumen.EstadoAsistencia);
        cmd.Parameters.AddWithValue("@Observaciones", (object?)resumen.Observaciones ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task AplicarJustificacionesYDescansosAsync(
        SqlConnection con,
        SqlTransaction tx,
        int empleadoId,
        DateTime dia,
        bool tieneMarcaciones,
        AsistenciaDiaria resumen)
    {
        // 1. Días no laborados (Descanso obligatorio / Empresa)
        const string sqlDiaNoLab = @"
            SELECT TOP (1) Nombre, Tipo
            FROM dbo.DiasNoLaborados
            WHERE Fecha = @Dia AND Activo = 1;";

        await using (var cmd = new SqlCommand(sqlDiaNoLab, con, tx))
        {
            cmd.Parameters.AddWithValue("@Dia", dia);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                string nombreDia = reader.GetString(0);
                string tipoDia = reader.GetString(1);
                if (!tieneMarcaciones)
                {
                    resumen.EstadoAsistencia = tipoDia == "DescansoObligatorio" ? "DescansoObligatorio" : "DiaEmpresa";
                    resumen.Observaciones = nombreDia;
                    return;
                }

                resumen.Observaciones = string.IsNullOrWhiteSpace(resumen.Observaciones)
                    ? $"Laborado en {nombreDia} ({tipoDia})."
                    : $"{resumen.Observaciones} Laborado en {nombreDia}.";
                if (tipoDia == "DescansoObligatorio")
                    resumen.TrabajoDescansoObligatorio = true;
                return;
            }
        }

        if (tieneMarcaciones)
            return;

        // 2. Vacaciones autorizadas
        const string sqlVac = @"
            SELECT TOP (1) Id
            FROM dbo.Vacaciones
            WHERE EmpleadoId = @EmpleadoId
              AND Estado = N'Autorizada'
              AND @Dia BETWEEN FechaInicio AND FechaFin;";

        await using (var cmd = new SqlCommand(sqlVac, con, tx))
        {
            cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
            cmd.Parameters.AddWithValue("@Dia", dia);
            if (await cmd.ExecuteScalarAsync() is not null)
            {
                resumen.EstadoAsistencia = "Vacaciones";
                resumen.Observaciones = "Periodo vacacional autorizado.";
                return;
            }
        }

        // 3. Permisos autorizados
        const string sqlPerm = @"
            SELECT TOP (1) tp.Nombre, tp.ConGoce
            FROM dbo.Permisos p
            INNER JOIN dbo.TiposPermiso tp ON tp.Id = p.TipoPermisoId
            WHERE p.EmpleadoId = @EmpleadoId
              AND p.Estado = N'Autorizado'
              AND @Dia BETWEEN p.FechaInicio AND p.FechaFin
            ORDER BY p.Id DESC;";

        await using (var cmd = new SqlCommand(sqlPerm, con, tx))
        {
            cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
            cmd.Parameters.AddWithValue("@Dia", dia);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                string nombrePermiso = reader.GetString(0);
                bool conGoce = reader.GetBoolean(1);
                resumen.EstadoAsistencia = conGoce ? "PermisoConGoce" : "PermisoSinGoce";
                resumen.Observaciones = nombrePermiso;
                return;
            }
        }

        // 4. Incidencias autorizadas que justifican asistencia
        const string sqlInc = @"
            SELECT TOP (1) ti.Nombre, ti.AfectaAsistencia
            FROM dbo.Incidencias i
            INNER JOIN dbo.TiposIncidencia ti ON ti.Id = i.TipoIncidenciaId
            WHERE i.EmpleadoId = @EmpleadoId
              AND i.Estado = N'Autorizada'
              AND @Dia BETWEEN i.FechaInicio AND i.FechaFin
            ORDER BY i.Id DESC;";

        await using (var cmd = new SqlCommand(sqlInc, con, tx))
        {
            cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
            cmd.Parameters.AddWithValue("@Dia", dia);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                string tipoInc = reader.GetString(0);
                bool afectaAsistencia = reader.GetBoolean(1);
                if (!afectaAsistencia)
                {
                    resumen.EstadoAsistencia = "Justificada";
                    resumen.Observaciones = $"Incidencia autorizada: {tipoInc}.";
                }
            }
        }
    }

    private static async Task<HorarioDia?> ObtenerHorarioProgramadoAsync(
        SqlConnection con,
        SqlTransaction tx,
        int empleadoId,
        DateTime dia,
        byte diaSemana)
    {
        const string sql = @"
            SELECT TOP (1)
                hd.Id, hd.HorarioId, hd.DiaSemana, hd.HoraEntrada, hd.HoraSalida,
                hd.HoraSalidaComida, hd.HoraEntradaComida, hd.DiaLaborable, hd.ToleranciaRetardoMinutos
            FROM dbo.AsignacionesHorario ah
            INNER JOIN dbo.HorariosDias hd ON hd.HorarioId = ah.HorarioId AND hd.DiaSemana = @DiaSemana
            WHERE ah.EmpleadoId = @EmpleadoId
              AND ah.FechaInicioVigencia <= @Dia
              AND (ah.FechaFinVigencia IS NULL OR ah.FechaFinVigencia >= @Dia)
            ORDER BY ah.FechaInicioVigencia DESC, ah.Id DESC;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
        cmd.Parameters.AddWithValue("@Dia", dia);
        cmd.Parameters.AddWithValue("@DiaSemana", diaSemana);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new HorarioDia
        {
            Id = reader.GetInt32(0),
            HorarioId = reader.GetInt32(1),
            DiaSemana = reader.GetByte(2),
            HoraEntrada = reader.IsDBNull(3) ? null : reader.GetTimeSpan(3),
            HoraSalida = reader.IsDBNull(4) ? null : reader.GetTimeSpan(4),
            HoraSalidaComida = reader.IsDBNull(5) ? null : reader.GetTimeSpan(5),
            HoraEntradaComida = reader.IsDBNull(6) ? null : reader.GetTimeSpan(6),
            DiaLaborable = reader.GetBoolean(7),
            ToleranciaRetardoMinutos = reader.GetInt32(8)
        };
    }

    private static async Task<List<(DateTime FechaHora, string TipoEvento)>> ObtenerEventosEfectivosDiaAsync(
        SqlConnection con,
        SqlTransaction tx,
        int empleadoId,
        DateTime dia)
    {
        var lista = new List<(DateTime, string)>();
        const string sql = @"
            SELECT
                ISNULL(corr.FechaHoraCorregida, e.FechaHora) AS FechaHoraEfectiva,
                ISNULL(corr.TipoEventoCorregido, e.TipoEvento) AS TipoEventoEfectivo
            FROM dbo.EventosAsistencia e
            OUTER APPLY (
                SELECT TOP (1) c.FechaHoraCorregida, c.TipoEventoCorregido
                FROM dbo.CorreccionesAsistencia c
                WHERE c.EventoAsistenciaId = e.Id
                ORDER BY c.Id DESC
            ) corr
            WHERE e.EmpleadoId = @EmpleadoId
              AND ISNULL(corr.FechaHoraCorregida, e.FechaHora) >= @Inicio
              AND ISNULL(corr.FechaHoraCorregida, e.FechaHora) < @Fin
            ORDER BY FechaHoraEfectiva, e.Id;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
        cmd.Parameters.AddWithValue("@Inicio", dia);
        cmd.Parameters.AddWithValue("@Fin", dia.AddDays(1));

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add((reader.GetDateTime(0), reader.GetString(1)));
        }

        return lista;
    }

    private static AsistenciaDiaria EvaluarAsistenciaDia(
        DateTime dia,
        HorarioDia? horario,
        List<(DateTime FechaHora, string TipoEvento)> eventos,
        MidpointRounding redondeoMinutos)
    {
        var resultado = new AsistenciaDiaria { Fecha = dia };
        var inconsistencias = new List<string>();

        if (eventos.Count == 0)
        {
            if (horario is not null && !horario.DiaLaborable)
            {
                resultado.EstadoAsistencia = "Descanso";
                return resultado;
            }

            resultado.EstadoAsistencia = "Falta";
            resultado.Observaciones = horario is null
                ? "Sin horario asignado y sin marcaciones."
                : "Sin marcaciones en día laborable.";
            return resultado;
        }

        var porTipo = eventos.GroupBy(e => e.TipoEvento).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var kv in porTipo.Where(x => x.Value.Count > 1))
            inconsistencias.Add($"Marcaciones duplicadas de {TipoEventoAsistencia.Etiqueta(kv.Key)}.");

        DateTime? dtEntrada = porTipo.TryGetValue(TipoEventoAsistencia.Entrada, out var entradas) ? entradas[0].FechaHora : null;
        DateTime? dtSalComida = porTipo.TryGetValue(TipoEventoAsistencia.SalidaComida, out var salCom) ? salCom[0].FechaHora : null;
        DateTime? dtEntComida = porTipo.TryGetValue(TipoEventoAsistencia.EntradaComida, out var entCom) ? entCom[0].FechaHora : null;
        DateTime? dtSalida = porTipo.TryGetValue(TipoEventoAsistencia.Salida, out var salidas) ? salidas[0].FechaHora : null;

        resultado.HoraEntrada = dtEntrada?.TimeOfDay;
        resultado.HoraSalidaComida = dtSalComida?.TimeOfDay;
        resultado.HoraEntradaComida = dtEntComida?.TimeOfDay;
        resultado.HoraSalida = dtSalida?.TimeOfDay;

        if (!dtEntrada.HasValue)
            inconsistencias.Add("Falta marcación de Entrada.");
        if (dtSalComida.HasValue && dtEntrada.HasValue && dtSalComida < dtEntrada)
            inconsistencias.Add("Salida a comer anterior a la Entrada.");
        if (dtEntComida.HasValue && !dtSalComida.HasValue)
            inconsistencias.Add("Entrada de comer sin Salida a comer previa.");
        if (dtEntComida.HasValue && dtSalComida.HasValue && dtEntComida < dtSalComida)
            inconsistencias.Add("Entrada de comer anterior a la Salida a comer.");
        if (dtSalida.HasValue && dtEntrada.HasValue && dtSalida < dtEntrada)
            inconsistencias.Add("Salida anterior a la Entrada.");
        if (dtSalida.HasValue && dtEntComida.HasValue && dtSalida < dtEntComida)
            inconsistencias.Add("Salida anterior a la Entrada de comer.");

        if (dtSalComida.HasValue && dtEntComida.HasValue && dtEntComida >= dtSalComida)
            resultado.MinutosComida = (int)Math.Round((dtEntComida.Value - dtSalComida.Value).TotalMinutes, 0, redondeoMinutos);

        if (dtEntrada.HasValue && dtSalida.HasValue && dtSalida >= dtEntrada)
        {
            int totalMin = (int)Math.Round((dtSalida.Value - dtEntrada.Value).TotalMinutes, 0, redondeoMinutos);
            resultado.MinutosTrabajados = Math.Max(0, totalMin - resultado.MinutosComida);
        }

        if (dtEntrada.HasValue && horario is { DiaLaborable: true, HoraEntrada: not null })
        {
            double diffMin = (dtEntrada.Value.TimeOfDay - horario.HoraEntrada.Value).TotalMinutes;
            if (diffMin > horario.ToleranciaRetardoMinutos)
                resultado.MinutosRetardo = (int)Math.Floor(diffMin);
        }

        if (inconsistencias.Count > 0)
        {
            resultado.EstadoAsistencia = "Inconsistente";
            resultado.Observaciones = string.Join(" ", inconsistencias);
            return resultado;
        }

        if (!dtSalida.HasValue || (dtSalComida.HasValue && !dtEntComida.HasValue))
        {
            resultado.EstadoAsistencia = "Incompleta";
            resultado.Observaciones = !dtSalida.HasValue ? "Falta marcación de Salida." : "Falta Entrada de comer.";
            return resultado;
        }

        if (horario is { DiaLaborable: true, HoraEntrada: not null, HoraSalida: not null })
        {
            int comidaProg = (horario.HoraSalidaComida.HasValue && horario.HoraEntradaComida.HasValue)
                ? (int)Math.Max(0, (horario.HoraEntradaComida.Value - horario.HoraSalidaComida.Value).TotalMinutes)
                : 0;
            int jornadaProg = Math.Max(0, (int)(horario.HoraSalida.Value - horario.HoraEntrada.Value).TotalMinutes - comidaProg);
            if (resultado.MinutosTrabajados > jornadaProg)
                resultado.MinutosExtra = resultado.MinutosTrabajados - jornadaProg;
        }

        resultado.EstadoAsistencia = resultado.MinutosRetardo > 0 ? "Retardo" : "Asistencia";
        return resultado;
    }

    private static DateTime CombinarFechaHora(DateTime fecha, string horaTexto)
    {
        if (!TimeSpan.TryParseExact(horaTexto.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var hora))
            throw new InvalidOperationException("El formato de hora debe ser HH:mm.");

        return fecha.Date.Add(hora);
    }
}
