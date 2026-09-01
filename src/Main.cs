using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Flow.Launcher.Plugin;
using Flow.Launcher.Plugin.Pomodoro.src.Commands;
using Flow.Launcher.Plugin.Pomodoro.UI;

namespace Flow.Launcher.Plugin.Pomodoro
{
    /// <summary>
    /// The main class for the Pomodoro plugin, passing queries and returning results.
    /// </summary>
    public class Pomodoro : IPlugin, ISettingProvider, ISavable, IDisposable
    {
        private PluginInitContext _context = null!;
        private Engine _engine = null!;
        private QueryParser _queryParser = null!;
        private ResultFactory _resultFactory = null!;
        private Settings _settings = null!;
        private FloatingWidget? _floatingWidget;

        private List<IAppCommand> _commands = null!;

        /// <inheritdoc/>
        public void Init(PluginInitContext context)
        {
            _context = context;
            _settings = context.API.LoadSettingJsonStorage<Settings>();

            _commands = CommandLoader.LoadAll();
            _queryParser = new QueryParser(_commands);
            _engine = new Engine(_commands);

            // Apply custom durations from settings
            _engine.SetPhaseDuration(Engine.Phase.WORK, _settings.WorkDurationMinutes);
            _engine.SetPhaseDuration(Engine.Phase.BREAK, _settings.BreakDurationMinutes);

            // Initialize Notifications with interactive action buttons and sound
            NotificationManager.Initialize(_engine, _settings);

            _resultFactory = new ResultFactory(_engine, _commands);

            // Initialize Floating Widget on UI thread
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                _floatingWidget = new FloatingWidget(_engine, _settings, _context.CurrentPluginMetadata.PluginDirectory);
                if (_settings.ShowFloatingWidget)
                {
                    _floatingWidget.Show();
                }
            });

            // Wire up command toggle for widget
            _engine.ToggleWidgetAction = () =>
            {
                _settings.ShowFloatingWidget = !_settings.ShowFloatingWidget;
                Application.Current?.Dispatcher?.Invoke(() =>
                {
                    if (_floatingWidget == null)
                    {
                        _floatingWidget = new FloatingWidget(_engine, _settings, _context.CurrentPluginMetadata.PluginDirectory);
                    }

                    if (_settings.ShowFloatingWidget)
                    {
                        _floatingWidget.PositionWindow();
                        _floatingWidget.Show();
                    }
                    else
                    {
                        _floatingWidget.Hide();
                    }
                });
                Save();
            };
        }

        /// <inheritdoc/>
        public List<Result> Query(Query query)
        {
            List<(IAppCommand, int score)> matchedCommands = _queryParser.Parse(query, _engine.GetCurrentPhase(), _engine.IsPaused);

            List<Result> results = new List<Result>();
            foreach (var (command, score) in matchedCommands)
            {
                results.Add(_resultFactory.Create(command, score));
            }
            return results;
        }

        /// <inheritdoc/>
        public Control CreateSettingPanel()
        {
            return new SettingControl(
                _settings,
                _engine,
                onSettingsUpdated: () =>
                {
                    Application.Current?.Dispatcher?.Invoke(() =>
                    {
                        if (_floatingWidget != null)
                        {
                            _floatingWidget.Opacity = Math.Clamp(_settings.WidgetOpacity, 0.3, 1.0);
                            if (_settings.ShowFloatingWidget)
                            {
                                _floatingWidget.Show();
                            }
                            else
                            {
                                _floatingWidget.Hide();
                            }
                        }
                    });
                    Save();
                },
                onResetWidgetPosition: () =>
                {
                    Application.Current?.Dispatcher?.Invoke(() =>
                    {
                        _floatingWidget?.ResetToDefaultPosition();
                    });
                    Save();
                }
            );
        }

        /// <inheritdoc/>
        public void Save()
        {
            _context?.API?.SaveSettingJsonStorage<Settings>();
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            Save();

            Application.Current?.Dispatcher?.Invoke(() =>
            {
                _floatingWidget?.Close();
                _floatingWidget = null;
            });
        }
    }
}