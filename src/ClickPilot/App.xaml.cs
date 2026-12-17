using System.Windows;
using ClickPilot.Services;
using ClickPilot.Views;

namespace ClickPilot;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var store = UserDataStore.Open();
        var data = await Task.Run(store.Load);
        MainWindow = new MainWindow(store, data.Settings, data.Preset);
        MainWindow.Show();
    }
}
