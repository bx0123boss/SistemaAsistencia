# 07 - Estado del desarrollo

**Última actualización:** 2026-12-15
**Fase actual:** Fases 1–6 y 8 completadas - Fase 7.1/7.2/7.3 implementadas; lector USB modular pendiente de hardware/SDK

---

## 1. Resumen ejecutivo

La arquitectura base y los módulos de Seguridad/Auditoría, Empleados y Sueldos, Horarios, Asistencia, Incidencias/Permisos/Días no laborados, Vacaciones, Horas Extras, Nómina Versionada, Reportes, Credencial QR y app cliente Checador (webcam QR) ya están implementados, compilan y se integran entre sí. La validación se realiza mediante pruebas manuales. El acceso a datos se realiza exclusivamente con ADO.NET (`Microsoft.Data.SqlClient`) mediante Services.

Nota técnica: el proyecto web compila contra `net9.0` y el cliente WinForms contra `net9.0-windows` (SDK disponible en el entorno). El retarget a .NET 10 LTS se documenta como pendiente de entorno cuando se instale el SDK correspondiente.

## 2. Decisiones confirmadas

1. **Nómina editable sin bloqueo duro:** La nómina permanece editable/recalculable mediante versionado. Cada recálculo o ajuste genera una nueva fila en `NominaEmpleados` por `(NominaId, EmpleadoId, VersionCalculo)` sin borrar el desglose anterior, y se registra en `HistorialNomina`. Los pagos ya registrados en `PagosNomina` no se alteran ni se reasignan.
2. **Horas extras:** Se calculan automáticamente a partir de la asistencia (`AsistenciaDiaria.MinutosExtra`) con `HorasExtras.Origen = 'Automatico'`, y pueden editarse manualmente (`Origen = 'Manual'`) desde la pantalla de horas extras o desde la nómina.
3. **Calendario compartido:** Todos los empleados comparten un mismo calendario de nómina (`CalendarioNomina`).
4. **Acceso a datos:** Exclusivamente ADO.NET (`Microsoft.Data.SqlClient`) sin Entity Framework Core.
5. **Estructura de carpetas real:** Scripts SQL en `Database/` (`Tables/`, `Seeds/`, `Views/`, `StoredProcedures/`).
6. **Credencial QR y checador (Fase 7):** El QR se construye con una combinación única de datos del empleado + `CodigoQrToken` GUID almacenado en la base de datos, no solo con Id/NumeroEmpleado. La generación/descarga se implementó en la web; la app WinForms usa WebView2 + ZXing JS para webcam QR y deja el lector USB U.are.U 4500 modular mediante `ILectorBiometrico` (stub pendiente de hardware/SDK). Los eventos se registran con `Origen = 'WebcamQR'` o `'Biometrico'` y `DispositivoId`.
7. **Checado móvil y QR dinámico (Fase 7.3):** Cada empleado vincula una llave de 256 bits generada en el navegador; el servidor solo almacena su SHA-256 en `DispositivosEmpleado` y mantiene un solo dispositivo activo por empleado. La activación usa un token de un solo uso con vigencia de 15 minutos. El QR de recepción es HMAC-SHA256 sobre ventanas TOTP de 30 segundos (actual y anterior). La vista móvil escanea con ZXing JS local vía JS Interop y registra vía `ChecadorMovilService`/`AsistenciaService` con `Origen = 'CelularQR'`; el hub SignalR notifica a WinForms. Las vistas móviles requieren HTTPS para cámara y `crypto.subtle`.

## 3. Estado por módulo

