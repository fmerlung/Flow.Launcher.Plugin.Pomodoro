using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace Flow.Launcher.Plugin.Pomodoro;

/// <summary>
/// The main engine for the Pomodoro timer.
/// </summary>
public class Engine
{
    /// <summary>
    /// Event fired every second while the timer is running, or when state changes.
    /// Parameters: (TimeSpan timeLeft, Phase currentPhase, bool isPaused)
    /// </summary>
    public event Action<TimeSpan, Phase, bool>? OnTick;

    /// <summary>
    /// Event fired when the phase changes (e.g. WORK -> BREAK or INIT).
    /// </summary>
    public event Action<Phase>? OnPhaseChanged;

    /// <summary>
    /// Event fired when the paused state changes.
    /// </summary>
    public event Action<bool>? OnPausedChanged;

    /// <summary>
    /// Event fired when a session starts.
    /// </summary>
    public event Action? OnSessionStarted;

    /// <summary>
    /// Event fired when a session stops.
    /// </summary>
    public event Action? OnSessionStopped;

    /// <summary>
    /// General event fired whenever any session state changes.
    /// </summary>
    public event Action? OnStateChanged;

    /// <summary>
    /// Action triggered when widget toggle is requested.
    /// </summary>
    public Action? ToggleWidgetAction { get; set; }

    /// <summary>
    /// Indicates whether a session is in progress.
    /// </summary>
    public bool IsRunning { get; private set; } = false;

    /// <summary>
    /// Indicates whether the current session is paused.
    /// </summary>
    public bool IsPaused { get; private set; } = false;

    /// <summary>
    /// Represents the different phases of the Pomodoro timer.
    /// </summary>
    public enum Phase
    {
        /// <summary>
        /// Initial phase before any work begins.
        /// </summary>
        INIT,
        /// <summary>
        /// The work aka "pomodoro" phase.
        /// </summary>
        WORK,
        /// <summary>
        /// The break phase.
        /// </summary>
        BREAK
    }

    private Phase _currentPhase = Phase.INIT;
    private readonly Timer _secondTimer;
    private readonly Dictionary<Phase, int> _phaseDurationsSeconds = new Dictionary<Phase, int>
    {
        { Phase.WORK, 25 * 60 },
        { Phase.BREAK, 5 * 60 },
        { Phase.INIT, 0 }
    };
    private DateTime _phaseStartTime;
    private TimeSpan _elapsedTimeInPhase = TimeSpan.Zero;

    private readonly Dictionary<Phase, Phase> _getNextPhase = new Dictionary<Phase, Phase>
    {
        { Phase.WORK, Phase.BREAK },
        { Phase.BREAK, Phase.WORK },
        { Phase.INIT, Phase.WORK }
    };

    private List<IAppCommand> _commands;

    /// <summary>
    /// Initializes a new instance of the <see cref="Engine"/> class.
    /// </summary>
    /// <param name="commands">The list of available app commands</param>
    public Engine(List<IAppCommand> commands)
    {
        _commands = commands;
        _secondTimer = new Timer(SecondTimerCallback, null, 1000, 1000);
    }

    /// <summary>
    /// Gets the time left in the current phase.
    /// </summary>
    /// <returns>A TimeSpan representing the time left in the current phase</returns>
    public TimeSpan GetTimeLeftInPhase()
    {
        if (_currentPhase == Phase.INIT || !_phaseDurationsSeconds.ContainsKey(_currentPhase))
        {
            return TimeSpan.Zero;
        }

        TimeSpan total = TimeSpan.FromSeconds(_phaseDurationsSeconds[_currentPhase]);
        TimeSpan elapsed = GetTimeElapsedInCurrentPhase();
        TimeSpan left = total - elapsed;
        return left < TimeSpan.Zero ? TimeSpan.Zero : left;
    }

    /// <summary>
    /// Gets the time elapsed in the current phase.
    /// </summary>
    /// <returns>A TimeSpan representing the time elapsed in the current phase</returns>
    public TimeSpan GetTimeElapsedInCurrentPhase()
    {
        if (_currentPhase == Phase.INIT)
        {
            return TimeSpan.Zero;
        }

        if (IsPaused)
        {
            return _elapsedTimeInPhase;
        }
        else
        {
            return (DateTime.Now - _phaseStartTime) + _elapsedTimeInPhase;
        }
    }

    /// <summary>
    /// Gets the fraction (0.0 to 1.0) of the current phase that has elapsed.
    /// </summary>
    public double GetPhaseProgressFraction()
    {
        if (_currentPhase == Phase.INIT || !_phaseDurationsSeconds.ContainsKey(_currentPhase) || _phaseDurationsSeconds[_currentPhase] == 0)
        {
            return 0.0;
        }

        double total = _phaseDurationsSeconds[_currentPhase];
        double elapsed = GetTimeElapsedInCurrentPhase().TotalSeconds;
        return Math.Clamp(elapsed / total, 0.0, 1.0);
    }

    /// <summary>
    /// Returns the current phase.
    /// </summary>
    /// <returns>The string representation of the current phase</returns>
    public Phase GetCurrentPhase()
    {
        return _currentPhase;
    }

    /// <summary>
    /// Gets the duration of the specified phase in seconds.
    /// </summary>
    public int GetPhaseDurationSeconds(Phase phase)
    {
        return _phaseDurationsSeconds.TryGetValue(phase, out int dur) ? dur : 0;
    }

    private void SwitchTimerToNextPhase()
    {
        _currentPhase = _getNextPhase[_currentPhase];
        _phaseStartTime = DateTime.Now;
        _elapsedTimeInPhase = TimeSpan.Zero;

        int durationMinutes = _phaseDurationsSeconds[_currentPhase] / 60;
        NotificationManager.ShowPhaseCompleted(_currentPhase, durationMinutes);

        OnPhaseChanged?.Invoke(_currentPhase);
        NotifyStateChanged();
    }

