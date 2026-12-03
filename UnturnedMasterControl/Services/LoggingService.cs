using System;
using System.IO;
using OpenMod.API.Ioc;
using Microsoft.Extensions.Logging;

namespace UnturnedMasterControl.Services
{
    [Service]
    public interface ILoggingService
    {
        void Log(string message);
        void LogError(string message);
    }

    public class LoggingService : ILoggingService
    {
        private readonly string _logPath;
        private readonly ILogger<LoggingService> _logger;

        public LoggingService(ILogger<LoggingService> logger)
        {
            _logger = logger;
            string baseDir = Path.Combine("Plugins", "UnturnedMasterControl");
            if (!Directory.Exists(baseDir))
            {
                Directory.CreateDirectory(baseDir);
            }
            _logPath = Path.Combine(baseDir, "changes.log");
        }

        public void Log(string message)
        {
            string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}";
            File.AppendAllText(_logPath, logEntry);
            _logger.LogInformation(message);
        }

        public void LogError(string message)
        {
            string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROR: {message}{Environment.NewLine}";
            File.AppendAllText(_logPath, logEntry);
            _logger.LogError(message);
        }
    }
}
