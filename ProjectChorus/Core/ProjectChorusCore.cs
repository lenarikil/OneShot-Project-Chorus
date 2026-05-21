using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using OneShotMG;
using OneShotMG.src;
using OneShotMG.src.Map;
using OneShotMG.src.MessageBox;
using OneShotMG.src.TWM;
using ProjectChorus.Core.Constants;
using ProjectChorus.Core.Interfaces;
using ProjectChorus.Core.Services;
using WorldMachineLoader.API.Core;
using WorldMachineLoader.API.Interfaces;
using WorldMachineLoader.API.Utils;

namespace ProjectChorus
{
    /// <summary>
    /// Основной класс мода с улучшенной архитектурой
    /// </summary>
    public class ProjectChorusCore : IMod
    {
        private ModContext _context;
        private Harmony _harmony;
        private readonly List<IDisposable> _disposables = new List<IDisposable>();

        // Основные сервисы
        private ILogger _logger;
        private ITextProcessor _textProcessor;
        private IAudioManager _audioManager;
        private IJsonBankManager _jsonBankManager;
        private IGlobalKeysManager _globalKeysManager;
        private IConfigurationManager _configurationManager;
        private IErrorHandler _errorHandler;
        private IValidationHelper _validationHelper;

        // Состояние игры
        private string _currentLevelName = ModConstants.UnknownLevel;
        private List<string> _voiceFragments = new List<string>();
        private int _currentVoiceIndex = 0;
        private bool _wasForcedNodLastFrame = false;

        public void OnLoad(ModContext modContext)
        {
            try
            {
                InstallAssemblyResolver();
                _context = modContext ?? throw new ArgumentNullException(nameof(modContext));
                _instance = this;
                
                InitializeServices();
                InitializeHarmony();
                LoadConfigurationAsync().Wait();
                
                _logger.Log("Project Chorus loaded successfully!");
            }
            catch (Exception ex)
            {
                try
                {
                    _context?.Logger.Log($"Failed to load Project Chorus: {ex.Message}");
                }
                catch
                {
                }
                throw;
            }
        }

        private static bool _resolveHookInstalled;

        private static void InstallAssemblyResolver()
        {
            if (_resolveHookInstalled) return;
            _resolveHookInstalled = true;
            AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;
        }

        private static Assembly ResolveAssembly(object sender, ResolveEventArgs args)
        {
            var name = new AssemblyName(args.Name).Name;
            var dir = Path.GetDirectoryName(typeof(ProjectChorusCore).Assembly.Location);
            while (dir != null)
            {
                var path = Path.Combine(dir, name + ".dll");
                if (File.Exists(path))
                    return Assembly.LoadFrom(path);
                var exePath = Path.Combine(dir, name + ".exe");
                if (File.Exists(exePath))
                    return Assembly.LoadFrom(exePath);
                var parent = Path.GetDirectoryName(dir);
                if (parent == dir) break;
                dir = parent;
            }
            return null;
        }

        public void OnShutdown()
        {
            try
            {
                _harmony?.UnpatchAll();
                
                // Освобождение ресурсов
                foreach (var disposable in _disposables)
                {
                    disposable?.Dispose();
                }
                _disposables.Clear();
                
                _logger?.Log("Project Chorus unloaded successfully!");
            }
            catch (Exception ex)
            {
                try
                {
                    _context?.Logger.Log($"Error during shutdown: {ex.Message}");
                }
                catch
                {
                    // Игнорируем ошибки при завершении
                }
            }
        }