| Módulo | Base de datos | Service | UI Blazor | Estado |
| :--- | :---: | :---: | :---: | :--- |
| Base técnica (`Conexion.cs`, DI) | Lista | Listo (`Data/Conexion.cs`) | N/A | Completado |
| Seguridad y Auditoría | Listo (`01_Seguridad_Y_Auditoria.sql`) | Listo (`AuthService`, `UsuarioService`, `AuditoriaService`) | Listo (`Login`, `Usuarios`, `Auditoria`) | Completado |
| Empleados y Sueldos | Listo (`02_Empleados_Y_Horarios.sql`) | Listo (`EmpleadoService`) | Listo (`Empleados`, `EmpleadoDetalle`) | Completado |
| Horarios y Asignaciones | Listo (`02_Empleados_Y_Horarios.sql`) | Listo (`HorarioService`) | Listo (`Horarios`, `EmpleadoDetalle`) | Completado |
| Asistencia Manual | Listo (`03_Asistencia.sql`) | Listo (`AsistenciaService`) | Listo (`Asistencia`, `Inconsistencias`) | Completado |
| Incidencias / Permisos / Días no laborados | Listo (`04_Incidencias_Y_Vacaciones.sql`) | Listo (`IncidenciaService`) | Listo (`Incidencias`, `Permisos`, `DiasNoLaborados`) | Completado |
| Vacaciones | Listo (`04_Incidencias_Y_Vacaciones.sql`) | Listo (`VacacionesService`) | Listo (`Vacaciones`) | Completado |
| Horas Extras | Listo (`05_HorasExtras_Y_Nomina.sql`) | Listo (`HorasExtrasService`) | Listo (`HorasExtras`) | Completado |
| Nómina y Pagos | Listo (`05_HorasExtras_Y_Nomina.sql` + `06_Nomina_Versionado_Y_HorasExtras_Origen.sql`) | Listo (`NominaService`) | Listo (`Nomina`) | Completado |
| Dashboard y Reportes | Listo (consulta sobre tablas existentes) | Listo (`DashboardService`, `ReporteService`) | Listo (`Dashboard`, `Reportes`) | Completado |
| Pruebas unitarias | N/A | N/A | N/A | Omitidas por ahora (validación manual) |
| Credencial QR del empleado (web) | Listo (`10_Empleados_CodigoQrToken.sql` + `11_EventosAsistencia_Origen_WebcamQR.sql`) | Listo (`EmpleadoService` + `CredencialQrService` + `ChecadorService`) | Listo (`Empleados`, `EmpleadoDetalle`, `EmpleadoQrCard`) | Completado |
| App Checador WinForms (Webcam QR / lector USB) | Listo (API de checador) | Listo (`ChecadorApiClient` + `ChecadorService`) | Listo (`SistemaAsistencia.Checador` con WebView2) | Webcam QR implementada; lector USB modular pendiente de hardware/SDK |
| Checado móvil y QR dinámico (Fase 7.3) | Listo (`12_DispositivosEmpleado.sql` + `13_EventosAsistencia_Origen_CelularQR.sql`) | Listo (`DispositivoEmpleadoService`, `QrDinamicoService`, `ChecadorMovilService`, `ChecadorHub`) | Listo (`DispositivoMovilCard`, `/vincular-dispositivo`, `/checar-movil`, `/recepcion-qr`, pestaña WinForms) | Completado; prueba física de cámara/teléfono pendiente |

## 4. Lo que se corrigió/cerró en Fase 5

1. **Versionado real:** `NominaEmpleados` ya no se sobrescribe. Cada cálculo/ajuste inserta una nueva fila por versión y `DetalleNomina` conserva el desglose de cada versión. Se puede consultar cualquier versión histórica desde la pantalla de Nómina.
2. **Horas extras automáticas integradas al cálculo:** `NominaService` sincroniza `HorasExtrasService.CalcularDesdeAsistenciaAsync` antes de calcular, y distingue registros automáticos de manuales (`HorasExtras.Origen`).
3. **Edición manual de horas extras desde la nómina:** en el desglose del empleado se pueden agregar o editar horas extras; el guardado genera una nueva versión de nómina.
4. **Cambios salariales dentro del periodo:** el sueldo ordinario se calcula por tramos de vigencia de `HistorialSueldos`, tanto para sueldo diario como por hora.
5. **Autorización y cierre:** `AutorizarNominaAsync` marca la nómina como `Autorizada`; `MarcarPeriodoPagadoAsync` marca el periodo como `Pagado` (requiere nómina autorizada). Un recálculo posterior devuelve la nómina a `Calculada` y el periodo a `Calculado` para revisión.
6. **Advertencia de diferencias:** la lista de empleados muestra lo pagado y la diferencia frente al neto de la versión consultada, incluyendo pagos hechos sobre versiones anteriores.

## 5. Lo que se cerró en Fase 6

