using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TunaGame.Core;
using TunaGame.InputSystem;

namespace TunaGame.UI
{
    /// <summary>
    /// Crisp 1280x720-calibrated uGUI Pause Modal and Victory Screen.
    /// </summary>
    public class PauseAndVictoryUI : MonoBehaviour
    {
        private GameObject pauseRoot;
        private Button pauseResumeBtn;
        private Text pauseTitleText;
        private Text resumeBtnText;
        private Text restartBtnText;
        private Text modeBtnText;
        private Text menuBtnText;

        private GameObject victoryRoot;
        private Button victoryReplayBtn;
        private Text victoryTitleText;
        private Text victorySubText;
        private Text victoryStatsText;
        private Text victoryStarsText;
        private Text replayBtnText;
        private Text vicMenuBtnText;

        public void Build(Transform canvasRoot)
        {
            BuildPauseModal(canvasRoot);
            BuildVictoryScreen(canvasRoot);
            RefreshLocalization();
        }

        private void OnEnable() => GameEvents.LanguageChanged += RefreshLocalization;
        private void OnDisable() => GameEvents.LanguageChanged -= RefreshLocalization;

        private void BuildPauseModal(Transform parent)
        {
            pauseRoot = UIBuilder.CreateUIObject("PauseModal", parent);
            UIBuilder.StretchFull(pauseRoot);
            Image bg = pauseRoot.AddComponent<Image>();
            bg.color = UIBuilder.BgOverlay;

            Image card = UIBuilder.CreatePanel("PauseCard", pauseRoot.transform, UIBuilder.PanelDark, UIBuilder.Gold);
            RectTransform rt = card.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(390f, 330f);

            pauseTitleText = UIBuilder.CreateText("PauseTitle", card.transform, "PAUSED", 24, UIBuilder.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            pauseTitleText.rectTransform.anchorMin = new Vector2(0f, 0.80f);
            pauseTitleText.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            pauseTitleText.rectTransform.offsetMin = Vector2.zero;
            pauseTitleText.rectTransform.offsetMax = Vector2.zero;

            GameObject btnCol = UIBuilder.CreateUIObject("PauseButtons", card.transform);
            RectTransform brt = btnCol.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.10f, 0.08f);
            brt.anchorMax = new Vector2(0.90f, 0.77f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = btnCol.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            pauseResumeBtn = UIBuilder.CreateButton("ResumeBtn", btnCol.transform, "RESUME", 16, true, () => GameManager.Instance?.ResumeGame(), out resumeBtnText);
            UIBuilder.CreateButton("RestartBtn", btnCol.transform, "RESTART", 15, false, () => GameManager.Instance?.RestartLevel(), out restartBtnText);
            UIBuilder.CreateButton("CycleModeBtn", btnCol.transform, "CYCLE MODE", 15, false, () => InputModeManager.Instance?.CycleMode(), out modeBtnText);
            UIBuilder.CreateButton("MainMenuBtn", btnCol.transform, "MAIN MENU", 15, false, () => GameManager.Instance?.ReturnToMainMenu(), out menuBtnText);

            pauseRoot.SetActive(false);
        }

        private void BuildVictoryScreen(Transform parent)
        {
            victoryRoot = UIBuilder.CreateUIObject("VictoryModal", parent);
            UIBuilder.StretchFull(victoryRoot);
            Image bg = victoryRoot.AddComponent<Image>();
            bg.color = UIBuilder.BgOverlay;

            Image card = UIBuilder.CreatePanel("VictoryCard", victoryRoot.transform, UIBuilder.PanelDark, UIBuilder.Gold);
            RectTransform rt = card.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(510f, 365f);

            victoryTitleText = UIBuilder.CreateText("VicTitle", card.transform, "VICTORY!", 24, UIBuilder.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            victoryTitleText.rectTransform.anchorMin = new Vector2(0.05f, 0.80f);
            victoryTitleText.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            victoryTitleText.rectTransform.offsetMin = Vector2.zero;
            victoryTitleText.rectTransform.offsetMax = Vector2.zero;

            victorySubText = UIBuilder.CreateText("VicSub", card.transform, "", 15, UIBuilder.TextLight, TextAnchor.MiddleCenter);
            victorySubText.rectTransform.anchorMin = new Vector2(0.06f, 0.69f);
            victorySubText.rectTransform.anchorMax = new Vector2(0.94f, 0.79f);
            victorySubText.rectTransform.offsetMin = Vector2.zero;
            victorySubText.rectTransform.offsetMax = Vector2.zero;

            victoryStatsText = UIBuilder.CreateText("VicStats", card.transform, "", 16, UIBuilder.Emerald, TextAnchor.MiddleCenter, FontStyle.Bold);
            victoryStatsText.rectTransform.anchorMin = new Vector2(0.06f, 0.41f);
            victoryStatsText.rectTransform.anchorMax = new Vector2(0.94f, 0.67f);
            victoryStatsText.rectTransform.offsetMin = Vector2.zero;
            victoryStatsText.rectTransform.offsetMax = Vector2.zero;

            victoryStarsText = UIBuilder.CreateText("VicStars", card.transform, "", 20, UIBuilder.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            victoryStarsText.rectTransform.anchorMin = new Vector2(0.06f, 0.25f);
            victoryStarsText.rectTransform.anchorMax = new Vector2(0.94f, 0.40f);
            victoryStarsText.rectTransform.offsetMin = Vector2.zero;
            victoryStarsText.rectTransform.offsetMax = Vector2.zero;

            GameObject row = UIBuilder.CreateUIObject("VicButtons", card.transform);
            RectTransform rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.08f, 0.07f);
            rrt.anchorMax = new Vector2(0.92f, 0.21f);
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            victoryReplayBtn = UIBuilder.CreateButton("ReplayBtn", row.transform, "PLAY AGAIN", 15, true, () => GameManager.Instance?.RestartFullGame(), out replayBtnText);
            UIBuilder.CreateButton("VicMenuBtn", row.transform, "MAIN MENU", 15, false, () => GameManager.Instance?.ReturnToMainMenu(), out vicMenuBtnText);

            victoryRoot.SetActive(false);
        }

        public void SetPauseVisible(bool visible)
        {
            if (pauseRoot == null) return;
            pauseRoot.SetActive(visible);
            if (visible && EventSystem.current != null && pauseResumeBtn != null)
            {
                EventSystem.current.SetSelectedGameObject(pauseResumeBtn.gameObject);
            }
        }

        public void SetVictoryVisible(bool visible)
        {
            if (victoryRoot == null) return;
            victoryRoot.SetActive(visible);
            if (visible)
            {
                string totalTime = GameManager.Instance != null ? GameManager.Instance.GetFormattedPlayTime() : "00:00";
                int falls = GameManager.Instance != null ? GameManager.Instance.TotalPitFalls : 0;
                int detections = GameManager.Instance != null ? GameManager.Instance.TotalDetections : 0;

                victoryStatsText.text =
                    $"{LocalizationManager.Get("hud_time")}: {totalTime}\n" +
                    $"{LocalizationManager.Get("hud_falls")}: {falls}   |   {LocalizationManager.Get("hud_detected")}: {detections}";

                int score = falls + detections;
                victoryStarsText.text = score <= 3
                    ? "★★★  ELITE SPIRIT EXPLORER"
                    : (score <= 9 ? "★★☆  SKILLED SHADOW WALKER" : "★☆☆  BRAVE FOREST TRAVELER");

                if (EventSystem.current != null && victoryReplayBtn != null)
                {
                    EventSystem.current.SetSelectedGameObject(victoryReplayBtn.gameObject);
                }
            }
        }

        public void RefreshLocalization()
        {
            if (pauseTitleText != null) pauseTitleText.text = LocalizationManager.Get("pause_title");
            if (resumeBtnText != null) resumeBtnText.text = LocalizationManager.Get("btn_resume");
            if (restartBtnText != null) restartBtnText.text = LocalizationManager.Get("btn_restart");
            if (modeBtnText != null) modeBtnText.text = LocalizationManager.Get("btn_cycle_mode");
            if (menuBtnText != null) menuBtnText.text = LocalizationManager.Get("btn_main_menu");

            if (victoryTitleText != null) victoryTitleText.text = LocalizationManager.Get("victory_title");
            if (victorySubText != null) victorySubText.text = LocalizationManager.Get("victory_sub");
            if (replayBtnText != null) replayBtnText.text = LocalizationManager.Get("btn_play_again");
            if (vicMenuBtnText != null) vicMenuBtnText.text = LocalizationManager.Get("btn_main_menu");
        }
    }
}
