using System;

namespace Flow.Launcher.Plugin.Pomodoro;

/// <summary>
/// User settings. Flow Launcher saves this class to disk as JSON and loads it back on startup.
/// Limits are enforced here so that a hand-edited file is held to the same rules as the settings panel.
/// </summary>
public class Settings
{
    private const int MinMinutes = 1;
    private const int MaxMinutes = 999;

    private int _workMinutes = 25;
    private int _breakMinutes = 5;

    /// <summary>
    /// Length of a work phase in minutes.
    /// </summary>
    public int WorkMinutes
    {
        get => _workMinutes;
        set => _workMinutes = Math.Clamp(value, MinMinutes, MaxMinutes);
    }

    /// <summary>
    /// Length of a break phase in minutes.
    /// </summary>
    public int BreakMinutes
    {
        get => _breakMinutes;
        set => _breakMinutes = Math.Clamp(value, MinMinutes, MaxMinutes);
    }
}
