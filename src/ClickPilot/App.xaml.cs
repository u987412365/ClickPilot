using System.Windows;
using ClickPilot.Services;
using ClickPilot.Views;

namespace ClickPilot;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--record-cursor", ..])
        {
            Shutdown(Interop.RecordingCursor.Run(e.Args));
            return;
        }
        if (e.Args is ["--apply-update", ..])
        {
            try { await Task.Run(() => UpdateInstaller.Apply(e.Args)); }
            catch (Exception)
            {
                MessageBox.Show("업데이트를 완료하지 못했습니다. 기존 실행 파일과 백업을 확인하세요.", "ClickPilot 업데이트");
            }
            Shutdown();
            return;
        }
        var store = UserDataStore.Open();
        var data = await Task.Run(store.Load);
        MainWindow = new MainWindow(store, data.Settings);
        MainWindow.Show();
        if (e.Args is ["--updated", var key])
        {
            try { UpdateInstaller.Confirm(key); }
            catch (WaitHandleCannotBeOpenedException) { }
        }
    }
}
