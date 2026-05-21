using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectChorus.Core.Interfaces
{
    /// <summary>
    /// Интерфейс для управления конфигурацией мода
    /// </summary>
    public interface IConfigurationManager
    {
        /// <summary>
        /// Загружает конфигурацию из файла
        /// </summary>
        Task<ModConfiguration> LoadConfigurationAsync();

        /// <summary>
        /// Сохраняет конфигурацию в файл
        /// </summary>
        /// <param name="configuration">Конфигурация для сохранения</param>
        Task SaveConfigurationAsync(ModConfiguration configuration);

        /// <summary>
        /// Получает текущую конфигурацию
        /// </summary>
        ModConfiguration CurrentConfiguration { get; }

        /// <summary>
        /// Обновляет конфигурацию
        /// </summary>
        /// <param name="configuration">Новая конфигурация</param>
        void UpdateConfiguration(ModConfiguration configuration);
    }

    /// <summary>
    /// Конфигурация мода
    /// </summary>
    public class ModConfiguration
    {
        public string JsonBankPath { get; set; } = "data/textbank.json";
        public string VoiceLinesPath { get; set; } = "data/VoiceLines";
        public AudioSettings AudioSettings { get; set; } = new AudioSettings();
        public LoggingSettings LoggingSettings { get; set; } = new LoggingSettings();
        public GlobalKeysConfiguration GlobalKeysConfiguration { get; set; } = new GlobalKeysConfiguration();
    }

    /// <summary>
    /// Настройки аудио
    /// </summary>
    public class AudioSettings
    {
        public float DefaultVolume { get; set; } = 1.0f;
        public float DefaultPitch { get; set; } = 0.0f;
        public bool AutoPlay { get; set; } = true;
        public bool StopPreviousAudio { get; set; } = true;
    }

    /// <summary>
    /// Настройки логирования
    /// </summary>
    public class LoggingSettings
    {
        public bool EnableDebugLogs { get; set; } = false;
        public bool EnableVoiceLogs { get; set; } = true;
        public bool EnableBankLogs { get; set; } = true;
        public bool EnableMapLogs { get; set; } = true;
    }

    /// <summary>
    /// Конфигурация глобальных ключей
    /// </summary>
    public class GlobalKeysConfiguration
    {
        public bool EnableCustomRules { get; set; } = true;
        public bool EnableDefaultRules { get; set; } = true;
        public List<GlobalKeyRule> Rules { get; set; } = new List<GlobalKeyRule>();
    }
}
