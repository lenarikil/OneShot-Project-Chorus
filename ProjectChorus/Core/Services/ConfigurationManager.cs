using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using ProjectChorus.Core.Interfaces;

namespace ProjectChorus.Core.Services
{
    /// <summary>
    /// Реализация менеджера конфигурации
    /// </summary>
    public class ConfigurationManager : IConfigurationManager
    {
        private readonly ILogger _logger;
        private readonly string _configPath;
        private ModConfiguration _currentConfiguration;

        public ConfigurationManager(ILogger logger, string configPath)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _configPath = configPath ?? throw new ArgumentNullException(nameof(configPath));
            _currentConfiguration = new ModConfiguration();
        }

        /// <summary>
        /// Загружает конфигурацию из файла
        /// </summary>
        public async Task<ModConfiguration> LoadConfigurationAsync()
        {
            try
            {
                if (!File.Exists(_configPath))
                {
                    _logger.LogDebug($"[Config] Config file not found, creating default: {_configPath}");
                    await SaveConfigurationAsync(new ModConfiguration());
                    return _currentConfiguration;
                }

                var content = File.ReadAllText(_configPath);
                var config = JsonConvert.DeserializeObject<ModConfiguration>(content);

                if (config != null)
                {
                    _currentConfiguration = config;
                    _logger.LogDebug($"[Config] Loaded configuration from: {_configPath}");
                }
                else
                {
                    _logger.LogWarning($"[Config] Failed to deserialize configuration, using defaults");
                    _currentConfiguration = new ModConfiguration();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"[Config] Error loading configuration: {ex.Message}");
                _currentConfiguration = new ModConfiguration();
            }

            return _currentConfiguration;
        }

        /// <summary>
        /// Сохраняет конфигурацию в файл
        /// </summary>
        public Task SaveConfigurationAsync(ModConfiguration configuration)
        {
            if (configuration == null)
                throw new ArgumentNullException(nameof(configuration));

            return Task.Run(() =>
            {
                try
                {
                    var dir = Path.GetDirectoryName(_configPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    var content = JsonConvert.SerializeObject(configuration, Formatting.Indented);
                    File.WriteAllText(_configPath, content);

                    _currentConfiguration = configuration;
                    _logger.LogDebug($"[Config] Saved configuration to: {_configPath}");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"[Config] Error saving configuration: {ex.Message}");
                    throw;
                }
            });
        }

        /// <summary>
        /// Получает текущую конфигурацию
        /// </summary>
        public ModConfiguration CurrentConfiguration => _currentConfiguration;

        /// <summary>
        /// Обновляет конфигурацию
        /// </summary>
        public void UpdateConfiguration(ModConfiguration configuration)
        {
            if (configuration == null)
                throw new ArgumentNullException(nameof(configuration));

            _currentConfiguration = configuration;
        }
    }
}
