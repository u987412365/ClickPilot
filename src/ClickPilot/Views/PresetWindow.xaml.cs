using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClickPilot.ViewModels;

namespace ClickPilot.Views;

public partial class PresetWindow : Window
{
    private readonly MainViewModel model;
    private readonly Func<Task<bool>> flush;
    private readonly bool createOnly;
    private bool refreshing;

    internal PresetWindow(MainViewModel model, bool create, Func<Task<bool>> flush)
    {
        InitializeComponent();
        DataContext = this.model = model;
        this.flush = flush;
        createOnly = create;
        if (create) ShowName("new");
        else RefreshList();
    }

    private void RefreshList()
    {
        refreshing = true;
        try
        {
            Heading.Text = Title = "프리셋 관리";
            Naming.Visibility = Visibility.Collapsed;
            Manager.Visibility = Visibility.Visible;
            var names = model.PresetNames;
            Count.Text = $"프리셋 {names.Length}개  ·  선택 시 적용";
            Presets.ItemsSource = names;
            Presets.SelectedIndex = model.PresetIndex;
            Presets.ScrollIntoView(Presets.SelectedItem);
            Up.IsEnabled = model.PresetIndex > 0;
            Down.IsEnabled = model.PresetIndex < names.Length - 1;
            Delete.IsEnabled = Sort.IsEnabled = names.Length > 1;
        }
        finally { refreshing = false; }
    }

    private async void SelectPreset(object sender, SelectionChangedEventArgs e)
    {
        int index = Presets.SelectedIndex;
        if (refreshing || index < 0 || index == model.PresetIndex) return;
        Manager.IsEnabled = false;
        try
        {
            bool saved = await flush();
            if (!IsVisible) return;
            if (saved) model.ChangePreset("select", index: index);
            else MessageBox.Show(this, "저장에 실패해 이전 선택을 유지합니다.", Title);
            RefreshList();
        }
        finally { Manager.IsEnabled = true; }
    }

    private void BeginName(object sender, RoutedEventArgs e) => ShowName((string)((Button)sender).Tag);

    private void ShowName(string action)
    {
        Manager.Visibility = Visibility.Collapsed;
        Naming.Visibility = Visibility.Visible;
        var current = model.Active.Name;
        Heading.Text = Title = action switch { "new" => "새 프리셋", "copy" => "프리셋 복제", _ => "프리셋 이름 변경" };
        Prompt.Text = action == "copy" ? $"‘{current}’ 복제본의 이름" : "프리셋 이름 (1~40자)";
        Input.Text = action switch
        {
            "new" => AvailableName("새 프리셋"),
            "copy" => AvailableName(current[..Math.Min(26, current.Length)] + " 복사본"),
            _ => current
        };
        Apply.Tag = action;
        Apply.Content = action switch { "new" => "만들기", "copy" => "복제하기", _ => "이름 변경" };
        Dispatcher.InvokeAsync(() => { Input.Focus(); Input.SelectAll(); }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void CancelName(object sender, RoutedEventArgs e)
    {
        if (createOnly) Close();
        else RefreshList();
    }

    private string AvailableName(string basis)
    {
        string name = basis;
        var names = model.PresetNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (int i = 2; names.Contains(name); i++) name = $"{basis} {i}";
        return name;
    }

    private async void Change(object sender, RoutedEventArgs e)
    {
        var action = (string)((Button)sender).Tag;
        if (action == "delete" && MessageBox.Show(this, $"‘{model.Active.Name}’ 프리셋과 좌표를 삭제할까요?",
            "프리셋 삭제", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try
        {
            if (action is "delete" or "copy" or "new")
            {
                IsEnabled = false;
                bool saved = await flush();
                IsEnabled = true;
                if (!IsVisible) return;
                if (!saved) throw new InvalidOperationException("저장에 실패해 작업을 중단했습니다.");
            }
            model.ChangePreset(action, Input.Text);
            if (createOnly) DialogResult = true;
            else RefreshList();
        }
        catch (InvalidOperationException ex) { MessageBox.Show(this, ex.Message, Title); }
    }

    private void DragTitle(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }
}
