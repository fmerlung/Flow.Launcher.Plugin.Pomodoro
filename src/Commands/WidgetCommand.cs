namespace Flow.Launcher.Plugin.Pomodoro.src.Commands;

/// <summary>
/// Command to toggle the floating timer widget.
/// </summary>
public class WidgetCommand : IAppCommand
{
    /// <inheritdoc/>
    public string CommandString { get; } = "widget";

    /// <inheritdoc/>
    public string DisplayTitle { get; } = "Toggle Floating Widget";

    /// <inheritdoc/>
    public string DisplaySubtitle { get; } = "Show or hide the floating timer widget above the taskbar";

    /// <inheritdoc/>
    public void Execute(Engine engine)
    {
        engine.ToggleWidget();
    }
}
