using System.Windows.Threading;
using ClickPilot.Models;
using ClickPilot.ViewModels;

namespace ClickPilot.Services;

// UI 스레드에서 불변 사본을 만들고 파일 작업은 한 번에 하나씩 실행한다.
internal sealed class AutoSave(UserDataStore store, MainViewModel model, ClickPreset initial)
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private ClickPreset preset = initial;
    private AppSettings settings = new();
    private Task<bool>? writing;
    private int revision;

    public void Start()
    {
        timer.Tick += OnTick;
        model.Edited += Schedule;
        Schedule();
    }

    public void Move(WindowBounds bounds)
    {
        settings = settings with { MainWindow = bounds };
        Schedule();
    }

    private void Schedule()
    {
        preset = model.Capture(preset);
        settings = settings with
        {
            Pinned = model.Pinned,
            HideOnStart = model.HideOnStart,
            ShowOnStop = model.ShowOnStop
        };
        revision++;
        model.SaveStatus = "저장 중…";
        timer.Stop();
        timer.Start();
    }

    private async void OnTick(object? sender, EventArgs args) => await FlushAsync();

    public Task<bool> FlushAsync()
    {
        timer.Stop();
        if (writing is not { IsCompleted: false }) writing = WriteLatestAsync();
        return writing;
    }

    private async Task<bool> WriteLatestAsync()
    {
        while (true)
        {
            var version = revision;
            var options = settings;
            var current = preset;
            bool success = await Task.Run(() => store.Save(options, current));
            if (version != revision) continue;
            model.SaveStatus = store.Blocked ? "설정 파일 확인 필요"
                : !success ? "자동 저장 실패"
                : model.HasError ? "유효한 값만 저장됨"
                : store.Recovered ? "백업 복구 후 저장됨" : "자동 저장됨";
            return success;
        }
    }

    public void Stop()
    {
        timer.Stop();
        timer.Tick -= OnTick;
        model.Edited -= Schedule;
    }
}
