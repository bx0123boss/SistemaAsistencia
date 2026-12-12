using Microsoft.Data.SqlClient;

namespace SistemaAsistencia.Web.Data;

/// <summary>
/// Administra la creación de conexiones ADO.NET hacia SQL Server.
/// </summary>
public class Conexion
{
    private readonly string _sqlString;

    public Conexion(IConfiguration configuracion)
    {
        _sqlString = configuracion.GetConnectionString("SQL")
            ?? throw new InvalidOperationException(
                "No se encontró la cadena de conexión SQL.");
    }

    /// <summary>
    /// Crea una nueva instancia de <see cref="SqlConnection"/> cerrada.
    /// </summary>
    public SqlConnection CrearConexion() => new SqlConnection(_sqlString);

    /// <summary>
    /// Crea y abre de forma asíncrona una instancia de <see cref="SqlConnection"/>.
    /// </summary>
    public async Task<SqlConnection> AbrirConexionAsync(CancellationToken cancellationToken = default)
    {
        var conexion = new SqlConnection(_sqlString);
        await conexion.OpenAsync(cancellationToken);
        return conexion;
    }
}