1. **`ReporteService`:** `ObtenerResumenAsistenciaAsync` (resumen por empleado: días, faltas, retardos, horas trabajadas/extra) y `ObtenerHistorialPagosAsync` (historial de pagos por rango de fechas).
2. **Pantalla `Reportes`:** selector de rango de fechas con resumen de asistencia e historial de pagos.
3. **Generación automática de periodos:** `NominaService.GenerarPeriodosAsync` genera periodos (Semanal/Quincenal/Mensual) a partir de la periodicidad y días de pago del `CalendarioNomina`, omitiendo traslapes. Migración `07_CalendarioNomina_Periodicidad.sql`.
4. **Configuración clave-valor:** tabla `ConfiguracionSistema` + `ConfiguracionService` (lectura/escritura tipada) + pantalla `Configuración`. Claves iniciales: descuento por retardo, prima dominical, prima vacacional, redondeo de minutos/centavos y tolerancia por defecto. Migración `08_ConfiguracionSistema.sql`.
5. **UI de reglas de horas extras:** CRUD de `ReglasHorasExtras` (nombre, factor, límite, vigencia, activo) dentro de la pantalla de horas extras.

> Nota: las pruebas unitarias automatizadas se omitieron por ahora; la validación se realiza manualmente.

## 6. Próximos pasos inmediatos

1. **Fase 7.3 (implementada):** en la red local abrir `http://192.168.1.81:5279` (HTTP directo); para el móvil usar `https://192.168.1.81:7064/checar-movil` con un certificado confiable. Vincular un empleado, escanear el QR dinámico y validar la notificación SignalR en WinForms. Ajustar la IP si cambia la red.
2. **Fase 7 (QR/webcam):** probar el flujo completo en la PC de checado con una webcam real y credenciales impresas; ajustar `UrlBase` y `ApiKey` en ambos `appsettings.json` si cambia el servidor.
3. **Lector USB:** cuando se conecte la **DigitalPersona U.are.U 4500**, integrar su SDK y el enrolamiento/correspondencia huella-empleado en `LectorBiometricoUareU`; el resto del flujo ya está desacoplado.
4. Aplicar el retarget a .NET 10 LTS cuando se instale el SDK correspondiente.

### Fase 7 implementada — Credencial QR y app Checador

- **7.1 Web:** token UUID único por empleado (`Empleados.CodigoQrToken`), generación de QR con `QRCoder` combinando datos del empleado + token, descarga PNG y regeneración desde la pantalla de empleados; API `POST /api/checador/registrar` y `GET /api/checador/estado` protegidas con `X-Api-Key`.
- **7.2 WinForms:** proyecto `SistemaAsistencia.Checador` con selección de método de entrada (`Webcam QR`, `Lector USB` o `Ambos`), tipo de evento, bandeja del sistema, ventana flotante de confirmación visual/sonora y registro de eventos con `Origen = 'WebcamQR'` o `'Biometrico'` y `DispositivoId`. La webcam usa WebView2 + ZXing JS local.
- El lector **DigitalPersona U.are.U 4500** queda como módulo opcional hasta contar con el hardware/SDK; la parte QR por webcam no depende de ello.
- **Configuración:** la API key por defecto está en `src/SistemaAsistencia.Web/appsettings.json` y `src/SistemaAsistencia.Checador/appsettings.json`; debe cambiarse y mantenerse sincronizada.
- **Verificación:** compilación correcta de web y WinForms (0 errores); migraciones 10 y 11 aplicadas y reaplicadas de forma idempotente. La API se probó para `estado` (200), clave inválida (401) y QR con token incorrecto (400, credencial no reconocida) sin insertar datos.

### Fase 7.3 implementada — Checado móvil y QR dinámico

