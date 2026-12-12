## 1. AGENTS.md

# Instrucciones para agentes de desarrollo

## Contexto obligatorio

Antes de realizar cualquier modificación, consulta:

1. `docs/00-CONTEXTO-PROYECTO.md`
2. `docs/01-ALCANCE-FUNCIONAL.md`
3. `docs/02-ARQUITECTURA.md`
4. `docs/07-ESTADO-DESARROLLO.md`

Consulta también el documento específico del módulo que vayas a modificar.

## Tecnologías obligatorias

- C#
- .NET 10 LTS
- ASP.NET Core Blazor Web App
- Blazor Interactive Server como modalidad inicial
- SQL Server
- ADO.NET mediante `Microsoft.Data.SqlClient`
- HTML, CSS y Bootstrap para la interfaz

## Arquitectura

El proyecto utilizará una arquitectura sencilla basada en Services.

- Los componentes Blazor se encargan de la interfaz.
- Los Services contienen la lógica de negocio.
- Los Models representan las entidades.
- Los DTOs representan los datos de entrada y salida.
- La carpeta Data contiene la conexión y utilidades de acceso a datos.
- SQL Server almacena la información.

No introducir Entity Framework Core, MediatR, CQRS, microservicios, Unit of Work ni capas adicionales sin autorización expresa.

## Acceso a datos

- Utilizar ADO.NET y SqlConnection.
- Seguir el patrón de conexión utilizado en JaegerSoft.
- Utilizar consultas SQL parametrizadas.
- Liberar correctamente conexiones, comandos y lectores.
- Utilizar transacciones cuando una operación afecte varios registros relacionados.
- No ejecutar consultas SQL directamente desde componentes Blazor.
- Evitar concatenar valores proporcionados por usuarios dentro de consultas SQL.
- Mantener separadas las consultas y la lógica de negocio.

## Services

- Cada módulo debe tener su propio Service.
- Los Services deben ser responsables de las operaciones de negocio.
- Evitar métodos excesivamente extensos.
- Reutilizar métodos cuando exista una responsabilidad común.
- No duplicar reglas de cálculo.
- Utilizar operaciones asíncronas cuando corresponda.

## Reglas de desarrollo

- Mantener nombres claros y consistentes.
- No modificar funcionalidades existentes sin revisar sus dependencias.
- No introducir refactorizaciones innecesarias.
- No eliminar datos históricos.
- Las modificaciones de asistencia y nómina deben conservar trazabilidad.
- Los cálculos de nómina deben poder explicarse mediante un desglose de conceptos.
- Las nóminas no tienen bloqueo definitivo; cualquier modificación o recálculo debe generar una nueva versión y conservar el historial de cambios en HistorialNomina.
- No asumir reglas laborales que todavía no estén documentadas.

## Documentación

Cuando se agregue o modifique una funcionalidad:

1. Actualizar el documento del módulo correspondiente.
2. Actualizar `07-ESTADO-DESARROLLO.md`.
3. Documentar las nuevas tablas o modificaciones de SQL Server.
4. Registrar las decisiones arquitectónicas importantes en `docs/decisions/`.

## Forma de trabajo

Antes de implementar una funcionalidad:

1. Revisar el código existente.
2. Revisar la documentación.
3. Identificar las tablas y Services involucrados.
4. Explicar brevemente los archivos que se modificarán.
5. Implementar únicamente el alcance solicitado.
6. Verificar compilación y pruebas.
7. Documentar los cambios.

No asumir que una funcionalidad está terminada únicamente porque exista su pantalla o su tabla.

---
