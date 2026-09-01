using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Flow.Launcher.Plugin.Pomodoro.UI;

/// <summary>
/// Interaction logic for FloatingWidget.xaml
/// </summary>
public partial class FloatingWidget : Window
{
    private readonly Engine _engine;
    private readonly Settings _settings;

    private static readonly SolidColorBrush WorkColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E53935"));
    private static readonly SolidColorBrush BreakColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50"));
    private static readonly SolidColorBrush PausedColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#757575"));

    private readonly string? _pluginDirectory;
    private readonly System.Windows.Threading.DispatcherTimer _uiTimer;

    /// <summary>
    /// Initializes a new instance of the <see cref="FloatingWidget"/> class.
    /// </summary>
    /// <param name="engine">Pomodoro engine</param>
    /// <param name="settings">Plugin settings</param>
    /// <param name="pluginDirectory">Directory of the plugin</param>
    public FloatingWidget(Engine engine, Settings settings, string? pluginDirectory = null)
    {
        InitializeComponent();
        _engine = engine;
        _settings = settings;
        _pluginDirectory = pluginDirectory;

        Opacity = Math.Clamp(_settings.WidgetOpacity, 0.3, 1.0);

        Loaded += OnLoaded;
        Closed += OnClosed;

        // Dispatcher timer running directly on WPF render loop for smooth real-time countdown updates
        _uiTimer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(200)
        };
        _uiTimer.Tick += (s, e) =>
        {
            if (IsVisible)
            {
                UpdateUI(_engine.GetTimeLeftInPhase(), _engine.GetCurrentPhase(), _engine.IsPaused);
            }
        };
        _uiTimer.Start();

        _engine.OnTick += (timeLeft, phase, isPaused) =>
        {
            Dispatcher.InvokeAsync(() => UpdateUI(timeLeft, phase, isPaused));
        };

        _engine.OnStateChanged += () =>
        {
            Dispatcher.InvokeAsync(() => UpdateUI(_engine.GetTimeLeftInPhase(), _engine.GetCurrentPhase(), _engine.IsPaused));
        };
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        LoadTomatoIcon();
        PositionWindow();
        UpdateUI(_engine.GetTimeLeftInPhase(), _engine.GetCurrentPhase(), _engine.IsPaused);
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _uiTimer.Stop();
    }

    private void LoadTomatoIcon()
    {
        try
        {
            string basePath = !string.IsNullOrEmpty(_pluginDirectory)
                ? _pluginDirectory
                : AppDomain.CurrentDomain.BaseDirectory;
            string iconPath = System.IO.Path.Combine(basePath, "Images", "icon.png");
            if (System.IO.File.Exists(iconPath))
            {
                var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(iconPath, UriKind.Absolute);
                bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                ImgTomato.Source = bitmap;
            }
        }
        catch
        {
            // Ignore icon loading error
        }
    }

    /// <summary>
    /// Positions the window on screen based on saved coordinates or bottom-right taskbar area.
    /// </summary>
    public void PositionWindow()
    {
        Rect workArea = SystemParameters.WorkArea;

        if (_settings.WidgetPositionX.HasValue && _settings.WidgetPositionY.HasValue)
        {
            double x = _settings.WidgetPositionX.Value;
            double y = _settings.WidgetPositionY.Value;

            // Ensure window is on-screen and not overlapping taskbar
            if (x >= workArea.Left && x <= workArea.Right - Width &&
                y >= workArea.Top && y <= workArea.Bottom - Height)
            {
                Left = x;
                Top = y;
                return;
            }
        }

        // Default position: Bottom-Right corner safely docked above the taskbar
        Left = Math.Max(workArea.Left, workArea.Right - Width - 24);
        Top = Math.Max(workArea.Top, workArea.Bottom - Height - 24);
    }

    /// <summary>
    /// Resets the widget to its default bottom-right position.
    /// </summary>
    public void ResetToDefaultPosition()
    {
        _settings.WidgetPositionX = null;
        _settings.WidgetPositionY = null;
        PositionWindow();
    }

    /// <summary>
    /// Updates the widget UI elements based on the current session status.
    /// </summary>
    /// <param name="timeLeft">Time remaining in current phase</param>
    /// <param name="phase">Current phase</param>
    /// <param name="isPaused">Whether the session is paused</param>
    public void UpdateUI(TimeSpan timeLeft, Engine.Phase phase, bool isPaused)
    {
        if (phase == Engine.Phase.INIT)
        {
            TimerDisplay.Text = $"{_settings.WorkDurationMinutes:D2}:00";
            PhaseBadgeText.Text = "READY";
            PhaseBadgeBorder.Background = PausedColor;
            ProgressBarFill.Fill = PausedColor;
            ProgressBarFill.Width = 0;
            BtnPlayPause.Content = "▶";
            BtnPlayPause.ToolTip = "Start session";
            BtnSkip.IsEnabled = false;
            BtnStop.IsEnabled = false;
            return;
        }

        BtnSkip.IsEnabled = true;
        BtnStop.IsEnabled = true;

        TimerDisplay.Text = $"{timeLeft.Minutes:D2}:{timeLeft.Seconds:D2}";

        SolidColorBrush phaseColor = phase == Engine.Phase.WORK ? WorkColor : BreakColor;
        string phaseTitle = phase == Engine.Phase.WORK ? "WORK" : "BREAK";

        if (isPaused)
        {
            PhaseBadgeText.Text = $"{phaseTitle} (PAUSED)";
            PhaseBadgeBorder.Background = PausedColor;
            ProgressBarFill.Fill = PausedColor;
            BtnPlayPause.Content = "▶";
            BtnPlayPause.ToolTip = "Resume session";
        }
        else
        {
            PhaseBadgeText.Text = phaseTitle;
            PhaseBadgeBorder.Background = phaseColor;
            ProgressBarFill.Fill = phaseColor;
            BtnPlayPause.Content = "⏸";
            BtnPlayPause.ToolTip = "Pause session";
        }

        double totalWidth = ActualWidth > 20 ? ActualWidth - 20 : 190;
        double progress = _engine.GetPhaseProgressFraction();
        ProgressBarFill.Width = Math.Max(0, totalWidth * progress);
    }

    private void OnWindowMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            try
            {
                DragMove();
            }
            catch
            {
                // Ignore DragMove exception on quick click
            }
        }
    }

    private void OnWindowLocationChanged(object? sender, EventArgs e)
    {
        if (IsLoaded)
        {
            _settings.WidgetPositionX = Left;
            _settings.WidgetPositionY = Top;
        }
    }

    private void OnPlayPauseClicked(object sender, RoutedEventArgs e)
    {
        if (!_engine.IsRunning || _engine.GetCurrentPhase() == Engine.Phase.INIT)
        {
            _engine.StartSession();
        }
        else if (_engine.IsPaused)
        {
            _engine.StartSession();
        }
        else
        {
            _engine.PauseSession();
        }
    }

    private void OnSkipClicked(object sender, RoutedEventArgs e)
    {
        _engine.SkipPhase();
    }

    private void OnStopClicked(object sender, RoutedEventArgs e)
    {
        _engine.StopSession();
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e)
    {
        _settings.ShowFloatingWidget = false;
        Hide();
    }
}
