using System;
using System.IO;
using System.Text.RegularExpressions;
using ProjectChorus.Core.Interfaces;

namespace ProjectChorus.Core.Services
{
    /// <summary>
    /// Реализация помощника валидации
    /// </summary>
    public class ValidationHelper : IValidationHelper
    {
        private static readonly Regex ValidFileNameRegex = new Regex(@"^[^<>:""/\\|?*]+$", RegexOptions.Compiled);

        /// <summary>
        /// Проверяет валидность текста
        /// </summary>
        public bool IsValidText(string text)
        {
            return !string.IsNullOrWhiteSpace(text) && text.Length > 0 && text.Length <= 10000;
        }

        /// <summary>
        /// Проверяет валидность имени патча
        /// </summary>
        public bool IsValidPatchName(string patchName)
        {
            return !string.IsNullOrWhiteSpace(patchName) && 
                   patchName.Length <= 100 && 
                   !patchName.Contains("..") && 
                   !patchName.Contains("/") && 
                   !patchName.Contains("\\");
        }

        /// <summary>
        /// Проверяет валидность имени уровня
        /// </summary>
        public bool IsValidLevelName(string levelName)
        {
            return !string.IsNullOrWhiteSpace(levelName) && 
                   levelName.Length <= 100 && 
                   !levelName.Contains("..") && 
                   !levelName.Contains("/") && 
                   !levelName.Contains("\\");
        }

        /// <summary>
        /// Проверяет валидность пути к файлу
        /// </summary>
        public bool IsValidFilePath(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            try
            {
                var fileName = Path.GetFileName(filePath);
                return !string.IsNullOrWhiteSpace(fileName) && 
                       ValidFileNameRegex.IsMatch(fileName) &&
                       filePath.Length <= 260; // Windows path limit
            }
            catch
            {
                return false;
            }
        }
    }
}
