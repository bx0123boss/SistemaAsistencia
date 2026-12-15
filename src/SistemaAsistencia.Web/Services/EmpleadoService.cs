using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Servicio de administración de empleados, sueldos históricos y tarifa de horas extras.
/// </summary>
public class EmpleadoService
{
    private readonly Conexion _conexion;
    private readonly AuditoriaService _auditoria;

    public EmpleadoService(Conexion conexion, AuditoriaService auditoria)
    {
        _conexion = conexion;
        _auditoria = auditoria;
    }

    public async Task<List<EmpleadoListadoDto>> ObtenerTodosAsync(string? filtro = null, bool? soloActivos = true)
    {
        var lista = new List<EmpleadoListadoDto>();
        const string sql = @"
            SELECT
                e.Id,
                e.NumeroEmpleado,
                LTRIM(RTRIM(CONCAT(e.Nombre, N' ', e.ApellidoPaterno, N' ', ISNULL(e.ApellidoMaterno, N'')))) AS NombreCompleto,
                e.Telefono,
                e.Correo,
                e.FechaIngreso,
                e.FechaBaja,
                e.Activo,
                s.TipoSueldoNombre,
                s.Importe,
                c.PrecioHoraExtra,
                h.HorarioNombre
            FROM dbo.Empleados e
            OUTER APPLY (
                SELECT TOP (1) ts.Nombre AS TipoSueldoNombre, hs.Importe
                FROM dbo.HistorialSueldos hs
                INNER JOIN dbo.TiposSueldo ts ON ts.Id = hs.TipoSueldoId
                WHERE hs.EmpleadoId = e.Id
                  AND hs.FechaInicioVigencia <= CAST(GETDATE() AS DATE)
                  AND (hs.FechaFinVigencia IS NULL OR hs.FechaFinVigencia >= CAST(GETDATE() AS DATE))
                ORDER BY hs.FechaInicioVigencia DESC, hs.Id DESC
            ) s
            OUTER APPLY (
                SELECT TOP (1) ce.PrecioHoraExtra
                FROM dbo.ConfiguracionEmpleados ce
                WHERE ce.EmpleadoId = e.Id
                  AND ce.FechaInicioVigencia <= CAST(GETDATE() AS DATE)
                  AND (ce.FechaFinVigencia IS NULL OR ce.FechaFinVigencia >= CAST(GETDATE() AS DATE))
                ORDER BY ce.FechaInicioVigencia DESC, ce.Id DESC
            ) c
            OUTER APPLY (
                SELECT TOP (1) ho.Nombre AS HorarioNombre
                FROM dbo.AsignacionesHorario ah
                INNER JOIN dbo.Horarios ho ON ho.Id = ah.HorarioId
                WHERE ah.EmpleadoId = e.Id
                  AND ah.FechaInicioVigencia <= CAST(GETDATE() AS DATE)
                  AND (ah.FechaFinVigencia IS NULL OR ah.FechaFinVigencia >= CAST(GETDATE() AS DATE))
                ORDER BY ah.FechaInicioVigencia DESC, ah.Id DESC
            ) h
            WHERE (@SoloActivos IS NULL OR e.Activo = @SoloActivos)
              AND (
                  @Filtro IS NULL
                  OR e.NumeroEmpleado LIKE N'%' + @Filtro + N'%'
                  OR e.Nombre LIKE N'%' + @Filtro + N'%'
                  OR e.ApellidoPaterno LIKE N'%' + @Filtro + N'%'
                  OR ISNULL(e.ApellidoMaterno, N'') LIKE N'%' + @Filtro + N'%'
              )
            ORDER BY e.NumeroEmpleado;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@SoloActivos", (object?)soloActivos ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Filtro", string.IsNullOrWhiteSpace(filtro) ? DBNull.Value : filtro.Trim());

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new EmpleadoListadoDto
            {
                Id = reader.GetInt32(0),
                NumeroEmpleado = reader.GetString(1),
                NombreCompleto = reader.GetString(2),
                Telefono = reader.IsDBNull(3) ? null : reader.GetString(3),
                Correo = reader.IsDBNull(4) ? null : reader.GetString(4),
                FechaIngreso = reader.GetDateTime(5),
                FechaBaja = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                Activo = reader.GetBoolean(7),
                TipoSueldoActual = reader.IsDBNull(8) ? null : reader.GetString(8),
                SueldoActual = reader.IsDBNull(9) ? null : reader.GetDecimal(9),
                TarifaHoraExtraActual = reader.IsDBNull(10) ? null : reader.GetDecimal(10),
                HorarioActual = reader.IsDBNull(11) ? null : reader.GetString(11)
            });
        }

        return lista;
    }

    public async Task<Empleado?> ObtenerPorIdAsync(int id)
    {
        const string sql = @"
            SELECT Id, NumeroEmpleado, Nombre, ApellidoPaterno, ApellidoMaterno,
                   Telefono, Correo, FechaIngreso, FechaBaja, Activo, FechaRegistro, FechaModificacion, CodigoQrToken
            FROM dbo.Empleados
            WHERE Id = @Id;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new Empleado
        {
            Id = reader.GetInt32(0),
            NumeroEmpleado = reader.GetString(1),
            Nombre = reader.GetString(2),
            ApellidoPaterno = reader.GetString(3),
            ApellidoMaterno = reader.IsDBNull(4) ? null : reader.GetString(4),
            Telefono = reader.IsDBNull(5) ? null : reader.GetString(5),
            Correo = reader.IsDBNull(6) ? null : reader.GetString(6),
            FechaIngreso = reader.GetDateTime(7),
            FechaBaja = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
            Activo = reader.GetBoolean(9),
            FechaRegistro = reader.GetDateTime(10),
            FechaModificacion = reader.IsDBNull(11) ? null : reader.GetDateTime(11),
            CodigoQrToken = reader.GetGuid(12)
        };
    }

    public async Task<int> GuardarAsync(EmpleadoGuardarDto dto, int? operadorUsuarioId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            string numero = dto.NumeroEmpleado.Trim();
            const string sqlDup = @"
                SELECT COUNT(1)
                FROM dbo.Empleados
                WHERE NumeroEmpleado = @NumeroEmpleado AND Id <> @Id;";

            await using (var cmdDup = new SqlCommand(sqlDup, con, tx))
            {
                cmdDup.Parameters.AddWithValue("@NumeroEmpleado", numero);
                cmdDup.Parameters.AddWithValue("@Id", dto.Id);
                if (Convert.ToInt32(await cmdDup.ExecuteScalarAsync()) > 0)
                    throw new InvalidOperationException($"Ya existe un empleado con el número '{numero}'.");
            }

            if (dto.Id == 0)
            {
                Guid codigoQrToken = Guid.NewGuid();
                const string sqlInsert = @"
                    INSERT INTO dbo.Empleados
                        (NumeroEmpleado, Nombre, ApellidoPaterno, ApellidoMaterno, Telefono, Correo, FechaIngreso, FechaBaja, Activo, CodigoQrToken)
                    OUTPUT INSERTED.Id
                    VALUES
                        (@NumeroEmpleado, @Nombre, @ApellidoPaterno, @ApellidoMaterno, @Telefono, @Correo, @FechaIngreso, @FechaBaja, @Activo, @CodigoQrToken);";

                int nuevoId;
                await using (var cmd = new SqlCommand(sqlInsert, con, tx))
                {
                    AgregarParametrosEmpleado(cmd, dto, numero, codigoQrToken);
                    nuevoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                await _auditoria.RegistrarAsync(
                    con, tx, operadorUsuarioId, "Empleados", nuevoId.ToString(), "CREAR",
                    null, new { numero, dto.Nombre, dto.ApellidoPaterno, dto.FechaIngreso, dto.Activo, CredencialQrGenerada = true });

                await tx.CommitAsync();
                return nuevoId;
            }
            else
            {
                const string sqlUpdate = @"
                    UPDATE dbo.Empleados
                    SET NumeroEmpleado = @NumeroEmpleado,
                        Nombre = @Nombre,
                        ApellidoPaterno = @ApellidoPaterno,
                        ApellidoMaterno = @ApellidoMaterno,
                        Telefono = @Telefono,
                        Correo = @Correo,
                        FechaIngreso = @FechaIngreso,
                        FechaBaja = @FechaBaja,
                        Activo = @Activo,
                        FechaModificacion = SYSUTCDATETIME()
                    WHERE Id = @Id;";

                await using (var cmd = new SqlCommand(sqlUpdate, con, tx))
                {
                    cmd.Parameters.AddWithValue("@Id", dto.Id);
                    AgregarParametrosEmpleado(cmd, dto, numero);
                    int filas = await cmd.ExecuteNonQueryAsync();
                    if (filas == 0)
                        throw new InvalidOperationException("El empleado no existe.");
                }

                await _auditoria.RegistrarAsync(
                    con, tx, operadorUsuarioId, "Empleados", dto.Id.ToString(), "ACTUALIZAR",
                    null, new { numero, dto.Nombre, dto.ApellidoPaterno, dto.FechaIngreso, dto.FechaBaja, dto.Activo });

                await tx.CommitAsync();
                return dto.Id;
            }
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<Guid> RegenerarCodigoQrAsync(int empleadoId, int? operadorUsuarioId)
    {
        Guid nuevoToken = Guid.NewGuid();

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sql = @"
                UPDATE dbo.Empleados
                SET CodigoQrToken = @CodigoQrToken,
                    FechaModificacion = SYSUTCDATETIME()
                WHERE Id = @Id;";

            await using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@Id", empleadoId);
                cmd.Parameters.AddWithValue("@CodigoQrToken", nuevoToken);
                int filas = await cmd.ExecuteNonQueryAsync();
                if (filas == 0)
                    throw new InvalidOperationException("El empleado no existe.");
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "Empleados", empleadoId.ToString(), "REGENERAR_QR",
                null, new { EmpleadoId = empleadoId, CredencialQrRegenerada = true });

            await tx.CommitAsync();
            return nuevoToken;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<List<TipoSueldo>> ObtenerTiposSueldoAsync()
    {
        var tipos = new List<TipoSueldo>();
        const string sql = "SELECT Id, Nombre, Descripcion, Activo FROM dbo.TiposSueldo WHERE Activo = 1 ORDER BY Id;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tipos.Add(new TipoSueldo
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Descripcion = reader.IsDBNull(2) ? null : reader.GetString(2),
                Activo = reader.GetBoolean(3)
            });
        }

        return tipos;
    }

    public async Task<List<HistorialSueldoDto>> ObtenerHistorialSueldosAsync(int empleadoId)
    {
        var lista = new List<HistorialSueldoDto>();
        const string sql = @"
            SELECT hs.Id, hs.EmpleadoId, hs.TipoSueldoId, ts.Nombre, hs.Importe,
                   hs.FechaInicioVigencia, hs.FechaFinVigencia, hs.FechaRegistro, hs.Observaciones
            FROM dbo.HistorialSueldos hs
            INNER JOIN dbo.TiposSueldo ts ON ts.Id = hs.TipoSueldoId
            WHERE hs.EmpleadoId = @EmpleadoId
            ORDER BY hs.FechaInicioVigencia DESC, hs.Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new HistorialSueldoDto
            {
                Id = reader.GetInt32(0),
                EmpleadoId = reader.GetInt32(1),
                TipoSueldoId = reader.GetInt32(2),
                TipoSueldoNombre = reader.GetString(3),
                Importe = reader.GetDecimal(4),
                FechaInicioVigencia = reader.GetDateTime(5),
                FechaFinVigencia = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                FechaRegistro = reader.GetDateTime(7),
                Observaciones = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }

        return lista;
    }

    public async Task<int> RegistrarSueldoAsync(HistorialSueldoCrearDto dto, int? operadorUsuarioId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            await VigenciaHelper.PrepararVigenciaAsync(
                con, tx, "HistorialSueldos", dto.EmpleadoId, dto.FechaInicioVigencia, dto.FechaFinVigencia);

            const string sqlInsert = @"
                INSERT INTO dbo.HistorialSueldos
                    (EmpleadoId, TipoSueldoId, Importe, FechaInicioVigencia, FechaFinVigencia, UsuarioRegistroId, Observaciones)
                OUTPUT INSERTED.Id
                VALUES
                    (@EmpleadoId, @TipoSueldoId, @Importe, @FechaInicioVigencia, @FechaFinVigencia, @UsuarioRegistroId, @Observaciones);";

            int nuevoId;
            await using (var cmd = new SqlCommand(sqlInsert, con, tx))
            {
                cmd.Parameters.AddWithValue("@EmpleadoId", dto.EmpleadoId);
                cmd.Parameters.AddWithValue("@TipoSueldoId", dto.TipoSueldoId);
                cmd.Parameters.AddWithValue("@Importe", dto.Importe);
                cmd.Parameters.AddWithValue("@FechaInicioVigencia", dto.FechaInicioVigencia.Date);
                cmd.Parameters.AddWithValue("@FechaFinVigencia", (object?)dto.FechaFinVigencia?.Date ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UsuarioRegistroId", (object?)operadorUsuarioId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Observaciones",
                    string.IsNullOrWhiteSpace(dto.Observaciones) ? DBNull.Value : dto.Observaciones.Trim());
                nuevoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "HistorialSueldos", nuevoId.ToString(), "CREAR",
                null, new { dto.EmpleadoId, dto.TipoSueldoId, dto.Importe, dto.FechaInicioVigencia, dto.FechaFinVigencia });

            await tx.CommitAsync();
            return nuevoId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<List<ConfiguracionEmpleadoDto>> ObtenerConfiguracionesAsync(int empleadoId)
    {
        var lista = new List<ConfiguracionEmpleadoDto>();
        const string sql = @"
            SELECT Id, EmpleadoId, PrecioHoraExtra, FechaInicioVigencia, FechaFinVigencia, FechaRegistro, Observaciones
            FROM dbo.ConfiguracionEmpleados
            WHERE EmpleadoId = @EmpleadoId
            ORDER BY FechaInicioVigencia DESC, Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new ConfiguracionEmpleadoDto
            {
                Id = reader.GetInt32(0),
                EmpleadoId = reader.GetInt32(1),
                PrecioHoraExtra = reader.GetDecimal(2),
                FechaInicioVigencia = reader.GetDateTime(3),
                FechaFinVigencia = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                FechaRegistro = reader.GetDateTime(5),
                Observaciones = reader.IsDBNull(6) ? null : reader.GetString(6)
            });
        }

        return lista;
    }

    public async Task<int> RegistrarTarifaHoraExtraAsync(ConfiguracionEmpleadoCrearDto dto, int? operadorUsuarioId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            await VigenciaHelper.PrepararVigenciaAsync(
                con, tx, "ConfiguracionEmpleados", dto.EmpleadoId, dto.FechaInicioVigencia, dto.FechaFinVigencia);

            const string sqlInsert = @"
                INSERT INTO dbo.ConfiguracionEmpleados
                    (EmpleadoId, PrecioHoraExtra, FechaInicioVigencia, FechaFinVigencia, UsuarioRegistroId, Observaciones)
                OUTPUT INSERTED.Id
                VALUES
                    (@EmpleadoId, @PrecioHoraExtra, @FechaInicioVigencia, @FechaFinVigencia, @UsuarioRegistroId, @Observaciones);";

            int nuevoId;
            await using (var cmd = new SqlCommand(sqlInsert, con, tx))
            {
                cmd.Parameters.AddWithValue("@EmpleadoId", dto.EmpleadoId);
                cmd.Parameters.AddWithValue("@PrecioHoraExtra", dto.PrecioHoraExtra);
                cmd.Parameters.AddWithValue("@FechaInicioVigencia", dto.FechaInicioVigencia.Date);
                cmd.Parameters.AddWithValue("@FechaFinVigencia", (object?)dto.FechaFinVigencia?.Date ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UsuarioRegistroId", (object?)operadorUsuarioId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Observaciones",
                    string.IsNullOrWhiteSpace(dto.Observaciones) ? DBNull.Value : dto.Observaciones.Trim());
                nuevoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "ConfiguracionEmpleados", nuevoId.ToString(), "CREAR",
                null, new { dto.EmpleadoId, dto.PrecioHoraExtra, dto.FechaInicioVigencia, dto.FechaFinVigencia });

            await tx.CommitAsync();
            return nuevoId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static void AgregarParametrosEmpleado(SqlCommand cmd, EmpleadoGuardarDto dto, string numero, Guid? codigoQrToken = null)
    {
        cmd.Parameters.AddWithValue("@NumeroEmpleado", numero);
        cmd.Parameters.AddWithValue("@Nombre", dto.Nombre.Trim());
        cmd.Parameters.AddWithValue("@ApellidoPaterno", dto.ApellidoPaterno.Trim());
        cmd.Parameters.AddWithValue("@ApellidoMaterno",
            string.IsNullOrWhiteSpace(dto.ApellidoMaterno) ? DBNull.Value : dto.ApellidoMaterno.Trim());
        cmd.Parameters.AddWithValue("@Telefono",
            string.IsNullOrWhiteSpace(dto.Telefono) ? DBNull.Value : dto.Telefono.Trim());
        cmd.Parameters.AddWithValue("@Correo",
            string.IsNullOrWhiteSpace(dto.Correo) ? DBNull.Value : dto.Correo.Trim());
        cmd.Parameters.AddWithValue("@FechaIngreso", dto.FechaIngreso.Date);
        cmd.Parameters.AddWithValue("@FechaBaja", (object?)dto.FechaBaja?.Date ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Activo", dto.Activo);

        if (codigoQrToken.HasValue)
            cmd.Parameters.AddWithValue("@CodigoQrToken", codigoQrToken.Value);
    }
}
