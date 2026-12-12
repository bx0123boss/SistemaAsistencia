# 02 - Arquitectura del sistema

## 1. Objetivo

Definir una arquitectura sencilla, mantenible y preparada para crecer, utilizando C#, .NET 10, Blazor y SQL Server.

La arquitectura deberá seguir el estilo de desarrollo utilizado actualmente en JaegerSoft, especialmente en el acceso a datos y la separación de la lógica de negocio.

No se busca implementar una arquitectura empresarial compleja. Se priorizará que el código sea fácil de entender, modificar y mantener.

## 2. Tecnologías

| Componente | Tecnología |
|---|---|
| Lenguaje | C# |
| Framework | .NET 10 |
| Interfaz web | ASP.NET Core Blazor Web App |
| Interactividad | Blazor Interactive Server |
| Base de datos principal | SQL Server |
| Acceso a datos | ADO.NET |
| Proveedor SQL | Microsoft.Data.SqlClient |
| Consultas | SQL parametrizado |
| Lógica de negocio | Clases Services |
| Control de versiones | Git |

No utilizar Entity Framework Core.

No introducir CQRS, MediatR, microservicios ni patrones adicionales que no sean necesarios para el alcance actual.

## 3. Organización general

El proyecto tendrá tres bloques principales:

### 3.1. Interfaz Blazor

Responsable de:

- Mostrar páginas y componentes.
- Presentar tablas y formularios.
- Capturar información del usuario.
- Mostrar resultados y reportes.
- Invocar los servicios correspondientes.

Los componentes Blazor no deberán ejecutar consultas SQL directamente.

### 3.2. Services

Responsables de:

- Ejecutar la lógica de negocio.
- Validar información.
- Aplicar reglas de asistencia.
- Calcular percepciones y deducciones.
- Consultar y guardar información mediante las clases de acceso a datos.
- Controlar operaciones que requieran transacciones.

Ejemplos:

- EmpleadoService.
- AsistenciaService.
- HorarioService.
- IncidenciaService.
- VacacionesService.
- HorasExtrasService.
- NominaService.
- ReporteService.

### 3.3. SQL Server

Responsable de almacenar:

- Empleados.
- Sueldos e historial.
- Horarios.
- Marcaciones.
- Incidencias.
- Vacaciones.
- Horas extras.
- Periodos de pago.
- Nóminas.
- Detalles de nómina.
- Usuarios y permisos.
- Auditoría.

La estructura de la base de datos deberá documentarse y mantenerse mediante scripts SQL versionados.

## 4. Estructura del proyecto

Estructura inicial propuesta:

```text
SistemaAsistencia/
│
├── AGENTS.md
├── README.md
│
|---Database/(Seeds/, StoredProcedures/, Tables/, Views/)
├── docs/
│   ├── 00-CONTEXTO-PROYECTO.md
│   ├── 01-ALCANCE-FUNCIONAL.md
│   ├── 02-ARQUITECTURA.md
│   ├── 03-MODELO-DATOS.md
│   ├── 04-REGLAS-NEGOCIO.md
│   ├── 05-MODULOS.md
│   ├── 06-ROADMAP.md
│   ├── 07-ESTADO-DESARROLLO.md
│   │
│   ├── database/
│   └── decisions/
│
├── src/
│   └── SistemaAsistencia.Web/
│       │
│       ├── Components/
│       │   ├── Layout/
│       │   ├── Pages/
│       │   │   ├── Dashboard/
│       │   │   ├── Empleados/
│       │   │   ├── Asistencia/
│       │   │   ├── Horarios/
│       │   │   ├── Incidencias/
│       │   │   ├── Vacaciones/
│       │   │   ├── HorasExtras/
│       │   │   └── Nomina/
│       │   │
│       │   └── Shared/
│       │
│       ├── Services/
│       ├── Models/
│       ├── DTOs/
│       ├── Data/
│       │   └── Conexion.cs
│       │
│       ├── wwwroot/
│       ├── appsettings.json
│       └── Program.cs
│
└── tests/
```

La estructura podrá ajustarse cuando se conozcan las necesidades reales de cada módulo.
## 5. Acceso a datos

El acceso a datos utilizará exclusivamente SQL Server mediante ADO.NET y el paquete `Microsoft.Data.SqlClient`.

Se seguirá el patrón utilizado actualmente en JaegerSoft:

- Obtener la cadena de conexión mediante `IConfiguration`.
- Utilizar `SqlConnection` para establecer conexiones.
- Utilizar `SqlCommand` para ejecutar consultas.
- Utilizar `SqlDataReader` para recuperar registros.
- Utilizar consultas SQL parametrizadas.
- Utilizar operaciones asíncronas.
- Implementar transacciones cuando una operación involucre varias modificaciones relacionadas.

Cada Service será responsable de sus consultas y operaciones de base de datos.

No se utilizará Entity Framework Core ni se implementará una capa de repositorios genérica innecesaria.

### 5.1. Configuración de conexión

La cadena de conexión se configurará en `appsettings.json`.

Ejemplo:

```json
{
  "ConnectionStrings": {
    "SQL": "Server=.\\SQLEXPRESS;Database=SistemaAsistencia;Integrated Security=True;MultipleActiveResultSets=True;TrustServerCertificate=True;"
  }
}
```

