using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectChorus.Core.Interfaces
{
    /// <summary>
    /// Интерфейс для управления глобальными ключами
    /// </summary>
    public interface IGlobalKeysManager
    {
        /// <summary>
        /// Проверяет, является ли текст глобальным ключом
        /// </summary>
        /// <param name="text">Текст для проверки</param>
        /// <param name="patchName">Имя патча</param>
        /// <returns>True, если текст является глобальным ключом</returns>
        bool IsGlobalKey(string text, string patchName);

        /// <summary>
        /// Добавляет новое правило для глобальных ключей
        /// </summary>
        /// <param name="rule">Правило для добавления</param>
        Task AddRuleAsync(GlobalKeyRule rule);

        /// <summary>
        /// Удаляет правило для глобальных ключей
        /// </summary>
        /// <param name="ruleName">Имя правила</param>
        Task RemoveRuleAsync(string ruleName);

        /// <summary>
        /// Получает все правила
        /// </summary>
        Task<List<GlobalKeyRule>> GetRulesAsync();

        /// <summary>
        /// Обновляет правило
        /// </summary>
        /// <param name="rule">Обновленное правило</param>
        Task UpdateRuleAsync(GlobalKeyRule rule);

        /// <summary>
        /// Загружает конфигурацию из файла
        /// </summary>
        Task LoadConfigurationAsync();

        /// <summary>
        /// Сохраняет конфигурацию в файл
        /// </summary>
        Task SaveConfigurationAsync();
    }

    /// <summary>
    /// Правило для глобальных ключей
    /// </summary>
    public class GlobalKeyRule
    {
        public string Name { get; set; }
        public GlobalKeyRuleType Type { get; set; }
        public string Pattern { get; set; }
        public bool IsEnabled { get; set; } = true;
        public string Description { get; set; }
    }

    /// <summary>
    /// Типы правил для глобальных ключей
    /// </summary>
    public enum GlobalKeyRuleType
    {
        ExactText,           // Точное совпадение текста
        ContainsText,        // Текст содержит подстроку
        PatchName,          // Имя патча
        RegexPattern,       // Регулярное выражение
        TextLength          // Длина текста
    }
}
