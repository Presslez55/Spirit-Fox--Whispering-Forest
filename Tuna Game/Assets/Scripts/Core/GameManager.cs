using System;
using System.Collections;
using UnityEngine;
using TunaGame.Levels;
using TunaGame.Audio;
using TunaGame.Player;
using TunaGame.Enemies;

namespace TunaGame.Core
{
    public enum GamePlayState
    {
        MainMenu,
        Playing,
        LevelComplete,
        GameWon,
        Paused
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GamePlayState CurrentState { get; private set; } = GamePlayState.MainMenu;
        public float TotalPlayTime { get; private set; } = 0f;
        public float CurrentLevelTime { get; private set; } = 0f;
        public int TotalPitFalls { get; private set; } = 0;
        public int CurrentLevelPitFalls { get; private set; } = 0;
        public int TotalDetections { get; private set; } = 0;
        public int CurrentLevelDetections { get; private set; } = 0;
        public EnemyState HighestEnemyAlert { get; private set; } = EnemyState.Patrol;

        public event Action<GamePlayState> OnGameStateChanged;

        private Coroutine transitionRoutine;
        private float alertScanTimer = 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            PlayerController2D player = FindObjectOfType<PlayerController2D>();
            if (player != null)
            {
                player.OnJumped += HandlePlayerJump;
                player.OnLanded += HandlePlayerLand;
            }
        }

