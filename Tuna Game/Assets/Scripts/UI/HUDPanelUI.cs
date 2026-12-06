using UnityEngine;
using UnityEngine.UI;
using TunaGame.Core;
using TunaGame.InputSystem;
using TunaGame.Levels;
using TunaGame.Enemies;

namespace TunaGame.UI
{
    /// <summary>
    /// Crisp, pixel-aligned In-Game HUD calibrated to 1280x720 reference resolution
    /// so text stays razor-sharp at every window size (720p, 1080p, 1440p, ultrawide).
    /// </summary>
    public class HUDPanelUI : MonoBehaviour
    {
        private GameObject root;

        // Top Left
        private Text levelTitleText;
        private Text statsText;
        private Text shortcutsText;
        private Text menuBtnText;

        // Top Center
        private Text hintText;
        private GameObject hiddenBadgeObj;
        private Text hiddenBadgeText;

        // Top Right Mode Badge
        private Image modeBadgeBg;
        private Text modeTitleText;
        private Text modeSwitchBtnText;

        // Bottom Left Mic Card
        private GameObject micCardObj;
        private Text micHeaderText;
        private Image micFillImage;
        private Text micCmdText;

        // Bottom Right Gesture Card
        private GameObject camCardObj;
        private Text camHeaderText;
        private RawImage camPreviewRaw;
        private Text camPlaceholderText;
        private Text camGestureText;

        // Overlays
        private Image stealthVignette;
        private Image dangerVignette;
        private Image screenFadeOverlay;
        private GameObject levelCompleteBanner;
        private Text levelCompleteText;

        // Floating Toast
        private GameObject toastObj;
        private Image toastBg;
        private Text toastText;
        private CanvasGroup toastGroup;
        private float toastTimer = 0f;

        // Voice Command Floating Pill
        private GameObject voicePillObj;
        private Text voicePillText;
        private CanvasGroup voicePillGroup;
        private float voicePillTimer = 0f;

        private float targetFadeAlpha = 0f;
        private float currentFadeAlpha = 0f;
        private bool isHiddenVisual = false;
        private EnemyState currentAlertState = EnemyState.Patrol;

        public void Build(Transform canvasRoot)
        {
            stealthVignette = CreateVignette("StealthVignette", canvasRoot, new Color(0.04f, 0.35f, 0.34f, 0f));
            dangerVignette = CreateVignette("DangerVignette", canvasRoot, new Color(0.75f, 0.08f, 0.08f, 0f));

            root = UIBuilder.CreateUIObject("InGameHUD", canvasRoot);
            UIBuilder.StretchFull(root);

            BuildTopLeftCard(root.transform);
            BuildTopCenterHint(root.transform);
            BuildTopRightModeBadge(root.transform);
            BuildBottomLeftMicCard(root.transform);
            BuildBottomRightCamCard(root.transform);
            BuildVoiceCommandPill(root.transform);

            BuildLevelCompleteBanner(canvasRoot);
            BuildToastBanner(canvasRoot);
            BuildScreenFadeOverlay(canvasRoot);

            RefreshLocalization();
        }

        private void OnEnable()
        {
            GameEvents.PlayerStealthStateChanged += HandleStealthChanged;
            GameEvents.HighestEnemyAlertChanged += HandleAlertChanged;
            GameEvents.VoiceCommandRecognized += HandleVoiceCommand;
            GameEvents.StatusToastRequested += ShowToast;
            GameEvents.LevelLoaded += HandleLevelLoaded;
            GameEvents.LanguageChanged += RefreshLocalization;
        }

        private void OnDisable()
        {
            GameEvents.PlayerStealthStateChanged -= HandleStealthChanged;
            GameEvents.HighestEnemyAlertChanged -= HandleAlertChanged;
            GameEvents.VoiceCommandRecognized -= HandleVoiceCommand;
            GameEvents.StatusToastRequested -= ShowToast;
            GameEvents.LevelLoaded -= HandleLevelLoaded;
            GameEvents.LanguageChanged -= RefreshLocalization;
        }

