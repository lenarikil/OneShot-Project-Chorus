using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectChorus.Core.Interfaces
{
    /// <summary>
    /// Интерфейс для управления JSON банком данных
    /// </summary>
    public interface IJsonBankManager
    {
        /// <summary>
        /// Добавляет текст в банк данных
        /// </summary>
        /// <param name="text">Текст для добавления</param>
        /// <param name="patchName">Имя патча</param>
        /// <param name="levelName">Имя уровня</param>
        Task AddTextToBankAsync(string text, string patchName, string levelName);

        /// <summary>
        /// Ищет аудиофайл для текста
        /// </summary>
        /// <param name="text">Текст для поиска</param>
        /// <param name="patchName">Имя патча</param>
        /// <param name="levelName">Имя уровня</param>
        /// <returns>Путь к аудиофайлу или null</returns>
        Task<string> FindAudioFileAsync(string text, string patchName, string levelName);

        /// <summary>
        /// Загружает банк данных из файла
        /// </summary>
        Task LoadBankAsync();

        /// <summary>
        /// Сохраняет банк данных в файл
        /// </summary>
        Task SaveBankAsync();

        /// <summary>
        /// Получает статистику банка данных
        /// </summary>
        Task<BankStatistics> GetStatisticsAsync();
    }

    /// <summary>
    /// Статистика банка данных
    /// </summary>
    public class BankStatistics
    {
        public int TotalLevels { get; set; }
        public int TotalPatches { get; set; }
        public int TotalTextEntries { get; set; }
        public int EntriesWithAudio { get; set; }
        public Dictionary<string, int> LevelCounts { get; set; } = new Dictionary<string, int>();
    }
}
