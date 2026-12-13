namespace HotelReservation.Web.Services;

public class FileLoggerProvider : ILoggerProvider
{
    private readonly string _chemin;
    private readonly object _verrou = new();

    public FileLoggerProvider(string chemin)
    {
        _chemin = chemin;
        var dossier = Path.GetDirectoryName(chemin);
        if (!string.IsNullOrEmpty(dossier)) Directory.CreateDirectory(dossier);
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(_chemin, categoryName, _verrou);

    public void Dispose()
    {
    }

    private class FileLogger : ILogger
    {
        private readonly string _chemin;
        private readonly string _categorie;
        private readonly object _verrou;

        public FileLogger(string chemin, string categorie, object verrou)
        {
            _chemin = chemin;
            _categorie = categorie;
            _verrou = verrou;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            var ligne = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{logLevel}] {_categorie} - {formatter(state, exception)}";
            if (exception != null) ligne += " | " + exception.Message;
            lock (_verrou)
            {
                File.AppendAllText(_chemin, ligne + Environment.NewLine);
            }
        }
    }
}
