using System;

namespace ProjectChorus.Core.Interfaces
{
    /// <summary>
    /// Интерфейс для логирования
    /// </summary>
    public interface ILogger
    {
        void Log(string message);
        void LogError(string message);
        void LogWarning(string message);
        void LogDebug(string message);
    }

    /// <summary>
    /// Интерфейс для обработки ошибок
    /// </summary>
    public interface IErrorHandler
    {
        void HandleException(Exception ex, string context, ILogger logger);
        void HandleError(string message, string context, ILogger logger);
    }

    /// <summary>
    /// Интерфейс для валидации данных
    /// </summary>
    public interface IValidationHelper
    {
        bool IsValidText(string text);
        bool IsValidPatchName(string patchName);
        bool IsValidLevelName(string levelName);
        bool IsValidFilePath(string filePath);
    }
}