    /// <summary>
    /// Starts a new Pomodoro session.
    /// </summary>
    public void StartSession()
    {
        IsRunning = true;

        if (_currentPhase == Phase.INIT)
        {
            _currentPhase = Phase.WORK;
            _phaseStartTime = DateTime.Now;
            _elapsedTimeInPhase = TimeSpan.Zero;
            NotificationManager.Show("⏱ Session started!");
            OnSessionStarted?.Invoke();
            OnPhaseChanged?.Invoke(_currentPhase);
        }
        else if (IsPaused)
        {
            IsPaused = false;
            _phaseStartTime = DateTime.Now;
            NotificationManager.Show("⚙ Session resumed!");
            OnPausedChanged?.Invoke(false);
        }
        else
        {
            NotificationManager.Show("⛔ Session already in progress!");
        }

        NotifyStateChanged();
    }

    /// <summary>
    /// Stops and terminates the current Pomodoro session.
    /// </summary>
    public void StopSession()
    {
        if (_currentPhase == Phase.INIT && !IsRunning)
        {
            NotificationManager.Show("No session in progress!");
            return;
        }

        IsRunning = false;
        IsPaused = false;
        _currentPhase = Phase.INIT;
        _elapsedTimeInPhase = TimeSpan.Zero;

        NotificationManager.Show("⏱ Session stopped!");

        OnSessionStopped?.Invoke();
        OnPhaseChanged?.Invoke(Phase.INIT);
        OnPausedChanged?.Invoke(false);
        NotifyStateChanged();
    }

    /// <summary>
    /// Skips to the next phase of a session.
    /// </summary>
    public void SkipPhase()
    {
        if (_currentPhase == Phase.INIT)
        {
            NotificationManager.Show("No session in progress!");
            return;
        }

        _currentPhase = _getNextPhase[_currentPhase];
        _phaseStartTime = DateTime.Now;
        _elapsedTimeInPhase = TimeSpan.Zero;
        IsPaused = false;

        NotificationManager.Show($"🏃‍♂️ Skipped to {_currentPhase.ToString().ToLower()}!");

        OnPhaseChanged?.Invoke(_currentPhase);
        OnPausedChanged?.Invoke(false);
        NotifyStateChanged();
    }

    /// <summary>
    /// Pauses the current session.
    /// </summary>
    public void PauseSession()
    {
        if (!IsRunning || _currentPhase == Phase.INIT || IsPaused)
        {
            return;
        }

        IsPaused = true;
        _elapsedTimeInPhase += DateTime.Now - _phaseStartTime;
        NotificationManager.Show("⏱ Session paused!");

        OnPausedChanged?.Invoke(true);
        NotifyStateChanged();
    }

    /// <summary>
    /// Sets the duration for a specific phase.
    /// </summary>
    /// <param name="phase">Phase to set the duration for</param>
    /// <param name="minutes">Duration in minutes</param>
    public void SetPhaseDuration(Phase phase, int minutes)
    {
        if (minutes > 0)
        {
            _phaseDurationsSeconds[phase] = minutes * 60;
        }
    }

    /// <summary>
    /// Gets the status of the current session.
    /// </summary>
    public class StatusNotificationData
    {
        /// <summary>
        /// Current phase of the session (WORK, BREAK, or INIT)
        /// </summary>
        public Phase CurrentPhase { get; set; }
        /// <summary>
        /// Time elapsed in the current phase
        /// </summary>
        public TimeSpan TimeElapsedInPhase { get; set; }
        /// <summary>
        /// Total duration of the current phase in seconds
        /// </summary>
        public int CurrentPhaseDurationSeconds { get; set; }
        /// <summary>
        /// Indicates whether the session is currently paused
        /// </summary>
        public bool IsPaused { get; set; }
    }

    /// <summary>
    /// Displays the status of the current session in a notification.
    /// </summary>
    public void DisplaySessionStatus()
    {
        if (_currentPhase == Phase.INIT)
        {
            NotificationManager.Show("No session in progress!\nRun 'po start' to start a new session.");
            return;
        }

        StatusNotificationData data = new StatusNotificationData
        {
            CurrentPhase = _currentPhase,
            TimeElapsedInPhase = GetTimeElapsedInCurrentPhase(),
            CurrentPhaseDurationSeconds = _phaseDurationsSeconds[_currentPhase],
            IsPaused = IsPaused
        };

        NotificationManager.ShowStatus(data);
    }

    private void SecondTimerCallback(object? state)
    {
        if (!IsRunning || IsPaused || _currentPhase == Phase.INIT)
        {
            return;
        }

        TimeSpan timeLeft = GetTimeLeftInPhase();
        if (timeLeft <= TimeSpan.Zero)
        {
            SwitchTimerToNextPhase();
        }
        else
        {
            OnTick?.Invoke(timeLeft, _currentPhase, IsPaused);
        }
    }

    private void NotifyStateChanged()
    {
        OnTick?.Invoke(GetTimeLeftInPhase(), _currentPhase, IsPaused);
        OnStateChanged?.Invoke();
    }

    /// <summary>
    /// Toggles the floating widget display.
    /// </summary>
    public void ToggleWidget()
    {
        ToggleWidgetAction?.Invoke();
    }

    /// <summary>
    /// Opens the help page for the plugin in the default web browser.
    /// </summary>
    public void ShowHelp()
    {
        ProcessStartInfo processStartInfo = new ProcessStartInfo
        {
            UseShellExecute = true,
            FileName = "https://github.com/fmerlung/Flow.Launcher.Plugin.Pomodoro/blob/main/Readme.md",
        };
        Process.Start(processStartInfo);
    }
}
