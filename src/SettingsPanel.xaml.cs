using System;
using System.Windows;
using System.Windows.Controls;

namespace Flow.Launcher.Plugin.Pomodoro;

/// <summary>
/// The plugin's page in Flow Launcher's settings window.
/// </summary>
public partial class SettingsPanel : UserControl
{
    private readonly Settings _settings;
    private readonly Action _save;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsPanel"/> class.
    /// </summary>
    /// <param name="settings">The settings to display and edit</param>
    /// <param name="save">Writes the settings to disk</param>
    public SettingsPanel(Settings settings, Action save)
    {
        InitializeComponent();
        _settings = settings;
        _save = save;
        ShowSettings();
    }

    // Saving when the user leaves a box, not on each keystroke, avoids saving the "5" in a half-typed "50".
    private void OnBoxLostFocus(object sender, RoutedEventArgs e) => Commit();

    // Closing the window does not reliably raise LostFocus on the box being edited.
    private void OnUnloaded(object sender, RoutedEventArgs e) => Commit();

    private void Commit()
    {
        _settings.WorkMinutes = ReadNumber(WorkMinutesBox, _settings.WorkMinutes);
        _settings.BreakMinutes = ReadNumber(BreakMinutesBox, _settings.BreakMinutes);

        // Settings may have adjusted a value, or the text may not have been a number.
        ShowSettings();
        _save();
    }

    private void ShowSettings()
    {
        WorkMinutesBox.Text = _settings.WorkMinutes.ToString();
        BreakMinutesBox.Text = _settings.BreakMinutes.ToString();
    }

    private static int ReadNumber(TextBox box, int fallback)
    {
        return int.TryParse(box.Text, out int value) ? value : fallback;
    }
}