- **Dispositivo móvil:** tabla `DispositivosEmpleado` con una llave activa por empleado, `LlaveHash` SHA-256 único, token de activación de un solo uso (15 minutos) y revocación desde `Pages/Empleados/`.
- **Vinculación:** vista pública `/vincular-dispositivo/{token}`; el navegador genera 256 bits con `crypto.getRandomValues`, guarda la llave en `localStorage` y envía el SHA-256 al servidor.
- **QR dinámico:** `QrDinamicoService` con HMAC-SHA256 y ventanas TOTP de 30 segundos; se muestra en `/recepcion-qr` y en una pestaña de WinForms.
- **Checado móvil:** vista `/checar-movil` con manifest PWA, lectura de cámara por JS Interop con ZXing JS local, selección de evento y registro vía `ChecadorMovilService`/`AsistenciaService` con `Origen = 'CelularQR'`. El escáner selecciona por defecto la cámara trasera principal, permite cambiar de cámara y aplica zoom nativo con gesto de pinza (mostrando el nivel de zoom en pantalla).
- **Tiempo real:** Hub SignalR `/hubs/checador` para que WinForms muestre la ventana flotante `TopMost` con nombre, evento y hora.
- **Red local:** `launchSettings.json` configura los puertos `http://0.0.0.0:5279` y `https://0.0.0.0:7064`. Se eliminó la sección `Kestrel` duplicada de `appsettings.json` para evitar el warning de direcciones sobrescritas, y se desactivó el logger de Windows EventLog (`Logging:EventLog:LogLevel:Default=None`) para que un warning de arranque no tumbe la app por falta de permisos. Se permite HTTP directo en la LAN y HTTPS queda disponible para las vistas móviles. `Checador:UrlPublica` apunta a `https://192.168.1.81:7064`. Las reglas de firewall TCP 5279/7064 (Private/Domain) quedaron creadas y verificadas mediante `scripts/abrir-puertos-lan.ps1`.
- **Configuración:** `Checador:QrDinamicoSecret`, `Checador:ApiKey` y `Checador:UrlPublica` en `appsettings.json`; acceso a vistas móviles mediante HTTPS.
- **Verificación:** compilación de la solución completa (web y WinForms) con 0 errores; migraciones 12 y 13 aplicadas, reaplicadas y comprobadas; API de QR dinámico y vistas móviles responden 200; la firma HMAC del token se verificó; el host respondió por HTTP directo tanto en localhost como por la IP LAN; Kestrel quedó escuchando en HTTP 5279 y HTTPS 7064; `/recepcion-qr` redirige a login sin sesión y el hub responde al negotiate. La conexión TLS desde un teléfono con certificado confiable y la prueba física de cámara quedan pendientes.

### Pendientes (mejoras)

1. ~~Dashboard operativo~~ — completado (`DashboardService` + pantalla `Dashboard` en la página de inicio).
2. ~~Ampliar reportes~~ — completado (desglose de nómina por periodo + exportación a CSV).
3. ~~Revisar el cálculo de vacaciones por antigüedad~~ — completado (días por año conforme a LFT, no acumulables; saldo por periodo).

### Fase 8 completada — Rediseño visual (UI/UX)

Se rediseñó el layout y la interfaz con el estilo HR Service Desk / Dashboard SaaS:

- Header superior unificado con marca, navegación horizontal con iconos, perfil del usuario y cierre de sesión.
- Sistema de diseño en `wwwroot/app.css` (fondo `#F4F7FB`, tarjetas con bordes suaves y sombra, tipografía Inter/Segoe UI, botones, badges y tablas).
- Dashboard de 3 columnas: selector/listado de empleados para elegir el resumen, perfil, detalles laborales, línea de tiempo, pestañas, métricas, vacaciones y próxima nómina.
- `Pages/Empleados/` modernizado (búsqueda, tarjeta de listado, badges y acciones compactas).

No se modificaron `Services`, `Models` ni `DTOs`; la lógica de negocio quedó intacta.

## 7. Reglas configuradas: estado del cableado

Infraestructura lista (tabla + UI + service). Estado de aplicación en el cálculo:

- ✅ Descuento por retardo (`Nomina.DescuentoRetardoTipo`: Ninguno/Proporcional/DiaCompleto, con `Nomina.JornadaMinutos` para prorrateo). Concepto `Descuento por retardo`.
- ✅ Redondeo de centavos (`Nomina.RedondeoCentavos`: Floor/Round/Ceil) aplicado en el cálculo de nómina.
- ✅ Prima por descanso obligatorio trabajado (`Nomina.PrimaDominical`): se marca `AsistenciaDiaria.TrabajoDescansoObligatorio` al laborar en descanso obligatorio y se genera el concepto `Pago por descanso obligatorio trabajado`.
- ✅ Prima vacacional (`Nomina.PrimaVacacional`): se detectan los días con `EstadoAsistencia = 'Vacaciones'` y se genera el concepto `Prima vacacional`.
- ✅ Redondeo de minutos (`Nomina.RedondeoMinutos`: Floor/Round/Ceil) aplicado a `MinutosTrabajados` y `MinutosComida` en el cálculo de asistencia.
- ➖ Tolerancia por defecto (`Nomina.ToleranciaRetardoDefault`): reservada; la tolerancia real se configura por horario (`HorariosDias.ToleranciaRetardoMinutos`), que es más específica.