        /// <summary>
        /// Инициализирует все сервисы
        /// </summary>
        private void InitializeServices()
        {
            // Создаем обертку для логгера WorldMachineLoader
            _logger = new WorldMachineLoggerWrapper(_context.Logger);

            // Инициализируем остальные сервисы
            _textProcessor = new TextProcessor();
            _audioManager = new AudioManager(_logger);

            var jsonBankPath = Path.Combine(
                Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppDomain.CurrentDomain.BaseDirectory,
                ModConstants.DefaultJsonBankPath
            );

            _jsonBankManager = new JsonBankManager(_logger, _textProcessor, jsonBankPath);

            var globalKeysConfigPath = Path.Combine(
                Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppDomain.CurrentDomain.BaseDirectory,
                ModConstants.DefaultGlobalKeysConfigPath
            );

            _globalKeysManager = new GlobalKeysManager(_logger, globalKeysConfigPath);

            var configPath = Path.Combine(
                Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppDomain.CurrentDomain.BaseDirectory,
                ModConstants.DefaultConfigPath
            );

            _configurationManager = new ConfigurationManager(_logger, configPath);

            _errorHandler = new ErrorHandler();
            _validationHelper = new ValidationHelper();
        }

        /// <summary>
        /// Инициализирует Harmony патчи
        /// </summary>
        private void InitializeHarmony()
        {
            _harmony = new Harmony("net.lenarikil.projectchorus");

            // Патчи для различных методов FeedText
            PatchFeedTextMethods();
            
            // Патчи для других методов
            PatchTextboxSetText();
            PatchHintBoxConstructor();
            PatchModalWindowProcessText();
            PatchTextBoxProcessInputText();
            PatchTileMapManagerChange();

            _logger.LogDebug("Harmony patches initialized");
        }

        /// <summary>
        /// Загружает конфигурацию
        /// </summary>
        private async Task LoadConfigurationAsync()
        {
            try
            {
                await _configurationManager.LoadConfigurationAsync();
                await _globalKeysManager.LoadConfigurationAsync();
                _logger.LogDebug("Configuration loaded successfully");
            }
            catch (Exception ex)
            {
                _errorHandler.HandleException(ex, "Configuration Loading", _logger);
            }
        }

        #region Harmony Patches

        private void PatchFeedTextMethods()
        {
            PatchMethod(typeof(CreditsBox), "FeedText");
            PatchMethod(typeof(DesktopBox), "FeedText");
            PatchMethod(typeof(DocBox), "FeedText");
            PatchMethod(typeof(EdBox), "FeedText");
            PatchMethod(typeof(TextBox), "FeedText");
            PatchMethod(typeof(TutorialBox), "FeedText");
        }

        private void PatchTextboxSetText()
        {
            var textboxType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .FirstOrDefault(t => t.FullName == "OneShotMG.src.TWM.Textbox");

            if (textboxType != null)
            {
                var method = AccessTools.Method(textboxType, "SetText", new[] { typeof(string) });
                if (method != null)
                {
                    _harmony.Patch(
                        original: method,
                        prefix: new HarmonyMethod(typeof(ProjectChorusCore), nameof(SetText_Prefix))
                    );
                }
            }
        }

        private void PatchModalWindowProcessText()
        {
            var modalWindowType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .FirstOrDefault(t => t.FullName == "OneShotMG.src.TWM.ModalWindow");

            if (modalWindowType != null)
            {
                var method = AccessTools.Method(modalWindowType, "ProcessText", new[] { typeof(string) });
                if (method != null)
                {
                    _harmony.Patch(
                        original: method,
                        prefix: new HarmonyMethod(typeof(ProjectChorusCore), nameof(ProcessText_Prefix))
                    );
                }
            }
        }

        private void PatchHintBoxConstructor()
        {
            var hintBoxType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .FirstOrDefault(t => t.FullName == "OneShotMG.src.TWM.HintBox");

            if (hintBoxType != null)
            {
                var constructor = hintBoxType.GetConstructors()
                    .FirstOrDefault(c => c.GetParameters().Length == 2 &&
                        c.GetParameters()[0].ParameterType == typeof(Vec2) &&
                        c.GetParameters()[1].ParameterType == typeof(string));

                if (constructor != null)
                {
                    _harmony.Patch(
                        original: constructor,
                        prefix: new HarmonyMethod(typeof(ProjectChorusCore), nameof(HintBox_Constructor_Prefix))
                    );
                }
            }
        }

        private void PatchTextBoxProcessInputText()
        {
            var textBoxType = typeof(TextBox);
            var method = AccessTools.Method(textBoxType, "ProcessInputText", new Type[] { typeof(bool) });
            if (method != null)
            {
                _harmony.Patch(
                    original: method,
                    postfix: new HarmonyMethod(typeof(ProjectChorusCore), nameof(ProcessInputText_Postfix))
                );
            }
        }

