using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Screen = System.Windows.Forms.Screen;

namespace QuickClock;

public partial class SettingsWindow : Window
{
    private static readonly string[] Anchors =
    {
        "Top left", "Top center", "Top right",
        "Middle left", "Center", "Middle right",
        "Bottom left", "Bottom center", "Bottom right"
    };

    public event Action<ClockSettings>? Changed;
    public event Action<bool>? MoveRequested;
    public event Action? ReplayRequested;
    private bool moving;
    private ClockSettings current = new();
    private bool updating;

    public SettingsWindow(ClockSettings initial, bool preview)
    {
        InitializeComponent();
        SettingsScroll.MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 54);
        new DotClock(SampleDots).Render("09:41");
        if (preview) Subtitle.Text = "Live preview · Changes won’t be saved";
        foreach (string anchor in Anchors)
        {
            var button = new RadioButton { Template = (ControlTemplate)FindResource("Anchor"), ToolTip = anchor };
            System.Windows.Automation.AutomationProperties.SetName(button, anchor);
            Positions.Children.Add(button);
        }
        BuildStyles();
        foreach (RadioButton font in Fonts.Children)
            font.Checked += (_, _) => Typeface.SelectedItem = font.Tag;
        foreach (var group in new[] { Positions, Formats })
            foreach (RadioButton button in group.Children)
                button.Checked += (_, _) => Refresh();
        KeyDown += (_, e) => { if (e.Key == Key.Escape && moving) MoveRequested?.Invoke(false); };
        Populate(initial);
    }

    private void SwitchPage(object sender, RoutedEventArgs e)
    {
        SettingsScroll.ScrollToTop();
        MoveRequested?.Invoke(false);
        bool customize = StylePage.Visibility != Visibility.Visible;
        StylePage.Visibility = customize ? Visibility.Visible : Visibility.Collapsed;
        PlacementPage.Visibility = customize ? Visibility.Collapsed : Visibility.Visible;
    }

    private void BuildStyles()
    {
        var names = System.Windows.Media.Fonts.SystemFontFamilies
            .Select(f => f.Source)
            .Concat(ClockStyle.All.Select(style => style.Font))
            .Where(name => name != "Dot Matrix").Distinct().OrderBy(name => name);
        Typeface.ItemsSource = names.Prepend("Dot Matrix").ToList();
        Typeface.SelectionChanged += (_, _) => Refresh();
        TimeSize.ValueChanged += SizeChangedByUser;
        DateSize.ValueChanged += SizeChangedByUser;
        foreach (var style in ClockStyle.All)
        {
            var sample = new StackPanel();
            var face = new Border
            {
                Background = style.Background, CornerRadius = new CornerRadius(style.Radius / 3),
                Width = 104, Height = 39
            };
            if (style.Font == "Dot Matrix")
            {
                var dots = new StackPanel { Orientation = Orientation.Horizontal };
                var matrix = new DotClock(dots);
                matrix.SetColors(style);
                matrix.Render("09:41");
                face.Child = new Viewbox { Child = dots, Margin = new Thickness(11, 6, 11, 6) };
            }
            else
            {
                face.Child = new TextBlock
                {
                    Text = "09:41", FontSize = 24, FontWeight = style.Weight,
                    Foreground = style.Foreground, FontFamily = new System.Windows.Media.FontFamily(style.Font),
                    VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center
                };
            }
            sample.Children.Add(face);
            sample.Children.Add(new TextBlock
            {
                Text = style.Name, FontSize = 12, Margin = new Thickness(0, 3, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            var button = new RadioButton { Content = sample, Tag = style };
            System.Windows.Automation.AutomationProperties.SetName(button, style.Name);
            button.Checked += (_, _) =>
            {
                if (updating) return;
                current = current with { Theme = style.Name };
                updating = true;
                Typeface.SelectedItem = style.Font;
                updating = false;
                Refresh();
            };
            Themes.Children.Add(button);
        }
    }

    private void Populate(ClockSettings value)
    {
        updating = true;
        current = value;
        LoadDisplays(Screen.AllScreens);
        for (int i = 0; i < Positions.Children.Count; i++)
            ((RadioButton)Positions.Children[i]).IsChecked = value.CustomX == null && i == value.Position;
        Scale.Value = value.Size;
        Typeface.SelectedItem = Typeface.Items.Contains(value.Font) ? value.Font : "Segoe UI";
        TimeSize.Value = value.TimeSize;
        DateSize.Value = value.DateSize;
        foreach (RadioButton item in Themes.Children)
            item.IsChecked = (ClockStyle)item.Tag == ClockStyle.Find(value.Theme);
        ((RadioButton)Formats.Children[value.TwelveHour ? 0 : 1]).IsChecked = true;
        updating = false;
        Refresh();
    }

    internal void SyncPosition(ClockSettings value) => Populate(value);

    private void LoadDisplays(Screen[] screens)
    {
        Displays.Children.Clear();

        DisplaySection.Visibility = screens.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
        bool usePrimary = !Array.Exists(screens, s => s.DeviceName == current.Display);
        foreach (var screen in screens)
        {
            var bounds = screen.Bounds;
            string number = screen.DeviceName.Split("DISPLAY")[^1];
            string title = $"Display {number}" + (screen.Primary ? " · Primary" : "");
            var button = new RadioButton
            {
                Content = title + Environment.NewLine + $"{bounds.Width} × {bounds.Height}",
                Height = 48, FontSize = 13, Tag = screen.DeviceName,
                IsChecked = screen.DeviceName == current.Display ||
                    (screen.Primary && usePrimary)
            };
            button.Checked += (_, _) => Refresh();
            Displays.Children.Add(button);
        }
        Displays.Columns = Math.Min(2, Math.Max(1, Displays.Children.Count));
    }

    private void ToggleMove(object sender, RoutedEventArgs e) => MoveRequested?.Invoke(!moving);

    internal void ShowMoveState(bool active)
    {
        moving = active;
        MoveLabel.Text = active ? "Cancel move" : "Move clock";
        PositionName.Text = active ? "Drag the clock now" :
            current.CustomX.HasValue ? "Custom" : Anchors[current.Position];
    }

    private static int Selection(Panel group)
    {
        for (int i = 0; i < group.Children.Count; i++)
            if (((RadioButton)group.Children[i]).IsChecked == true) return i;
        return -1;
    }

    private void Refresh()
    {
        if (updating) return;
        int position = Selection(Positions);
        if (Typeface.SelectedItem is not string font) return;
        int display = Selection(Displays);
        if (display < 0 || Selection(Formats) < 0) return;
        if (position >= 0)
            current = current with { Position = position, CustomX = null, CustomY = null };
        current = current with
        {
            Display = (string)((RadioButton)Displays.Children[display]).Tag,
            Size = (int)Scale.Value,
            Font = font,
            TimeSize = (int)TimeSize.Value,
            DateSize = (int)DateSize.Value,
            TwelveHour = Selection(Formats) == 0
        };
        Pin.Visibility = current.CustomX.HasValue ? Visibility.Visible : Visibility.Collapsed;
        Canvas.SetLeft(Pin, 4 + 124 * current.CustomX.GetValueOrDefault());
        Canvas.SetTop(Pin, 4 + 79 * current.CustomY.GetValueOrDefault());
        foreach (RadioButton button in Fonts.Children)
            button.IsChecked = (string)button.Tag == font;
        TimeLabel.Text = current.TimeSize.ToString();
        DateLabel.Text = current.DateSize.ToString();
        ShowMoveState(moving);
        Percent.Text = $"{Scale.Value:0}%";
        Changed?.Invoke(current);
    }

    private void SizeChangedByUser(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (IsInitialized) Refresh();
    }

    private void DragHeader(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void Reset(object sender, RoutedEventArgs e) => Populate(new());
    private void Replay(object sender, RoutedEventArgs e) => ReplayRequested?.Invoke();
    private void Finish(object sender, RoutedEventArgs e) => Close();
}
