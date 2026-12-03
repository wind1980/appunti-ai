using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace MeNoter;

/// <summary>
/// Finestrella sempre in primo piano per scrivere un appunto al volo durante la call (Ctrl+Alt+N):
/// Invio salva, Esc annulla. Il minuto è quello in cui si è aperta.
/// </summary>
public class QuickNoteWindow : Window
{
    public string NoteText => _box.Text.Trim();
    public bool UseInAi => _ai.IsChecked == true;

    private readonly TextBox _box;
    private readonly CheckBox _ai;

    public QuickNoteWindow(string minute)
    {
        Title = "Appunto – MeNoter";
        Width = 520;
        SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.ToolWindow;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = (Brush)Application.Current.FindResource("Background");
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = $"📝  Appunto al minuto {minute}", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) });
        _box = new TextBox
        {
            Style = (Style)Application.Current.FindResource("Field"),
            Tag = "Scrivi e premi Invio (Maiusc+Invio per andare a capo)",
            AcceptsReturn = false,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 40,
        };
        panel.Children.Add(_box);
        _ai = new CheckBox { Content = "Usa nelle elaborazioni AI (riassunti, mappe…)", IsChecked = true, Margin = new Thickness(4, 10, 0, 0) };
        panel.Children.Add(_ai);
        panel.Children.Add(new TextBlock
        {
            Text = "Invio salva · Esc annulla",
            Style = (Style)Application.Current.FindResource("Hint"),
            Margin = new Thickness(4, 6, 0, 0),
        });
        Content = panel;

        _box.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                var i = _box.CaretIndex;
                _box.Text = _box.Text.Insert(i, Environment.NewLine);
                _box.CaretIndex = i + Environment.NewLine.Length;
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                DialogResult = NoteText.Length > 0;
                e.Handled = true;
            }
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) DialogResult = false;
        };
        Loaded += (_, _) =>
        {
            Activate();
            _box.Focus();
        };
    }
}

/// <summary>Breve conferma in basso a destra dello schermo (es. «Screenshot aggiunto al minuto 12:34»).</summary>
public class Toast : Window
{
    public static void Show(string text)
    {
        var t = new Toast(text);
        t.Show();
    }

    private Toast(string text)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        Content = new Border
        {
            Background = (Brush)Application.Current.FindResource("HeroGradient"),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(18, 12, 18, 12),
            Child = new TextBlock { Text = text, Foreground = Brushes.White, FontFamily = new FontFamily("Segoe UI"), FontSize = 14, FontWeight = FontWeights.SemiBold },
        };
        Loaded += (_, _) =>
        {
            var area = SystemParameters.WorkArea;
            Left = area.Right - ActualWidth - 24;
            Top = area.Bottom - ActualHeight - 24;
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Close();
        };
        timer.Start();
    }
}

/// <summary>
/// Dopo uno screenshot: anteprima e commento facoltativo (es. «partecipanti»), che dice a Claude cosa ricavarne.
/// Lo screenshot è già salvato: Invio salva il commento, Esc lo lascia senza.
/// </summary>
public class ScreenshotCommentWindow : Window
{
    public string Comment => _box.Text.Trim();

    private readonly TextBox _box;

    private static readonly string[] Suggestions = { "Partecipanti", "Slide", "Agenda", "Dati e numeri", "Decisioni", "Da fare" };

    public ScreenshotCommentWindow(string imagePath, string minute, string? initial)
    {
        Title = "Screenshot – MeNoter";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.ToolWindow;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = (Brush)Application.Current.FindResource("Background");
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = $"🖼  Screenshot salvato al minuto {minute}", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) });
        try
        {
            var bmp = new System.Windows.Media.Imaging.BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(imagePath);
            bmp.DecodePixelWidth = 1000;
            bmp.EndInit();
            panel.Children.Add(new Image { Source = bmp, MaxHeight = 220, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) });
        }
        catch
        {
        }
        panel.Children.Add(new TextBlock { Text = "Commento (facoltativo): cosa contiene e cosa deve ricavarne Claude", Style = (Style)Application.Current.FindResource("Hint"), Margin = new Thickness(2, 0, 0, 6) });
        _box = new TextBox
        {
            Style = (Style)Application.Current.FindResource("Field"),
            Tag = "es. partecipanti · slide con i costi · decisioni prese",
            Text = initial ?? "",
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 40,
        };
        panel.Children.Add(_box);
        var chips = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        foreach (var s in Suggestions)
        {
            var b = new Button { Content = s, Style = (Style)Application.Current.FindResource("Ghost"), Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(10, 4, 10, 4) };
            b.Click += (_, _) =>
            {
                _box.Text = _box.Text.Trim().Length == 0 ? s.ToLowerInvariant() : _box.Text.TrimEnd() + ", " + s.ToLowerInvariant();
                _box.CaretIndex = _box.Text.Length;
                _box.Focus();
            };
            chips.Children.Add(b);
        }
        panel.Children.Add(chips);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0) };
        var skip = new Button { Content = "Senza commento", Style = (Style)Application.Current.FindResource("Ghost"), Margin = new Thickness(0, 0, 8, 0) };
        skip.Click += (_, _) => DialogResult = false;
        var ok = new Button { Content = "Salva", Style = (Style)Application.Current.FindResource("Primary"), IsDefault = true };
        ok.Click += (_, _) => DialogResult = true;
        buttons.Children.Add(skip);
        buttons.Children.Add(ok);
        panel.Children.Add(buttons);
        panel.Children.Add(new TextBlock { Text = "Invio salva · Esc senza commento", Style = (Style)Application.Current.FindResource("Hint"), Margin = new Thickness(2, 6, 0, 0) });
        Content = panel;

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) DialogResult = false;
        };
        Loaded += (_, _) =>
        {
            Activate();
            _box.Focus();
            _box.CaretIndex = _box.Text.Length;
        };
    }
}
