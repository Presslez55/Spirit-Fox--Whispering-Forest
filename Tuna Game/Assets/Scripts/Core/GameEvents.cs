using System;
using UnityEngine;
using TunaGame.Enemies;
using TunaGame.Levels;

namespace TunaGame.Core
{
    public enum ToastSeverity
    {
        Info,
        Success,
        Warning,
        Danger
    }

    /// <summary>
    /// Lightweight decoupled event bus connecting gameplay, enemies, audio, VFX, and UI.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<int, LevelDefinition> LevelLoaded;
        public static event Action<int> LevelCompleted;
        public static event Action PlayerDetected;
        public static event Action PlayerCaught;
        public static event Action PlayerFellInPit;
        public static event Action<Vector3> CheckpointActivated;
        public static event Action<EnemyState> HighestEnemyAlertChanged;
        public static event Action<bool> PlayerStealthStateChanged;
        public static event Action<string, float> VoiceCommandRecognized;
        public static event Action<string, ToastSeverity, float> StatusToastRequested;
        public static event Action SettingsChanged;
        public static event Action LanguageChanged;

        public static void RaiseLevelLoaded(int levelIndex, LevelDefinition def) => LevelLoaded?.Invoke(levelIndex, def);
        public static void RaiseLevelCompleted(int levelIndex) => LevelCompleted?.Invoke(levelIndex);
        public static void RaisePlayerDetected() => PlayerDetected?.Invoke();
        public static void RaisePlayerCaught() => PlayerCaught?.Invoke();
        public static void RaisePlayerFellInPit() => PlayerFellInPit?.Invoke();
        public static void RaiseCheckpointActivated(Vector3 pos) => CheckpointActivated?.Invoke(pos);
        public static void RaiseHighestEnemyAlertChanged(EnemyState highestState) => HighestEnemyAlertChanged?.Invoke(highestState);
        public static void RaisePlayerStealthStateChanged(bool isHidden) => PlayerStealthStateChanged?.Invoke(isHidden);
        public static void RaiseVoiceCommandRecognized(string command, float confidence) => VoiceCommandRecognized?.Invoke(command, confidence);
        public static void RaiseStatusToast(string message, ToastSeverity severity = ToastSeverity.Info, float duration = 2.2f) => StatusToastRequested?.Invoke(message, severity, duration);
        public static void RaiseSettingsChanged() => SettingsChanged?.Invoke();
        public static void RaiseLanguageChanged() => LanguageChanged?.Invoke();
    }
}
