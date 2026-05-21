using System;
using System.IO;
using ProjectChorus.Core.Interfaces;

namespace ProjectChorus.Core.Services
{
    /// <summary>
    /// Реализация обработчика ошибок
    /// </summary>
    public class ErrorHandler : IErrorHandler
    {
        /// <summary>
        /// Обрабатывает исключение
        /// </summary>
        public void HandleException(Exception ex, string context, ILogger logger)
        {
            if (ex == null || logger == null)
                return;

            logger.LogError($"[{context}] {ex.Message}");

            // Специфичная обработка для разных типов ошибок
            switch (ex)
            {
                case FileNotFoundException fileEx:
                    logger.LogWarning($"File not found: {fileEx.FileName}");
                    break;
                case DirectoryNotFoundException dirEx:
                    logger.LogWarning($"Directory not found: {dirEx.Message}");
                    break;
                case UnauthorizedAccessException authEx:
                    logger.LogError($"Access denied: {authEx.Message}");
                    break;
                case ArgumentException argEx:
                    logger.LogError($"Invalid argument: {argEx.Message}");
                    break;
                case InvalidOperationException opEx:
                    logger.LogError($"Invalid operation: {opEx.Message}");
                    break;
                default:
                    logger.LogError($"Unexpected error: {ex}");
                    break;
            }
        }

        /// <summary>
        /// Обрабатывает ошибку
        /// </summary>
        public void HandleError(string message, string context, ILogger logger)
        {
            if (string.IsNullOrWhiteSpace(message) || logger == null)
                return;

            logger.LogError($"[{context}] {message}");
        }
    }
}
