using System.Drawing;
using System.Windows.Forms;

namespace BasicCrm.Host.Desktop;

/// <summary>
/// O executável não tem janela própria: a tela é o navegador. O ícone perto do relógio é o jeito de
/// reabrir a tela e de fechar o programa.
/// </summary>
public sealed class TrayIcon(IHostApplicationLifetime lifetime, string appUrl) : IHostedService
{
    private static readonly TimeSpan IconRemovalTimeout = TimeSpan.FromSeconds(2);

    private Thread? uiThread;
    private ApplicationContext? context;
    private SynchronizationContext? uiContext;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        uiThread = new Thread(RunMessageLoop) { IsBackground = true, Name = "TrayIcon" };
        uiThread.SetApartmentState(ApartmentState.STA);
        uiThread.Start();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        uiContext?.Post(_ => context?.ExitThread(), null);
        uiThread?.Join(IconRemovalTimeout);
        return Task.CompletedTask;
    }

    private void RunMessageLoop()
    {
        using var iconStream = EmbeddedAssets.OpenIcon();
        using var icon = new Icon(iconStream);
        using var menu = new ContextMenuStrip();
        menu.Items.Add("Abrir o Basic CRM", null, (_, _) => Browser.Open(appUrl));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Sair", null, (_, _) => lifetime.StopApplication());

        using var notifyIcon = new NotifyIcon { Icon = icon, Text = "Basic CRM", ContextMenuStrip = menu, Visible = true };
        notifyIcon.DoubleClick += (_, _) => Browser.Open(appUrl);

        context = new ApplicationContext();
        uiContext = new WindowsFormsSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(uiContext);
        Application.Run(context);
        notifyIcon.Visible = false;
    }
}
