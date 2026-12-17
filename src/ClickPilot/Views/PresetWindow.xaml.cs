using System.Windows;
using System.Windows.Controls;
using ClickPilot.ViewModels;

namespace ClickPilot.Views;

public partial class PresetWindow : Window
{
    private readonly MainViewModel model;

    internal PresetWindow(MainViewModel model, bool create)
    {
        InitializeComponent();
        this.model = model;
        Heading.Text = create ? "새 프리셋" : "프리셋 관리";
        Input.Text = create ? AvailableName("새 프리셋") : model.Active.Name;
        if (create)
        {
            Actions.Visibility = Visibility.Collapsed;
            Apply.Tag = "new";
            Apply.Content = "프리셋 만들기";
        }
        Loaded += (_, _) => { Input.Focus(); Input.SelectAll(); };
    }

    private string AvailableName(string basis)
    {
        string name = basis;
        for (int i = 2; model.PresetNames.Contains(name, StringComparer.OrdinalIgnoreCase); i++)
            name = $"{basis} {i}";
        return name;
    }

    private void Choose(object sender, RoutedEventArgs e)
    {
        var action = (string)((Button)sender).Tag;
        var name = Input.Text.Trim();
        if (action == "copy" && name == model.Active.Name)
            name = AvailableName(name[..Math.Min(26, name.Length)] + " 복사본");
        if (action == "delete" && MessageBox.Show(this, $"‘{model.Active.Name}’ 프리셋과 좌표를 삭제할까요?",
            "프리셋 삭제", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try
        {
            model.ChangePreset(action, name);
            DialogResult = true;
        }
        catch (InvalidOperationException ex) { MessageBox.Show(this, ex.Message, Title); }
    }
}
