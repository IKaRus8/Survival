using System;
using Features.Battle.Data.Models;
using Features.Levels.Data.Models;

namespace Features.Battle.Interfaces
{
    /// <summary>Состояние и операции одной сценической попытки Survival.</summary>
    public interface IBattleRun
    {
        /// <summary>Параметры попытки, полученные при загрузке сцены.</summary>
        LevelRunSpec Spec { get; }

        /// <summary>Текущая фаза попытки.</summary>
        BattlePhase Phase { get; }

        /// <summary>Зафиксированный итог или null, пока попытка активна.</summary>
        BattleResult Result { get; }

        /// <summary>Игрок начал уход из попытки или её сцена завершила работу.</summary>
        bool IsLeaving { get; }

        /// <summary>Однократно сообщает зафиксированный итог синхронным подписчикам.</summary>
        event Action<BattleResult> BattleFinished;

        /// <summary>Принимает кадр Unity, в котором истекло время. Победа определяется после этого кадра.</summary>
        void ReportTimeExpired(int frame);

        /// <summary>Принимает кадр Unity первого смертельного удара. Зафиксированный итог сохраняется.</summary>
        void ReportHeroDeath(int frame);

        /// <summary>Начинает выход из сцены. Активная попытка получает исход выхода, готовый итог сохраняется.</summary>
        void RequestExit();
    }
}