        private void PatchTileMapManagerChange()
        {
            var tileMapType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .FirstOrDefault(t => t.FullName == "OneShotMG.src.Map.TileMapManager");

            if (tileMapType == null)
                return;

            // ChangeMap(string)
            var mName = AccessTools.Method(tileMapType, "ChangeMap", new Type[] { typeof(string) });
            if (mName != null)
                _harmony.Patch(original: mName, prefix: new HarmonyMethod(typeof(ProjectChorusCore), nameof(TileMapManager_ChangeMapByName_Prefix)));

            // ChangeMap(int, float, float, float, Entity.Direction)
            var methods = tileMapType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.Name == "ChangeMap" && m.GetParameters().Length == 5);
            var mId = methods.FirstOrDefault();
            if (mId != null)
                _harmony.Patch(original: mId, prefix: new HarmonyMethod(typeof(ProjectChorusCore), nameof(TileMapManager_ChangeMapById_Prefix)));
        }

        private void PatchMethod(Type type, string methodName)
        {
            _harmony.Patch(
                original: AccessTools.Method(type, methodName),
                prefix: new HarmonyMethod(typeof(ProjectChorusCore), nameof(FeedText_Prefix))
            );
        }

        #endregion

        #region Harmony Patch Methods

        public static void FeedText_Prefix(object __instance, string text, string playerName)
        {
            var instance = GetInstance();
            if (instance == null) return;

            try
            {
                instance._logger.LogDebug($"{__instance.GetType().Name} Player: {playerName}");
                instance._logger.LogDebug($"{__instance.GetType().Name} Text (оригинал): {text?.Replace("\n", "\\n") ?? string.Empty}");

                string patch = $"{__instance.GetType().Name}.FeedText";

                instance._voiceFragments = instance._textProcessor.SplitFragmentsByControlNext(text);
                instance._currentVoiceIndex = 0;

                for (int i = 0; i < instance._voiceFragments.Count; i++)
                {
                    instance.AddTextToJsonBankAsync(instance._voiceFragments[i], patch).Wait();
                }

                if (instance._voiceFragments.Count > 0)
                    instance.PlayExternalVoiceLineForFragmentAsync(instance._voiceFragments[0], patch).Wait();
            }
            catch (Exception ex)
            {
                instance._errorHandler.HandleException(ex, "FeedText_Prefix", instance._logger);
            }
        }

        public static void SetText_Prefix(object __instance, string text)
        {
            var instance = GetInstance();
            if (instance == null) return;

            try
            {
                instance._logger.LogDebug($"TWM.Textbox SetText: {text}");
                string patch = $"{__instance.GetType().Name}.SetText";
                instance.AddTextToJsonBankAsync(text, patch).Wait();
            }
            catch (Exception ex)
            {
                instance._errorHandler.HandleException(ex, "SetText_Prefix", instance._logger);
            }
        }

        public static void ProcessText_Prefix(ModalWindow __instance, string text)
        {
            var instance = GetInstance();
            if (instance == null) return;

            try
            {
                instance._logger.LogDebug($"ModalWindow ProcessText called");
                instance._logger.LogDebug($"Original text: {text}");
                string patch = "ModalWindow.ProcessText";
                instance.AddTextToJsonBankAsync(text, patch).Wait();
                instance.TryPlayAudioForTextAsync(text, patch).Wait();
            }
            catch (Exception ex)
            {
                instance._errorHandler.HandleException(ex, "ProcessText_Prefix", instance._logger);
            }
        }

        public static void HintBox_Constructor_Prefix(Vec2 screenCenter, string text)
        {
            var instance = GetInstance();
            if (instance == null) return;

            try
            {
                instance._logger.LogDebug($"HintBox Created at {screenCenter}");
                instance._logger.LogDebug($"HintBox Text: {text}");
                string patch = "HintBox.Constructor";
                instance.AddTextToJsonBankAsync(text, patch).Wait();
                instance.TryPlayAudioForTextAsync(text, patch).Wait();
            }
            catch (Exception ex)
            {
                instance._errorHandler.HandleException(ex, "HintBox_Constructor_Prefix", instance._logger);
            }
        }

