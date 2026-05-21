using System.Collections.Generic;

namespace ProjectChorus.Core.Interfaces
{
    /// <summary>
    /// Интерфейс для обработки текста игры
    /// </summary>
    public interface ITextProcessor
    {
        /// <summary>
        /// Разделяет текст на фрагменты по управляющим последовательностям
        /// </summary>
        /// <param name="text">Исходный текст</param>
        /// <returns>Список фрагментов</returns>
        List<string> SplitFragmentsByControlNext(string text);

        /// <summary>
        /// Очищает текст от управляющих последовательностей для использования в качестве ключа
        /// </summary>
        /// <param name="text">Исходный текст</param>
        /// <returns>Очищенный текст</returns>
        string CleanTextForAudio(string text);

        /// <summary>
        /// Нормализует текст для банка данных
        /// </summary>
        /// <param name="text">Исходный текст</param>
        /// <returns>Нормализованный текст</returns>
        string NormalizeForBank(string text);
    }
}
