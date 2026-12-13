using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Servicio de horas extras: cálculo automático desde asistencia y captura/ajuste manual.
/// </summary>
public class HorasExtrasService
{
    private readonly Conexion _conexion;
    private readonly AuditoriaService _auditoria;

    public HorasExtrasService(Conexion conexion, AuditoriaService auditoria)
    {
        _conexion = conexion;
        _auditoria = auditoria;
    }

    public async Task<List<ReglaHorasExtras>> ObtenerReglasActivasAsync()
    {
        var lista = new List<ReglaHorasExtras>();
        const string sql = @"
            SELECT Id, Nombre, Descripcion, FactorPago, LimiteHoras, FechaInicioVigencia, FechaFinVigencia, Activo
            FROM dbo.ReglasHorasExtras
            WHERE Activo = 1
            ORDER BY FechaInicioVigencia DESC, Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new ReglaHorasExtras
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Descripcion = reader.IsDBNull(2) ? null : reader.GetString(2),
                FactorPago = reader.GetDecimal(3),
                LimiteHoras = reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                FechaInicioVigencia = reader.GetDateTime(5),
                FechaFinVigencia = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                Activo = reader.GetBoolean(7)
            });
        }

        return lista;
    }

    public async Task<List<ReglaHorasExtras>> ObtenerTodasReglasAsync()
    {
        var lista = new List<ReglaHorasExtras>();
        const string sql = @"
            SELECT Id, Nombre, Descripcion, FactorPago, LimiteHoras, FechaInicioVigencia, FechaFinVigencia, Activo
            FROM dbo.ReglasHorasExtras
            ORDER BY FechaInicioVigencia DESC, Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new ReglaHorasExtras
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Descripcion = reader.IsDBNull(2) ? null : reader.GetString(2),
                FactorPago = reader.GetDecimal(3),
                LimiteHoras = reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                FechaInicioVigencia = reader.GetDateTime(5),
                FechaFinVigencia = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                Activo = reader.GetBoolean(7)
            });
        }

        return lista;
    }

    /// <summary>
    /// Crea o actualiza una regla de horas extras.
    /// </summary>
    public async Task<int> GuardarReglaAsync(ReglaHorasExtrasGuardarDto dto, int? operadorId)
    {
        await using var con = await _conexion.AbrirConexionAsync();

        int id = dto.Id;
        if (id == 0)
        {
            const string sqlIns = @"
                INSERT INTO dbo.ReglasHorasExtras
                    (Nombre, Descripcion, FactorPago, LimiteHoras, FechaInicioVigencia, FechaFinVigencia, Activo)
                OUTPUT INSERTED.Id
                VALUES
                    (@Nombre, @Descripcion, @Factor, @Limite, @Inicio, @Fin, @Activo);";

            await using var cmd = new SqlCommand(sqlIns, con);
            cmd.Parameters.AddWithValue("@Nombre", dto.Nombre.Trim());
            cmd.Parameters.AddWithValue("@Descripcion", (object?)dto.Descripcion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Factor", dto.FactorPago);
            cmd.Parameters.AddWithValue("@Limite", (object?)dto.LimiteHoras ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Inicio", dto.FechaInicioVigencia.Date);
            cmd.Parameters.AddWithValue("@Fin", (object?)dto.FechaFinVigencia ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Activo", dto.Activo);
            id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }
        else
        {
            const string sqlUpd = @"
                UPDATE dbo.ReglasHorasExtras
                SET Nombre = @Nombre,
                    Descripcion = @Descripcion,
                    FactorPago = @Factor,
                    LimiteHoras = @Limite,
                    FechaInicioVigencia = @Inicio,
                    FechaFinVigencia = @Fin,
                    Activo = @Activo
                WHERE Id = @Id;";

            await using var cmd = new SqlCommand(sqlUpd, con);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.Parameters.AddWithValue("@Nombre", dto.Nombre.Trim());
            cmd.Parameters.AddWithValue("@Descripcion", (object?)dto.Descripcion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Factor", dto.FactorPago);
            cmd.Parameters.AddWithValue("@Limite", (object?)dto.LimiteHoras ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Inicio", dto.FechaInicioVigencia.Date);
            cmd.Parameters.AddWithValue("@Fin", (object?)dto.FechaFinVigencia ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Activo", dto.Activo);
            await cmd.ExecuteNonQueryAsync();
        }

        await _auditoria.RegistrarAsync(
            operadorId, "ReglasHorasExtras", id.ToString(), dto.Id == 0 ? "CREAR" : "EDITAR",
            null, new { dto.Nombre, dto.FactorPago, dto.LimiteHoras, dto.FechaInicioVigencia, dto.Activo });

        return id;
    }

    public async Task<List<HoraExtraListadoDto>> ObtenerPorRangoAsync(DateTime inicio, DateTime fin, int? empleadoId = null)
    {
        var lista = new List<HoraExtraListadoDto>();
        const string sql = @"
            SELECT
                he.Id,
                he.EmpleadoId,
                emp.NumeroEmpleado,
                LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))) AS NombreEmpleado,
                he.Fecha,
                he.Minutos,
                he.Origen,
                he.ReglaHorasExtrasId,
                r.Nombre AS ReglaNombre,
                ISNULL(cfg.PrecioHoraExtra, 0) AS TarifaVigente,
                he.ImporteCalculado,
                he.Observaciones
            FROM dbo.HorasExtras he
            INNER JOIN dbo.Empleados emp ON emp.Id = he.EmpleadoId
            LEFT JOIN dbo.ReglasHorasExtras r ON r.Id = he.ReglaHorasExtrasId
            OUTER APPLY (
                SELECT TOP (1) ce.PrecioHoraExtra
                FROM dbo.ConfiguracionEmpleados ce
                WHERE ce.EmpleadoId = he.EmpleadoId
                  AND ce.FechaInicioVigencia <= he.Fecha
                  AND (ce.FechaFinVigencia IS NULL OR ce.FechaFinVigencia >= he.Fecha)
                ORDER BY ce.FechaInicioVigencia DESC, ce.Id DESC
            ) cfg
            WHERE he.Fecha BETWEEN @Inicio AND @Fin
              AND (@EmpleadoId IS NULL OR he.EmpleadoId = @EmpleadoId)
            ORDER BY he.Fecha DESC, emp.NumeroEmpleado;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Inicio", inicio.Date);
        cmd.Parameters.AddWithValue("@Fin", fin.Date);
        cmd.Parameters.AddWithValue("@EmpleadoId", (object?)empleadoId ?? DBNull.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new HoraExtraListadoDto
            {
                Id = reader.GetInt64(0),
                EmpleadoId = reader.GetInt32(1),
                NumeroEmpleado = reader.GetString(2),
                NombreEmpleado = reader.GetString(3),
                Fecha = reader.GetDateTime(4),
                Minutos = reader.GetInt32(5),
                Origen = reader.GetString(6),
                ReglaHorasExtrasId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                ReglaNombre = reader.IsDBNull(8) ? null : reader.GetString(8),
                TarifaVigente = reader.GetDecimal(9),
                ImporteCalculado = reader.GetDecimal(10),
                Observaciones = reader.IsDBNull(11) ? null : reader.GetString(11)
            });
        }

        return lista;
    }

    /// <summary>
    /// Sincroniza las horas extras automáticas con AsistenciaDiaria:
    /// - Crea o actualiza registros Origen = 'Automatico' cuando MinutosExtra > 0.
    /// - Elimina el registro automático cuando MinutosExtra vuelve a 0.
    /// - Nunca modifica registros manuales.
    /// Devuelve la cantidad de registros creados o actualizados.
    /// </summary>
    public async Task<int> CalcularDesdeAsistenciaAsync(DateTime inicio, DateTime fin, int? operadorId)
    {
        if (fin.Date < inicio.Date)
            throw new InvalidOperationException("La fecha fin no puede ser menor a la fecha inicio.");

        var pendientes = new List<(int EmpleadoId, DateTime Fecha, int MinutosExtra, long? AutoId, long? ManualId)>();
        await using var con = await _conexion.AbrirConexionAsync();

        const string sqlPendientes = @"
            SELECT
                a.EmpleadoId,
                a.Fecha,
                a.MinutosExtra,
                (SELECT TOP (1) he.Id FROM dbo.HorasExtras he
                 WHERE he.EmpleadoId = a.EmpleadoId AND he.Fecha = a.Fecha AND he.Origen = N'Automatico'
                 ORDER BY he.Id DESC) AS AutoId,
                (SELECT TOP (1) he.Id FROM dbo.HorasExtras he
                 WHERE he.EmpleadoId = a.EmpleadoId AND he.Fecha = a.Fecha AND he.Origen = N'Manual'
                 ORDER BY he.Id DESC) AS ManualId
            FROM dbo.AsistenciaDiaria a
            WHERE a.Fecha BETWEEN @Inicio AND @Fin
              AND (
                    a.MinutosExtra > 0
                    OR EXISTS (
                        SELECT 1 FROM dbo.HorasExtras he
                        WHERE he.EmpleadoId = a.EmpleadoId AND he.Fecha = a.Fecha AND he.Origen = N'Automatico'
                    )
              );";

        await using (var cmd = new SqlCommand(sqlPendientes, con))
        {
            cmd.Parameters.AddWithValue("@Inicio", inicio.Date);
            cmd.Parameters.AddWithValue("@Fin", fin.Date);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                pendientes.Add((
                    reader.GetInt32(0),
                    reader.GetDateTime(1),
                    reader.GetInt32(2),
                    reader.IsDBNull(3) ? null : reader.GetInt64(3),
                    reader.IsDBNull(4) ? null : reader.GetInt64(4)));
            }
        }

        if (pendientes.Count == 0)
            return 0;

        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();
        try
        {
            int generados = 0;
            int eliminados = 0;

            foreach (var item in pendientes)
            {
                // Un registro manual siempre tiene prioridad; no se toca.
                if (item.ManualId is not null)
                    continue;

                // Ya no hay horas extras y existe un registro automático: se elimina.
                if (item.MinutosExtra <= 0 && item.AutoId is not null)
                {
                    const string sqlDel = "DELETE FROM dbo.HorasExtras WHERE Id = @Id;";
                    await using var cmdDel = new SqlCommand(sqlDel, con, tx);
                    cmdDel.Parameters.AddWithValue("@Id", item.AutoId.Value);
                    await cmdDel.ExecuteNonQueryAsync();
                    eliminados++;
                    continue;
                }

                if (item.MinutosExtra <= 0)
                    continue;

                var (reglaId, factor) = await ObtenerReglaVigenteAsync(con, tx, item.Fecha, null);
                decimal tarifa = await ObtenerTarifaHoraExtraVigenteAsync(con, tx, item.EmpleadoId, item.Fecha);
                decimal importe = Math.Round((item.MinutosExtra / 60m) * tarifa * factor, 2, MidpointRounding.AwayFromZero);
                string observacion = tarifa <= 0
                    ? "Calculado automáticamente desde AsistenciaDiaria. Tarifa de hora extra no configurada."
                    : "Calculado automáticamente desde AsistenciaDiaria.";

                if (item.AutoId is not null)
                {
                    const string sqlUpd = @"
                        UPDATE dbo.HorasExtras
                        SET Minutos = @Minutos,
                            ReglaHorasExtrasId = @ReglaId,
                            ImporteCalculado = @Importe,
                            Observaciones = @Obs,
                            UsuarioRegistroId = @UsuarioId,
                            Origen = N'Automatico'
                        WHERE Id = @Id;";

                    await using var cmdUpd = new SqlCommand(sqlUpd, con, tx);
                    cmdUpd.Parameters.AddWithValue("@Id", item.AutoId.Value);
                    cmdUpd.Parameters.AddWithValue("@Minutos", item.MinutosExtra);
                    cmdUpd.Parameters.AddWithValue("@ReglaId", (object?)reglaId ?? DBNull.Value);
                    cmdUpd.Parameters.AddWithValue("@Importe", importe);
                    cmdUpd.Parameters.AddWithValue("@Obs", observacion);
                    cmdUpd.Parameters.AddWithValue("@UsuarioId", (object?)operadorId ?? DBNull.Value);
                    await cmdUpd.ExecuteNonQueryAsync();
                }
                else
                {
                    const string sqlIns = @"
                        INSERT INTO dbo.HorasExtras
                            (EmpleadoId, Fecha, Minutos, Origen, ReglaHorasExtrasId, ImporteCalculado, Observaciones, UsuarioRegistroId)
                        VALUES
                            (@EmpleadoId, @Fecha, @Minutos, N'Automatico', @ReglaId, @Importe, @Obs, @UsuarioId);";

                    await using var cmdIns = new SqlCommand(sqlIns, con, tx);
                    cmdIns.Parameters.AddWithValue("@EmpleadoId", item.EmpleadoId);
                    cmdIns.Parameters.AddWithValue("@Fecha", item.Fecha);
                    cmdIns.Parameters.AddWithValue("@Minutos", item.MinutosExtra);
                    cmdIns.Parameters.AddWithValue("@ReglaId", (object?)reglaId ?? DBNull.Value);
                    cmdIns.Parameters.AddWithValue("@Importe", importe);
                    cmdIns.Parameters.AddWithValue("@Obs", observacion);
                    cmdIns.Parameters.AddWithValue("@UsuarioId", (object?)operadorId ?? DBNull.Value);
                    await cmdIns.ExecuteNonQueryAsync();
                }

                generados++;
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "HorasExtras", $"{inicio:yyyy-MM-dd}_{fin:yyyy-MM-dd}", "CALCULO_AUTOMATICO",
                null, new { Inicio = inicio.Date, Fin = fin.Date, Generados = generados, Eliminados = eliminados });

            await tx.CommitAsync();
            return generados;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// Crea o actualiza un registro manual de horas extras. Si ya existe un
    /// registro (manual o automático) para el mismo empleado y fecha, lo
    /// convierte en manual y lo actualiza para evitar duplicados.
    /// </summary>
    public async Task<long> GuardarManualAsync(HoraExtraGuardarDto dto, int? operadorId)
    {
        if (dto.Minutos < 0 || dto.Minutos > 1440)
            throw new InvalidOperationException("Los minutos deben estar entre 0 y 1440.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            long id = dto.Id;

            if (id == 0)
            {
                const string sqlExist = @"
                    SELECT TOP (1) Id
                    FROM dbo.HorasExtras
                    WHERE EmpleadoId = @EmpleadoId AND Fecha = @Fecha
                    ORDER BY CASE WHEN Origen = N'Manual' THEN 0 ELSE 1 END, Id DESC;";

                await using var cmdExist = new SqlCommand(sqlExist, con, tx);
                cmdExist.Parameters.AddWithValue("@EmpleadoId", dto.EmpleadoId);
                cmdExist.Parameters.AddWithValue("@Fecha", dto.Fecha.Date);
                object? existente = await cmdExist.ExecuteScalarAsync();
                if (existente is not null)
                    id = Convert.ToInt64(existente);
            }

            var (reglaId, factor) = await ObtenerReglaVigenteAsync(con, tx, dto.Fecha.Date, dto.ReglaHorasExtrasId);
            decimal tarifa = await ObtenerTarifaHoraExtraVigenteAsync(con, tx, dto.EmpleadoId, dto.Fecha.Date);
            decimal importe = dto.ImporteManual.HasValue
                ? Math.Round(dto.ImporteManual.Value, 2, MidpointRounding.AwayFromZero)
                : Math.Round((dto.Minutos / 60m) * tarifa * factor, 2, MidpointRounding.AwayFromZero);

            string observacion = string.IsNullOrWhiteSpace(dto.Observaciones) ? "Registro manual." : dto.Observaciones.Trim();

            if (id == 0)
            {
                const string sqlIns = @"
                    INSERT INTO dbo.HorasExtras
                        (EmpleadoId, Fecha, Minutos, Origen, ReglaHorasExtrasId, ImporteCalculado, Observaciones, UsuarioRegistroId)
                    OUTPUT INSERTED.Id
                    VALUES
                        (@EmpleadoId, @Fecha, @Minutos, N'Manual', @ReglaId, @Importe, @Obs, @UsuarioId);";

                await using var cmd = new SqlCommand(sqlIns, con, tx);
                cmd.Parameters.AddWithValue("@EmpleadoId", dto.EmpleadoId);
                cmd.Parameters.AddWithValue("@Fecha", dto.Fecha.Date);
                cmd.Parameters.AddWithValue("@Minutos", dto.Minutos);
                cmd.Parameters.AddWithValue("@ReglaId", (object?)reglaId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Importe", importe);
                cmd.Parameters.AddWithValue("@Obs", observacion);
                cmd.Parameters.AddWithValue("@UsuarioId", (object?)operadorId ?? DBNull.Value);
                id = Convert.ToInt64(await cmd.ExecuteScalarAsync());
            }
            else
            {
                const string sqlUpd = @"
                    UPDATE dbo.HorasExtras
                    SET Minutos = @Minutos,
                        Origen = N'Manual',
                        ReglaHorasExtrasId = @ReglaId,
                        ImporteCalculado = @Importe,
                        Observaciones = @Obs,
                        UsuarioRegistroId = @UsuarioId
                    WHERE Id = @Id;";

                await using var cmd = new SqlCommand(sqlUpd, con, tx);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@Minutos", dto.Minutos);
                cmd.Parameters.AddWithValue("@ReglaId", (object?)reglaId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Importe", importe);
                cmd.Parameters.AddWithValue("@Obs", observacion);
                cmd.Parameters.AddWithValue("@UsuarioId", (object?)operadorId ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "HorasExtras", id.ToString(), dto.Id == 0 ? "CREAR_MANUAL" : "EDITAR_MANUAL",
                null, new { dto.EmpleadoId, dto.Fecha, dto.Minutos, Importe = importe, dto.Observaciones });

            await tx.CommitAsync();
            return id;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static async Task<(int? ReglaId, decimal FactorPago)> ObtenerReglaVigenteAsync(
        SqlConnection con,
        SqlTransaction tx,
        DateTime fecha,
        int? reglaPreferidaId)
    {
        const string sql = @"
            SELECT TOP (1) Id, FactorPago
            FROM dbo.ReglasHorasExtras
            WHERE Activo = 1
              AND (@PreferidaId IS NULL OR Id = @PreferidaId)
              AND FechaInicioVigencia <= @Fecha
              AND (FechaFinVigencia IS NULL OR FechaFinVigencia >= @Fecha)
            ORDER BY FechaInicioVigencia DESC, Id DESC;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@PreferidaId", (object?)reglaPreferidaId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
            return (reader.GetInt32(0), reader.GetDecimal(1));

        return (null, 1.00m);
    }

    private static async Task<decimal> ObtenerTarifaHoraExtraVigenteAsync(
        SqlConnection con,
        SqlTransaction tx,
        int empleadoId,
        DateTime fecha)
    {
        const string sql = @"
            SELECT TOP (1) PrecioHoraExtra
            FROM dbo.ConfiguracionEmpleados
            WHERE EmpleadoId = @EmpleadoId
              AND FechaInicioVigencia <= @Fecha
              AND (FechaFinVigencia IS NULL OR FechaFinVigencia >= @Fecha)
            ORDER BY FechaInicioVigencia DESC, Id DESC;";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
        cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
        var val = await cmd.ExecuteScalarAsync();
        return val is null or DBNull ? 0m : Convert.ToDecimal(val);
    }
}
