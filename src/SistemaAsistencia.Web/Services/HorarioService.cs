using System.Globalization;
using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Servicio de administración de horarios fijos, configuración diaria y asignaciones con vigencia.
/// </summary>
public class HorarioService
{
    private readonly Conexion _conexion;
    private readonly AuditoriaService _auditoria;

    public HorarioService(Conexion conexion, AuditoriaService auditoria)
    {
        _conexion = conexion;
        _auditoria = auditoria;
    }

    public async Task<List<Horario>> ObtenerHorariosAsync(bool? soloActivos = null)
    {
        var lista = new List<Horario>();
        const string sql = @"
            SELECT Id, Nombre, Descripcion, Activo
            FROM dbo.Horarios
            WHERE (@SoloActivos IS NULL OR Activo = @SoloActivos)
            ORDER BY Nombre;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@SoloActivos", (object?)soloActivos ?? DBNull.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new Horario
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Descripcion = reader.IsDBNull(2) ? null : reader.GetString(2),
                Activo = reader.GetBoolean(3)
            });
        }

        return lista;
    }

    public async Task<List<HorarioDiaDto>> ObtenerDiasHorarioAsync(int horarioId)
    {
        var porDia = new Dictionary<byte, HorarioDiaDto>();

        if (horarioId > 0)
        {
            const string sql = @"
                SELECT DiaSemana, DiaLaborable, HoraEntrada, HoraSalidaComida,
                       HoraEntradaComida, HoraSalida, ToleranciaRetardoMinutos
                FROM dbo.HorariosDias
                WHERE HorarioId = @HorarioId;";

            await using var con = await _conexion.AbrirConexionAsync();
            await using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@HorarioId", horarioId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                byte dia = reader.GetByte(0);
                porDia[dia] = new HorarioDiaDto
                {
                    DiaSemana = dia,
                    DiaLaborable = reader.GetBoolean(1),
                    HoraEntradaTexto = FormatearHora(reader, 2),
                    HoraSalidaComidaTexto = FormatearHora(reader, 3),
                    HoraEntradaComidaTexto = FormatearHora(reader, 4),
                    HoraSalidaTexto = FormatearHora(reader, 5),
                    ToleranciaRetardoMinutos = reader.GetInt32(6)
                };
            }
        }

        var semana = new List<HorarioDiaDto>(7);
        for (byte d = 1; d <= 7; d++)
        {
            if (porDia.TryGetValue(d, out var existente))
            {
                semana.Add(existente);
            }
            else
            {
                bool laborableDefault = d <= 5;
                semana.Add(new HorarioDiaDto
                {
                    DiaSemana = d,
                    DiaLaborable = laborableDefault,
                    HoraEntradaTexto = laborableDefault ? "09:00" : null,
                    HoraSalidaComidaTexto = laborableDefault ? "14:00" : null,
                    HoraEntradaComidaTexto = laborableDefault ? "15:00" : null,
                    HoraSalidaTexto = laborableDefault ? "18:00" : null,
                    ToleranciaRetardoMinutos = laborableDefault ? 10 : 0
                });
            }
        }

        return semana;
    }

    public async Task<int> GuardarHorarioAsync(HorarioGuardarDto dto, List<HorarioDiaDto> dias, int? operadorUsuarioId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            string nombre = dto.Nombre.Trim();
            const string sqlDup = "SELECT COUNT(1) FROM dbo.Horarios WHERE Nombre = @Nombre AND Id <> @Id;";
            await using (var cmdDup = new SqlCommand(sqlDup, con, tx))
            {
                cmdDup.Parameters.AddWithValue("@Nombre", nombre);
                cmdDup.Parameters.AddWithValue("@Id", dto.Id);
                if (Convert.ToInt32(await cmdDup.ExecuteScalarAsync()) > 0)
                    throw new InvalidOperationException($"Ya existe un horario llamado '{nombre}'.");
            }

            int horarioId = dto.Id;
            if (horarioId == 0)
            {
                const string sqlInsert = @"
                    INSERT INTO dbo.Horarios (Nombre, Descripcion, Activo)
                    OUTPUT INSERTED.Id
                    VALUES (@Nombre, @Descripcion, @Activo);";

                await using var cmd = new SqlCommand(sqlInsert, con, tx);
                cmd.Parameters.AddWithValue("@Nombre", nombre);
                cmd.Parameters.AddWithValue("@Descripcion",
                    string.IsNullOrWhiteSpace(dto.Descripcion) ? DBNull.Value : dto.Descripcion.Trim());
                cmd.Parameters.AddWithValue("@Activo", dto.Activo);
                horarioId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
            else
            {
                const string sqlUpdate = @"
                    UPDATE dbo.Horarios
                    SET Nombre = @Nombre, Descripcion = @Descripcion, Activo = @Activo
                    WHERE Id = @Id;";

                await using var cmd = new SqlCommand(sqlUpdate, con, tx);
                cmd.Parameters.AddWithValue("@Id", horarioId);
                cmd.Parameters.AddWithValue("@Nombre", nombre);
                cmd.Parameters.AddWithValue("@Descripcion",
                    string.IsNullOrWhiteSpace(dto.Descripcion) ? DBNull.Value : dto.Descripcion.Trim());
                cmd.Parameters.AddWithValue("@Activo", dto.Activo);
                await cmd.ExecuteNonQueryAsync();
            }

            const string sqlDelDias = "DELETE FROM dbo.HorariosDias WHERE HorarioId = @HorarioId;";
            await using (var cmdDel = new SqlCommand(sqlDelDias, con, tx))
            {
                cmdDel.Parameters.AddWithValue("@HorarioId", horarioId);
                await cmdDel.ExecuteNonQueryAsync();
            }

            const string sqlInsDia = @"
                INSERT INTO dbo.HorariosDias
                    (HorarioId, DiaSemana, HoraEntrada, HoraSalida, HoraSalidaComida, HoraEntradaComida, DiaLaborable, ToleranciaRetardoMinutos)
                VALUES
                    (@HorarioId, @DiaSemana, @HoraEntrada, @HoraSalida, @HoraSalidaComida, @HoraEntradaComida, @DiaLaborable, @Tolerancia);";

            foreach (var dia in dias)
            {
                await using var cmdDia = new SqlCommand(sqlInsDia, con, tx);
                cmdDia.Parameters.AddWithValue("@HorarioId", horarioId);
                cmdDia.Parameters.AddWithValue("@DiaSemana", dia.DiaSemana);
                cmdDia.Parameters.AddWithValue("@DiaLaborable", dia.DiaLaborable);
                cmdDia.Parameters.AddWithValue("@Tolerancia", dia.DiaLaborable ? dia.ToleranciaRetardoMinutos : 0);
                cmdDia.Parameters.AddWithValue("@HoraEntrada", dia.DiaLaborable ? ParseHora(dia.HoraEntradaTexto, dia.NombreDia, "Entrada") : DBNull.Value);
                cmdDia.Parameters.AddWithValue("@HoraSalida", dia.DiaLaborable ? ParseHora(dia.HoraSalidaTexto, dia.NombreDia, "Salida") : DBNull.Value);
                cmdDia.Parameters.AddWithValue("@HoraSalidaComida", dia.DiaLaborable ? ParseHoraOpcional(dia.HoraSalidaComidaTexto, dia.NombreDia, "Salida a comer") : DBNull.Value);
                cmdDia.Parameters.AddWithValue("@HoraEntradaComida", dia.DiaLaborable ? ParseHoraOpcional(dia.HoraEntradaComidaTexto, dia.NombreDia, "Entrada de comer") : DBNull.Value);
                await cmdDia.ExecuteNonQueryAsync();
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "Horarios", horarioId.ToString(),
                dto.Id == 0 ? "CREAR" : "ACTUALIZAR", null, new { nombre, dto.Activo });

            await tx.CommitAsync();
            return horarioId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<List<AsignacionHorarioDto>> ObtenerAsignacionesPorEmpleadoAsync(int empleadoId)
    {
        var lista = new List<AsignacionHorarioDto>();
        const string sql = @"
            SELECT ah.Id, ah.EmpleadoId, ah.HorarioId, h.Nombre,
                   ah.FechaInicioVigencia, ah.FechaFinVigencia, ah.FechaRegistro, ah.Observaciones
            FROM dbo.AsignacionesHorario ah
            INNER JOIN dbo.Horarios h ON h.Id = ah.HorarioId
            WHERE ah.EmpleadoId = @EmpleadoId
            ORDER BY ah.FechaInicioVigencia DESC, ah.Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new AsignacionHorarioDto
            {
                Id = reader.GetInt32(0),
                EmpleadoId = reader.GetInt32(1),
                HorarioId = reader.GetInt32(2),
                HorarioNombre = reader.GetString(3),
                FechaInicioVigencia = reader.GetDateTime(4),
                FechaFinVigencia = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                FechaRegistro = reader.GetDateTime(6),
                Observaciones = reader.IsDBNull(7) ? null : reader.GetString(7)
            });
        }

        return lista;
    }

    public async Task<int> AsignarHorarioAsync(AsignacionHorarioCrearDto dto, int? operadorUsuarioId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            await VigenciaHelper.PrepararVigenciaAsync(
                con, tx, "AsignacionesHorario", dto.EmpleadoId, dto.FechaInicioVigencia, dto.FechaFinVigencia);

            const string sqlInsert = @"
                INSERT INTO dbo.AsignacionesHorario
                    (EmpleadoId, HorarioId, FechaInicioVigencia, FechaFinVigencia, UsuarioRegistroId, Observaciones)
                OUTPUT INSERTED.Id
                VALUES
                    (@EmpleadoId, @HorarioId, @FechaInicioVigencia, @FechaFinVigencia, @UsuarioRegistroId, @Observaciones);";

            int nuevoId;
            await using (var cmd = new SqlCommand(sqlInsert, con, tx))
            {
                cmd.Parameters.AddWithValue("@EmpleadoId", dto.EmpleadoId);
                cmd.Parameters.AddWithValue("@HorarioId", dto.HorarioId);
                cmd.Parameters.AddWithValue("@FechaInicioVigencia", dto.FechaInicioVigencia.Date);
                cmd.Parameters.AddWithValue("@FechaFinVigencia", (object?)dto.FechaFinVigencia?.Date ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UsuarioRegistroId", (object?)operadorUsuarioId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Observaciones",
                    string.IsNullOrWhiteSpace(dto.Observaciones) ? DBNull.Value : dto.Observaciones.Trim());
                nuevoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "AsignacionesHorario", nuevoId.ToString(), "CREAR",
                null, new { dto.EmpleadoId, dto.HorarioId, dto.FechaInicioVigencia, dto.FechaFinVigencia });

            await tx.CommitAsync();
            return nuevoId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static string? FormatearHora(SqlDataReader reader, int col)
        => reader.IsDBNull(col) ? null : reader.GetTimeSpan(col).ToString(@"hh\:mm");

    private static object ParseHora(string? valor, string dia, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new InvalidOperationException($"Falta la hora de {campo} para {dia}.");

        if (!TimeSpan.TryParseExact(valor.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var ts))
            throw new InvalidOperationException($"Formato inválido en {campo} para {dia} (usa HH:mm).");

        return ts;
    }

    private static object ParseHoraOpcional(string? valor, string dia, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return DBNull.Value;

        if (!TimeSpan.TryParseExact(valor.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var ts))
            throw new InvalidOperationException($"Formato inválido en {campo} para {dia} (usa HH:mm).");

        return ts;
    }
}
