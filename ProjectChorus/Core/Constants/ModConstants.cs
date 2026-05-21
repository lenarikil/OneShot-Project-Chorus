namespace ProjectChorus.Core.Constants
{
    /// <summary>
    /// Константы мода
    /// </summary>
    public static class ModConstants
    {
        /// <summary>
        /// Ключ для глобального уровня
        /// </summary>
        public const string GlobalLevelKey = "__GLOBAL__";

        /// <summary>
        /// Имя неизвестного патча
        /// </summary>
        public const string UnknownPatch = "UnknownPatch";

        /// <summary>
        /// Имя неизвестного уровня
        /// </summary>
        public const string UnknownLevel = "UnknownLevel";

        /// <summary>
        /// Путь к папке с озвучкой по умолчанию
        /// </summary>
        public const string DefaultVoiceLinesPath = "data/VoiceLines";

        /// <summary>
        /// Путь к JSON банку по умолчанию
        /// </summary>
        public const string DefaultJsonBankPath = "data/textbank.json";

        /// <summary>
        /// Путь к конфигурации по умолчанию
        /// </summary>
        public const string DefaultConfigPath = "data/config.json";

        /// <summary>
        /// Путь к конфигурации глобальных ключей по умолчанию
        /// </summary>
        public const string DefaultGlobalKeysConfigPath = "data/globalkeys.json";

        /// <summary>
        /// Максимальная длина текста
        /// </summary>
        public const int MaxTextLength = 10000;

        /// <summary>
        /// Максимальная длина имени патча
        /// </summary>
        public const int MaxPatchNameLength = 100;

        /// <summary>
        /// Максимальная длина имени уровня
        /// </summary>
        public const int MaxLevelNameLength = 100;

        /// <summary>
        /// Минимальная громкость аудио
        /// </summary>
        public const float MinVolume = 0.0f;

        /// <summary>
        /// Максимальная громкость аудио
        /// </summary>
        public const float MaxVolume = 1.0f;
    }
}
