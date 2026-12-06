using System.Diagnostics;
using UnityEngine;

namespace TunaGame.Core
{
    /// <summary>
    /// Editor-only logging wrapper so standalone builds stay clean and allocation-free.
    /// </summary>
    public static class GameLog
    {
        [Conditional("UNITY_EDITOR")]
        public static void Info(string message)
        {
            UnityEngine.Debug.Log(message);
        }

        [Conditional("UNITY_EDITOR")]
        public static void Warn(string message)
        {
            UnityEngine.Debug.LogWarning(message);
        }

        [Conditional("UNITY_EDITOR")]
        public static void Error(string message)
        {
            UnityEngine.Debug.LogError(message);
        }
    }
}
