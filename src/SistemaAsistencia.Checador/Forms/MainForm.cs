using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using SistemaAsistencia.Checador.Configuracion;
using SistemaAsistencia.Checador.Models;
using SistemaAsistencia.Checador.Services;

namespace SistemaAsistencia.Checador.Forms;

public class MainForm : Form
{
    private static readonly Color ColorFondo = Color.FromArgb(244, 247, 251);
    private static readonly Color ColorTexto = Color.FromArgb(15, 23, 42);
    private static readonly Color ColorMuted = Color.FromArgb(100, 116, 139);
    private static readonly Color ColorExito = Color.FromArgb(16, 185, 129);
    private static readonly Color ColorAlerta = Color.FromArgb(245, 158, 11);
    private static readonly Color ColorError = Color.FromArgb(239, 68, 68);

    private readonly ChecadorSettings _settings;
    private readonly ChecadorApiClient _apiClient;
    private readonly ILectorBiometrico _lectorBiometrico;
    private readonly ChecadorRealtimeClient _realtimeClient;

    private readonly ComboBox _cmbMetodo;
    private readonly ComboBox _cmbEvento;
    private readonly TextBox _txtDispositivo;
    private readonly Button _btnProbarConexion;
    private readonly Label _lblEstadoApi;
    private readonly Label _lblBiometrico;
    private readonly Label _lblEstado;
    private readonly Label _lblModoAlternativo;
    private readonly WebView2 _webView;
    private readonly NotifyIcon _notifyIcon;
    private readonly TabControl _tabs;
    private readonly TabPage _tabCamara;
    private readonly TabPage _tabQrDinamico;
    private readonly PictureBox _picQrDinamico;
    private readonly Label _lblQrDinamicoEstado;
    private readonly Button _btnActualizarQrDinamico;
    private readonly System.Windows.Forms.Timer _timerQrDinamico;

    private ConfirmacionForm? _confirmacion;
    private bool _webViewInicializado;
    private bool _webViewError;
    private bool _paginaLista;
    private bool _procesando;
    private bool _actualizandoUi;
    private bool _salirSolicitado;
    private bool _avisoBandejaMostrado;
    private bool _actualizandoQrDinamico;
    private string _ultimoCodigo = string.Empty;
    private DateTime _ultimoCodigoAt = DateTime.MinValue;

