using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json;
using ProjectChorus.Core.Interfaces;

namespace ProjectChorus.Core.Services
{
    /// <summary>
    /// Реализация менеджера глобальных ключей
    /// </summary>
    public class GlobalKeysManager : IGlobalKeysManager
    {
        private readonly ILogger _logger;
        private readonly string _configPath;
        private List<GlobalKeyRule> _rules;
        private readonly object _rulesLock = new object();

        public GlobalKeysManager(ILogger logger, string configPath)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _configPath = configPath ?? throw new ArgumentNullException(nameof(configPath));
            _rules = new List<GlobalKeyRule>();
            LoadDefaultRules();
        }

        /// <summary>
        /// Проверяет, является ли текст глобальным ключом
        /// </summary>
        public bool IsGlobalKey(string text, string patchName)
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(patchName))
                return false;

            lock (_rulesLock)
            {
                var activeRules = _rules.Where(r => r.IsEnabled).ToList();
                
                foreach (var rule in activeRules)
                {
                    if (EvaluateRule(rule, text, patchName))
                    {
                        _logger.LogDebug($"Text '{text}' marked as global by rule '{rule.Name}'");
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Добавляет новое правило для глобальных ключей
        /// </summary>
        public async Task AddRuleAsync(GlobalKeyRule rule)
        {
            if (rule == null)
                throw new ArgumentNullException(nameof(rule));

            lock (_rulesLock)
            {
                if (_rules.Any(r => r.Name == rule.Name))
                    throw new InvalidOperationException($"Rule with name '{rule.Name}' already exists");

                _rules.Add(rule);
            }

            await SaveConfigurationAsync();
            _logger.LogDebug($"Added global key rule: {rule.Name}");
        }

        /// <summary>
        /// Удаляет правило для глобальных ключей
        /// </summary>
        public async Task RemoveRuleAsync(string ruleName)
        {
            if (string.IsNullOrWhiteSpace(ruleName))
                throw new ArgumentException("Rule name cannot be null or empty", nameof(ruleName));

            lock (_rulesLock)
            {
                var rule = _rules.FirstOrDefault(r => r.Name == ruleName);
                if (rule == null)
                    throw new InvalidOperationException($"Rule with name '{ruleName}' not found");

                _rules.Remove(rule);
            }

            await SaveConfigurationAsync();
            _logger.LogDebug($"Removed global key rule: {ruleName}");
        }

        /// <summary>
        /// Получает все правила
        /// </summary>
        public async Task<List<GlobalKeyRule>> GetRulesAsync()
        {
            await LoadConfigurationAsync();
            
            lock (_rulesLock)
            {
                return _rules.ToList(); // Возвращаем копию
            }
        }

        /// <summary>
        /// Обновляет правило
        /// </summary>
        public async Task UpdateRuleAsync(GlobalKeyRule rule)
        {
            if (rule == null)
                throw new ArgumentNullException(nameof(rule));

            lock (_rulesLock)
            {
                var existingRule = _rules.FirstOrDefault(r => r.Name == rule.Name);
                if (existingRule == null)
                    throw new InvalidOperationException($"Rule with name '{rule.Name}' not found");

                var index = _rules.IndexOf(existingRule);
                _rules[index] = rule;
            }

            await SaveConfigurationAsync();
            _logger.LogDebug($"Updated global key rule: {rule.Name}");
        }

        /// <summary>
        /// Загружает конфигурацию из файла
        /// </summary>
        public Task LoadConfigurationAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    if (!File.Exists(_configPath))
                    {
                        _logger.LogDebug($"[GlobalKeys] Config file not found, using defaults: {_configPath}");
                        return;
                    }

                    var content = File.ReadAllText(_configPath);
                    var config = JsonConvert.DeserializeObject<GlobalKeysConfiguration>(content);

                    if (config?.Rules != null)
                    {
                        lock (_rulesLock)
                        {
                            _rules = config.Rules.ToList();
                        }
                        _logger.LogDebug($"[GlobalKeys] Loaded {_rules.Count} rules from config");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"[GlobalKeys] Error loading configuration: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// Сохраняет конфигурацию в файл
        /// </summary>
        public Task SaveConfigurationAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    var dir = Path.GetDirectoryName(_configPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    var config = new GlobalKeysConfiguration();
                    
                    lock (_rulesLock)
                    {
                        config.Rules = _rules.ToList();
                    }

                    var content = JsonConvert.SerializeObject(config, Formatting.Indented);
                    File.WriteAllText(_configPath, content);
                    
                    _logger.LogDebug($"[GlobalKeys] Saved configuration to: {_configPath}");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"[GlobalKeys] Error saving configuration: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// Загружает правила по умолчанию
        /// </summary>
        private void LoadDefaultRules()
        {
            _rules = new List<GlobalKeyRule>
            {
                new GlobalKeyRule
                {
                    Name = "Default - UnknownPatch",
                    Type = GlobalKeyRuleType.PatchName,
                    Pattern = "UnknownPatch",
                    IsEnabled = true,
                    Description = "Все тексты из UnknownPatch считаются глобальными"
                },
                new GlobalKeyRule
                {
                    Name = "Default - HintBox",
                    Type = GlobalKeyRuleType.PatchName,
                    Pattern = "HintBox.Constructor",
                    IsEnabled = true,
                    Description = "Все тексты из HintBox считаются глобальными"
                },
                new GlobalKeyRule
                {
                    Name = "Default - Specific Text",
                    Type = GlobalKeyRuleType.ExactText,
                    Pattern = "[Эти вещи не сочетаются.]",
                    IsEnabled = true,
                    Description = "Конкретный текст, который всегда глобальный"
                }
            };
        }

        /// <summary>
        /// Оценивает правило
        /// </summary>
        private bool EvaluateRule(GlobalKeyRule rule, string text, string patchName)
        {
            try
            {
                switch (rule.Type)
                {
                    case GlobalKeyRuleType.ExactText:
                        return text == rule.Pattern;
                    case GlobalKeyRuleType.ContainsText:
                        return text.Contains(rule.Pattern);
                    case GlobalKeyRuleType.PatchName:
                        return patchName == rule.Pattern;
                    case GlobalKeyRuleType.RegexPattern:
                        return Regex.IsMatch(text, rule.Pattern);
                    case GlobalKeyRuleType.TextLength:
                        return text.Length <= int.Parse(rule.Pattern);
                    default:
                        return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"[GlobalKeys] Error evaluating rule '{rule.Name}': {ex.Message}");
                return false;
            }
        }
    }
}
