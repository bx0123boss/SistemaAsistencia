using System.Drawing;
using System.Media;
using System.Windows.Forms;

namespace SistemaAsistencia.Checador.Forms;

public enum ConfirmacionTipo
{
    Exito,
    Advertencia,
    Error
}

/// <summary>
/// Ventana flotante (TopMost) que confirma visual y sonoramente una marcación.
/// </summary>
public class ConfirmacionForm : Form
{
    private readonly ConfirmacionTipo _tipo;
    private readonly System.Windows.Forms.Timer _timerCierre;

    public ConfirmacionForm(
        ConfirmacionTipo tipo,
        string titulo,
        string mensajePrincipal,
        string mensajeSecundario)
    {
        _tipo = tipo;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(470, 205);
        BackColor = ObtenerFondo(tipo);
        KeyPreview = true;
        DoubleBuffered = true;

        var acento = new Panel
        {
            Dock = DockStyle.Left,
            Width = 10,
            BackColor = ObtenerAcento(tipo)
        };

        var icono = new Label
        {
            Text = ObtenerIcono(tipo),
            Font = new Font("Segoe UI", 27f, FontStyle.Bold),
            ForeColor = ObtenerAcento(tipo),
            Location = new Point(32, 46),
            AutoSize = true
        };

        var lblTitulo = new Label
        {
            Text = titulo,
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            Location = new Point(108, 34),
            AutoSize = true
        };

        var lblMensaje = new Label
        {
            Text = mensajePrincipal,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            Location = new Point(108, 78),
            Size = new Size(330, 44)
        };

        var lblDetalle = new Label
        {
            Text = mensajeSecundario,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(71, 85, 105),
            Location = new Point(108, 125),
            Size = new Size(330, 46)
        };

        var lblCerrar = new Label
        {
            Text = "Haz clic para cerrar",
            Font = new Font("Segoe UI", 8f),
            ForeColor = Color.FromArgb(148, 163, 184),
            Location = new Point(108, 180),
            AutoSize = true
        };

        Controls.AddRange(new Control[]
        {
            icono,
            lblTitulo,
            lblMensaje,
            lblDetalle,
            lblCerrar,
            acento
        });

        // Cualquier clic cierra la confirmación.
        Click += (_, _) => Close();
        foreach (Control control in Controls)
            control.Click += (_, _) => Close();

        _timerCierre = new System.Windows.Forms.Timer { Interval = 4500 };
        _timerCierre.Tick += (_, _) =>
        {
            _timerCierre.Stop();
            Close();
        };
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _timerCierre.Start();
        ReproducirSonido();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timerCierre.Stop();
        _timerCierre.Dispose();
        base.OnFormClosed(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
            Close();

        base.OnKeyDown(e);
    }

    private void ReproducirSonido()
    {
        try
        {
            switch (_tipo)
            {
                case ConfirmacionTipo.Exito:
                    SystemSounds.Asterisk.Play();
                    break;
                case ConfirmacionTipo.Advertencia:
                    SystemSounds.Exclamation.Play();
                    break;
                default:
                    SystemSounds.Hand.Play();
                    break;
            }
        }
        catch
        {
            // Si el equipo no tiene sonido, la confirmación visual sigue funcionando.
        }
    }

    private static Color ObtenerFondo(ConfirmacionTipo tipo) => tipo switch
    {
        ConfirmacionTipo.Exito => Color.FromArgb(236, 253, 245),
        ConfirmacionTipo.Advertencia => Color.FromArgb(255, 251, 235),
        _ => Color.FromArgb(254, 242, 242)
    };

    private static Color ObtenerAcento(ConfirmacionTipo tipo) => tipo switch
    {
        ConfirmacionTipo.Exito => Color.FromArgb(16, 185, 129),
        ConfirmacionTipo.Advertencia => Color.FromArgb(245, 158, 11),
        _ => Color.FromArgb(239, 68, 68)
    };

    private static string ObtenerIcono(ConfirmacionTipo tipo) => tipo switch
    {
        ConfirmacionTipo.Exito => "✓",
        ConfirmacionTipo.Advertencia => "!",
        _ => "✕"
    };
}
