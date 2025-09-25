using HarmonyLib;
using NAudio.Wave;
using Newtonsoft.Json;
using OneShotMG;
using OneShotMG.src;
using OneShotMG.src.Map;
using OneShotMG.src.MessageBox;
using OneShotMG.src.TWM;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using WorldMachineLoader.API.Core;
using WorldMachineLoader.API.Interfaces;

namespace textlogger
{
    public class textlogger : IMod
    {
        private ModContext _context;
        private Harmony _harmony;
        private static ModContext StaticContext;
        private static readonly string JsonBankPath = Path.Combine(
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppDomain.CurrentDomain.BaseDirectory,
            "data",
            "textbank.json"
        );
        private static IWavePlayer _naudioPlayer;
        private static AudioFileReader _naudioReader;
        // текущее имя уровня (обновляем в TileMapManager_ChangeMap префиксах)
        private static string CurrentLevelName = "UnknownLevel";


        // Для озвучки фрагментов
        private static List<string> _voiceFragments = new List<string>();
        private static int _currentVoiceIndex = 0;
        private static bool _wasForcedNodLastFrame = false;

        // Добавить глобальную константу в начало класса
        private const string GlobalLevelKey = "__GLOBAL__";

        public void OnLoad(ModContext modContext)
        {
            _context = modContext;
            StaticContext = modContext;
            _harmony = new Harmony("net.referr.textlogger");

            PatchFeedTextMethods();
            PatchTextboxSetText();
            PatchHintBoxConstructor();
            PatchModalWindowProcessText();

            // Патч для ProcessInputText
            PatchTextBoxProcessInputText();

            // Патч для логирования смены карты
            PatchTileMapManagerChange();

            _context.Logger.Log("Text Logger Mod loaded!");
        }

        public void OnShutdown()
        {
            _harmony.UnpatchAll();
            _context.Logger.Log("Text Logger Mod unloaded!");
        }

