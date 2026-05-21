using System;
using System.IO;
using System.Threading.Tasks;
using NAudio.Wave;
using ProjectChorus.Core.Interfaces;

namespace ProjectChorus.Core.Services
{
    /// <summary>
    /// Реализация менеджера аудио
    /// </summary>
    public class AudioManager : IAudioManager, IDisposable
    {
        private readonly ILogger _logger;
        private IWavePlayer _naudioPlayer;
        private AudioFileReader _naudioReader;
        private bool _disposed = false;

        public AudioManager(ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Воспроизводит аудиофайл
        /// </summary>
        public Task PlayAudioAsync(string filePath, float volume = 1f, float pitch = 0f)
        {
            return Task.Run(() =>
            {
                if (_disposed)
                    throw new ObjectDisposedException(nameof(AudioManager));

                try
                {
                    _logger.LogDebug($"[AudioManager] PlayAudioAsync: {filePath}");

                    if (!File.Exists(filePath))
                    {
                        _logger.LogError($"[AudioManager] File not found: {filePath}");
                        return;
                    }

                    // Останавливаем предыдущий звук, если он был
                    StopAudio();

                    _naudioReader = new AudioFileReader(filePath)
                    {
                        Volume = Math.Max(0f, Math.Min(1f, volume)) // Ограничиваем volume от 0 до 1
                    };

                    _naudioPlayer = new WaveOutEvent();
                    _naudioPlayer.Init(_naudioReader);
                    _naudioPlayer.Play();

                    _logger.LogDebug($"[AudioManager] Playback started for: {filePath}");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"[AudioManager] Error playing audio: {ex.Message}");
                    throw;
                }
            });
        }

        /// <summary>
        /// Останавливает текущее воспроизведение
        /// </summary>
        public void StopAudio()
        {
            try
            {
                _naudioPlayer?.Stop();
                _naudioPlayer?.Dispose();
                _naudioReader?.Dispose();
                
                _naudioPlayer = null;
                _naudioReader = null;
            }
            catch (Exception ex)
            {
                _logger.LogError($"[AudioManager] Error stopping audio: {ex.Message}");
            }
        }

        /// <summary>
        /// Проверяет, воспроизводится ли аудио в данный момент
        /// </summary>
        public bool IsPlaying => _naudioPlayer?.PlaybackState == PlaybackState.Playing;

        /// <summary>
        /// Освобождает ресурсы
        /// </summary>
        public void Dispose()
        {
            if (!_disposed)
            {
                StopAudio();
                _disposed = true;
            }
        }
    }
}
