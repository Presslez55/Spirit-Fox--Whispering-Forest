using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TunaGame.Core;
using TunaGame.InputSystem;
using TunaGame.Levels;

namespace TunaGame.UI
{
    /// <summary>
    /// Crisp 1280x720-calibrated uGUI Main Menu with Home, Level Select (stars & best times),
    /// Controls & Calibration, Settings, and How-to-Play Guide.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        private enum Tab { Home, LevelSelect, Controls, Settings, Guide }

        private GameObject root;
        private GameObject homeTab;
        private GameObject levelSelectTab;
        private GameObject controlsTab;
        private GameObject settingsTab;
        private GameObject guideTab;

        private Text titleText;
        private Text subtitleText;
        private Text footerText;

        private Text foxTitleText;
        private Text foxLoreText;
        private Text homeModeBadgeText;
        private Button primaryPlayBtn;
        private Text playBtnText;
        private Text levelSelectBtnText;
        private Text controlsBtnText;
        private Text settingsBtnText;
        private Text guideBtnText;
        private Text quitBtnText;

        private readonly List<Button> levelButtons = new List<Button>();
        private readonly List<Text> levelButtonLabels = new List<Text>();

        private Image calibMicFill;
        private Text calibMicCmdText;
        private RawImage calibCamPreview;
        private Text calibGestureText;
        private Text calibBtnText;
        private readonly Button[] modeToggleButtons = new Button[4];
        private readonly Text[] modeToggleLabels = new Text[4];

        private Text masterValText;
        private Text musicValText;
        private Text sfxValText;
        private Text micSensValText;
        private Text langBtnText;
        private Text fullscreenBtnText;
        private Text resBtnText;
        private Text micDevBtnText;
        private Text camDevBtnText;

        private Text guideVoiceTitle, guideVoiceBody;
        private Text guideGestTitle, guideGestBody;
        private Text guideStealthTitle, guideStealthBody;

#if !UNITY_WEBGL || UNITY_EDITOR
        private readonly Vector2Int[] resolutions = new[]
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440)
        };
        private int resIndex = 2;
        private int micDevIndex = 0;