        public static void ProcessInputText_Postfix(object __instance)
        {
            var instance = GetInstance();
            if (instance == null) return;

            try
            {
                var inputTextField = __instance.GetType().GetField("inputText", BindingFlags.NonPublic | BindingFlags.Instance);
                string inputText = inputTextField?.GetValue(__instance) as string;

                if (!string.IsNullOrWhiteSpace(inputText) && (instance._voiceFragments == null || instance._voiceFragments.Count == 0))
                {
                    instance._voiceFragments = instance._textProcessor.SplitFragmentsByControlNext(inputText);
                    instance._currentVoiceIndex = 0;

                    var forcedNodFieldInit = __instance.GetType().GetField("forcedNod", BindingFlags.NonPublic | BindingFlags.Instance);
                    bool forcedNodInit = forcedNodFieldInit != null && (bool)forcedNodFieldInit.GetValue(__instance);

                    if (instance._voiceFragments.Count > 0 && !forcedNodInit)
                    {
                        instance.PlayExternalVoiceLineForFragmentAsync(instance._voiceFragments[0]).Wait();
                        instance._logger.LogDebug($"[Voice] Инициализирована озвучка {instance._voiceFragments.Count} фрагментов, запущен 1-й фрагмент");
                    }
                }

                var forcedNodField = __instance.GetType().GetField("forcedNod", BindingFlags.NonPublic | BindingFlags.Instance);
                bool forcedNod = forcedNodField != null && (bool)forcedNodField.GetValue(__instance);

                if (!forcedNod && instance._wasForcedNodLastFrame)
                {
                    instance._currentVoiceIndex++;
                    if (instance._currentVoiceIndex < instance._voiceFragments.Count)
                    {
                        instance.PlayExternalVoiceLineForFragmentAsync(instance._voiceFragments[instance._currentVoiceIndex]).Wait();
                        instance._logger.LogDebug($"[Voice] Запущена озвучка фрагмента {instance._currentVoiceIndex + 1}/{instance._voiceFragments.Count}");
                    }
                }

                instance._wasForcedNodLastFrame = forcedNod;
            }
            catch (Exception ex)
            {
                instance._errorHandler.HandleException(ex, "ProcessInputText_Postfix", instance._logger);
            }
        }

