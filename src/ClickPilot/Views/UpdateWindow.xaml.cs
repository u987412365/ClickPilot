using System.ComponentModel;
using System.IO;
using System.Windows;
using ClickPilot.Services;

namespace ClickPilot.Views;

public partial class UpdateWindow : Window
{
    private readonly ReleaseInfo release;
    private readonly AutoSave save;
    private CancellationTokenSource? pending;

    internal UpdateWindow(ReleaseInfo release, AutoSave save)
    {
        InitializeComponent();
        this.release = release;
        this.save = save;
        Versions.Text = $"현재 v{ReleaseClient.Current.ToString(3)}   →   최신 v{release.Version}    ·    {release.Size / 1048576d:F1} MB";
        Notes.Text = release.Notes;
    }

    private void Cancel(object sender, RoutedEventArgs e)
    {
        if (pending != null) pending.Cancel();
        else Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (pending != null) { e.Cancel = true; pending.Cancel(); }
        base.OnClosing(e);
    }

    private async void Begin(object sender, RoutedEventArgs e)
    {
        if (pending != null) return;
        Install.IsEnabled = false;
        Later.Content = "취소";
        Status.Text = "설정 저장 중…";
        using var cancel = pending = new CancellationTokenSource();
        try
        {
            if (!await save.FlushAsync()) throw new InvalidOperationException("설정을 저장하지 못해 설치를 중단했습니다.");
            var progress = new Progress<int>(value =>
            {
                if (pending != cancel) return;
                Progress.Value = value;
                Status.Text = value < 100 ? $"다운로드 중  {value}%" : "무결성 검증 및 재시작 준비 중…";
                if (value == 100) Later.IsEnabled = false;
            });
            Status.Text = "다운로드 준비 중…";
            await Task.Run(() => UpdateInstaller.PrepareAsync(release, progress, cancel.Token));
            pending = null;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Status.Text = ex switch
            {
                OperationCanceledException => "다운로드가 취소되었거나 시간이 초과되었습니다.",
                UnauthorizedAccessException => "설치 폴더에 쓰기 권한이 없습니다.",
                InvalidDataException or InvalidOperationException => ex.Message,
                _ => "설치 준비 실패 · 네트워크, 쓰기 권한과 디스크 공간을 확인하세요."
            };
            Install.IsEnabled = Later.IsEnabled = true;
            Later.Content = "닫기";
            Progress.Value = 0;
        }
        finally { pending = null; }
    }
}
