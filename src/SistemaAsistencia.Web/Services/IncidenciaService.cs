using System.Globalization;
using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Servicio para administrar incidencias, permisos y días no laborados.
/// </summary>
public class IncidenciaService
{
    private readonly Conexion _conexion;
    private readonly AuditoriaService _auditoria;

    public IncidenciaService(Conexion conexion, AuditoriaService auditoria)
    {
        _conexion = conexion;
        _auditoria = auditoria;
    }

    public async Task<List<TipoIncidencia>> ObtenerTiposIncidenciaAsync()
    {
        var lista = new List<TipoIncidencia>();
        const string sql = "SELECT Id, Nombre, Descripcion, AfectaAsistencia, AfectaSueldo, Activo FROM dbo.TiposIncidencia WHERE Activo = 1 ORDER BY Nombre;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new TipoIncidencia
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Descripcion = reader.IsDBNull(2) ? null : reader.GetString(2),
                AfectaAsistencia = reader.GetBoolean(3),
                AfectaSueldo = reader.GetBoolean(4),
                Activo = reader.GetBoolean(5)
            });
        }

        return lista;
    }

    public async Task<List<IncidenciaListadoDto>> ObtenerIncidenciasAsync(int? empleadoId = null)
    {
        var lista = new List<IncidenciaListadoDto>();
        const string sql = @"
            SELECT i.Id, i.EmpleadoId, emp.NumeroEmpleado,
                   LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))) AS NombreEmpleado,
                   ti.Nombre, ti.AfectaAsistencia, ti.AfectaSueldo,
                   i.FechaInicio, i.FechaFin, i.Motivo, i.Observaciones, i.Estado, i.FechaRegistro
            FROM dbo.Incidencias i
            INNER JOIN dbo.Empleados emp ON emp.Id = i.EmpleadoId
            INNER JOIN dbo.TiposIncidencia ti ON ti.Id = i.TipoIncidenciaId
            WHERE (@EmpleadoId IS NULL OR i.EmpleadoId = @EmpleadoId)
            ORDER BY i.FechaInicio DESC, i.Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@EmpleadoId", (object?)empleadoId ?? DBNull.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new IncidenciaListadoDto
            {
                Id = reader.GetInt32(0),
                EmpleadoId = reader.GetInt32(1),
                NumeroEmpleado = reader.GetString(2),
                NombreEmpleado = reader.GetString(3),
                TipoIncidencia = reader.GetString(4),
                AfectaAsistencia = reader.GetBoolean(5),
                AfectaSueldo = reader.GetBoolean(6),
                FechaInicio = reader.GetDateTime(7),
                FechaFin = reader.GetDateTime(8),
                Motivo = reader.GetString(9),
                Observaciones = reader.IsDBNull(10) ? null : reader.GetString(10),
                Estado = reader.GetString(11),
                FechaRegistro = reader.GetDateTime(12)
            });
        }

        return lista;
    }

    public async Task<int> CrearIncidenciaAsync(IncidenciaCrearDto dto, int? operadorId)
    {
        if (dto.FechaFin.Date < dto.FechaInicio.Date)
            throw new InvalidOperationException("La fecha fin no puede ser menor a la fecha inicio.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sql = @"
                INSERT INTO dbo.Incidencias
                    (EmpleadoId, TipoIncidenciaId, FechaInicio, FechaFin, Motivo, Observaciones, UsuarioRegistroId)
                OUTPUT INSERTED.Id
                VALUES
                    (@EmpleadoId, @TipoIncidenciaId, @FechaInicio, @FechaFin, @Motivo, @Observaciones, @UsuarioRegistroId);";

            int nuevoId;
            await using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@EmpleadoId", dto.EmpleadoId);
                cmd.Parameters.AddWithValue("@TipoIncidenciaId", dto.TipoIncidenciaId);
                cmd.Parameters.AddWithValue("@FechaInicio", dto.FechaInicio.Date);
                cmd.Parameters.AddWithValue("@FechaFin", dto.FechaFin.Date);
                cmd.Parameters.AddWithValue("@Motivo", dto.Motivo.Trim());
                cmd.Parameters.AddWithValue("@Observaciones",
                    string.IsNullOrWhiteSpace(dto.Observaciones) ? DBNull.Value : dto.Observaciones.Trim());
                cmd.Parameters.AddWithValue("@UsuarioRegistroId", (object?)operadorId ?? DBNull.Value);
                nuevoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "Incidencias", nuevoId.ToString(), "CREAR",
                null, new { dto.EmpleadoId, dto.TipoIncidenciaId, dto.FechaInicio, dto.FechaFin, dto.Motivo });

            await tx.CommitAsync();
            return nuevoId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task CambiarEstadoIncidenciaAsync(int id, string nuevoEstado, int? operadorId)
    {
        if (nuevoEstado is not ("Autorizada" or "Rechazada"))
            throw new InvalidOperationException("Estado no válido para incidencia.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sql = "UPDATE dbo.Incidencias SET Estado = @Estado WHERE Id = @Id;";
            await using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@Estado", nuevoEstado);
                if (await cmd.ExecuteNonQueryAsync() == 0)
                    throw new InvalidOperationException("Incidencia no encontrada.");
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "Incidencias", id.ToString(), "CAMBIAR_ESTADO",
                null, new { Estado = nuevoEstado });

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<List<TipoPermiso>> ObtenerTiposPermisoAsync()
    {
        var lista = new List<TipoPermiso>();
        const string sql = "SELECT Id, Nombre, ConGoce, Activo FROM dbo.TiposPermiso WHERE Activo = 1 ORDER BY Id;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new TipoPermiso
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                ConGoce = reader.GetBoolean(2),
                Activo = reader.GetBoolean(3)
            });
        }

        return lista;
    }

    public async Task<List<PermisoListadoDto>> ObtenerPermisosAsync(int? empleadoId = null)
    {
        var lista = new List<PermisoListadoDto>();
        const string sql = @"
            SELECT p.Id, p.EmpleadoId, emp.NumeroEmpleado,
                   LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))) AS NombreEmpleado,
                   tp.Nombre, tp.ConGoce, p.FechaInicio, p.FechaFin, p.HoraInicio, p.HoraFin,
                   p.Motivo, p.Estado, p.FechaRegistro
            FROM dbo.Permisos p
            INNER JOIN dbo.Empleados emp ON emp.Id = p.EmpleadoId
            INNER JOIN dbo.TiposPermiso tp ON tp.Id = p.TipoPermisoId
            WHERE (@EmpleadoId IS NULL OR p.EmpleadoId = @EmpleadoId)
            ORDER BY p.FechaInicio DESC, p.Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@EmpleadoId", (object?)empleadoId ?? DBNull.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new PermisoListadoDto
            {
                Id = reader.GetInt32(0),
                EmpleadoId = reader.GetInt32(1),
                NumeroEmpleado = reader.GetString(2),
                NombreEmpleado = reader.GetString(3),
                TipoPermiso = reader.GetString(4),
                ConGoce = reader.GetBoolean(5),
                FechaInicio = reader.GetDateTime(6),
                FechaFin = reader.GetDateTime(7),
                HoraInicio = reader.IsDBNull(8) ? null : reader.GetTimeSpan(8),
                HoraFin = reader.IsDBNull(9) ? null : reader.GetTimeSpan(9),
                Motivo = reader.GetString(10),
                Estado = reader.GetString(11),
                FechaRegistro = reader.GetDateTime(12)
            });
        }

        return lista;
    }

    public async Task<int> CrearPermisoAsync(PermisoCrearDto dto, int? operadorId)
    {
        if (dto.FechaFin.Date < dto.FechaInicio.Date)
            throw new InvalidOperationException("La fecha fin no puede ser menor a la fecha inicio.");

        TimeSpan? horaInicio = ParseHoraOpcional(dto.HoraInicioTexto, "Hora inicio");
        TimeSpan? horaFin = ParseHoraOpcional(dto.HoraFinTexto, "Hora fin");
        if (horaInicio.HasValue && horaFin.HasValue && horaFin < horaInicio)
            throw new InvalidOperationException("La hora fin no puede ser menor a la hora inicio.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sql = @"
                INSERT INTO dbo.Permisos
                    (EmpleadoId, TipoPermisoId, FechaInicio, FechaFin, HoraInicio, HoraFin, Motivo, UsuarioRegistroId)
                OUTPUT INSERTED.Id
                VALUES
                    (@EmpleadoId, @TipoPermisoId, @FechaInicio, @FechaFin, @HoraInicio, @HoraFin, @Motivo, @UsuarioRegistroId);";

            int nuevoId;
            await using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@EmpleadoId", dto.EmpleadoId);
                cmd.Parameters.AddWithValue("@TipoPermisoId", dto.TipoPermisoId);
                cmd.Parameters.AddWithValue("@FechaInicio", dto.FechaInicio.Date);
                cmd.Parameters.AddWithValue("@FechaFin", dto.FechaFin.Date);
                cmd.Parameters.AddWithValue("@HoraInicio", (object?)horaInicio ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@HoraFin", (object?)horaFin ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Motivo", dto.Motivo.Trim());
                cmd.Parameters.AddWithValue("@UsuarioRegistroId", (object?)operadorId ?? DBNull.Value);
                nuevoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "Permisos", nuevoId.ToString(), "CREAR",
                null, new { dto.EmpleadoId, dto.TipoPermisoId, dto.FechaInicio, dto.FechaFin, horaInicio, horaFin });

            await tx.CommitAsync();
            return nuevoId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task CambiarEstadoPermisoAsync(int id, string nuevoEstado, int? operadorId)
    {
        if (nuevoEstado is not ("Autorizado" or "Rechazado"))
            throw new InvalidOperationException("Estado no válido para permiso.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sql = "UPDATE dbo.Permisos SET Estado = @Estado WHERE Id = @Id;";
            await using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@Estado", nuevoEstado);
                if (await cmd.ExecuteNonQueryAsync() == 0)
                    throw new InvalidOperationException("Permiso no encontrado.");
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "Permisos", id.ToString(), "CAMBIAR_ESTADO",
                null, new { Estado = nuevoEstado });

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<List<DiaNoLaborado>> ObtenerDiasNoLaboradosAsync()
    {
        var lista = new List<DiaNoLaborado>();
        const string sql = "SELECT Id, Fecha, Nombre, Tipo, Descripcion, Activo FROM dbo.DiasNoLaborados ORDER BY Fecha DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new DiaNoLaborado
            {
                Id = reader.GetInt32(0),
                Fecha = reader.GetDateTime(1),
                Nombre = reader.GetString(2),
                Tipo = reader.GetString(3),
                Descripcion = reader.IsDBNull(4) ? null : reader.GetString(4),
                Activo = reader.GetBoolean(5)
            });
        }

        return lista;
    }

    public async Task GuardarDiaNoLaboradoAsync(DiaNoLaboradoGuardarDto dto, int? operadorId)
    {
        if (dto.Tipo is not ("DescansoObligatorio" or "Empresa"))
            throw new InvalidOperationException("Tipo de día no laborado inválido.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sqlUpsert = @"
                IF EXISTS (SELECT 1 FROM dbo.DiasNoLaborados WHERE Fecha = @Fecha)
                BEGIN
                    UPDATE dbo.DiasNoLaborados
                    SET Nombre = @Nombre, Tipo = @Tipo, Descripcion = @Descripcion, Activo = @Activo
                    WHERE Fecha = @Fecha;
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.DiasNoLaborados (Fecha, Nombre, Tipo, Descripcion, Activo)
                    VALUES (@Fecha, @Nombre, @Tipo, @Descripcion, @Activo);
                END;";

            await using (var cmd = new SqlCommand(sqlUpsert, con, tx))
            {
                cmd.Parameters.AddWithValue("@Fecha", dto.Fecha.Date);
                cmd.Parameters.AddWithValue("@Nombre", dto.Nombre.Trim());
                cmd.Parameters.AddWithValue("@Tipo", dto.Tipo);
                cmd.Parameters.AddWithValue("@Descripcion",
                    string.IsNullOrWhiteSpace(dto.Descripcion) ? DBNull.Value : dto.Descripcion.Trim());
                cmd.Parameters.AddWithValue("@Activo", dto.Activo);
                await cmd.ExecuteNonQueryAsync();
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "DiasNoLaborados", dto.Fecha.ToString("yyyy-MM-dd"), "GUARDAR",
                null, new { dto.Fecha, dto.Nombre, dto.Tipo, dto.Activo });

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static TimeSpan? ParseHoraOpcional(string? texto, string campo)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return null;

        if (!TimeSpan.TryParseExact(texto.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var ts))
            throw new InvalidOperationException($"Formato inválido en {campo} (usa HH:mm).");

        return ts;
    }
}
