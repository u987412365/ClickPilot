using System.ComponentModel;
using System.Windows.Input;
using ClickPilot.Models;
using ClickPilot.Services;

namespace ClickPilot.ViewModels;

internal sealed class PointEditor : INotifyPropertyChanged
{
    private readonly MainViewModel model;
    private readonly IMouseInput mouse;
    public ClickPoint[] Points => model.Points;
    public sealed record Row(int Number, ClickPoint Point);
    public Row[] Rows => Points.Select((point, i) => new Row(i + 1, point)).ToArray();
    public string[] Buttons => ["기본", .. model.Buttons];
    public string X { get; set; } = "";
    public string Y { get; set; } = "";
    public string Delay { get; set; } = "";
    public int Button { get; set; }
    public string? Error { get; private set; }
    public ICommand Edit { get; }
    public int Index
    {
        get;
        set
        {
            field = value;
            if (value < 0 || value >= Points.Length) return;
            var point = Points[value];
            X = point.X.ToString();
            Y = point.Y.ToString();
            Delay = point.DelayMs?.ToString() ?? "";
            Button = (point.Button ?? -1) + 1;
            foreach (var name in new[] { nameof(X), nameof(Y), nameof(Delay), nameof(Button) })
                PropertyChanged?.Invoke(this, new(name));
        }
    } = -1;

    public PointEditor(MainViewModel model, IMouseInput mouse)
    {
        this.model = model;
        this.mouse = mouse;
        Edit = new RelayCommand(parameter =>
        {
            try { Error = Apply(parameter as string); }
            catch (InvalidOperationException ex) { Error = ex.Message; }
            PropertyChanged?.Invoke(this, new(nameof(Error)));
        });
    }

    private string? Apply(string? action)
    {
        var list = Points.ToList();
        int index = Index;
        if (action is not ("add" or "clear" or "preview") && (index < 0 || index >= list.Count))
            return "목록에서 좌표를 선택하세요.";
        switch (action)
        {
            case "add":
            case "replace":
            case "preview":
                if (!int.TryParse(X, out int x) || !int.TryParse(Y, out int y)) return "X와 Y에 정수를 입력하세요.";
                int? delay = string.IsNullOrWhiteSpace(Delay) ? null : int.TryParse(Delay, out int ms) ? ms : -1;
                var point = new ClickPoint(x, y, Button == 0 ? null : Button - 1, delay);
                if (!point.IsValid()) return "좌표 범위 또는 대기 시간(1~359999999ms)을 확인하세요.";
                if (action == "preview") { mouse.Move(x, y); return null; }
                if (action == "add") { index = list.Count; list.Add(point); }
                else list[index] = point;
                break;
            case "delete": list.RemoveAt(index); break;
            case "clear": list.Clear(); break;
            case "up":
            case "down":
                int next = index + (action == "up" ? -1 : 1);
                if (next < 0 || next >= list.Count) return null;
                (list[index], list[next]) = (list[next], list[index]);
                index = next;
                break;
            default: return null;
        }
        model.ReplacePoints([.. list]);
        PropertyChanged?.Invoke(this, new(nameof(Points)));
        PropertyChanged?.Invoke(this, new(nameof(Rows)));
        Index = Math.Min(index, list.Count - 1);
        PropertyChanged?.Invoke(this, new(nameof(Index)));
        return null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
