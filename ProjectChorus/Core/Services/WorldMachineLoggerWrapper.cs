using System;
using ProjectChorus.Core.Interfaces;
using WorldMachineLoader.API.Utils;

namespace ProjectChorus.Core.Services
{
    /// <summary>
    /// Обертка для логгера WorldMachineLoader
    /// </summary>
    public class WorldMachineLoggerWrapper : ILogger, IDisposable
    {
        private readonly Logger _wmlLogger;
        private bool _disposed = false;

        public WorldMachineLoggerWrapper(Logger wmlLogger)
        {
            _wmlLogger = wmlLogger ?? throw new ArgumentNullException(nameof(wmlLogger));
        }

        public void Log(string message)
        {
            if (_disposed) return;
            try
            {
                _wmlLogger.Log(message);
            }
            catch
            {
                // Игнорируем ошибки логирования
            }
        }

        public void LogError(string message)
        {
            if (_disposed) return;
            try
            {
                _wmlLogger.Log($"[ERROR] {message}");
            }
            catch
            {
                // Игнорируем ошибки логирования
            }
        }

        public void LogWarning(string message)
        {
            if (_disposed) return;
            try
            {
                _wmlLogger.Log($"[WARNING] {message}");
            }
            catch
            {
                // Игнорируем ошибки логирования
            }
        }

        public void LogDebug(string message)
        {
            if (_disposed) return;
            try
            {
                _wmlLogger.Log($"[DEBUG] {message}");
            }
            catch
            {
                // Игнорируем ошибки логирования
            }
        }

        public void Dispose()
        {
            _disposed = true;
        }
    }
}