Los Services obtendrán la cadena de conexión mediante inyección de dependencias:

```csharp
private readonly string _sqlString;

public EmpleadoService(IConfiguration configuracion)
{
    _sqlString = configuracion.GetConnectionString("SQL")
        ?? throw new InvalidOperationException(
            "No se encontró la cadena de conexión SQL.");
}
```

Las conexiones deberán abrirse únicamente cuando se necesiten y liberarse correctamente mediante `using` o `await using`.

Las cadenas de conexión con credenciales sensibles no deberán almacenarse en Git.

### 5.2. Ejemplo del patrón de acceso

El siguiente ejemplo representa el estilo de acceso a datos que deberá seguir el proyecto:

```csharp
using Microsoft.Data.SqlClient;

public class EmpleadoService
{
    private readonly string _sqlString;

    public EmpleadoService(IConfiguration configuracion)
    {
        _sqlString = configuracion.GetConnectionString("SQL")
            ?? throw new InvalidOperationException(
                "No se encontró la cadena de conexión SQL.");
    }

    public async Task<List<Empleado>> ObtenerEmpleados()
    {
        var lista = new List<Empleado>();

        using (var con = new SqlConnection(_sqlString))
        {
            await con.OpenAsync();

            string sql = @"
                SELECT Id, Nombre, Sueldo
                FROM Empleados
                WHERE Activo = 1
                ORDER BY Nombre";

            using (var cmd = new SqlCommand(sql, con))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    lista.Add(new Empleado
                    {
                        Id = Convert.ToInt32(reader["Id"]),
                        Nombre = reader["Nombre"].ToString(),
                        Sueldo = Convert.ToDecimal(reader["Sueldo"])
                    });
                }
            }
        }

        return lista;
    }
}
```

Este código es ilustrativo. Los campos definitivos dependerán del modelo de datos.

### 5.3. Buenas prácticas

- Utilizar parámetros SQL para los valores recibidos del usuario.
- No concatenar valores de entrada en consultas SQL.
- Utilizar operaciones asíncronas.
- Liberar correctamente conexiones, comandos y lectores.
- Utilizar transacciones cuando una operación modifique varias tablas y deba completarse de manera atómica.
- Evitar mantener conexiones abiertas innecesariamente.
- Utilizar `decimal` para importes monetarios.
- Manejar las excepciones sin ocultar errores importantes.
- Mantener las consultas organizadas y legibles.
  
## 6. Lógica de negocio

La lógica de negocio se implementará en clases Services.

Ejemplo:

```text
Services/
    EmpleadoService.cs
    AsistenciaService.cs
    HorarioService.cs
    IncidenciaService.cs
    VacacionesService.cs
    HorasExtrasService.cs
    NominaService.cs
    ReporteService.cs
```

Cada servicio tendrá responsabilidades relacionadas con su módulo.

Por ejemplo, `NominaService` deberá encargarse de:

1. Obtener los empleados del periodo.
2. Consultar los sueldos vigentes.
3. Obtener las asistencias.
4. Consultar incidencias y permisos.
5. Consultar vacaciones y días no laborados.
6. Obtener las horas extras autorizadas.
7. Calcular percepciones y deducciones.
8. Generar el detalle de nómina.
9. Validar el cálculo.
10. Autorizar y cerrar el periodo.

Los cálculos monetarios deberán utilizar `decimal`, nunca `double`.

## 7. Modelos y DTOs

Los modelos representarán las entidades utilizadas por el sistema.

Los DTOs permitirán transportar información entre los componentes y los Services cuando sea conveniente.

No se deberán utilizar directamente modelos de base de datos para todos los formularios si esto provoca que se expongan campos que no deberían modificarse.

Se deberán separar las operaciones de consulta, creación y actualización cuando sea necesario.

## 8. Inyección de dependencias

Los Services se registrarán en `Program.cs` mediante el contenedor de dependencias de ASP.NET Core.

Ejemplo:

```csharp
builder.Services.AddScoped<EmpleadoService>();
builder.Services.AddScoped<AsistenciaService>();
builder.Services.AddScoped<HorarioService>();
builder.Services.AddScoped<IncidenciaService>();
builder.Services.AddScoped<VacacionesService>();
builder.Services.AddScoped<NominaService>();
```

La configuración definitiva deberá ajustarse conforme se implementen los servicios.

## 9. Seguridad

El sistema deberá implementar autenticación y autorización.

Se contemplan usuarios, roles y permisos para controlar el acceso a módulos y operaciones.

Las operaciones sensibles deberán registrar:

- Usuario responsable.
- Fecha y hora.
- Acción realizada.
- Registro afectado.
- Valores anteriores y nuevos cuando corresponda.

Las credenciales y datos sensibles no deberán exponerse en el código fuente ni en los registros de aplicación.

## 10. Integración futura con JaegerSoft

El sistema deberá diseñarse de manera que pueda integrarse posteriormente con JaegerSoft.

Para facilitarlo:

- Mantener separada la lógica de negocio de los componentes visuales.
- Evitar dependencias innecesarias de la interfaz.
- Mantener consultas y acceso a datos organizados.
- Documentar las entidades y relaciones.
- Mantener identificadores y reglas de negocio consistentes.
- Evitar duplicar