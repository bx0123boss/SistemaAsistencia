using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Servicio de administración de solicitudes, autorizaciones y saldo de vacaciones (LFT México).
/// </summary>
public class VacacionesService
{
    private readonly Conexion _conexion;
    private readonly AuditoriaService _auditoria;

    public VacacionesService(Conexion conexion, AuditoriaService auditoria)
    {
        _conexion = conexion;
        _auditoria = auditoria;
    }

    public async Task<SaldoVacacionesDto> CalcularSaldoAsync(int empleadoId, DateTime? fechaReferencia = null)
    {
        DateTime refDate = (fechaReferencia ?? DateTime.Today).Date;
        DateTime fechaIngreso;
        string nombreEmpleado;
        int diasDisfrutados;

        await using var con = await _conexion.AbrirConexionAsync();

        const string sqlEmp = @"
            SELECT FechaIngreso,
                   LTRIM(RTRIM(CONCAT(Nombre, N' ', ApellidoPaterno, N' ', ISNULL(ApellidoMaterno, N''))))
            FROM dbo.Empleados
            WHERE Id = @EmpleadoId;";

        await using (var cmd = new SqlCommand(sqlEmp, con))
        {
            cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                throw new InvalidOperationException("Empleado no encontrado.");

            fechaIngreso = reader.GetDateTime(0);
            nombreEmpleado = reader.GetString(1);
        }

        int anios = CalcularAniosCumplidos(fechaIngreso, refDate);
        DateTime inicioPeriodo = fechaIngreso.AddYears(anios);
        int diasLey = CalcularDiasVacacionesLft(anios);

        const string sqlUsados = @"
            SELECT ISNULL(SUM(ISNULL(DiasAutorizados, DiasSolicitados)), 0)
            FROM dbo.Vacaciones
            WHERE EmpleadoId = @EmpleadoId
              AND Estado = N'Autorizada'
              AND FechaInicio >= @InicioPeriodo
              AND FechaInicio <= @RefDate;";

        await using (var cmdUsados = new SqlCommand(sqlUsados, con))
        {
            cmdUsados.Parameters.AddWithValue("@EmpleadoId", empleadoId);
            cmdUsados.Parameters.AddWithValue("@InicioPeriodo", inicioPeriodo);
            cmdUsados.Parameters.AddWithValue("@RefDate", refDate);
            diasDisfrutados = Convert.ToInt32(await cmdUsados.ExecuteScalarAsync());
        }

        return new SaldoVacacionesDto
        {
            EmpleadoId = empleadoId,
            NombreEmpleado = nombreEmpleado,
            FechaIngreso = fechaIngreso,
            AniosAntiguedad = anios,
            PeriodoInicio = inicioPeriodo,
            DiasCorrespondientes = diasLey,
            DiasDisfrutados = diasDisfrutados
        };
    }