        private void PatchFeedTextMethods()
        {
            PatchMethod(typeof(CreditsBox), "FeedText");
            PatchMethod(typeof(DesktopBox), "FeedText");
            PatchMethod(typeof(DocBox), "FeedText");
            PatchMethod(typeof(EdBox), "FeedText");
            PatchMethod(typeof(TextBox), "FeedText"); // ВЕРНУЛ патч для TextBox.FeedText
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
                        prefix: new HarmonyMethod(typeof(textlogger), nameof(SetText_Prefix))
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
                        prefix: new HarmonyMethod(typeof(textlogger), nameof(ProcessText_Prefix))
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
                        prefix: new HarmonyMethod(typeof(textlogger), nameof(HintBox_Constructor_Prefix))
                    );
                }
            }
        }

        // Добавляем патчинг TileMapManager.ChangeMap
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
                _harmony.Patch(original: mName, prefix: new HarmonyMethod(typeof(textlogger), nameof(TileMapManager_ChangeMapByName_Prefix)));

            // ChangeMap(int, float, float, float, Entity.Direction) — используем параметры через Harmony (параметры необязательны в префиксах)
            var methods = tileMapType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.Name == "ChangeMap" && m.GetParameters().Length == 5);
            var mId = methods.FirstOrDefault();
            if (mId != null)
                _harmony.Patch(original: mId, prefix: new HarmonyMethod(typeof(textlogger), nameof(TileMapManager_ChangeMapById_Prefix)));
        }

        // Prefix для ChangeMap(string)
        public static void TileMapManager_ChangeMapByName_Prefix(TileMapManager __instance, string mapName)
        {
            try
            {
                StaticContext.Logger.Log($"[Map] Entering ChangeMapByName: '{mapName}'");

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

                if (!string.IsNullOrEmpty(display))
                    CurrentLevelName = display;
                else
                    CurrentLevelName = mapName ?? "UnknownLevel";

                StaticContext.Logger.Log($"[Map] CurrentLevelName set to '{CurrentLevelName}'");
            }
            catch (Exception ex)
            {
                try { StaticContext?.Logger.Log($"TileMapManager_ChangeMapByName_Prefix error: {ex}"); } catch { }
            }
        }

        // Prefix для ChangeMap(int, float, float, float, Direction)
        public static void TileMapManager_ChangeMapById_Prefix(
        TileMapManager __instance,
        int mapId,
        float xTile,
        float yTile,
        float time,
        Entity.Direction direction)
        {
            try
            {
                StaticContext.Logger.Log($"[Map] Entering ChangeMapById: '{mapId}'");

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
                    try { StaticContext?.Logger.Log($"GetMapName failed: {innerEx}"); } catch { }
                }

                if (!string.IsNullOrEmpty(display))
                    CurrentLevelName = display;
                else
                    CurrentLevelName = $"map{mapId}";

                StaticContext.Logger.Log($"[Map] CurrentLevelName set to '{CurrentLevelName}'");
            }
            catch (Exception ex)
            {
                try { StaticContext?.Logger.Log($"TileMapManager_ChangeMapById_Prefix error: {ex}"); } catch { }
            }
        }

        private void PatchMethod(Type type, string methodName)
        {
            _harmony.Patch(
                original: AccessTools.Method(type, methodName),
                prefix: new HarmonyMethod(typeof(textlogger), nameof(FeedText_Prefix))
            );
        }

        // Патч для ProcessInputText
        private void PatchTextBoxProcessInputText()
        {
            var textBoxType = typeof(TextBox);
            var method = AccessTools.Method(textBoxType, "ProcessInputText", new Type[] { typeof(bool) });
            if (method != null)
            {
                _harmony.Patch(
                    original: method,
                    postfix: new HarmonyMethod(typeof(textlogger), nameof(ProcessInputText_Postfix))
                );
            }
        }

        // Новый FeedText_Prefix для TextBox
        private static void FeedText_Prefix(object __instance, string text, string playerName)
        {
            StaticContext.Logger.Log($"{__instance.GetType().Name} Player: {playerName}");
            // Покажем оригинальную строку с видимыми escape-последовательностями
            StaticContext.Logger.Log($"{__instance.GetType().Name} Text (оригинал): {text?.Replace("\n", "\\n") ?? string.Empty}");

            // Разделяем на фрагменты по \>
            string patch = $"{__instance.GetType().Name}.FeedText";

            _voiceFragments = SplitFragmentsByControlNext(text);
            _currentVoiceIndex = 0;

            for (int i = 0; i < _voiceFragments.Count; i++)
            {
                AddTextToJsonBank(_voiceFragments[i], patch);
            }

            if (_voiceFragments.Count > 0)
                PlayExternalVoiceLineForFragment(_voiceFragments[0], patch);
        }

        private static void SetText_Prefix(object __instance, string text)
        {
            StaticContext.Logger.Log($"TWM.Textbox SetText: {text}");
            string patch = $"{__instance.GetType().Name}.SetText";
            AddTextToJsonBank(text, patch);

            // Убираем раннюю инициализацию фрагментов здесь — делаем её в ProcessInputText_Postfix
        }

        private static void ProcessText_Prefix(ModalWindow __instance, string text)
        {
            StaticContext.Logger.Log($"ModalWindow ProcessText called");
            StaticContext.Logger.Log($"Original text: {text}");
            string patch = "ModalWindow.ProcessText";
            AddTextToJsonBank(text, patch);
            TryPlayAudioForText(text, patch);
        }

        private static void HintBox_Constructor_Prefix(Vec2 screenCenter, string text)
        {
            StaticContext.Logger.Log($"HintBox Created at {screenCenter}");
            StaticContext.Logger.Log($"HintBox Text: {text}");
            string patch = "HintBox.Constructor";
            AddTextToJsonBank(text, patch);
            TryPlayAudioForText(text, patch);
        }

        // Патч: Postfix для ProcessInputText
        // === FIX: корректная инициализация фрагментов ===
        private static void ProcessInputText_Postfix(object __instance)
        {
            try
            {
                var inputTextField = __instance.GetType().GetField("inputText", BindingFlags.NonPublic | BindingFlags.Instance);
                string inputText = inputTextField != null ? inputTextField.GetValue(__instance) as string : null;
                //StaticContext.Logger.Log($"[ProcessInputText_Postfix] inputText: {inputText}");

                if (!string.IsNullOrWhiteSpace(inputText) && (_voiceFragments == null || _voiceFragments.Count == 0))
                {
                    _voiceFragments = SplitFragmentsByControlNext(inputText);
                    _currentVoiceIndex = 0;

                    //StaticContext.Logger.Log($"[Voice] Всего фрагментов: {_voiceFragments.Count}");
                    for (int i = 0; i < _voiceFragments.Count; i++)
                    {
                        //StaticContext.Logger.Log($"[Voice] Фрагмент {i + 1}: {_voiceFragments[i]}");
                        // Кладём в банк СТРОГО очищенный ключ (без JsonEscape!)
                        //AddTextToJsonBank(_voiceFragments[i]);
                    }

                    var forcedNodFieldInit = __instance.GetType().GetField("forcedNod", BindingFlags.NonPublic | BindingFlags.Instance);
                    bool forcedNodInit = forcedNodFieldInit != null && (bool)forcedNodFieldInit.GetValue(__instance);

                    if (_voiceFragments.Count > 0 && !forcedNodInit)
                    {
                        PlayExternalVoiceLineForFragment(_voiceFragments[0]);
                        StaticContext.Logger.Log($"[Voice] Инициализирована озвучка {_voiceFragments.Count} фрагментов, запущен 1-й фрагмент");
                    }
                }
            }
            catch (Exception ex)
            {
                try { StaticContext?.Logger.Log($"ProcessInputText_Postfix init error: {ex}"); } catch { }
            }

            var forcedNodField = __instance.GetType().GetField("forcedNod", BindingFlags.NonPublic | BindingFlags.Instance);
            bool forcedNod = forcedNodField != null && (bool)forcedNodField.GetValue(__instance);

            /*if (forcedNod && !_wasForcedNodLastFrame) // Данный кусок кода только мешает, так как forcedNod ставится в true при достижении конца текста фрагмента. Тем более в PlayExternalVoiceLineForFragment уже есть остановка предыдущего звука, так что предыдущее аудио не будет мешать при запуске новой строки.
            {
                _naudioPlayer?.Stop();
                StaticContext.Logger.Log("[Voice] Остановлена озвучка текущего фрагмента (forcedNod)");
            }*/

            if (!forcedNod && _wasForcedNodLastFrame)
            {
                _currentVoiceIndex++;
                if (_currentVoiceIndex < _voiceFragments.Count)
                {
                    PlayExternalVoiceLineForFragment(_voiceFragments[_currentVoiceIndex]);
                    StaticContext.Logger.Log($"[Voice] Запущена озвучка фрагмента {_currentVoiceIndex + 1}/{_voiceFragments.Count}");
                }
            }

            _wasForcedNodLastFrame = forcedNod;
        }


        // Метод для озвучки фрагмента
        private static void PlayExternalVoiceLineForFragment(string fragment, string patchName = null)
        {
            TryPlayAudioForText(fragment, patchName);
        }

        private static void PlayExternalVoiceLine(string filePath, float volume = 1f, float pitch = 0f)
        {
            try
            {
                StaticContext.Logger.Log($"[NAudio] PlayExternalVoiceLine: {filePath}");

                if (!File.Exists(filePath))
                {
                    StaticContext.Logger.Log($"[NAudio] File not found: {filePath}");
                    return;
                }

                // Останавливаем предыдущий звук, если он был
                _naudioPlayer?.Stop();
                _naudioPlayer?.Dispose();
                _naudioReader?.Dispose();

                _naudioReader = new AudioFileReader(filePath)
                {
                    Volume = volume
                };
                _naudioPlayer = new WaveOutEvent();
                _naudioPlayer.Init(_naudioReader);
                _naudioPlayer.Play();

                StaticContext.Logger.Log($"[NAudio] Playback started for: {filePath}");
            }
            catch (Exception ex)
            {
                StaticContext.Logger.Log($"[NAudio] Error: {ex}");
            }
        }

        // Обновлённый AddTextToJsonBank: при добавлении ключа ищем уже существующее сопоставление в других уровнях и повторно используем audioName, чтобы не дублировать работу
        private static void AddTextToJsonBank(string text, string patchName = "UnknownPatch")
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            try
            {
                var path = JsonBankPath;
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                if (!File.Exists(path))
                    File.WriteAllText(path, "{}", System.Text.Encoding.UTF8);

                var content = File.ReadAllText(path, System.Text.Encoding.UTF8);

                var nested = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, Dictionary<string, string>>>>(content);
                if (nested == null)
                {
                    var flat = JsonConvert.DeserializeObject<Dictionary<string, string>>(content);
                    nested = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>();
                    if (flat != null)
                    {
                        nested["UnknownLevel"] = new Dictionary<string, Dictionary<string, string>>();
                        nested["UnknownLevel"]["UnknownPatch"] = new Dictionary<string, string>(flat);
                    }
                }

                // Проверка на глобальный текст
                var cleanedKey = CleanTextForAudio(text);
                var isGlobalPatch = patchName == "UnknownPatch" || patchName == "HintBox.Constructor" || (patchName == "ModalWindow.ProcessText" & !cleanedKey.Contains("У тебя только одна попытка"))  || cleanedKey == "[Эти вещи не сочетаются.]";
                var levelKey = isGlobalPatch ? GlobalLevelKey : (string.IsNullOrWhiteSpace(CurrentLevelName) ? "UnknownLevel" : CurrentLevelName);

                if (!nested.ContainsKey(levelKey))
                    nested[levelKey] = new Dictionary<string, Dictionary<string, string>>();

                if (!nested[levelKey].ContainsKey(patchName))
                    nested[levelKey][patchName] = new Dictionary<string, string>();

                // Ищем, может ли этот ключ уже иметь назначенный файл в других уровнях/патчах
                string existingAudio = null;
                foreach (var levelKvp in nested)
                {
                    foreach (var patchKvp in levelKvp.Value)
                    {
                        if (patchKvp.Value != null && patchKvp.Value.TryGetValue(cleanedKey, out var audio) && !string.IsNullOrWhiteSpace(audio))
                        {
                            existingAudio = audio;
                            break;
                        }
                    }
                    if (existingAudio != null) break;
                }

                if (!nested[levelKey][patchName].ContainsKey(cleanedKey))
                {
                    nested[levelKey][patchName][cleanedKey] = existingAudio ?? "";
                    File.WriteAllText(path, JsonConvert.SerializeObject(nested, Formatting.Indented), System.Text.Encoding.UTF8);

                    if (!string.IsNullOrEmpty(existingAudio))
                        StaticContext?.Logger.Log($"[Bank] Reused existing audio '{existingAudio}' for key '{cleanedKey}' under {levelKey}/{patchName}");
                    else
                        StaticContext?.Logger.Log($"[Bank] Added key under {levelKey}/{patchName}: '{cleanedKey}'");
                }
            }
            catch (Exception ex)
            {
                try { StaticContext?.Logger.Log($"AddTextToJsonBank error: {ex.Message}"); } catch { }
            }
        }


        private static void TryPlayAudioForText(string text, string patchName = null)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            try
            {
                var path = JsonBankPath;
                if (!File.Exists(path))
                {
                    StaticContext.Logger.Log($"JSON bank not found: {path}");
                    return;
                }

                var json = File.ReadAllText(path,System.Text.Encoding.UTF8);
                var bank = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, Dictionary<string, string>>>>(json);

                // Обработка старого формата — конвертируем во временный bank
                if (bank == null)
                {
                    var flat = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
                    bank = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>();
                    if (flat != null)
                    {
                        bank["UnknownLevel"] = new Dictionary<string, Dictionary<string, string>>();
                        bank["UnknownLevel"]["UnknownPatch"] = new Dictionary<string, string>(flat);
                    }
                }

                if (bank == null || bank.Count == 0)
                {
                    StaticContext.Logger.Log("JSON bank is empty after deserialization.");
                    return;
                }

                var lookup = CleanTextForAudio(text);

                // 1) Current level + patchName
                string foundAudio = null;
                string foundLevel = null;
                string foundPatch = null;

                if (!string.IsNullOrEmpty(CurrentLevelName))
                {
                    if (!string.IsNullOrEmpty(patchName) && bank.TryGetValue(CurrentLevelName, out var patches1) && patches1.TryGetValue(patchName, out var map1) && map1.TryGetValue(lookup, out var audio1))
                    {
                        foundAudio = audio1; foundLevel = CurrentLevelName; foundPatch = patchName;
                    }

                    // 2) Current level + any patch
                    if (foundAudio == null && bank.TryGetValue(CurrentLevelName, out var patches2))
                    {
                        foreach (var kv in patches2)
                        {
                            if (kv.Value != null && kv.Value.TryGetValue(lookup, out var audio2) && !string.IsNullOrEmpty(audio2))
                            {
                                foundAudio = audio2; foundLevel = CurrentLevelName; foundPatch = kv.Key; break;
                            }
                        }
                    }
                }

                // 3) Any level + patchName
                if (foundAudio == null && !string.IsNullOrEmpty(patchName))
                {
                    foreach (var levelKvp in bank)
                    {
                        if (levelKvp.Value != null && levelKvp.Value.TryGetValue(patchName, out var map3) && map3.TryGetValue(lookup, out var audio3) && !string.IsNullOrEmpty(audio3))
                        {
                            foundAudio = audio3; foundLevel = levelKvp.Key; foundPatch = patchName; break;
                        }
                    }
                }

                // 4) Global search
                if (foundAudio == null)
                {
                    foreach (var levelKvp in bank)
                    {
                        foreach (var patchKvp in levelKvp.Value)
                        {
                            if (patchKvp.Value != null && patchKvp.Value.TryGetValue(lookup, out var audio4) && !string.IsNullOrEmpty(audio4))
                            {
                                foundAudio = audio4; foundLevel = levelKvp.Key; foundPatch = patchKvp.Key; break;
                            }
                        }
                        if (foundAudio != null) break;
                    }
                }

                if (string.IsNullOrEmpty(foundAudio))
                {
                    StaticContext.Logger.Log($"No audio filename mapped for this text (lookup='{lookup}').");
                    return;
                }

                var baseDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppDomain.CurrentDomain.BaseDirectory;
                var candidatePath = Path.Combine(baseDir, "data", "VoiceLines", foundLevel, foundPatch, foundAudio);
                StaticContext.Logger.Log($"[TryPlayAudio] resolved '{lookup}' -> '{foundAudio}', trying '{candidatePath}'");

                if (!File.Exists(candidatePath))
                {
                    // fallback: sometimes audio stored as relative path inside audioName
                    var alt = Path.Combine(baseDir, "data", "VoiceLines", foundAudio);
                    if (File.Exists(alt))
                        candidatePath = alt;
                    else
                    {
                        StaticContext.Logger.Log($"Audio file not found at '{candidatePath}' or '{alt}'.");
                        return;
                    }
                }

                PlayExternalVoiceLine(candidatePath);
            }
            catch (Exception ex)
            {
                try { StaticContext?.Logger.Log($"TryPlayAudioForText exception: {ex}"); } catch { }
            }
        }


        // Метод для очистки текста от управляющих последовательностей перед поиском/сохранением аудио
        // === FIX: единая очистка для аудио/ключей ===
        private static string CleanTextForAudio(string text)
        {
            return CleanTextForAudio_Strict(text);
        }


        // === FIX: универсальный парсер управляющих кодов ===
        private static List<string> SplitFragmentsByControlNext(string text)
        {
            var fragments = new List<string>();
            var sb = new StringBuilder();

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];

                if (ch == '\\' && i + 1 < text.Length)
                {
                    char next = text[i + 1];

                    // Разделитель фрагмента: \>
                    if (next == '>')
                    {
                        fragments.Add(sb.ToString());
                        sb.Clear();
                        i++; // пропускаем '>'
                        continue;
                    }

                    // Паузы/ожидания: \. и \|
                    if (next == '.' || next == '|')
                    {
                        i++;
                        continue;
                    }

                    // Перенос: \n
                    if (next == 'n')
                    {
                        sb.Append('\n');
                        i++;
                        continue;
                    }

                    // Маркер имени игрока \p — игнорируем
                    if (next == 'p')
                    {
                        i++;
                        continue;
                    }

                    // Цвет \cX — игнорируем целиком
                    if (next == 'c')
                    {
                        if (i + 2 < text.Length && char.IsDigit(text[i + 2]))
                            i += 2;
                        else
                            i++; // просто пропускаем \c
                        continue;
                    }

                    // Переменная \v[123] — игнорируем всю конструкцию
                    if (next == 'v')
                    {
                        int j = i + 2;
                        if (j < text.Length && text[j] == '[')
                        {
                            j++;
                            while (j < text.Length && text[j] != ']') j++;
                            i = (j < text.Length) ? j : j - 1;
                            continue;
                        }
                        i++; // просто \v — пропускаем
                        continue;
                    }

                    // Портрет/ник \@name — пропускаем до пробела/слэша
                    if (next == '@')
                    {
                        int j = i + 2;
                        while (j < text.Length && !char.IsWhiteSpace(text[j]) && text[j] != '\\') j++;
                        i = j - 1;
                        continue;
                    }

                    // По умолчанию: это неуправляющий \X — отбросим сам слеш, оставим символ (если он «обычный»)
                    i++; // съели слеш
                    if (i < text.Length)
                        sb.Append(text[i]);
                    continue;
                }

                // Обычный символ
                sb.Append(ch);
            }

            fragments.Add(sb.ToString());
            // Убираем пустые хвосты, но не удаляем валидные пустые между \>
            for (int k = fragments.Count - 1; k >= 0; k--)
            {
                if (fragments[k] == null) fragments.RemoveAt(k);
            }
            return fragments;
        }

        private static string CleanTextForAudio_Strict(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            // Получаем фрагменты (парсер убирает управляющие конструкции)
            var frags = SplitFragmentsByControlNext(text);

            // Склеиваем фрагменты в единый текст для ключа и нормализуем
            var joined = string.Join(" ", frags ?? new List<string>());
            return NormalizeForBank(joined);
        }


        // Новая вспомогательная нормализация для ключей/банка
        private static string NormalizeForBank(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;

            // Заменим literal \n и реальные переводы строки на пробел
            s = s.Replace("\\n", " ");
            s = s.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ");

            // Удаляем цветовые коды \cX и переменные \v[123]
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\\c\d", "");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\\v\[\d+\]", "");

            // Удаляем одиночные квадратные скобки с одной цифрой: [2]
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\[\d\]", "");

            // Удаляем маркеры имени/портрета @name оставшиеся слэши и прочие escape-последовательности
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\\[@>.\|p]", "");
            s = s.Replace("\\", "");

            // Нормализация пробелов
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ").Trim();

            return s;
        }
    }
}