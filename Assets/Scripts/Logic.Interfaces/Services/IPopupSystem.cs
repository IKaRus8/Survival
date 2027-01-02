using System;
using Cysharp.Threading.Tasks;

namespace Logic.Interfaces.Services
{
    public interface IPopupSystem
    {
        /// <summary>Создаёт окно в исходном корне сцены, если корень и запрос показа ещё действуют.</summary>
        UniTask<T> ShowPopup<T>(string key, Func<bool> canShow = null);
    }
}
