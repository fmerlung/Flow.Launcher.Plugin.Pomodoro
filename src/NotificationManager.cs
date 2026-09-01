using System;
using System.Threading;
using Microsoft.Toolkit.Uwp.Notifications;
using static Flow.Launcher.Plugin.Pomodoro.Engine;

namespace Flow.Launcher.Plugin.Pomodoro;

/// <summary>
/// Notification manager for displaying interactive Windows notifications to the user.
/// </summary>
public static class NotificationManager
{
    private static readonly Timer ClearTimer = new(ClearHistory, null, Timeout.Infinite, Timeout.Infinite);
    private static Engine? _engine;
    private static Settings? _settings;
    private static bool _isActivatedHandlerRegistered;

    /// <summary>
    /// Initializes the notification manager with engine and settings.
    /// </summary>
    /// <param name="engine">Pomodoro engine instance</param>
    /// <param name="settings">Plugin settings</param>
    public static void Initialize(Engine engine, Settings settings)
    {
        _engine = engine;
        _settings = settings;

        if (!_isActivatedHandlerRegistered)
        {
            _isActivatedHandlerRegistered = true;
            ToastNotificationManagerCompat.OnActivated += OnToastActivated;
        }
    }

    private static void OnToastActivated(ToastNotificationActivatedEventArgsCompat toastArgs)
    {
        if (string.IsNullOrEmpty(toastArgs.Argument) || _engine == null)
        {
            return;
        }

        string arg = toastArgs.Argument;
        if (arg.Contains("action=start"))
        {
            _engine.StartSession();
        }
        else if (arg.Contains("action=skip"))
        {
            _engine.SkipPhase();
        }
        else if (arg.Contains("action=pause"))
        {
            _engine.PauseSession();
        }
        else if (arg.Contains("action=stop"))
        {
            _engine.StopSession();
        }
    }

    /// <summary>
    /// Shows an interactive notification when a Pomodoro phase completes.
    /// </summary>
    /// <param name="newPhase">The new phase starting</param>
    /// <param name="durationMinutes">Duration in minutes of the new phase</param>
    public static void ShowPhaseCompleted(Phase newPhase, int durationMinutes)
    {
        if (_settings != null)
        {
            if (!_settings.EnableToastNotifications) return;
            // Suppress toast notifications if the floating widget is active and user opted for notifications only when widget is hidden
            if (_settings.NotifyOnlyWhenWidgetHidden && _settings.ShowFloatingWidget) return;
        }

        ClearHistory(null);

        string title;
        string body;
        string primaryButtonText;

        if (newPhase == Phase.BREAK)
        {
            title = "🍅 Pomodoro completed! Great job.";
            body = $"Time for a {durationMinutes}-minute break.";
            primaryButtonText = "☕ Start Break";
        }
        else
        {
            title = "☕ Break finished!";
            body = $"Ready for a {durationMinutes}-minute focus session?";
            primaryButtonText = "🍅 Start Focus";
        }

        var builder = new ToastContentBuilder()
            .AddHeader("pomodoro_phase", "🍅 Pomodoro Timer", "")
            .AddText(title)
            .AddText(body)
            .AddButton(new ToastButton(primaryButtonText, "action=start").SetBackgroundActivation())
            .AddButton(new ToastButton("⏭ Skip", "action=skip").SetBackgroundActivation())
            .AddButton(new ToastButton("⏹ Stop", "action=stop").SetBackgroundActivation());

        if (_settings?.EnableNotificationSound ?? true)
        {
            builder.AddAudio(new ToastAudio
            {
                Src = new Uri("ms-winsoundevent:Notification.Reminder")
            });
        }

        builder.Show();
        ClearTimer.Change(10 * 1000, Timeout.Infinite);
    }

    /// <summary>
    /// Shows a standard event notification (e.g. session started, paused, stopped).
    /// </summary>
    /// <param name="message">Message text</param>
    /// <param name="isImportant">If true, shown even when NotifyOnlyWhenWidgetHidden is enabled</param>
    public static void Show(string message, bool isImportant = false)
    {
        if (_settings != null)
        {
            if (!_settings.EnableToastNotifications) return;
            if (!isImportant && _settings.NotifyOnlyWhenWidgetHidden && _settings.ShowFloatingWidget) return;
        }

        ClearHistory(null);

        var builder = new ToastContentBuilder()
            .AddHeader("pomodoro_notification", "🍅 Pomodoro", "")
            .AddText(message);

        if (_settings?.EnableNotificationSound ?? true)
        {
            builder.AddAudio(new ToastAudio
            {
                Src = new Uri("ms-winsoundevent:Notification.Default")
            });
        }

        builder.Show();
        ClearTimer.Change(3 * 1000, Timeout.Infinite);
    }

    /// <summary>
    /// Shows a notification with the remaining time left and a visual progress bar.
    /// </summary>
    /// <param name="data">Data object with the session status information</param>
    public static void ShowStatus(StatusNotificationData data)
    {
        ClearHistory(null);

        string timeElapsedString = $"{data.TimeElapsedInPhase.Minutes:D2}:{data.TimeElapsedInPhase.Seconds:D2}";
        string phaseDurationString = $"{(data.CurrentPhaseDurationSeconds / 60):D2}:{(data.CurrentPhaseDurationSeconds % 60):D2}";
        string statusString = data.IsPaused ? "PAUSED " : "";
        string phaseLabel = data.CurrentPhase == Phase.WORK ? "⚙ WORK" : "☕ BREAK";

        new ToastContentBuilder()
            .AddText("🍅 Pomodoro Timer")
            .AddProgressBar(
                title: "Session progress",
                value: data.CurrentPhaseDurationSeconds > 0 ? (double)data.TimeElapsedInPhase.TotalSeconds / data.CurrentPhaseDurationSeconds : 0.0,
                valueStringOverride: $"{timeElapsedString} / {phaseDurationString}",
                status: $"{statusString}{phaseLabel}"
            )
            .Show();

        ClearTimer.Change(5 * 1000, Timeout.Infinite);
    }

    private static void ClearHistory(object? state)
    {
        try
        {
            ToastNotificationManagerCompat.History.Clear();
        }
        catch
        {
            // Ignore notification cleanup errors
        }
    }
}