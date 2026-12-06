using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TunaGame.Core;

namespace TunaGame.UI
{
    /// <summary>
    /// Responsive uGUI coordinator replacing the legacy OnGUI HUD.
    /// Builds a 1920x1080 CanvasScaler (Match 0.5) and delegates to modular
    /// MainMenuUI, HUDPanelUI, and PauseAndVictoryUI controllers.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("Legacy Serialized Theme Colors (preserved for scene compatibility)")]
        [SerializeField] private Color fantasyGold = new Color(1f, 0.85f, 0.4f, 1f);
        [SerializeField] private Color fantasyEmerald = new Color(0.1f, 0.85f, 0.55f, 1f);
        [SerializeField] private Color fantasyTeal = new Color(0.15f, 0.75f, 0.95f, 1f);
        [SerializeField] private Color dangerRed = new Color(1f, 0.28f, 0.28f, 1f);

        private Canvas uiCanvas;
        private MainMenuUI mainMenuUI;
        private HUDPanelUI hudPanelUI;
        private PauseAndVictoryUI pauseAndVictoryUI;

        private void Awake()
        {
            EnsureEventSystem();
            BuildResponsiveCanvas();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                HandleGameStateChanged(GameManager.Instance.CurrentState);
            }
            else
            {
                HandleGameStateChanged(GamePlayState.Playing);
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("UI_EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<StandaloneInputModule>();
                DontDestroyOnLoad(esObj);
            }
        }

        private void BuildResponsiveCanvas()
        {
            GameObject canvasObj = new GameObject("TunaGame_UICanvas");
            canvasObj.transform.SetParent(transform, false);

            uiCanvas = canvasObj.AddComponent<Canvas>();
            uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvas.pixelPerfect = true;
            uiCanvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            hudPanelUI = canvasObj.AddComponent<HUDPanelUI>();
            hudPanelUI.Build(canvasObj.transform);

            mainMenuUI = canvasObj.AddComponent<MainMenuUI>();
            mainMenuUI.Build(canvasObj.transform);

            pauseAndVictoryUI = canvasObj.AddComponent<PauseAndVictoryUI>();
            pauseAndVictoryUI.Build(canvasObj.transform);
        }

        private void HandleGameStateChanged(GamePlayState state)
        {
            bool isMenu = state == GamePlayState.MainMenu;
            bool isPlaying = state == GamePlayState.Playing;
            bool isComplete = state == GamePlayState.LevelComplete;
            bool isPaused = state == GamePlayState.Paused;
            bool isWon = state == GamePlayState.GameWon;

            mainMenuUI?.SetVisible(isMenu);
            hudPanelUI?.SetVisible(isPlaying || isComplete || isPaused);
            hudPanelUI?.SetLevelCompleteVisible(isComplete);
            pauseAndVictoryUI?.SetPauseVisible(isPaused);
            pauseAndVictoryUI?.SetVictoryVisible(isWon);
        }
    }
}