        private Image CreateVignette(string name, Transform parent, Color initial)
        {
            GameObject go = UIBuilder.CreateUIObject(name, parent);
            UIBuilder.StretchFull(go);
            Image img = go.AddComponent<Image>();
            img.sprite = SpriteLibrary.Instance.GetVignetteSprite();
            img.color = initial;
            img.raycastTarget = false;
            return img;
        }

        private void BuildTopLeftCard(Transform parent)
        {
            Image card = UIBuilder.CreatePanel("LevelInfoCard", parent, UIBuilder.PanelDark, UIBuilder.BorderTeal);
            RectTransform rt = card.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(16f, -14f);
            rt.sizeDelta = new Vector2(305f, 78f);

            levelTitleText = UIBuilder.CreateText("LevelTitle", card.transform, "1. Whispering Path", 15, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            levelTitleText.rectTransform.anchorMin = new Vector2(0f, 0.62f);
            levelTitleText.rectTransform.anchorMax = new Vector2(0.74f, 0.96f);
            levelTitleText.rectTransform.offsetMin = new Vector2(12f, 0f);
            levelTitleText.rectTransform.offsetMax = Vector2.zero;

            Button menuBtn = UIBuilder.CreateButton("MenuBtn", card.transform, "Menu", 13, false, () => GameManager.Instance?.PauseGame(), out menuBtnText);
            RectTransform mbrt = menuBtn.GetComponent<RectTransform>();
            mbrt.anchorMin = new Vector2(0.75f, 0.62f);
            mbrt.anchorMax = new Vector2(0.96f, 0.93f);
            mbrt.offsetMin = Vector2.zero;
            mbrt.offsetMax = Vector2.zero;

            statsText = UIBuilder.CreateText("Stats", card.transform, "Waktu: 00:00  |  Jatuh: 0  |  Terdeteksi: 0", 13, UIBuilder.TextLight, TextAnchor.MiddleLeft);
            statsText.rectTransform.anchorMin = new Vector2(0f, 0.30f);
            statsText.rectTransform.anchorMax = new Vector2(1f, 0.60f);
            statsText.rectTransform.offsetMin = new Vector2(12f, 0f);
            statsText.rectTransform.offsetMax = new Vector2(-10f, 0f);

            shortcutsText = UIBuilder.CreateText("Shortcuts", card.transform, "[R] Ulangi  |  [Tab] Mode  |  [Esc] Jeda", 11, UIBuilder.TextMuted, TextAnchor.MiddleLeft);
            shortcutsText.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            shortcutsText.rectTransform.anchorMax = new Vector2(1f, 0.30f);
            shortcutsText.rectTransform.offsetMin = new Vector2(12f, 0f);
            shortcutsText.rectTransform.offsetMax = new Vector2(-10f, 0f);
        }

        private void BuildTopCenterHint(Transform parent)
        {
            Image hintCard = UIBuilder.CreatePanel("HintBanner", parent, new Color(0.035f, 0.095f, 0.13f, 0.92f), UIBuilder.BorderTeal);
            RectTransform rt = hintCard.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -14f);
            rt.sizeDelta = new Vector2(490f, 48f);

            hintText = UIBuilder.CreateText("HintText", hintCard.transform, "", 13, UIBuilder.Emerald, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFull(hintText.gameObject, 14f, 4f, 14f, 4f);

            Image hiddenCard = UIBuilder.CreatePanel("HiddenBadge", parent, new Color(0.05f, 0.32f, 0.28f, 0.95f), UIBuilder.Emerald);
            hiddenBadgeObj = hiddenCard.gameObject;
            RectTransform hrt = hiddenCard.rectTransform;
            hrt.anchorMin = new Vector2(0.5f, 1f);
            hrt.anchorMax = new Vector2(0.5f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.anchoredPosition = new Vector2(0f, -68f);
            hrt.sizeDelta = new Vector2(148f, 26f);

            hiddenBadgeText = UIBuilder.CreateText("HiddenText", hiddenCard.transform, "TERSEMBUNYI", 12, UIBuilder.TextLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFull(hiddenBadgeText.gameObject);
            hiddenBadgeObj.SetActive(false);
        }

        private void BuildTopRightModeBadge(Transform parent)
        {
            modeBadgeBg = UIBuilder.CreatePanel("InputModeBadge", parent, UIBuilder.PanelDark, UIBuilder.Cyan);
            RectTransform rt = modeBadgeBg.rectTransform;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-16f, -14f);
            rt.sizeDelta = new Vector2(215f, 68f);

            modeTitleText = UIBuilder.CreateText("ModeTitle", modeBadgeBg.transform, "Hybrid", 14, UIBuilder.Cyan, TextAnchor.MiddleCenter, FontStyle.Bold);
            modeTitleText.rectTransform.anchorMin = new Vector2(0f, 0.52f);
            modeTitleText.rectTransform.anchorMax = new Vector2(1f, 0.95f);
            modeTitleText.rectTransform.offsetMin = new Vector2(8f, 0f);
            modeTitleText.rectTransform.offsetMax = new Vector2(-8f, 0f);

            Button switchBtn = UIBuilder.CreateButton("CycleModeBtn", modeBadgeBg.transform, "Tab / 1-4", 12, false, () => InputModeManager.Instance?.CycleMode(), out modeSwitchBtnText);
            RectTransform brt = switchBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.06f, 0.10f);
            brt.anchorMax = new Vector2(0.94f, 0.48f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
        }

        private void BuildBottomLeftMicCard(Transform parent)
        {
            Image card = UIBuilder.CreatePanel("MicHUDCard", parent, UIBuilder.PanelDark, UIBuilder.BorderTeal);
            micCardObj = card.gameObject;
            RectTransform rt = card.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(16f, 14f);
            rt.sizeDelta = new Vector2(235f, 78f);

            micHeaderText = UIBuilder.CreateText("MicTitle", card.transform, "Mic / Kebisingan", 13, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            micHeaderText.rectTransform.anchorMin = new Vector2(0f, 0.68f);
            micHeaderText.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            micHeaderText.rectTransform.offsetMin = new Vector2(10f, 0f);
            micHeaderText.rectTransform.offsetMax = new Vector2(-10f, 0f);

            Image barBg = UIBuilder.CreatePanel("MeterBg", card.transform, new Color(0.025f, 0.055f, 0.08f, 1f));
            RectTransform brt = barBg.rectTransform;
            brt.anchorMin = new Vector2(0.05f, 0.42f);
            brt.anchorMax = new Vector2(0.95f, 0.62f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            GameObject fillGo = UIBuilder.CreateUIObject("Fill", barBg.transform);
            micFillImage = fillGo.AddComponent<Image>();
            micFillImage.color = UIBuilder.Emerald;
            RectTransform frt = micFillImage.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0f, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            GameObject markerGo = UIBuilder.CreateUIObject("DangerMarker", barBg.transform);
            Image marker = markerGo.AddComponent<Image>();
            marker.color = UIBuilder.Danger;
            RectTransform mrt = marker.rectTransform;
            mrt.anchorMin = new Vector2(0.55f, -0.15f);
            mrt.anchorMax = new Vector2(0.568f, 1.15f);
            mrt.offsetMin = Vector2.zero;
            mrt.offsetMax = Vector2.zero;

            micCmdText = UIBuilder.CreateText("MicCmd", card.transform, "Perintah: -", 12, UIBuilder.TextLight, TextAnchor.MiddleLeft);
            micCmdText.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            micCmdText.rectTransform.anchorMax = new Vector2(1f, 0.36f);
            micCmdText.rectTransform.offsetMin = new Vector2(10f, 0f);
            micCmdText.rectTransform.offsetMax = new Vector2(-10f, 0f);
        }

        private void BuildBottomRightCamCard(Transform parent)
        {
            Image card = UIBuilder.CreatePanel("GestureCamCard", parent, UIBuilder.PanelDark, UIBuilder.Purple);
            camCardObj = card.gameObject;
            RectTransform rt = card.rectTransform;
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-16f, 14f);
            rt.sizeDelta = new Vector2(188f, 148f);

            camHeaderText = UIBuilder.CreateText("CamTitle", card.transform, "Isyarat (Kamera)", 13, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            camHeaderText.rectTransform.anchorMin = new Vector2(0f, 0.82f);
            camHeaderText.rectTransform.anchorMax = new Vector2(1f, 0.98f);
            camHeaderText.rectTransform.offsetMin = new Vector2(10f, 0f);
            camHeaderText.rectTransform.offsetMax = new Vector2(-10f, 0f);

            GameObject rawGo = UIBuilder.CreateUIObject("CamPreview", card.transform);
            camPreviewRaw = rawGo.AddComponent<RawImage>();
            camPreviewRaw.color = Color.white;
            RectTransform prt = camPreviewRaw.rectTransform;
            prt.anchorMin = new Vector2(0.06f, 0.22f);
            prt.anchorMax = new Vector2(0.94f, 0.80f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;

            camPlaceholderText = UIBuilder.CreateText("NoCamText", rawGo.transform, "Kamera tidak terdeteksi", 11, UIBuilder.TextMuted, TextAnchor.MiddleCenter);
            UIBuilder.StretchFull(camPlaceholderText.gameObject, 4f, 4f, 4f, 4f);

            camGestureText = UIBuilder.CreateText("GestureLabel", card.transform, "Menunggu tangan...", 12, UIBuilder.Cyan, TextAnchor.MiddleCenter, FontStyle.Bold);
            camGestureText.rectTransform.anchorMin = new Vector2(0.05f, 0.04f);
            camGestureText.rectTransform.anchorMax = new Vector2(0.95f, 0.20f);
            camGestureText.rectTransform.offsetMin = Vector2.zero;
            camGestureText.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildVoiceCommandPill(Transform parent)
        {
            Image pill = UIBuilder.CreatePanel("VoiceCommandPill", parent, new Color(0.05f, 0.26f, 0.24f, 0.96f), UIBuilder.Emerald);
            voicePillObj = pill.gameObject;
            voicePillGroup = voicePillObj.AddComponent<CanvasGroup>();
            RectTransform rt = pill.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(16f, 100f);
            rt.sizeDelta = new Vector2(215f, 30f);

            voicePillText = UIBuilder.CreateText("VoicePillLabel", pill.transform, "", 13, UIBuilder.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFull(voicePillText.gameObject, 8f, 2f, 8f, 2f);
            voicePillObj.SetActive(false);
        }

        private void BuildLevelCompleteBanner(Transform parent)
        {
            Image banner = UIBuilder.CreatePanel("LevelCompleteBanner", parent, new Color(0.04f, 0.16f, 0.18f, 0.97f), UIBuilder.Gold);
            levelCompleteBanner = banner.gameObject;
            RectTransform rt = banner.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(400f, 86f);

            levelCompleteText = UIBuilder.CreateText("BannerText", banner.transform, "LEVEL SELESAI!", 26, UIBuilder.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFull(levelCompleteText.gameObject);
            levelCompleteBanner.SetActive(false);
        }

        private void BuildToastBanner(Transform parent)
        {
            toastBg = UIBuilder.CreatePanel("StatusToast", parent, UIBuilder.PanelDark, UIBuilder.Gold);
            toastObj = toastBg.gameObject;
            toastGroup = toastObj.AddComponent<CanvasGroup>();
            RectTransform rt = toastBg.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 24f);
            rt.sizeDelta = new Vector2(400f, 36f);

            toastText = UIBuilder.CreateText("ToastText", toastBg.transform, "", 14, UIBuilder.TextLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFull(toastText.gameObject, 12f, 3f, 12f, 3f);
            toastObj.SetActive(false);
        }

        private void BuildScreenFadeOverlay(Transform parent)
        {
            GameObject fadeGo = UIBuilder.CreateUIObject("ScreenFade", parent);
            UIBuilder.StretchFull(fadeGo);
            screenFadeOverlay = fadeGo.AddComponent<Image>();
            screenFadeOverlay.color = new Color(0.02f, 0.05f, 0.07f, 0f);
            screenFadeOverlay.raycastTarget = false;
        }

        public void SetVisible(bool visible)
        {
            if (root != null) root.SetActive(visible);
        }

        public void SetLevelCompleteVisible(bool visible)
        {
            if (levelCompleteBanner != null) levelCompleteBanner.SetActive(visible);
        }

        public void FlashTransitionFade()
        {
            currentFadeAlpha = 0.80f;
            targetFadeAlpha = 0f;
        }

        private void HandleLevelLoaded(int levelNum, LevelDefinition def)
        {
            FlashTransitionFade();
            if (def != null && levelTitleText != null)
            {
                levelTitleText.text = def.levelName;
                hintText.text = def.hintText;
            }
        }

        private void HandleStealthChanged(bool hidden)
        {
            isHiddenVisual = hidden;
            if (hiddenBadgeObj != null) hiddenBadgeObj.SetActive(hidden);
        }

        private void HandleAlertChanged(EnemyState state)
        {
            currentAlertState = state;
        }

        private void HandleVoiceCommand(string command, float confidence)
        {
            if (voicePillObj == null) return;
            int pct = Mathf.RoundToInt(confidence * 100f);
            voicePillText.text = $"\"{command}\" ({pct}%)";
            voicePillObj.SetActive(true);
            voicePillGroup.alpha = 1f;
            voicePillTimer = 1.4f;
        }

        public void ShowToast(string message, ToastSeverity severity, float duration)
        {
            if (toastObj == null) return;
            toastText.text = message;
            toastBg.color = severity switch
            {
                ToastSeverity.Success => new Color(0.06f, 0.24f, 0.20f, 0.96f),
                ToastSeverity.Warning => new Color(0.28f, 0.20f, 0.05f, 0.96f),
                ToastSeverity.Danger => new Color(0.32f, 0.06f, 0.07f, 0.96f),
                _ => UIBuilder.PanelDark
            };
            toastObj.SetActive(true);
            toastGroup.alpha = 1f;
            toastTimer = Mathf.Max(0.8f, duration);
        }

        public void RefreshLocalization()
        {
            if (menuBtnText != null) menuBtnText.text = LocalizationManager.Get("hud_menu_btn");
            if (shortcutsText != null) shortcutsText.text = LocalizationManager.Get("hud_shortcuts");
            if (hiddenBadgeText != null) hiddenBadgeText.text = LocalizationManager.Get("hud_hidden");
            if (levelCompleteText != null) levelCompleteText.text = LocalizationManager.Get("level_complete");
            if (modeSwitchBtnText != null) modeSwitchBtnText.text = $"{LocalizationManager.Get("btn_cycle_mode")} (Tab)";
            if (micHeaderText != null) micHeaderText.text = $"Mic / {LocalizationManager.Get("hud_noise")}";
            if (camHeaderText != null) camHeaderText.text = LocalizationManager.Get("mode_gesture");
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (screenFadeOverlay != null)
            {
                currentFadeAlpha = Mathf.MoveTowards(currentFadeAlpha, targetFadeAlpha, dt * 1.8f);
                screenFadeOverlay.color = new Color(0.02f, 0.05f, 0.07f, currentFadeAlpha);
            }

            if (stealthVignette != null)
            {
                float targetA = (root != null && root.activeSelf && isHiddenVisual) ? 0.38f : 0f;
                Color c = stealthVignette.color;
                c.a = Mathf.Lerp(c.a, targetA, dt * 6f);
                stealthVignette.color = c;
            }
            if (dangerVignette != null)
            {
                float targetDanger = 0f;
                if (root != null && root.activeSelf && currentAlertState == EnemyState.AlertChase)
                {
                    targetDanger = 0.26f + 0.14f * Mathf.Sin(Time.unscaledTime * 8f);
                }
                Color c = dangerVignette.color;
                c.a = Mathf.Lerp(c.a, targetDanger, dt * 6f);
                dangerVignette.color = c;
            }

            if (toastTimer > 0f)
            {
                toastTimer -= dt;
                if (toastTimer < 0.4f && toastGroup != null) toastGroup.alpha = Mathf.Clamp01(toastTimer / 0.4f);
                if (toastTimer <= 0f && toastObj != null) toastObj.SetActive(false);
            }

            if (voicePillTimer > 0f)
            {
                voicePillTimer -= dt;
                if (voicePillTimer < 0.4f && voicePillGroup != null) voicePillGroup.alpha = Mathf.Clamp01(voicePillTimer / 0.4f);
                if (voicePillTimer <= 0f && voicePillObj != null) voicePillObj.SetActive(false);
            }

            if (root == null || !root.activeSelf) return;

            UpdateLiveStats();
            UpdateModeAndSensorWidgets();
        }

        private void UpdateLiveStats()
        {
            if (LevelManager.Instance != null && LevelManager.Instance.CurrentLevelData != null)
            {
                levelTitleText.text = LevelManager.Instance.CurrentLevelData.levelName;
                hintText.text = LevelManager.Instance.CurrentLevelData.hintText;
            }

            string timeStr = GameManager.Instance != null ? GameManager.Instance.GetFormattedPlayTime() : "00:00";
            int falls = GameManager.Instance != null ? GameManager.Instance.TotalPitFalls : 0;
            int det = GameManager.Instance != null ? GameManager.Instance.TotalDetections : 0;
            statsText.text = $"{LocalizationManager.Get("hud_time")}: {timeStr}  |  {LocalizationManager.Get("hud_falls")}: {falls}  |  {LocalizationManager.Get("hud_detected")}: {det}";
        }

        private void UpdateModeAndSensorWidgets()
        {
            InputModeManager imm = InputModeManager.Instance;
            ControlMode mode = imm != null ? imm.CurrentMode : ControlMode.KeyboardFallback;

            Color badgeAccent = mode switch
            {
                ControlMode.Voice => UIBuilder.Emerald,
                ControlMode.Gesture => UIBuilder.Purple,
                ControlMode.Hybrid => UIBuilder.Cyan,
                _ => UIBuilder.Blue
            };
            string modeLabel = mode switch
            {
                ControlMode.Voice => LocalizationManager.Get("mode_voice"),
                ControlMode.Gesture => LocalizationManager.Get("mode_gesture"),
                ControlMode.Hybrid => LocalizationManager.Get("mode_hybrid"),
                _ => LocalizationManager.Get("mode_keyboard")
            };

            modeTitleText.text = modeLabel;
            modeTitleText.color = badgeAccent;
            UIBuilder.SetPanelBorderColor(modeBadgeBg.transform, badgeAccent);

            bool showMic = mode == ControlMode.Voice || mode == ControlMode.Hybrid;
            bool showCam = mode == ControlMode.Gesture || mode == ControlMode.Hybrid;

            if (micCardObj != null && micCardObj.activeSelf != showMic) micCardObj.SetActive(showMic);
            if (camCardObj != null && camCardObj.activeSelf != showCam) camCardObj.SetActive(showCam);

            if (showMic && imm != null && imm.VoiceManager != null)
            {
                float loud = Mathf.Clamp01(imm.VoiceManager.MicLoudness);
                micFillImage.rectTransform.anchorMax = new Vector2(loud, 1f);
                micFillImage.color = loud > 0.55f ? UIBuilder.Danger : (loud > 0.28f ? UIBuilder.Warning : UIBuilder.Emerald);
                micCmdText.text = imm.VoiceManager.IsMicAvailable
                    ? $"{LocalizationManager.Get("hud_last_cmd")}: '{imm.VoiceManager.LastCommand}'"
                    : LocalizationManager.Get("hud_no_mic");
            }

            if (showCam && imm != null && imm.GestureManager != null)
            {
                GestureControlManager g = imm.GestureManager;
                bool camOk = g.IsCameraAvailable && g.ProcessedPreviewTexture != null;
                camPreviewRaw.texture = camOk ? g.ProcessedPreviewTexture : null;
                camPreviewRaw.color = camOk ? Color.white : new Color(0.05f, 0.08f, 0.1f, 1f);
                camPlaceholderText.gameObject.SetActive(!camOk);
                camPlaceholderText.text = LocalizationManager.Get("hud_no_cam");
                camGestureText.text = g.CurrentGesture != HandGesture.None
                    ? g.GestureName
                    : LocalizationManager.Get("hud_waiting_hand");
            }
        }
    }
}
