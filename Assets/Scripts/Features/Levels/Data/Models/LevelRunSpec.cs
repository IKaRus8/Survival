using System;

namespace Features.Levels.Data.Models
{
    /// <summary>Неизменяемая спецификация одной попытки уровня.</summary>
    public sealed class LevelRunSpec
    {
        /// <summary>Уникальный идентификатор попытки.</summary>
        public Guid RunId { get; }

        /// <summary>Ключ сцены уровня для загрузки.</summary>
        public string LevelKey { get; }

        /// <summary>Длительность попытки в секундах.</summary>
        public int DurationSeconds { get; }

        /// <summary>Фиксирует параметры и создаёт идентификатор новой попытки.</summary>
        public LevelRunSpec(string levelKey, int durationSeconds)
        {
            RunId = Guid.NewGuid();
            LevelKey = levelKey;
            DurationSeconds = durationSeconds;
        }
    }
}
