using System;
using System.IO;
using System.Threading.Tasks;

namespace OvrikaStokTakip.Services
{
    /// <summary>
    /// Simple file-based logger implementation
    /// </summary>
    public class LoggerService : ILoggerService
    {
        private readonly string _logDirectory;
        private readonly string _logFile;
        private readonly object _lockObject = new object();

        public LoggerService()
        {
            _logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(_logDirectory))
            {
                Directory.CreateDirectory(_logDirectory);
            }

            var logFileName = $"log_{DateTime.Now:yyyyMMdd}.txt";
            _logFile = Path.Combine(_logDirectory, logFileName);
        }

        public void LogInformation(string message)
        {
            Log("INFO", message);
        }

        public void LogWarning(string message)
        {
            Log("WARN", message);
        }

        public void LogError(string message, Exception? exception = null)
        {
            var fullMessage = message;
            if (exception != null)
            {
                fullMessage += $"\nException: {exception.GetType().Name}\nMessage: {exception.Message}\nStack Trace: {exception.StackTrace}";
            }
            Log("ERROR", fullMessage);
        }

        public void LogDebug(string message)
        {
            Log("DEBUG", message);
        }

        private void Log(string level, string message)
        {
            try
            {
                var logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}";
                
                lock (_lockObject)
                {
                    File.AppendAllText(_logFile, logEntry + Environment.NewLine);
                }
            }
            catch
            {
                // Logging hatası durumunda sessizce devam et
                // Bu, loglama hatasının uygulama akışını bozmaması için
            }
        }
    }
}

