using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectChorus.Core.Interfaces
{
    /// <summary>
    /// Интерфейс для управления аудиофайлами
    /// </summary>
    public interface IAudioManager
    {
        /// <summary>
        /// Воспроизводит аудиофайл
        /// </summary>
        /// <param name="filePath">Путь к аудиофайлу</param>
        /// <param name="volume">Громкость (0.0 - 1.0)</param>
        /// <param name="pitch">Высота тона</param>
        Task PlayAudioAsync(string filePath, float volume = 1f, float pitch = 0f);

        /// <summary>
        /// Останавливает текущее воспроизведение
        /// </summary>
        void StopAudio();

        /// <summary>
        /// Проверяет, воспроизводится ли аудио в данный момент
        /// </summary>
        bool IsPlaying { get; }

        /// <summary>
        /// Освобождает ресурсы
        /// </summary>
        void Dispose();
    }
}
