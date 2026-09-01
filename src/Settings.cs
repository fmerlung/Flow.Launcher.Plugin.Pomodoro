namespace Flow.Launcher.Plugin.Pomodoro;

/// <summary>
/// Settings for the Pomodoro plugin.
/// </summary>
public class Settings
{
    /// <summary>
    /// Indicates whether to show the floating overlay widget.
    /// </summary>
    public bool ShowFloatingWidget { get; set; } = true;

    /// <summary>
    /// Opacity of the floating widget (0.3 to 1.0).
    /// </summary>
    public double WidgetOpacity { get; set; } = 0.95;

    /// <summary>
    /// Saved X position of the floating widget.
    /// </summary>
    public double? WidgetPositionX { get; set; } = null;

    /// <summary>
    /// Saved Y position of the floating widget.
    /// </summary>
    public double? WidgetPositionY { get; set; } = null;

    /// <summary>
    /// Work phase duration in minutes.
    /// </summary>
    public int WorkDurationMinutes { get; set; } = 25;

    /// <summary>
    /// Break phase duration in minutes.
    /// </summary>
    public int BreakDurationMinutes { get; set; } = 5;

    /// <summary>
    /// Indicates whether Windows toast notifications are enabled.
    /// </summary>
    public bool EnableToastNotifications { get; set; } = true;

    /// <summary>
    /// Indicates whether sound should play on notifications.
    /// </summary>
    public bool EnableNotificationSound { get; set; } = true;

    /// <summary>
    /// When true, notifications are ONLY shown when the floating widget is hidden/inactive.
    /// </summary>
    public bool NotifyOnlyWhenWidgetHidden { get; set; } = true;
}


