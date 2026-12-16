using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using RDPManager.App.ViewModels;
using RDPManager.App.Views;
using RDPManager.Core.Launching;
using RDPManager.Core.Storage;

namespace RDPManager.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(
                    ConnectionStore.CreateDefault(),
                    RdpLauncherFactory.CreateForCurrentPlatform(),
                    HistoryStore.CreateDefault()),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
