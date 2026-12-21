using System.Collections.Generic;
using System.Windows.Controls;
using Flow.Launcher.Plugin;
using Flow.Launcher.Plugin.Pomodoro.src.Commands;

namespace Flow.Launcher.Plugin.Pomodoro
{
    /// <summary>
    /// The main class for the Pomodoro plugin, passing queries and returning results.
    /// </summary>
    public class Pomodoro : IPlugin, ISettingProvider
    {
        private PluginInitContext _context;
        private Settings _settings;
        private Engine _engine;
        private QueryParser _queryParser;
        private ResultFactory _resultFactory;

        private List<IAppCommand> _commands;

        /// <inheritdoc/>
        public void Init(PluginInitContext context)
        {
            _context = context;
            _settings = context.API.LoadSettingJsonStorage<Settings>();
            _commands = CommandLoader.LoadAll();
            _queryParser = new QueryParser(_commands);
            _engine = new Engine(_commands, _settings);
            _resultFactory = new ResultFactory(_engine, _commands);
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
            return new SettingsPanel(_settings, () => _context.API.SaveSettingJsonStorage<Settings>());
        }
    }
}