    public MainForm(
        ChecadorSettings settings,
        ChecadorApiClient apiClient,
        ILectorBiometrico lectorBiometrico,
        ChecadorRealtimeClient realtimeClient)
    {
        _settings = settings;
        _apiClient = apiClient;
        _lectorBiometrico = lectorBiometrico;
        _realtimeClient = realtimeClient;
        _lectorBiometrico.HuellaCapturada += LectorBiometrico_HuellaCapturada;
        _realtimeClient.MarcacionRegistrada += RealtimeClient_MarcacionRegistrada;

        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1120, 750);
        Text = "SistemaAsistencia - Checador";
        BackColor = ColorFondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = ColorFondo
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 160));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        var headerPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ColorFondo,
            Padding = new Padding(18, 14, 18, 10)
        };

        var headerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        headerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        headerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        headerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        headerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lblTitulo = new Label
        {
            Text = "Checador de asistencia",
            Font = new Font("Segoe UI", 15f, FontStyle.Bold),
            ForeColor = ColorTexto,
            AutoSize = true,
            Dock = DockStyle.Fill
        };

        var lblSubtitulo = new Label
        {
            Text = "Selecciona el método de entrada y el tipo de evento. Acerca el código QR del empleado a la cámara.",
            ForeColor = ColorMuted,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 0, 8)
        };

        _cmbMetodo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 160
        };
        _cmbMetodo.Items.Add(new MetodoEntradaItem("WebcamQR", "Webcam QR"));
        _cmbMetodo.Items.Add(new MetodoEntradaItem("LectorUSB", "Lector USB"));
        _cmbMetodo.Items.Add(new MetodoEntradaItem("Ambos", "Ambos"));

        _cmbEvento = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 180
        };
        _cmbEvento.Items.Add(new TipoEventoItem("Entrada", "Entrada"));
        _cmbEvento.Items.Add(new TipoEventoItem("SalidaComida", "Salida a comer"));
        _cmbEvento.Items.Add(new TipoEventoItem("EntradaComida", "Entrada de comer"));
        _cmbEvento.Items.Add(new TipoEventoItem("Salida", "Salida"));

        _txtDispositivo = new TextBox { Width = 170 };
        _btnProbarConexion = new Button
        {
            Text = "Probar conexión",
            AutoSize = false,
            Size = new Size(130, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = ColorTexto
        };
        _btnProbarConexion.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);

        var controlesFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 6)
        };
        controlesFlow.Controls.Add(CrearCampo("Método de entrada:", _cmbMetodo));
        controlesFlow.Controls.Add(CrearCampo("Tipo de evento:", _cmbEvento));
        controlesFlow.Controls.Add(CrearCampo("Dispositivo:", _txtDispositivo));
        controlesFlow.Controls.Add(_btnProbarConexion);

        _lblEstadoApi = new Label
        {
            Text = "API: verificando...",
            ForeColor = ColorMuted,
            AutoSize = true,
            Margin = new Padding(0, 0, 18, 0)
        };
        _lblBiometrico = new Label
        {
            Text = $"Lector USB: {_lectorBiometrico.Estado}",
            ForeColor = ColorMuted,
            AutoSize = true
        };

        var estadoFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight
        };
        estadoFlow.Controls.Add(_lblEstadoApi);
        estadoFlow.Controls.Add(_lblBiometrico);

        headerLayout.Controls.Add(lblTitulo, 0, 0);
        headerLayout.Controls.Add(lblSubtitulo, 0, 1);
        headerLayout.Controls.Add(controlesFlow, 0, 2);
        headerLayout.Controls.Add(estadoFlow, 0, 3);
        headerPanel.Controls.Add(headerLayout);

        var hostPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(12)
        };

        _webView = new WebView2 { Dock = DockStyle.Fill };
        _lblModoAlternativo = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 11f),
            ForeColor = ColorMuted,
            BackColor = Color.White,
            Visible = false
        };

        _tabCamara = new TabPage("Cámara QR")
        {
            BackColor = Color.White,
            Padding = new Padding(8)
        };
        _tabCamara.Controls.Add(_webView);
        _tabCamara.Controls.Add(_lblModoAlternativo);

        _tabQrDinamico = new TabPage("QR Dinámico Recepción")
        {
            BackColor = Color.White,
            Padding = new Padding(16)
        };

        var qrLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        qrLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        qrLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        qrLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        qrLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lblTituloQr = new Label
        {
            Text = "QR de recepción",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = ColorTexto,
            AutoSize = true,
            Dock = DockStyle.Fill
        };

        var lblIndicacionQr = new Label
        {
            Text = "Muestra este código en recepción. Se renueva cada 30 segundos; los empleados lo escanean desde /checar-movil.",
            ForeColor = ColorMuted,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 0, 10)
        };

        var qrImagenPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };
        _picQrDinamico = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.White
        };
        qrImagenPanel.Controls.Add(_picQrDinamico);

        var qrFooter = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 10, 0, 0)
        };
        _lblQrDinamicoEstado = new Label
        {
            Text = "QR: cargando...",
            AutoSize = true,
            ForeColor = ColorMuted,
            Margin = new Padding(0, 6, 18, 0)
        };
        _btnActualizarQrDinamico = new Button
        {
            Text = "Actualizar QR",
            AutoSize = false,
            Size = new Size(130, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = ColorTexto
        };
        _btnActualizarQrDinamico.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        _btnActualizarQrDinamico.Click += async (_, _) => await ActualizarQrDinamicoAsync();

        qrFooter.Controls.Add(_lblQrDinamicoEstado);
        qrFooter.Controls.Add(_btnActualizarQrDinamico);

        qrLayout.Controls.Add(lblTituloQr, 0, 0);
        qrLayout.Controls.Add(lblIndicacionQr, 0, 1);
        qrLayout.Controls.Add(qrImagenPanel, 0, 2);
        qrLayout.Controls.Add(qrFooter, 0, 3);
        _tabQrDinamico.Controls.Add(qrLayout);

        _tabs = new TabControl { Dock = DockStyle.Fill };
        _tabs.TabPages.Add(_tabCamara);
        _tabs.TabPages.Add(_tabQrDinamico);
        _tabs.SelectedIndexChanged += async (_, _) =>
        {
            if (_tabs.SelectedTab == _tabQrDinamico)
                await ActualizarQrDinamicoAsync();
        };
        hostPanel.Controls.Add(_tabs);

        _timerQrDinamico = new System.Windows.Forms.Timer { Interval = 5000 };
        _timerQrDinamico.Tick += async (_, _) =>
        {
            if (_tabs.SelectedTab == _tabQrDinamico)
                await ActualizarQrDinamicoAsync();
        };
        _timerQrDinamico.Start();

        var statusPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(18, 6, 18, 6)
        };
        _lblEstado = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Listo.",
            ForeColor = ColorMuted,
            TextAlign = ContentAlignment.MiddleLeft
        };
        statusPanel.Controls.Add(_lblEstado);

        root.Controls.Add(headerPanel, 0, 0);
        root.Controls.Add(hostPanel, 0, 1);
        root.Controls.Add(statusPanel, 0, 2);
        Controls.Add(root);

        _cmbMetodo.SelectedIndexChanged += async (_, _) =>
        {
            if (_actualizandoUi)
                return;

            await AplicarModoEntradaAsync();
        };
        _btnProbarConexion.Click += async (_, _) => await ProbarConexionAsync();

        AplicarConfiguracionInicial();
        _notifyIcon = CrearNotifyIcon();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);

        await InicializarWebViewAsync();
        await ProbarConexionAsync();

        try
        {
            await _realtimeClient.IniciarAsync();
        }
        catch (Exception ex)
        {
            _lblEstado.Text = $"Tiempo real sin conexión: {ex.Message}";
        }

        await AplicarModoEntradaAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_salirSolicitado && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();

            if (!_avisoBandejaMostrado)
            {
                _avisoBandejaMostrado = true;
                _notifyIcon.ShowBalloonTip(
                    2500,
                    "Checador activo",
                    "La aplicación sigue ejecutándose en la bandeja del sistema.",
                    ToolTipIcon.Info);
            }
            return;
        }

        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        try
        {
            _webView.CoreWebView2?.ExecuteScriptAsync("window.checadorScanner && window.checadorScanner.stop()");
        }
        catch
        {
            // La cámara se libera al cerrar el proceso aunque el script falle.
        }

        _realtimeClient.MarcacionRegistrada -= RealtimeClient_MarcacionRegistrada;
        _ = _realtimeClient.DisposeAsync();

        _lectorBiometrico.HuellaCapturada -= LectorBiometrico_HuellaCapturada;
        _timerQrDinamico.Stop();
        _timerQrDinamico.Dispose();
        _picQrDinamico.Image?.Dispose();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _webView.Dispose();

        base.OnFormClosed(e);
    }

    private void AplicarConfiguracionInicial()
    {
        string modoConfigurado = string.IsNullOrWhiteSpace(_settings.ModoEntrada)
            ? "WebcamQR"
            : _settings.ModoEntrada.Trim();

        MetodoEntradaItem? metodo = _cmbMetodo.Items
            .OfType<MetodoEntradaItem>()
            .FirstOrDefault(m => string.Equals(m.Codigo, modoConfigurado, StringComparison.OrdinalIgnoreCase));

        _actualizandoUi = true;
        _cmbMetodo.SelectedItem = metodo ?? _cmbMetodo.Items[0];

        string tipoConfigurado = string.IsNullOrWhiteSpace(_settings.TipoEventoDefault)
            ? "Entrada"
            : _settings.TipoEventoDefault.Trim();

        TipoEventoItem? tipoEvento = _cmbEvento.Items
            .OfType<TipoEventoItem>()
            .FirstOrDefault(t => string.Equals(t.Codigo, tipoConfigurado, StringComparison.OrdinalIgnoreCase));

        _cmbEvento.SelectedItem = tipoEvento ?? _cmbEvento.Items[0];
        _txtDispositivo.Text = _settings.DispositivoId;
        _actualizandoUi = false;
    }

    private NotifyIcon CrearNotifyIcon()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Abrir", null, (_, _) => MostrarVentana());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Webcam QR", null, async (_, _) => await CambiarModoAsync("WebcamQR"));
        menu.Items.Add("Lector USB", null, async (_, _) => await CambiarModoAsync("LectorUSB"));
        menu.Items.Add("Ambos", null, async (_, _) => await CambiarModoAsync("Ambos"));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Salir", null, (_, _) =>
        {
            _salirSolicitado = true;
            Close();
        });

        var icono = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "SistemaAsistencia - Checador",
            Visible = true,
            ContextMenuStrip = menu
        };
        icono.DoubleClick += (_, _) => MostrarVentana();
        return icono;
    }

    private static FlowLayoutPanel CrearCampo(string etiqueta, Control control)
    {
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 16, 0)
        };

        panel.Controls.Add(new Label
        {
            Text = etiqueta,
            AutoSize = true,
            ForeColor = ColorMuted,
            Margin = new Padding(0, 6, 6, 0)
        });
        panel.Controls.Add(control);
        return panel;
    }

    private async Task InicializarWebViewAsync()
    {
        try
        {
            await _webView.EnsureCoreWebView2Async();
            if (_webView.CoreWebView2 is null)
                throw new InvalidOperationException("No se pudo obtener el entorno de WebView2.");

            _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
            _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
            _webView.CoreWebView2.Settings.IsZoomControlEnabled = false;

            _webView.CoreWebView2.PermissionRequested += CoreWebView2_PermissionRequested;
            _webView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;

            string scannerPath = Path.Combine(AppContext.BaseDirectory, "Scanner");
            _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "checador.local",
                scannerPath,
                CoreWebView2HostResourceAccessKind.Allow);

            _webViewInicializado = true;
            _webView.CoreWebView2.Navigate("https://checador.local/scanner.html");
        }
        catch (Exception ex)
        {
            _webViewError = true;
            _webView.Visible = false;
            _lblModoAlternativo.Visible = true;
            _lblModoAlternativo.Text =
                "No se pudo inicializar la cámara (WebView2). " +
                "Instala el runtime de Microsoft Edge WebView2 en este equipo.\n\n" + ex.Message;
            _lblModoAlternativo.BringToFront();
            _lblEstado.Text = "WebView2 no disponible.";
        }
    }

    private void CoreWebView2_PermissionRequested(object? sender, CoreWebView2PermissionRequestedEventArgs e)
    {
        if (e.PermissionKind == CoreWebView2PermissionKind.Camera)
            e.State = CoreWebView2PermissionState.Allow;
    }

    private async void CoreWebView2_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string? mensaje;
        try
        {
            mensaje = e.TryGetWebMessageAsString();
        }
        catch
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(mensaje))
            return;

        try
        {
            using var documento = JsonDocument.Parse(mensaje);
            string? tipo = documento.RootElement.TryGetProperty("type", out var typeElement)
                ? typeElement.GetString()
                : null;

            switch (tipo)
            {
                case "ready":
                    _paginaLista = true;
                    await AplicarModoEntradaAsync();
                    break;

                case "qr":
                    if (documento.RootElement.TryGetProperty("text", out var textElement))
                    {
                        string? texto = textElement.GetString();
                        if (!string.IsNullOrWhiteSpace(texto))
                            await ProcesarCredencialAsync(texto, "WebcamQR");
                    }
                    break;

                case "error":
                    string? error = documento.RootElement.TryGetProperty("message", out var errorElement)
                        ? errorElement.GetString()
                        : "No se pudo iniciar la cámara.";

                    MostrarConfirmacion(
                        ConfirmacionTipo.Advertencia,
                        "Cámara no disponible",
                        error ?? "No se pudo iniciar la cámara.",
                        "Revisa que la webcam esté conectada y permitida.");

                    _lblEstado.Text = $"{DateTime.Now:HH:mm:ss} · Cámara: {error}";
                    break;
            }
        }
        catch (JsonException)
        {
            // Mensaje no reconocido.
        }
    }

    private async Task AplicarModoEntradaAsync()
    {
        string modo = (_cmbMetodo.SelectedItem as MetodoEntradaItem)?.Codigo ?? "WebcamQR";
        bool usaWebcam = modo is "WebcamQR" or "Ambos";
        bool usaLector = modo is "LectorUSB" or "Ambos";

        if (usaLector && _lectorBiometrico.Disponible)
            await _lectorBiometrico.IniciarAsync();
        else
            await _lectorBiometrico.DetenerAsync();

        _lblBiometrico.Text = $"Lector USB: {_lectorBiometrico.Estado}";

        if (!usaWebcam)
        {
            await EjecutarScannerAsync("window.checadorScanner && window.checadorScanner.stop()");
            _webView.Visible = false;
            _lblModoAlternativo.Text =
                "Modo Lector USB seleccionado.\n\n" +
                "El lector de huellas DigitalPersona U.are.U 4500 está desconectado en este momento. " +
                "Conéctalo o cambia el método a Webcam QR / Ambos.";
            _lblModoAlternativo.Visible = true;
            _lblModoAlternativo.BringToFront();
            _lblEstado.Text = "Modo actual: Lector USB.";
            return;
        }

        if (_webViewError)
        {
            _webView.Visible = false;
            _lblModoAlternativo.Visible = true;
            _lblModoAlternativo.BringToFront();
            _lblEstado.Text = "WebView2 no disponible para la cámara.";
            return;
        }

        _lblModoAlternativo.Visible = false;
        _webView.Visible = true;
        _webView.BringToFront();
        _lblEstado.Text = modo == "Ambos"
            ? "Modo actual: Webcam QR + Lector USB (lector USB desconectado)."
            : "Modo actual: Webcam QR.";

        if (_webViewInicializado && _paginaLista)
            await EjecutarScannerAsync("window.checadorScanner && window.checadorScanner.start()");
    }

    private async Task CambiarModoAsync(string codigo)
    {
        MetodoEntradaItem? item = _cmbMetodo.Items
            .OfType<MetodoEntradaItem>()
            .FirstOrDefault(m => string.Equals(m.Codigo, codigo, StringComparison.OrdinalIgnoreCase));

        if (item is null)
            return;

        if (!ReferenceEquals(_cmbMetodo.SelectedItem, item))
        {
            _actualizandoUi = true;
            _cmbMetodo.SelectedItem = item;
            _actualizandoUi = false;
        }

        await AplicarModoEntradaAsync();
    }

    private async Task ProbarConexionAsync()
    {
        _btnProbarConexion.Enabled = false;
        _lblEstadoApi.Text = "API: verificando...";
        _lblEstadoApi.ForeColor = ColorMuted;

        try
        {
            var respuesta = await _apiClient.ProbarConexionAsync();
            if (respuesta.Exito)
            {
                _lblEstadoApi.Text = "API: conectada";
                _lblEstadoApi.ForeColor = ColorExito;
            }
            else
            {
                _lblEstadoApi.Text = "API: " + respuesta.Mensaje;
                _lblEstadoApi.ForeColor = ColorError;
            }
        }
        catch (Exception ex)
        {
            _lblEstadoApi.Text = "API: sin conexión";
            _lblEstadoApi.ForeColor = ColorError;
            _lblEstado.Text = $"{DateTime.Now:HH:mm:ss} · No se pudo contactar la API: {ex.Message}";
        }
        finally
        {
            _btnProbarConexion.Enabled = true;
        }
    }

    private async Task ActualizarQrDinamicoAsync()
    {
        if (_actualizandoQrDinamico)
            return;

        _actualizandoQrDinamico = true;

        try
        {
            var qr = await _apiClient.ObtenerQrDinamicoAsync();
            byte[] bytes = Convert.FromBase64String(qr.PngBase64);

            using var memoria = new MemoryStream(bytes);
            using var temporal = Image.FromStream(memoria);
            var nuevaImagen = new Bitmap(temporal);

            var anterior = _picQrDinamico.Image;
            _picQrDinamico.Image = nuevaImagen;
            anterior?.Dispose();

            _lblQrDinamicoEstado.Text = $"QR vigente. Se renueva en {qr.SegundosRestantes} s.";
            _lblQrDinamicoEstado.ForeColor = ColorExito;
        }
        catch (Exception ex)
        {
            _lblQrDinamicoEstado.Text = "QR no disponible: " + ex.Message;
            _lblQrDinamicoEstado.ForeColor = ColorError;
        }
        finally
        {
            _actualizandoQrDinamico = false;
        }
    }

    private void RealtimeClient_MarcacionRegistrada(ChecadorNotificacionDto notificacion)
    {
        if (InvokeRequired)
        {
            BeginInvoke(new Action(() => RealtimeClient_MarcacionRegistrada(notificacion)));
            return;
        }

        string tipo = TipoEventoItem.NombreDe(notificacion.TipoEvento);
        string hora = notificacion.FechaHora.ToString("HH:mm:ss");

        MostrarConfirmacion(
            ConfirmacionTipo.Exito,
            "Checado móvil registrado",
            notificacion.NombreEmpleado ?? "Empleado",
            $"{tipo} · {hora}");

        _lblEstado.Text = $"{DateTime.Now:HH:mm:ss} · {notificacion.NombreEmpleado} · {tipo} · {notificacion.Origen}";
    }

    private async Task EjecutarScannerAsync(string script)
    {
        if (!_webViewInicializado || _webView.CoreWebView2 is null)
            return;

        try
        {
            await _webView.ExecuteScriptAsync(script);
        }
        catch
        {
            // Si la página aún no está lista, el siguiente evento ready reinicia el escáner.
        }
    }

    private async Task ProcesarCredencialAsync(string codigo, string origen)
    {
        if (string.IsNullOrWhiteSpace(codigo) || _procesando)
            return;

        DateTime ahora = DateTime.Now;
        if (string.Equals(codigo, _ultimoCodigo, StringComparison.Ordinal) &&
            (ahora - _ultimoCodigoAt).TotalSeconds < 4)
        {
            return;
        }

        _ultimoCodigo = codigo;
        _ultimoCodigoAt = ahora;
        _procesando = true;

        await EjecutarScannerAsync("window.checadorScanner && window.checadorScanner.setPaused(true)");

        string tipoEvento = (_cmbEvento.SelectedItem as TipoEventoItem)?.Codigo ?? "Entrada";
        string dispositivo = string.IsNullOrWhiteSpace(_txtDispositivo.Text)
            ? _settings.DispositivoId
            : _txtDispositivo.Text.Trim();

        try
        {
            var respuesta = await _apiClient.RegistrarAsync(codigo, tipoEvento, origen, dispositivo);

            if (respuesta.Exito)
            {
                string nombre = respuesta.NombreEmpleado ?? "Empleado";
                string tipoMostrado = TipoEventoItem.NombreDe(respuesta.TipoEvento ?? tipoEvento);
                string hora = (respuesta.FechaHora ?? DateTime.Now).ToString("HH:mm:ss");

                MostrarConfirmacion(
                    ConfirmacionTipo.Exito,
                    "Marcación registrada",
                    nombre,
                    $"{tipoMostrado} · {hora}");

                _lblEstado.Text = $"{DateTime.Now:HH:mm:ss} · {nombre} · {tipoMostrado} · {origen}";
            }
            else
            {
                MostrarConfirmacion(
                    ConfirmacionTipo.Advertencia,
                    "No se registró la marcación",
                    respuesta.Mensaje,
                    "Verifica la credencial, el tipo de evento o si ya existe una marcación igual.");

                _lblEstado.Text = $"{DateTime.Now:HH:mm:ss} · {respuesta.Mensaje}";
            }
        }
        catch (Exception ex)
        {
            MostrarConfirmacion(
                ConfirmacionTipo.Error,
                "Error de conexión",
                "No se pudo contactar al servidor.",
                ex.Message);

            _lblEstado.Text = $"{DateTime.Now:HH:mm:ss} · Error de conexión: {ex.Message}";
        }
        finally
        {
            await Task.Delay(1800);
            await EjecutarScannerAsync("window.checadorScanner && window.checadorScanner.setPaused(false)");
            _procesando = false;
        }
    }

    private async void LectorBiometrico_HuellaCapturada(object? sender, HuellaCapturadaEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(e.CodigoCredencial))
            await ProcesarCredencialAsync(e.CodigoCredencial, "Biometrico");
    }

    private void MostrarConfirmacion(
        ConfirmacionTipo tipo,
        string titulo,
        string mensajePrincipal,
        string mensajeSecundario)
    {
        if (_confirmacion is not null && !_confirmacion.IsDisposed)
        {
            try
            {
                _confirmacion.Close();
            }
            catch
            {
                // Si ya se estaba cerrando, continuamos con la nueva confirmación.
            }
        }

        _confirmacion = new ConfirmacionForm(tipo, titulo, mensajePrincipal, mensajeSecundario);
        _confirmacion.Show();
    }

    private void MostrarVentana()
    {
        Show();
        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;

        Activate();
        BringToFront();
    }

    private sealed class MetodoEntradaItem
    {
        public string Codigo { get; }
        public string Nombre { get; }

        public MetodoEntradaItem(string codigo, string nombre)
        {
            Codigo = codigo;
            Nombre = nombre;
        }

        public override string ToString() => Nombre;
    }

    private sealed class TipoEventoItem
    {
        public string Codigo { get; }
        public string Nombre { get; }

        public TipoEventoItem(string codigo, string nombre)
        {
            Codigo = codigo;
            Nombre = nombre;
        }

        public override string ToString() => Nombre;

        public static string NombreDe(string? codigo) => codigo switch
        {
            "Entrada" => "Entrada",
            "SalidaComida" => "Salida a comer",
            "EntradaComida" => "Entrada de comer",
            "Salida" => "Salida",
            _ => codigo ?? string.Empty
        };
    }
}
