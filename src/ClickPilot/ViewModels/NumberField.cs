using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;

namespace ClickPilot.ViewModels;

public sealed class NumberField(string name, string unit, int initial, int minimum, int maximum)
    : INotifyPropertyChanged
{
    public string Name => name;
    public string Unit => unit;
    public string Hint => $"{name} ({minimum}~{maximum})";
    public int? Value => int.TryParse(Text, NumberStyles.None, CultureInfo.InvariantCulture, out int value)
        && value >= minimum && value <= maximum ? value : null;
    public bool Invalid => Value is null;

    public string Text
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Invalid)));
            PropertyChanged?.Invoke(this, new(nameof(Text)));
        }
    } = initial.ToString(CultureInfo.InvariantCulture);

    private ICommand? step;
    public ICommand Step => step ??= new RelayCommand(direction =>
    {
        int delta = direction as string == "+" ? 1 : -1;
        Text = (Value is int value ? Math.Clamp(value + delta, minimum, maximum) : minimum)
            .ToString(CultureInfo.InvariantCulture);
    });

    public event PropertyChangedEventHandler? PropertyChanged;
}