        public static void TileMapManager_ChangeMapByName_Prefix(TileMapManager __instance, string mapName)
        {
            var instance = GetInstance();
            if (instance == null) return;

            try
            {
                instance._logger.LogDebug($"[Map] Entering ChangeMapByName: '{mapName}'");

                string display = null;
                var field = __instance.GetType().GetField("GameMode", BindingFlags.NonPublic | BindingFlags.Instance);
                if (field != null)
                {
                    var gameMode = field.GetValue(__instance);
                    if (gameMode != null)
                    {
                        var mapListField = gameMode.GetType().GetField("MapList", BindingFlags.Public | BindingFlags.Instance);
                        if (mapListField != null)
                        {
                            var mapList = mapListField.GetValue(gameMode) as System.Collections.IEnumerable;
                            if (mapList != null)
                            {
                                foreach (var m in mapList)
                                {
                                    var mapNameField = m.GetType().GetField("MapName", BindingFlags.Public | BindingFlags.Instance);
                                    var displayNameField = m.GetType().GetField("DisplayName", BindingFlags.Public | BindingFlags.Instance);
                                    if (mapNameField != null && displayNameField != null)
                                    {
                                        var mapNameValue = mapNameField.GetValue(m) as string;
                                        if (mapNameValue == mapName)
                                        {
                                            display = displayNameField.GetValue(m) as string;
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                instance._currentLevelName = !string.IsNullOrEmpty(display) ? display : (mapName ?? ModConstants.UnknownLevel);
                instance._logger.LogDebug($"[Map] CurrentLevelName set to '{instance._currentLevelName}'");
            }
            catch (Exception ex)
            {
                instance._errorHandler.HandleException(ex, "TileMapManager_ChangeMapByName_Prefix", instance._logger);
            }
        }

        public static void TileMapManager_ChangeMapById_Prefix(
            TileMapManager __instance,
            int mapId,
            float xTile,
            float yTile,
            float time,
            Entity.Direction direction)
        {
            var instance = GetInstance();
            if (instance == null) return;

            try
            {
                instance._logger.LogDebug($"[Map] Entering ChangeMapById: '{mapId}'");

                string display = null;
                try
                {
                    var getNameMethod = __instance.GetType().GetMethod("GetMapName", BindingFlags.Public | BindingFlags.Instance);
                    if (getNameMethod != null)
                    {
                        display = getNameMethod.Invoke(__instance, new object[] { mapId }) as string;
                    }
                }
                catch (Exception innerEx)
                {
                    instance._logger.LogDebug($"GetMapName failed: {innerEx.Message}");
                }

                instance._currentLevelName = !string.IsNullOrEmpty(display) ? display : $"map{mapId}";
                instance._logger.LogDebug($"[Map] CurrentLevelName set to '{instance._currentLevelName}'");
            }
            catch (Exception ex)
            {
                instance._errorHandler.HandleException(ex, "TileMapManager_ChangeMapById_Prefix", instance._logger);
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Получает экземпляр мода (для статических методов Harmony)
        /// </summary>
        private static ProjectChorusCore GetInstance()
        {
            return _instance;
        }

        private static ProjectChorusCore _instance;

        /// <summary>
        /// Добавляет текст в JSON банк
        /// </summary>
        private async Task AddTextToJsonBankAsync(string text, string patchName)
        {
            if (!_validationHelper.IsValidText(text) || !_validationHelper.IsValidPatchName(patchName))
                return;

            try
            {
                var isGlobalPatch = _globalKeysManager.IsGlobalKey(text, patchName);
                var levelKey = isGlobalPatch ? ModConstants.GlobalLevelKey : _currentLevelName;

                await _jsonBankManager.AddTextToBankAsync(text, patchName, levelKey);
            }
            catch (Exception ex)
            {
                _errorHandler.HandleException(ex, "AddTextToJsonBank", _logger);
            }
        }

        /// <summary>
        /// Пытается воспроизвести аудио для текста
        /// </summary>
        private async Task TryPlayAudioForTextAsync(string text, string patchName)
        {
            if (!_validationHelper.IsValidText(text))
                return;

            try
            {
                var audioFile = await _jsonBankManager.FindAudioFileAsync(text, patchName, _currentLevelName);
                if (string.IsNullOrEmpty(audioFile))
                {
                    _logger.LogDebug($"No audio filename mapped for this text (lookup='{_textProcessor.CleanTextForAudio(text)}').");
                    return;
                }

                var baseDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppDomain.CurrentDomain.BaseDirectory;
                var candidatePath = Path.Combine(baseDir, ModConstants.DefaultVoiceLinesPath, audioFile);

                if (!File.Exists(candidatePath))
                {
                    // fallback: sometimes audio stored as relative path inside audioName
                    var alt = Path.Combine(baseDir, ModConstants.DefaultVoiceLinesPath, audioFile);
                    if (File.Exists(alt))
                        candidatePath = alt;
                    else
                    {
                        _logger.LogDebug($"Audio file not found at '{candidatePath}' or '{alt}'.");
                        return;
                    }
                }

                var config = _configurationManager.CurrentConfiguration;
                await _audioManager.PlayAudioAsync(candidatePath, config.AudioSettings.DefaultVolume, config.AudioSettings.DefaultPitch);
            }
            catch (Exception ex)
            {
                _errorHandler.HandleException(ex, "TryPlayAudioForText", _logger);
            }
        }

        /// <summary>
        /// Воспроизводит озвучку для фрагмента
        /// </summary>
        private async Task PlayExternalVoiceLineForFragmentAsync(string fragment, string patchName = null)
        {
            await TryPlayAudioForTextAsync(fragment, patchName);
        }

        #endregion
    }
}