#endif
        private int camDevIndex = 0;
        private Tab activeTab = Tab.Home;

        public void Build(Transform canvasRoot)
        {
            root = UIBuilder.CreateUIObject("MainMenuRoot", canvasRoot);
            UIBuilder.StretchFull(root);

            Image backdrop = root.AddComponent<Image>();
            backdrop.color = UIBuilder.BgOverlay;

            // Main centered card (calibrated cleanly for 1280x720 reference)
            Image card = UIBuilder.CreatePanel("MenuCard", root.transform, UIBuilder.PanelDark, UIBuilder.Gold);
            RectTransform crt = card.rectTransform;
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(920f, 565f);

            titleText = UIBuilder.CreateText("Title", card.transform, "WHISPERS OF THE ELDERTREE", 30, UIBuilder.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            titleText.rectTransform.anchorMin = new Vector2(0f, 0.885f);
            titleText.rectTransform.anchorMax = new Vector2(1f, 0.98f);
            titleText.rectTransform.offsetMin = Vector2.zero;
            titleText.rectTransform.offsetMax = Vector2.zero;

            subtitleText = UIBuilder.CreateText("Subtitle", card.transform, "", 15, UIBuilder.Cyan, TextAnchor.MiddleCenter, FontStyle.Italic);
            subtitleText.rectTransform.anchorMin = new Vector2(0f, 0.825f);
            subtitleText.rectTransform.anchorMax = new Vector2(1f, 0.885f);
            subtitleText.rectTransform.offsetMin = Vector2.zero;
            subtitleText.rectTransform.offsetMax = Vector2.zero;

            GameObject div = UIBuilder.CreateUIObject("Divider", card.transform);
            Image divImg = div.AddComponent<Image>();
            divImg.color = UIBuilder.BorderTeal;
            RectTransform drt = divImg.rectTransform;
            drt.anchorMin = new Vector2(0.04f, 0.816f);
            drt.anchorMax = new Vector2(0.96f, 0.820f);
            drt.offsetMin = Vector2.zero;
            drt.offsetMax = Vector2.zero;

            GameObject contentArea = UIBuilder.CreateUIObject("ContentArea", card.transform);
            RectTransform areaRt = contentArea.GetComponent<RectTransform>();
            areaRt.anchorMin = new Vector2(0.035f, 0.085f);
            areaRt.anchorMax = new Vector2(0.965f, 0.795f);
            areaRt.offsetMin = Vector2.zero;
            areaRt.offsetMax = Vector2.zero;

            BuildHomeTab(contentArea.transform);
            BuildLevelSelectTab(contentArea.transform);
            BuildControlsTab(contentArea.transform);
            BuildSettingsTab(contentArea.transform);
            BuildGuideTab(contentArea.transform);

            footerText = UIBuilder.CreateText("Footer", card.transform, "", 13, UIBuilder.TextMuted, TextAnchor.MiddleCenter);
            footerText.rectTransform.anchorMin = new Vector2(0.03f, 0.015f);
            footerText.rectTransform.anchorMax = new Vector2(0.97f, 0.072f);
            footerText.rectTransform.offsetMin = Vector2.zero;
            footerText.rectTransform.offsetMax = Vector2.zero;

            ShowTab(Tab.Home);
            RefreshLocalization();
        }

        private void OnEnable() => GameEvents.LanguageChanged += RefreshLocalization;
        private void OnDisable() => GameEvents.LanguageChanged -= RefreshLocalization;

        private void BuildHomeTab(Transform parent)
        {
            homeTab = UIBuilder.CreateUIObject("HomeTab", parent);
            UIBuilder.StretchFull(homeTab);

            Image leftCard = UIBuilder.CreatePanel("LoreCard", homeTab.transform, UIBuilder.CardBg, UIBuilder.BorderTeal);
            RectTransform lrt = leftCard.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(0.45f, 1f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            Sprite portalSp = SpriteLibrary.Instance.GetPortalSprite();
            if (portalSp != null)
            {
                GameObject pGo = UIBuilder.CreateUIObject("PortalEmblem", leftCard.transform);
                Image pImg = pGo.AddComponent<Image>();
                pImg.sprite = portalSp;
                pImg.preserveAspect = true;
                RectTransform prt = pImg.rectTransform;
                prt.anchorMin = new Vector2(0.46f, 0.50f);
                prt.anchorMax = new Vector2(0.92f, 0.94f);
                prt.offsetMin = Vector2.zero;
                prt.offsetMax = Vector2.zero;
            }

            Sprite foxSp = SpriteLibrary.Instance.GetSprite("Art/Sprites/fox_idle");
            if (foxSp != null)
            {
                GameObject fGo = UIBuilder.CreateUIObject("FoxEmblem", leftCard.transform);
                Image fImg = fGo.AddComponent<Image>();
                fImg.sprite = foxSp;
                fImg.preserveAspect = true;
                RectTransform frt = fImg.rectTransform;
                frt.anchorMin = new Vector2(0.06f, 0.50f);
                frt.anchorMax = new Vector2(0.58f, 0.92f);
                frt.offsetMin = Vector2.zero;
                frt.offsetMax = Vector2.zero;
            }

            foxTitleText = UIBuilder.CreateText("FoxTitle", leftCard.transform, "", 19, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            foxTitleText.rectTransform.anchorMin = new Vector2(0.06f, 0.39f);
            foxTitleText.rectTransform.anchorMax = new Vector2(0.94f, 0.48f);
            foxTitleText.rectTransform.offsetMin = Vector2.zero;
            foxTitleText.rectTransform.offsetMax = Vector2.zero;

            foxLoreText = UIBuilder.CreateText("FoxLore", leftCard.transform, "", 14, UIBuilder.TextLight, TextAnchor.UpperLeft);
            foxLoreText.rectTransform.anchorMin = new Vector2(0.06f, 0.16f);
            foxLoreText.rectTransform.anchorMax = new Vector2(0.94f, 0.38f);
            foxLoreText.rectTransform.offsetMin = Vector2.zero;
            foxLoreText.rectTransform.offsetMax = Vector2.zero;

            Image modeBadge = UIBuilder.CreatePanel("ModePill", leftCard.transform, UIBuilder.PanelDark, UIBuilder.Cyan);
            RectTransform mrt = modeBadge.rectTransform;
            mrt.anchorMin = new Vector2(0.06f, 0.04f);
            mrt.anchorMax = new Vector2(0.94f, 0.14f);
            mrt.offsetMin = Vector2.zero;
            mrt.offsetMax = Vector2.zero;
            homeModeBadgeText = UIBuilder.CreateText("ModePillText", modeBadge.transform, "", 14, UIBuilder.Cyan, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFull(homeModeBadgeText.gameObject);

            GameObject rightCol = UIBuilder.CreateUIObject("NavButtons", homeTab.transform);
            RectTransform rrt = rightCol.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.49f, 0f);
            rrt.anchorMax = new Vector2(1f, 1f);
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = rightCol.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            primaryPlayBtn = UIBuilder.CreateButton("PlayBtn", rightCol.transform, "START", 18, true, () =>
            {
                int highest = SaveSystem.Data.highestUnlockedLevel;
                if (highest > 1) GameManager.Instance?.StartGameAtLevel(highest);
                else GameManager.Instance?.StartNewGame();
            }, out playBtnText);

            UIBuilder.CreateButton("LevelsBtn", rightCol.transform, "LEVELS", 16, false, () => ShowTab(Tab.LevelSelect), out levelSelectBtnText);
            UIBuilder.CreateButton("ControlsBtn", rightCol.transform, "CONTROLS", 16, false, () => ShowTab(Tab.Controls), out controlsBtnText);
            UIBuilder.CreateButton("SettingsBtn", rightCol.transform, "SETTINGS", 16, false, () => ShowTab(Tab.Settings), out settingsBtnText);
            UIBuilder.CreateButton("GuideBtn", rightCol.transform, "GUIDE", 16, false, () => ShowTab(Tab.Guide), out guideBtnText);
#if !UNITY_WEBGL || UNITY_EDITOR
            UIBuilder.CreateButton("QuitBtn", rightCol.transform, "QUIT", 15, false, () => GameManager.Instance?.QuitGame(), out quitBtnText);
#endif
        }

        private void BuildLevelSelectTab(Transform parent)
        {
            levelSelectTab = UIBuilder.CreateUIObject("LevelSelectTab", parent);
            UIBuilder.StretchFull(levelSelectTab);

            Text header = UIBuilder.CreateText("Header", levelSelectTab.transform, "PILIH LEVEL (1 - 15)", 20, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            header.rectTransform.anchorMin = new Vector2(0f, 0.90f);
            header.rectTransform.anchorMax = new Vector2(0.58f, 1f);
            header.rectTransform.offsetMin = Vector2.zero;
            header.rectTransform.offsetMax = Vector2.zero;

            Button unlockBtn = UIBuilder.CreateButton("UnlockAllBtn", levelSelectTab.transform, "Buka Semua", 13, false, () =>
            {
                SaveSystem.UnlockAllLevels();
                RefreshLevelSelectGrid();
            }, out _);
            RectTransform urt = unlockBtn.GetComponent<RectTransform>();
            urt.anchorMin = new Vector2(0.60f, 0.90f);
            urt.anchorMax = new Vector2(0.81f, 0.99f);
            urt.offsetMin = Vector2.zero;
            urt.offsetMax = Vector2.zero;

            Button backBtn = UIBuilder.CreateButton("BackBtn", levelSelectTab.transform, "Kembali", 14, false, () => ShowTab(Tab.Home), out _);
            RectTransform brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.83f, 0.90f);
            brt.anchorMax = new Vector2(1f, 0.99f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            GameObject gridObj = UIBuilder.CreateUIObject("LevelGrid", levelSelectTab.transform);
            RectTransform grt = gridObj.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0f, 0f);
            grt.anchorMax = new Vector2(1f, 0.87f);
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;

            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.cellSize = new Vector2(276f, 62f);
            grid.spacing = new Vector2(12f, 9f);

            levelButtons.Clear();
            levelButtonLabels.Clear();
            for (int i = 0; i < 15; i++)
            {
                int lvlNum = i + 1;
                Button btn = UIBuilder.CreateButton($"Lvl_{lvlNum}", gridObj.transform, $"Level {lvlNum}", 13, false, () =>
                {
                    if (!SaveSystem.IsLevelUnlocked(lvlNum)) return;
                    ShowTab(Tab.Home);
                    GameManager.Instance?.StartGameAtLevel(lvlNum);
                }, out Text lbl);
                levelButtons.Add(btn);
                levelButtonLabels.Add(lbl);
            }
        }

        private void BuildControlsTab(Transform parent)
        {
            controlsTab = UIBuilder.CreateUIObject("ControlsTab", parent);
            UIBuilder.StretchFull(controlsTab);

            Text header = UIBuilder.CreateText("Header", controlsTab.transform, "KONTROL & KALIBRASI", 20, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            header.rectTransform.anchorMin = new Vector2(0f, 0.90f);
            header.rectTransform.anchorMax = new Vector2(0.80f, 1f);
            header.rectTransform.offsetMin = Vector2.zero;
            header.rectTransform.offsetMax = Vector2.zero;

            Button backBtn = UIBuilder.CreateButton("BackBtn", controlsTab.transform, "Kembali", 14, false, () => ShowTab(Tab.Home), out _);
            RectTransform brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.83f, 0.90f);
            brt.anchorMax = new Vector2(1f, 0.99f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            GameObject modeRow = UIBuilder.CreateUIObject("ModeRow", controlsTab.transform);
            RectTransform mrt = modeRow.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0f, 0.77f);
            mrt.anchorMax = new Vector2(1f, 0.87f);
            mrt.offsetMin = Vector2.zero;
            mrt.offsetMax = Vector2.zero;
            HorizontalLayoutGroup hlg = modeRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            ControlMode[] modes = { ControlMode.Voice, ControlMode.Gesture, ControlMode.Hybrid, ControlMode.KeyboardFallback };
            for (int i = 0; i < 4; i++)
            {
                ControlMode m = modes[i];
                modeToggleButtons[i] = UIBuilder.CreateButton($"Mode_{m}", modeRow.transform, m.ToString(), 14, false, () =>
                {
                    InputModeManager.Instance?.SetMode(m);
                }, out modeToggleLabels[i]);
            }

            Image micCard = UIBuilder.CreatePanel("MicCalibCard", controlsTab.transform, UIBuilder.CardBg, UIBuilder.BorderTeal);
            RectTransform mcrt = micCard.rectTransform;
            mcrt.anchorMin = new Vector2(0f, 0f);
            mcrt.anchorMax = new Vector2(0.49f, 0.74f);
            mcrt.offsetMin = Vector2.zero;
            mcrt.offsetMax = Vector2.zero;

            Text micT = UIBuilder.CreateText("MicTitle", micCard.transform, "Mikrofon & Kalibrasi Kebisingan", 16, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            micT.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            micT.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            micT.rectTransform.offsetMin = Vector2.zero;
            micT.rectTransform.offsetMax = Vector2.zero;

            Image barBg = UIBuilder.CreatePanel("CalibBarBg", micCard.transform, new Color(0.025f, 0.055f, 0.08f, 1f));
            barBg.rectTransform.anchorMin = new Vector2(0.05f, 0.68f);
            barBg.rectTransform.anchorMax = new Vector2(0.95f, 0.79f);
            barBg.rectTransform.offsetMin = Vector2.zero;
            barBg.rectTransform.offsetMax = Vector2.zero;

            GameObject fillGo = UIBuilder.CreateUIObject("Fill", barBg.transform);
            calibMicFill = fillGo.AddComponent<Image>();
            calibMicFill.color = UIBuilder.Emerald;
            calibMicFill.rectTransform.anchorMin = Vector2.zero;
            calibMicFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            calibMicFill.rectTransform.offsetMin = Vector2.zero;
            calibMicFill.rectTransform.offsetMax = Vector2.zero;

            calibMicCmdText = UIBuilder.CreateText("CalibCmd", micCard.transform, "Perintah: -", 14, UIBuilder.TextLight, TextAnchor.MiddleLeft, FontStyle.Bold);
            calibMicCmdText.rectTransform.anchorMin = new Vector2(0.05f, 0.52f);
            calibMicCmdText.rectTransform.anchorMax = new Vector2(0.95f, 0.64f);
            calibMicCmdText.rectTransform.offsetMin = Vector2.zero;
            calibMicCmdText.rectTransform.offsetMax = Vector2.zero;

            Button calibBtn = UIBuilder.CreateButton("CalibBtn", micCard.transform, "Kalibrasi Kebisingan (2d)", 14, true, () =>
            {
                InputModeManager.Instance?.VoiceManager?.StartNoiseFloorCalibration();
            }, out calibBtnText);
            RectTransform cbrt = calibBtn.GetComponent<RectTransform>();
            cbrt.anchorMin = new Vector2(0.05f, 0.34f);
            cbrt.anchorMax = new Vector2(0.95f, 0.48f);
            cbrt.offsetMin = Vector2.zero;
            cbrt.offsetMax = Vector2.zero;

            Text voiceTips = UIBuilder.CreateText("Tips", micCard.transform, "ID: Maju, Mundur, Lompat, Tunduk, Berdiri, Diam\nEN: Go, Back, Jump, Crouch, Stand, Stop", 13, UIBuilder.Cyan, TextAnchor.UpperLeft);
            voiceTips.rectTransform.anchorMin = new Vector2(0.05f, 0.05f);
            voiceTips.rectTransform.anchorMax = new Vector2(0.95f, 0.30f);
            voiceTips.rectTransform.offsetMin = Vector2.zero;
            voiceTips.rectTransform.offsetMax = Vector2.zero;

            Image camCard = UIBuilder.CreatePanel("CamCalibCard", controlsTab.transform, UIBuilder.CardBg, UIBuilder.Purple);
            RectTransform ccrt = camCard.rectTransform;
            ccrt.anchorMin = new Vector2(0.51f, 0f);
            ccrt.anchorMax = new Vector2(1f, 0.74f);
            ccrt.offsetMin = Vector2.zero;
            ccrt.offsetMax = Vector2.zero;

            Text camT = UIBuilder.CreateText("CamTitle", camCard.transform, "Zona Kamera (Atas=Lompat, Bawah=Tunduk)", 14, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            camT.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            camT.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            camT.rectTransform.offsetMin = Vector2.zero;
            camT.rectTransform.offsetMax = Vector2.zero;

            GameObject rawGo = UIBuilder.CreateUIObject("Preview", camCard.transform);
            calibCamPreview = rawGo.AddComponent<RawImage>();
            calibCamPreview.color = new Color(0.04f, 0.07f, 0.1f, 1f);
            calibCamPreview.rectTransform.anchorMin = new Vector2(0.05f, 0.20f);
            calibCamPreview.rectTransform.anchorMax = new Vector2(0.95f, 0.82f);
            calibCamPreview.rectTransform.offsetMin = Vector2.zero;
            calibCamPreview.rectTransform.offsetMax = Vector2.zero;

            calibGestureText = UIBuilder.CreateText("GestureStatus", camCard.transform, "Menunggu tangan...", 14, UIBuilder.Emerald, TextAnchor.MiddleCenter, FontStyle.Bold);
            calibGestureText.rectTransform.anchorMin = new Vector2(0.05f, 0.04f);
            calibGestureText.rectTransform.anchorMax = new Vector2(0.95f, 0.17f);
            calibGestureText.rectTransform.offsetMin = Vector2.zero;
            calibGestureText.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildSettingsTab(Transform parent)
        {
            settingsTab = UIBuilder.CreateUIObject("SettingsTab", parent);
            UIBuilder.StretchFull(settingsTab);

            Text header = UIBuilder.CreateText("Header", settingsTab.transform, "PENGATURAN", 20, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            header.rectTransform.anchorMin = new Vector2(0f, 0.90f);
            header.rectTransform.anchorMax = new Vector2(0.80f, 1f);
            header.rectTransform.offsetMin = Vector2.zero;
            header.rectTransform.offsetMax = Vector2.zero;

            Button backBtn = UIBuilder.CreateButton("BackBtn", settingsTab.transform, "Kembali", 14, false, () =>
            {
                SaveSystem.Save();
                ShowTab(Tab.Home);
            }, out _);
            RectTransform brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.83f, 0.90f);
            brt.anchorMax = new Vector2(1f, 0.99f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            Image card = UIBuilder.CreatePanel("SettingsCard", settingsTab.transform, UIBuilder.CardBg, UIBuilder.BorderTeal);
            RectTransform crt = card.rectTransform;
            crt.anchorMin = new Vector2(0f, 0f);
            crt.anchorMax = new Vector2(1f, 0.87f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 16, 16);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            var s = SaveSystem.Settings;

            UIBuilder.CreateSliderRow("MasterVol", card.transform, LocalizationManager.Get("settings_master"), 0f, 1f, s.masterVolume, v =>
            {
                SaveSystem.Settings.masterVolume = v;
                masterValText.text = $"{Mathf.RoundToInt(v * 100)}%";
                GameEvents.RaiseSettingsChanged();
            }, out _, out masterValText);
            masterValText.text = $"{Mathf.RoundToInt(s.masterVolume * 100)}%";

            UIBuilder.CreateSliderRow("MusicVol", card.transform, LocalizationManager.Get("settings_music"), 0f, 1f, s.musicVolume, v =>
            {
                SaveSystem.Settings.musicVolume = v;
                musicValText.text = $"{Mathf.RoundToInt(v * 100)}%";
                GameEvents.RaiseSettingsChanged();
            }, out _, out musicValText);
            musicValText.text = $"{Mathf.RoundToInt(s.musicVolume * 100)}%";

            UIBuilder.CreateSliderRow("SfxVol", card.transform, LocalizationManager.Get("settings_sfx"), 0f, 1f, s.sfxVolume, v =>
            {
                SaveSystem.Settings.sfxVolume = v;
                sfxValText.text = $"{Mathf.RoundToInt(v * 100)}%";
                GameEvents.RaiseSettingsChanged();
            }, out _, out sfxValText);
            sfxValText.text = $"{Mathf.RoundToInt(s.sfxVolume * 100)}%";

            UIBuilder.CreateSliderRow("MicSens", card.transform, LocalizationManager.Get("settings_mic_sens"), 10f, 80f, s.micSensitivity, v =>
            {
                SaveSystem.Settings.micSensitivity = v;
                micSensValText.text = $"{Mathf.RoundToInt(v)}";
                GameEvents.RaiseSettingsChanged();
            }, out _, out micSensValText);
            micSensValText.text = $"{Mathf.RoundToInt(s.micSensitivity)}";

            GameObject toggleRow1 = UIBuilder.CreateUIObject("ToggleRow1", card.transform);
            toggleRow1.AddComponent<LayoutElement>().preferredHeight = 38f;
            HorizontalLayoutGroup h1 = toggleRow1.AddComponent<HorizontalLayoutGroup>();
            h1.spacing = 10f;
            h1.childControlWidth = true;
            h1.childControlHeight = true;
            h1.childForceExpandWidth = true;
            h1.childForceExpandHeight = true;

            UIBuilder.CreateButton("LangBtn", toggleRow1.transform, "Bahasa: Indonesia", 13, false, () =>
            {
                LocalizationManager.CurrentLanguage = LocalizationManager.CurrentLanguage == GameLanguage.Indonesian
                    ? GameLanguage.English : GameLanguage.Indonesian;
                RefreshSettingsButtons();
            }, out langBtnText);

            UIBuilder.CreateButton("FsBtn", toggleRow1.transform, "Fullscreen: ON", 13, false, () =>
            {
                SaveSystem.Settings.fullscreen = !SaveSystem.Settings.fullscreen;
                SaveSystem.ApplyDisplaySettings();
                SaveSystem.Save();
                RefreshSettingsButtons();
            }, out fullscreenBtnText);

            UIBuilder.CreateButton("ResBtn", toggleRow1.transform, "1920 x 1080", 13, false, () =>
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                resIndex = (resIndex + 1) % resolutions.Length;
                SaveSystem.Settings.resolutionWidth = resolutions[resIndex].x;
                SaveSystem.Settings.resolutionHeight = resolutions[resIndex].y;
                SaveSystem.ApplyDisplaySettings();
                SaveSystem.Save();
#endif
                RefreshSettingsButtons();
            }, out resBtnText);

            GameObject toggleRow2 = UIBuilder.CreateUIObject("ToggleRow2", card.transform);
            toggleRow2.AddComponent<LayoutElement>().preferredHeight = 38f;
            HorizontalLayoutGroup h2 = toggleRow2.AddComponent<HorizontalLayoutGroup>();
            h2.spacing = 10f;
            h2.childControlWidth = true;
            h2.childControlHeight = true;
            h2.childForceExpandWidth = true;
            h2.childForceExpandHeight = true;

            UIBuilder.CreateButton("MicDevBtn", toggleRow2.transform, "Mic: Default", 13, false, () =>
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                string[] devs = VoiceControlManager.GetAvailableMicrophoneDevices();
                if (devs.Length > 0)
                {
                    micDevIndex = (micDevIndex + 1) % devs.Length;
                    InputModeManager.Instance?.VoiceManager?.SelectMicrophoneDevice(devs[micDevIndex]);
                    RefreshSettingsButtons();
                }
#else
                InputModeManager.Instance?.VoiceManager?.RequestWebGLMicAndSpeech();
                RefreshSettingsButtons();
#endif
            }, out micDevBtnText);

            UIBuilder.CreateButton("CamDevBtn", toggleRow2.transform, "Cam: Default", 13, false, () =>
            {
                WebCamDevice[] devs = WebCamTexture.devices;
                if (devs.Length > 0)
                {
                    camDevIndex = (camDevIndex + 1) % devs.Length;
                    InputModeManager.Instance?.GestureManager?.SelectCameraDevice(devs[camDevIndex].name);
                    RefreshSettingsButtons();
                }
            }, out camDevBtnText);

            RefreshSettingsButtons();
        }

        private void BuildGuideTab(Transform parent)
        {
            guideTab = UIBuilder.CreateUIObject("GuideTab", parent);
            UIBuilder.StretchFull(guideTab);

            Text header = UIBuilder.CreateText("Header", guideTab.transform, "PANDUAN BERMAIN & MEKANIK STEALTH", 20, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            header.rectTransform.anchorMin = new Vector2(0f, 0.90f);
            header.rectTransform.anchorMax = new Vector2(0.80f, 1f);
            header.rectTransform.offsetMin = Vector2.zero;
            header.rectTransform.offsetMax = Vector2.zero;

            Button backBtn = UIBuilder.CreateButton("BackBtn", guideTab.transform, "Kembali", 14, false, () => ShowTab(Tab.Home), out _);
            RectTransform brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.83f, 0.90f);
            brt.anchorMax = new Vector2(1f, 0.99f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            Image card = UIBuilder.CreatePanel("GuideCard", guideTab.transform, UIBuilder.CardBg, UIBuilder.BorderTeal);
            RectTransform crt = card.rectTransform;
            crt.anchorMin = new Vector2(0f, 0f);
            crt.anchorMax = new Vector2(1f, 0.87f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            guideVoiceTitle = UIBuilder.CreateText("VT", card.transform, "", 16, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            guideVoiceTitle.rectTransform.anchorMin = new Vector2(0.03f, 0.86f);
            guideVoiceTitle.rectTransform.anchorMax = new Vector2(0.49f, 0.96f);
            guideVoiceTitle.rectTransform.offsetMin = Vector2.zero;
            guideVoiceTitle.rectTransform.offsetMax = Vector2.zero;

            guideVoiceBody = UIBuilder.CreateText("VB", card.transform, "", 13, UIBuilder.TextLight, TextAnchor.UpperLeft);
            guideVoiceBody.rectTransform.anchorMin = new Vector2(0.03f, 0.44f);
            guideVoiceBody.rectTransform.anchorMax = new Vector2(0.49f, 0.85f);
            guideVoiceBody.rectTransform.offsetMin = Vector2.zero;
            guideVoiceBody.rectTransform.offsetMax = Vector2.zero;

            guideGestTitle = UIBuilder.CreateText("GT", card.transform, "", 16, UIBuilder.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            guideGestTitle.rectTransform.anchorMin = new Vector2(0.51f, 0.86f);
            guideGestTitle.rectTransform.anchorMax = new Vector2(0.97f, 0.96f);
            guideGestTitle.rectTransform.offsetMin = Vector2.zero;
            guideGestTitle.rectTransform.offsetMax = Vector2.zero;

            guideGestBody = UIBuilder.CreateText("GB", card.transform, "", 13, UIBuilder.TextLight, TextAnchor.UpperLeft);
            guideGestBody.rectTransform.anchorMin = new Vector2(0.51f, 0.44f);
            guideGestBody.rectTransform.anchorMax = new Vector2(0.97f, 0.85f);
            guideGestBody.rectTransform.offsetMin = Vector2.zero;
            guideGestBody.rectTransform.offsetMax = Vector2.zero;

            guideStealthTitle = UIBuilder.CreateText("ST", card.transform, "", 16, UIBuilder.Emerald, TextAnchor.MiddleLeft, FontStyle.Bold);
            guideStealthTitle.rectTransform.anchorMin = new Vector2(0.03f, 0.34f);
            guideStealthTitle.rectTransform.anchorMax = new Vector2(0.97f, 0.43f);
            guideStealthTitle.rectTransform.offsetMin = Vector2.zero;
            guideStealthTitle.rectTransform.offsetMax = Vector2.zero;

            guideStealthBody = UIBuilder.CreateText("SB", card.transform, "", 13, UIBuilder.TextLight, TextAnchor.UpperLeft);
            guideStealthBody.rectTransform.anchorMin = new Vector2(0.03f, 0.04f);
            guideStealthBody.rectTransform.anchorMax = new Vector2(0.97f, 0.33f);
            guideStealthBody.rectTransform.offsetMin = Vector2.zero;
            guideStealthBody.rectTransform.offsetMax = Vector2.zero;
        }

        private void ShowTab(Tab tab)
        {
            activeTab = tab;
            if (homeTab != null) homeTab.SetActive(tab == Tab.Home);
            if (levelSelectTab != null) levelSelectTab.SetActive(tab == Tab.LevelSelect);
            if (controlsTab != null) controlsTab.SetActive(tab == Tab.Controls);
            if (settingsTab != null) settingsTab.SetActive(tab == Tab.Settings);
            if (guideTab != null) guideTab.SetActive(tab == Tab.Guide);

            if (tab == Tab.LevelSelect) RefreshLevelSelectGrid();
            if (tab == Tab.Settings) RefreshSettingsButtons();
            if (tab == Tab.Home && EventSystem.current != null && primaryPlayBtn != null)
            {
                EventSystem.current.SetSelectedGameObject(primaryPlayBtn.gameObject);
            }
        }

        public void SetVisible(bool visible)
        {
            if (root == null) return;
            root.SetActive(visible);
            if (visible)
            {
                ShowTab(Tab.Home);
                RefreshLocalization();
            }
        }

        private void RefreshLevelSelectGrid()
        {
            var levels = LevelManager.Instance != null ? LevelManager.Instance.AllLevels : null;
            for (int i = 0; i < levelButtons.Count; i++)
            {
                int lvlNum = i + 1;
                bool unlocked = SaveSystem.IsLevelUnlocked(lvlNum);
                LevelProgressRecord rec = SaveSystem.GetLevelRecord(lvlNum);
                string lvlName = (levels != null && i < levels.Count) ? levels[i].levelName : $"Level {lvlNum}";

                levelButtons[i].interactable = unlocked;

                if (!unlocked)
                {
                    levelButtonLabels[i].text = $"{lvlName}\n[{LocalizationManager.Get("locked_label")}]";
                    levelButtonLabels[i].color = UIBuilder.TextMuted;
                }
                else if (rec != null && rec.completed)
                {
                    string stars = new string('*', rec.bestStars).Replace("*", "★");
                    string emptyStars = new string('☆', 3 - rec.bestStars);
                    levelButtonLabels[i].text = $"{lvlName}\n{stars}{emptyStars}  {GameManager.FormatTime(rec.bestTimeSeconds)}";
                    levelButtonLabels[i].color = UIBuilder.Gold;
                }
                else
                {
                    levelButtonLabels[i].text = lvlName;
                    levelButtonLabels[i].color = UIBuilder.TextLight;
                }
            }
        }

        private void RefreshSettingsButtons()
        {
            var s = SaveSystem.Settings;
            if (langBtnText != null)
                langBtnText.text = LocalizationManager.CurrentLanguage == GameLanguage.Indonesian ? "Bahasa: Indonesia" : "Language: English";
            if (fullscreenBtnText != null)
                fullscreenBtnText.text = $"{LocalizationManager.Get("settings_fullscreen")}: {(s.fullscreen ? "ON" : "OFF")}";
            if (resBtnText != null)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                resBtnText.text = $"{LocalizationManager.Get("settings_resolution")}: Auto";
#else
                resBtnText.text = $"{LocalizationManager.Get("settings_resolution")}: {s.resolutionWidth}x{s.resolutionHeight}";
#endif
            }

            string micName = InputModeManager.Instance?.VoiceManager?.ActiveMicDevice;
            if (micDevBtnText != null)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                bool micReady = InputModeManager.Instance?.VoiceManager?.IsMicAvailable ?? false;
                micDevBtnText.text = micReady ? "Mic: Browser (Active)" : "Mic: Browser (Click)";
#else
                micDevBtnText.text = $"Mic: {(string.IsNullOrEmpty(micName) ? "None" : Truncate(micName, 20))}";
#endif
            }

            string camName = InputModeManager.Instance?.GestureManager?.ActiveCameraDevice;
            if (camDevBtnText != null)
                camDevBtnText.text = $"Cam: {(string.IsNullOrEmpty(camName) ? "None" : Truncate(camName, 20))}";
        }

        private static string Truncate(string s, int max)
        {
            if (string.IsNullOrEmpty(s) || s.Length <= max) return s;
            return s.Substring(0, max - 2) + "..";
        }

        public void RefreshLocalization()
        {
            if (titleText != null) titleText.text = LocalizationManager.Get("game_title");
            if (subtitleText != null) subtitleText.text = LocalizationManager.Get("game_subtitle");
            if (foxTitleText != null) foxTitleText.text = LocalizationManager.Get("fox_title");
            if (foxLoreText != null) foxLoreText.text = LocalizationManager.Get("fox_lore");

            int unlocked = SaveSystem.Data.highestUnlockedLevel;
            if (playBtnText != null)
                playBtnText.text = unlocked > 1
                    ? $"{LocalizationManager.Get("btn_continue")} (LEVEL {unlocked})"
                    : $"{LocalizationManager.Get("btn_play")} (LEVEL 1)";

            if (levelSelectBtnText != null) levelSelectBtnText.text = LocalizationManager.Get("btn_level_select");
            if (controlsBtnText != null) controlsBtnText.text = LocalizationManager.Get("btn_controls");
            if (settingsBtnText != null) settingsBtnText.text = LocalizationManager.Get("btn_settings");
            if (guideBtnText != null) guideBtnText.text = LocalizationManager.Get("btn_guide");
            if (quitBtnText != null) quitBtnText.text = LocalizationManager.Get("btn_quit");
            if (calibBtnText != null) calibBtnText.text = LocalizationManager.Get("btn_calibrate_mic");

            if (guideVoiceTitle != null) guideVoiceTitle.text = LocalizationManager.Get("guide_voice_title");
            if (guideVoiceBody != null) guideVoiceBody.text = LocalizationManager.Get("guide_voice_body");
            if (guideGestTitle != null) guideGestTitle.text = LocalizationManager.Get("guide_gesture_title");
            if (guideGestBody != null) guideGestBody.text = LocalizationManager.Get("guide_gesture_body");
            if (guideStealthTitle != null) guideStealthTitle.text = LocalizationManager.Get("guide_stealth_title");
            if (guideStealthBody != null) guideStealthBody.text = LocalizationManager.Get("guide_stealth_body");
        }

        private void Update()
        {
            if (root == null || !root.activeSelf) return;

            InputModeManager imm = InputModeManager.Instance;
            ControlMode mode = imm != null ? imm.CurrentMode : ControlMode.KeyboardFallback;

            if (homeModeBadgeText != null)
            {
                string modeStr = mode switch
                {
                    ControlMode.Voice => LocalizationManager.Get("mode_voice"),
                    ControlMode.Gesture => LocalizationManager.Get("mode_gesture"),
                    ControlMode.Hybrid => LocalizationManager.Get("mode_hybrid"),
                    _ => LocalizationManager.Get("mode_keyboard")
                };
                homeModeBadgeText.text = $"Mode: {modeStr}";
            }

            if (footerText != null)
            {
                bool micOk = imm != null && imm.VoiceManager != null && imm.VoiceManager.IsMicAvailable;
                bool camOk = imm != null && imm.GestureManager != null && imm.GestureManager.IsCameraAvailable;
                footerText.text = $"Mic: {(micOk ? "Active" : "Fallback")}   |   Camera: {(camOk ? "Active" : "Not Detected")}   |   Progress: {SaveSystem.Data.highestUnlockedLevel}/15";
            }

            if (activeTab == Tab.Controls && imm != null)
            {
                string[] labels = {
                    LocalizationManager.Get("mode_voice"),
                    LocalizationManager.Get("mode_gesture"),
                    LocalizationManager.Get("mode_hybrid"),
                    LocalizationManager.Get("mode_keyboard")
                };
                for (int i = 0; i < 4; i++)
                {
                    bool active = (int)mode == i;
                    modeToggleLabels[i].text = active ? $"[ON] {labels[i]}" : labels[i];
                    modeToggleLabels[i].color = active ? UIBuilder.Gold : UIBuilder.TextLight;
                }

                if (imm.VoiceManager != null)
                {
                    float loud = Mathf.Clamp01(imm.VoiceManager.MicLoudness);
                    calibMicFill.rectTransform.anchorMax = new Vector2(loud, 1f);
                    calibMicFill.color = loud > 0.55f ? UIBuilder.Danger : (loud > 0.28f ? UIBuilder.Warning : UIBuilder.Emerald);
                    calibMicCmdText.text = $"{LocalizationManager.Get("hud_last_cmd")}: '{imm.VoiceManager.LastCommand}'  (Floor: {imm.VoiceManager.NoiseFloor:F2})";
                }

                if (imm.GestureManager != null)
                {
                    var g = imm.GestureManager;
                    bool ok = g.IsCameraAvailable && g.ProcessedPreviewTexture != null;
                    calibCamPreview.texture = ok ? g.ProcessedPreviewTexture : null;
                    calibCamPreview.color = ok ? Color.white : new Color(0.05f, 0.08f, 0.1f, 1f);
                    calibGestureText.text = ok
                        ? (g.CurrentGesture != HandGesture.None ? g.GestureName : LocalizationManager.Get("hud_waiting_hand"))
                        : LocalizationManager.Get("hud_no_cam");
                }
            }

            if (activeTab != Tab.Home && Input.GetKeyDown(KeyCode.Escape))
            {
                ShowTab(Tab.Home);
            }
        }
    }
}
