using Features.Levels.Data.Models;

namespace Features.Levels.Interfaces
{
    /// <summary>Передаёт спецификацию попытки сцене текущей загрузки.</summary>
    public interface ILevelRunSpecSource
    {
        /// <summary>Однократно забирает спецификацию. Без ожидаемой передачи вызов завершается ошибкой.</summary>
        LevelRunSpec TakeSpec();
    }
}