        private void OnDestroy()
        {
            if (Time.timeScale == 0f) Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        private void HandlePlayerJump() => ProceduralAudio.Instance?.PlayJump();
        private void HandlePlayerLand() => ProceduralAudio.Instance?.PlayLand();

        private void Update()
        {
            if (CurrentState == GamePlayState.Playing)
            {
                TotalPlayTime += Time.deltaTime;
                CurrentLevelTime += Time.deltaTime;

                alertScanTimer += Time.deltaTime;
                if (alertScanTimer >= 0.12f)
                {
                    alertScanTimer = 0f;
                    PollHighestEnemyAlert();
                }

                if (Input.GetKeyDown(KeyCode.R))
                {
                    RestartLevel();
                }
                else if (Input.GetKeyDown(KeyCode.Escape))
                {
                    PauseGame();
                }
            }
            else if (CurrentState == GamePlayState.Paused)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    ResumeGame();
                }
            }
        }

        private void PollHighestEnemyAlert()
        {
            EnemyState highest = EnemyState.Patrol;
            ForestGuardianAI[] enemies = FindObjectsOfType<ForestGuardianAI>();
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] == null) continue;
                EnemyState s = enemies[i].CurrentState;
                if (s == EnemyState.AlertChase)
                {
                    highest = EnemyState.AlertChase;
                    break;
                }
                if (s == EnemyState.Suspicious && highest != EnemyState.AlertChase)
                {
                    highest = EnemyState.Suspicious;
                }
            }

            if (highest != HighestEnemyAlert)
            {
                HighestEnemyAlert = highest;
                GameEvents.RaiseHighestEnemyAlertChanged(highest);
            }
        }

        public void StartNewGame()
        {
            Time.timeScale = 1f;
            TotalPlayTime = 0f;
            TotalPitFalls = 0;
            TotalDetections = 0;
            ResetCurrentLevelStats();
            SetState(GamePlayState.Playing);
            LevelManager.Instance?.LoadLevel(1);
        }

        public void StartGameAtLevel(int levelIndex)
        {
            Time.timeScale = 1f;
            ResetCurrentLevelStats();
            SetState(GamePlayState.Playing);
            LevelManager.Instance?.LoadLevel(levelIndex);
        }

        public void PauseGame()
        {
            if (CurrentState != GamePlayState.Playing) return;
            Time.timeScale = 0f;
            ProceduralAudio.Instance?.PlayUIPause();
            SetState(GamePlayState.Paused);
        }

        public void ResumeGame()
        {
            if (CurrentState != GamePlayState.Paused) return;
            Time.timeScale = 1f;
            ProceduralAudio.Instance?.PlayUIClick();
            SetState(GamePlayState.Playing);
        }

        public void ReturnToMainMenu()
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }
            Time.timeScale = 1f;
            HighestEnemyAlert = EnemyState.Patrol;
            GameEvents.RaiseHighestEnemyAlertChanged(EnemyState.Patrol);
            SetState(GamePlayState.MainMenu);
            LevelManager.Instance?.LoadLevel(1);
        }

        public void QuitGame()
        {
            SaveSystem.Save();
            GameLog.Info("[GameManager] Quitting game...");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
            ReturnToMainMenu();
#else
            Application.Quit();
#endif
        }

        public void CompleteCurrentLevel()
        {
            if (CurrentState != GamePlayState.Playing) return;

            int completedLvl = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevelIndex : 1;
            SaveSystem.RecordLevelCompletion(completedLvl, CurrentLevelTime, CurrentLevelPitFalls, CurrentLevelDetections);

            SetState(GamePlayState.LevelComplete);
            GameEvents.RaiseLevelCompleted(completedLvl);
            ProceduralAudio.Instance?.PlayPortalEnter();
            ProceduralAudio.Instance?.PlayVictory();

            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(NextLevelTransitionRoutine());
        }

        private IEnumerator NextLevelTransitionRoutine()
        {
            yield return new WaitForSecondsRealtime(1.35f);
            transitionRoutine = null;

            ResetCurrentLevelStats();
            HighestEnemyAlert = EnemyState.Patrol;
            GameEvents.RaiseHighestEnemyAlertChanged(EnemyState.Patrol);

            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.LoadNextLevel();
            }
            if (CurrentState != GamePlayState.GameWon && CurrentState != GamePlayState.MainMenu)
            {
                SetState(GamePlayState.Playing);
            }
        }

        public void OnPlayerFellInPit()
        {
            TotalPitFalls++;
            CurrentLevelPitFalls++;
            ProceduralAudio.Instance?.PlayFall();
            CameraController2D.Instance?.TriggerShake(0.22f, 0.25f);
            GameEvents.RaisePlayerFellInPit();
        }

        public void OnPlayerDetectedByEnemy()
        {
            TotalDetections++;
            CurrentLevelDetections++;
            ProceduralAudio.Instance?.PlayAlert();
            CameraController2D.Instance?.TriggerShake(0.32f, 0.35f);
            GameEvents.RaisePlayerDetected();
            GameEvents.RaisePlayerCaught();
        }

        public void TriggerGameWon()
        {
            Time.timeScale = 1f;
            HighestEnemyAlert = EnemyState.Patrol;
            GameEvents.RaiseHighestEnemyAlertChanged(EnemyState.Patrol);
            SetState(GamePlayState.GameWon);
            ProceduralAudio.Instance?.PlayVictory();
            GameLog.Info($"[GameManager] Game completed in {TotalPlayTime:F1}s with {TotalPitFalls} pit falls!");
        }

        public void RestartLevel()
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }
            Time.timeScale = 1f;
            ResetCurrentLevelStats();
            HighestEnemyAlert = EnemyState.Patrol;
            GameEvents.RaiseHighestEnemyAlertChanged(EnemyState.Patrol);
            LevelManager.Instance?.RestartCurrentLevel();
            SetState(GamePlayState.Playing);
        }

        public void RestartFullGame()
        {
            StartNewGame();
        }

        private void ResetCurrentLevelStats()
        {
            CurrentLevelTime = 0f;
            CurrentLevelPitFalls = 0;
            CurrentLevelDetections = 0;
        }

        private void SetState(GamePlayState newState)
        {
            CurrentState = newState;
            OnGameStateChanged?.Invoke(CurrentState);
        }

        public string GetFormattedPlayTime() => FormatTime(TotalPlayTime);

        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) return "--:--";
            int minutes = Mathf.FloorToInt(seconds / 60f);
            int secs = Mathf.FloorToInt(seconds % 60f);
            return $"{minutes:D2}:{secs:D2}";
        }
    }
}
