using System;
using System.Windows;
using System.Windows.Controls;

namespace Flow.Launcher.Plugin.Pomodoro.UI;

/// <summary>
/// Interaction logic for SettingControl.xaml
/// </summary>
public partial class SettingControl : UserControl
{
    private readonly Settings _settings;
    private readonly Engine _engine;
    private readonly Action _onSettingsUpdated;
    private readonly Action _onResetWidgetPosition;
    private bool _isInitializing = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingControl"/> class.
    /// </summary>
    /// <param name="settings">Plugin settings</param>
    /// <param name="engine">Pomodoro engine</param>
    /// <param name="onSettingsUpdated">Callback when settings are updated</param>
    /// <param name="onResetWidgetPosition">Callback to reset widget position</param>
    public SettingControl(Settings settings, Engine engine, Action onSettingsUpdated, Action onResetWidgetPosition)
    {
        InitializeComponent();
        _settings = settings;
        _engine = engine;
        _onSettingsUpdated = onSettingsUpdated;
        _onResetWidgetPosition = onResetWidgetPosition;

        LoadSettings();
        _isInitializing = false;
    }

    private void LoadSettings()
    {
        CbShowFloatingWidget.IsChecked = _settings.ShowFloatingWidget;
        SliderOpacity.Value = _settings.WidgetOpacity;
        TxtOpacityValue.Text = $"{(int)(_settings.WidgetOpacity * 100)}%";
        CbEnableToastNotifications.IsChecked = _settings.EnableToastNotifications;
        CbNotifyOnlyWhenWidgetHidden.IsChecked = _settings.NotifyOnlyWhenWidgetHidden;
        CbEnableNotificationSound.IsChecked = _settings.EnableNotificationSound;

        TbWorkDuration.Text = _settings.WorkDurationMinutes.ToString();
        TbBreakDuration.Text = _settings.BreakDurationMinutes.ToString();
    }

    private void OnNotificationSettingChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;

        _settings.EnableToastNotifications = CbEnableToastNotifications.IsChecked ?? true;
        _settings.NotifyOnlyWhenWidgetHidden = CbNotifyOnlyWhenWidgetHidden.IsChecked ?? true;
        _settings.EnableNotificationSound = CbEnableNotificationSound.IsChecked ?? true;

        _onSettingsUpdated?.Invoke();
    }

    private void OnFloatingWidgetChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;

        _settings.ShowFloatingWidget = CbShowFloatingWidget.IsChecked ?? false;
        _onSettingsUpdated?.Invoke();
    }

    private void OnOpacityValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isInitializing) return;

        _settings.WidgetOpacity = SliderOpacity.Value;
        if (TxtOpacityValue != null)
        {
            TxtOpacityValue.Text = $"{(int)(SliderOpacity.Value * 100)}%";
        }

        _onSettingsUpdated?.Invoke();
    }

    private void OnDurationTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing) return;

        if (int.TryParse(TbWorkDuration.Text, out int workMin) && workMin > 0)
        {
            _settings.WorkDurationMinutes = workMin;
            _engine.SetPhaseDuration(Engine.Phase.WORK, workMin);
        }

        if (int.TryParse(TbBreakDuration.Text, out int breakMin) && breakMin > 0)
        {
            _settings.BreakDurationMinutes = breakMin;
            _engine.SetPhaseDuration(Engine.Phase.BREAK, breakMin);
        }

        _onSettingsUpdated?.Invoke();
    }

    private void OnResetWidgetPositionClicked(object sender, RoutedEventArgs e)
    {
        _onResetWidgetPosition?.Invoke();
    }
}