    public async Task<List<VacacionListadoDto>> ObtenerVacacionesAsync(int? empleadoId = null)
    {
        var lista = new List<VacacionListadoDto>();
        const string sql = @"
            SELECT v.Id, v.EmpleadoId, emp.NumeroEmpleado,
                   LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))),
                   v.FechaSolicitud, v.FechaInicio, v.FechaFin, v.DiasSolicitados, v.DiasAutorizados,
                   v.Estado, v.Observaciones
            FROM dbo.Vacaciones v
            INNER JOIN dbo.Empleados emp ON emp.Id = v.EmpleadoId
            WHERE (@EmpleadoId IS NULL OR v.EmpleadoId = @EmpleadoId)
            ORDER BY v.FechaInicio DESC, v.Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@EmpleadoId", (object?)empleadoId ?? DBNull.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new VacacionListadoDto
            {
                Id = reader.GetInt32(0),
                EmpleadoId = reader.GetInt32(1),
                NumeroEmpleado = reader.GetString(2),
                NombreEmpleado = reader.GetString(3),
                FechaSolicitud = reader.GetDateTime(4),
                FechaInicio = reader.GetDateTime(5),
                FechaFin = reader.GetDateTime(6),
                DiasSolicitados = reader.GetInt32(7),
                DiasAutorizados = reader.IsDBNull(8) ? null : reader.GetInt32(8),
                Estado = reader.GetString(9),
                Observaciones = reader.IsDBNull(10) ? null : reader.GetString(10)
            });
        }

        return lista;
    }

    public async Task<int> RegistrarSolicitudAsync(VacacionCrearDto dto, int? operadorId)
    {
        if (dto.FechaFin.Date < dto.FechaInicio.Date)
            throw new InvalidOperationException("La fecha fin no puede ser menor a la fecha inicio.");

        var saldo = await CalcularSaldoAsync(dto.EmpleadoId);
        if (dto.DiasSolicitados > saldo.DiasDisponibles)
            throw new InvalidOperationException($"Saldo insuficiente. Días disponibles: {saldo.DiasDisponibles}.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sql = @"
                INSERT INTO dbo.Vacaciones
                    (EmpleadoId, FechaInicio, FechaFin, DiasSolicitados, Observaciones, UsuarioRegistroId)
                OUTPUT INSERTED.Id
                VALUES
                    (@EmpleadoId, @FechaInicio, @FechaFin, @DiasSolicitados, @Observaciones, @UsuarioRegistroId);";

            int nuevoId;
            await using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@EmpleadoId", dto.EmpleadoId);
                cmd.Parameters.AddWithValue("@FechaInicio", dto.FechaInicio.Date);
                cmd.Parameters.AddWithValue("@FechaFin", dto.FechaFin.Date);
                cmd.Parameters.AddWithValue("@DiasSolicitados", dto.DiasSolicitados);
                cmd.Parameters.AddWithValue("@Observaciones",
                    string.IsNullOrWhiteSpace(dto.Observaciones) ? DBNull.Value : dto.Observaciones.Trim());
                cmd.Parameters.AddWithValue("@UsuarioRegistroId", (object?)operadorId ?? DBNull.Value);
                nuevoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "Vacaciones", nuevoId.ToString(), "CREAR",
                null, new { dto.EmpleadoId, dto.FechaInicio, dto.FechaFin, dto.DiasSolicitados });

            await tx.CommitAsync();
            return nuevoId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task AutorizarORechazarAsync(int id, bool autorizar, int? diasAutorizados, int? operadorId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            string estado = autorizar ? "Autorizada" : "Rechazada";
            const string sql = @"
                UPDATE dbo.Vacaciones
                SET Estado = @Estado,
                    DiasAutorizados = CASE WHEN @Autorizar = 1 THEN ISNULL(@DiasAutorizados, DiasSolicitados) ELSE 0 END
                WHERE Id = @Id;";

            await using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@Estado", estado);
                cmd.Parameters.AddWithValue("@Autorizar", autorizar ? 1 : 0);
                cmd.Parameters.AddWithValue("@DiasAutorizados", (object?)diasAutorizados ?? DBNull.Value);
                if (await cmd.ExecuteNonQueryAsync() == 0)
                    throw new InvalidOperationException("Solicitud de vacaciones no encontrada.");
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorId, "Vacaciones", id.ToString(), "CAMBIAR_ESTADO",
                null, new { Estado = estado, DiasAutorizados = diasAutorizados });

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static int CalcularAniosCumplidos(DateTime fechaIngreso, DateTime refDate)
    {
        if (refDate < fechaIngreso.Date)
            return 0;

        int anios = refDate.Year - fechaIngreso.Year;
        if (refDate.Month < fechaIngreso.Month || (refDate.Month == fechaIngreso.Month && refDate.Day < fechaIngreso.Day))
            anios--;

        return Math.Max(0, anios);
    }

    /// <summary>
    /// Calcula los días de vacaciones del periodo anual conforme a la reforma de
    /// vacaciones dignas (LFT México, Art. 76). Devuelve el derecho del año en
    /// curso según la antigüedad (no es acumulable entre años).
    /// </summary>
    private static int CalcularDiasVacacionesLft(int aniosCumplidos)
    {
        if (aniosCumplidos <= 0)
            return 0;

        if (aniosCumplidos <= 5)
            return 12 + (aniosCumplidos - 1) * 2; // 12, 14, 16, 18, 20

        return 20 + ((aniosCumplidos - 6) / 5 + 1) * 2; // 22, 24, 26, ...
    }
}
