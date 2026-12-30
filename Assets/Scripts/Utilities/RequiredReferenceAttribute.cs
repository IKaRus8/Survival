using System;
using UnityEngine;

namespace Utilities
{
    /// <summary>
    /// Помечает сериализуемое поле со ссылкой на объект Unity как обязательное в инспекторе.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class RequiredReferenceAttribute : PropertyAttribute
    {
    }
}
