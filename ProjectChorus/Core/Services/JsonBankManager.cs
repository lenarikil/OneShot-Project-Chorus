using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using ProjectChorus.Core.Interfaces;

namespace ProjectChorus.Core.Services
{
    /// <summary>
    /// Реализация менеджера JSON банка данных
    /// </summary>
    public class JsonBankManager : IJsonBankManager
    {
        private readonly ILogger _logger;
        private readonly ITextProcessor _textProcessor;
        private readonly string _jsonBankPath;
        private Dictionary<string, Dictionary<string, Dictionary<string, string>>> _bank;
        private readonly object _bankLock = new object();

        public JsonBankManager(ILogger logger, ITextProcessor textProcessor, string jsonBankPath)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _textProcessor = textProcessor ?? throw new ArgumentNullException(nameof(textProcessor));
            _jsonBankPath = jsonBankPath ?? throw new ArgumentNullException(nameof(jsonBankPath));
            _bank = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>();
        }

        /// <summary>
        /// Добавляет текст в банк данных
        /// </summary>
        public async Task AddTextToBankAsync(string text, string patchName, string levelName)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            try
            {
                var cleanedKey = _textProcessor.CleanTextForAudio(text);
                if (string.IsNullOrWhiteSpace(cleanedKey))
                    return;

                await LoadBankAsync();

                lock (_bankLock)
                {
                    if (!_bank.ContainsKey(levelName))
                        _bank[levelName] = new Dictionary<string, Dictionary<string, string>>();

                    if (!_bank[levelName].ContainsKey(patchName))
                        _bank[levelName][patchName] = new Dictionary<string, string>();

                    // Ищем, может ли этот ключ уже иметь назначенный файл в других уровнях/патчах
                    string existingAudio = FindExistingAudio(cleanedKey);

                    if (!_bank[levelName][patchName].ContainsKey(cleanedKey))
                    {
                        _bank[levelName][patchName][cleanedKey] = "";
                        _logger.LogDebug($"[Bank] Added key under {levelName}/{patchName}: '{cleanedKey}'");
                    }
                }

                await SaveBankAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError($"[Bank] Error adding text to bank: {ex.Message}");
            }
        }

        /// <summary>
        /// Ищет аудиофайл для текста
        /// </summary>
        public async Task<string> FindAudioFileAsync(string text, string patchName, string levelName)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            try
            {
                await LoadBankAsync();
                var lookup = _textProcessor.CleanTextForAudio(text);

                lock (_bankLock)
                {
                    // 1) Current level + patchName
                    if (!string.IsNullOrEmpty(levelName) && !string.IsNullOrEmpty(patchName))
                    {
                        if (_bank.TryGetValue(levelName, out var patches) && 
                            patches.TryGetValue(patchName, out var map) && 
                            map.TryGetValue(lookup, out var audio) && 
                            !string.IsNullOrEmpty(audio))
                        {
                            return audio;
                        }
                    }

                    // 2) Current level + any patch
                    if (!string.IsNullOrEmpty(levelName) && _bank.TryGetValue(levelName, out var patches2))
                    {
                        foreach (var kv in patches2)
                        {
                            if (kv.Value != null && kv.Value.TryGetValue(lookup, out var audio2) && !string.IsNullOrEmpty(audio2))
                            {
                                return audio2;
                            }
                        }
                    }

                    // 3) Any level + patchName
                    if (!string.IsNullOrEmpty(patchName))
                    {
                        foreach (var levelKvp in _bank)
                        {
                            if (levelKvp.Value != null && 
                                levelKvp.Value.TryGetValue(patchName, out var map3) && 
                                map3.TryGetValue(lookup, out var audio3) && 
                                !string.IsNullOrEmpty(audio3))
                            {
                                return audio3;
                            }
                        }
                    }

                    // 4) Global search
                    foreach (var levelKvp in _bank)
                    {
                        foreach (var patchKvp in levelKvp.Value)
                        {
                            if (patchKvp.Value != null && 
                                patchKvp.Value.TryGetValue(lookup, out var audio4) && 
                                !string.IsNullOrEmpty(audio4))
                            {
                                return audio4;
                            }
                        }
                    }
                }

                _logger.LogDebug($"No audio filename mapped for this text (lookup='{lookup}').");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError($"[Bank] Error finding audio file: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Загружает банк данных из файла
        /// </summary>
        public async Task LoadBankAsync()
        {
            try
            {
                if (!File.Exists(_jsonBankPath))
                {
                    _logger.LogDebug($"[Bank] JSON bank not found, creating new: {_jsonBankPath}");
                    await SaveBankAsync();
                    return;
                }

                var content = File.ReadAllText(_jsonBankPath);
                
                lock (_bankLock)
                {
                    var nested = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, Dictionary<string, string>>>>(content);
                    
                    if (nested == null)
                    {
                        // Обработка старого формата — конвертируем во временный bank
                        var flat = JsonConvert.DeserializeObject<Dictionary<string, string>>(content);
                        nested = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>();
                        if (flat != null)
                        {
                            nested["UnknownLevel"] = new Dictionary<string, Dictionary<string, string>>();
                            nested["UnknownLevel"]["UnknownPatch"] = new Dictionary<string, string>(flat);
                        }
                    }

                    _bank = nested ?? new Dictionary<string, Dictionary<string, Dictionary<string, string>>>();
                }

                _logger.LogDebug($"[Bank] Loaded bank with {_bank.Count} levels");
            }
            catch (Exception ex)
            {
                _logger.LogError($"[Bank] Error loading bank: {ex.Message}");
                lock (_bankLock)
                {
                    _bank = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>();
                }
            }
        }

        /// <summary>
        /// Сохраняет банк данных в файл
        /// </summary>
        public Task SaveBankAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    var dir = Path.GetDirectoryName(_jsonBankPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    string content;
                    lock (_bankLock)
                    {
                        content = JsonConvert.SerializeObject(_bank, Formatting.Indented);
                    }

                    File.WriteAllText(_jsonBankPath, content);
                    _logger.LogDebug($"[Bank] Saved bank to: {_jsonBankPath}");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"[Bank] Error saving bank: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// Получает статистику банка данных
        /// </summary>
        public async Task<BankStatistics> GetStatisticsAsync()
        {
            await LoadBankAsync();

            var stats = new BankStatistics();
            
            lock (_bankLock)
            {
                stats.TotalLevels = _bank.Count;
                
                foreach (var level in _bank)
                {
                    stats.TotalPatches += level.Value.Count;
                    stats.LevelCounts[level.Key] = level.Value.Count;
                    
                    foreach (var patch in level.Value)
                    {
                        stats.TotalTextEntries += patch.Value.Count;
                        stats.EntriesWithAudio += patch.Value.Count(kv => !string.IsNullOrEmpty(kv.Value));
                    }
                }
            }

            return stats;
        }

        /// <summary>
        /// Ищет существующий аудиофайл для ключа
        /// </summary>
        private string FindExistingAudio(string cleanedKey)
        {
            foreach (var levelKvp in _bank)
            {
                foreach (var patchKvp in levelKvp.Value)
                {
                    if (patchKvp.Value != null && 
                        patchKvp.Value.TryGetValue(cleanedKey, out var audio) && 
                        !string.IsNullOrWhiteSpace(audio))
                    {
                        return audio;
                    }
                }
            }
            return null;
        }
    }
}
