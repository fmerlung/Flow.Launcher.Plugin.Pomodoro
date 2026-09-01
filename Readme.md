Flow.Launcher.Plugin.Pomodoro
==================

A plugin for [Flow Launcher](https://github.com/Flow-Launcher/Flow.Launcher), based on the [Pomodoro Technique](https://en.wikipedia.org/wiki/Pomodoro_Technique).


### Usage

When the user runs 'po start' a new session is created. A session is understood as a sequence of 'work' and 'break' phases, alternating between the two indefinitely.

The default duration a work phase is 25 minutes, while a break phase is 5 minutes.

### Commands

    po start
    - starts a new session or resumes a paused session.

    po pause
    - pauses the current session.

    po stop 
    - stops the current session, resetting the plugin.

    po skip
    - skips to the next part of the session, whether it be a pomodoro or a break.

    po widget
    - toggles the floating overlay timer widget docked near the taskbar.

    po help
    - opens the browser directed to this repository.

### Dynamic Displays & Notifications

* **Floating Mini Widget**: Minimalist, draggable, always-on-top total black overlay widget docked safely above the taskbar with a small tomato icon, fluid real-time centered countdown, phase badges (WORK / BREAK / PAUSED), progress bar, and quick controls (▶/⏸, ⏭, ⏹, ✕).
* **Smart Toast Notifications**: Actionable Windows notifications with interactive action buttons (`[ Start Break ]` / `[ Start Focus ]`, `[ Skip ]`, `[ Stop ]`) and chime reminder sounds. By default, notifications only appear when the widget is hidden, avoiding visual redundancy.
* **Plugin Settings**: Configurable in Flow Launcher Settings to toggle the Floating Widget, adjust opacity, customize phase durations, and configure notification behavior.