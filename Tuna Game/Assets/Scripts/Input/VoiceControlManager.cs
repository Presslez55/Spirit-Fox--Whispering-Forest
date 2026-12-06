using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TunaGame.Core;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using UnityEngine.Windows.Speech;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace TunaGame.InputSystem
{
    public class VoiceControlManager : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void WebGLVoice_Start(int langCode);
        [DllImport("__Internal")] private static extern void WebGLVoice_SetLanguage(int langCode);
        [DllImport("__Internal")] private static extern int WebGLVoice_IsMicReady();
        [DllImport("__Internal")] private static extern int WebGLVoice_IsPendingPermission();
        [DllImport("__Internal")] private static extern float WebGLVoice_GetRms();
        [DllImport("__Internal")] private static extern int WebGLVoice_PopCommandCode();
        [DllImport("__Internal")] private static extern void WebGLVoice_Stop();
#endif

        [Header("Microphone Loudness Settings")]
#pragma warning disable CS0414
        [SerializeField] private int sampleWindow = 128;
#pragma warning restore CS0414
        [SerializeField] private float loudnessSensitivity = 35f;
        [SerializeField] private float enemyAlertLoudnessThreshold = 0.55f;

        [Header("Movement Settings")]
        [SerializeField] private float commandDuration = 1.9f;

        // States
        public bool IsActive { get; private set; } = true;
        public bool IsMicAvailable => micInitialized;
        public bool IsPendingBrowserPermission
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                try { return WebGLVoice_IsPendingPermission() != 0; }
                catch { return false; }
#else
                return false;
#endif
            }
        }
        public bool IsCalibrating { get; private set; } = false;
        public float HorizontalInput { get; private set; }
        public bool IsCrouching { get; private set; }
        public float MicLoudness { get; private set; }
        public float NoiseFloor { get; private set; } = 0.04f;
        public float EnemyAlertThreshold => enemyAlertLoudnessThreshold;
        public string ActiveMicDevice => micDeviceName ?? "";
        public string LastCommand { get; private set; } = "None";
        public float LastCommandConfidence { get; private set; } = 0f;
        public float LastCommandTime { get; private set; }

        private bool jumpPending = false;
        private float moveExpiryTimer = 0f;
        private float crouchExpiryTimer = 0f;

        // Pre-allocated audio sample buffer (zero GC per frame)
#if !UNITY_WEBGL || UNITY_EDITOR
        private float[] sampleBuffer;
        private AudioClip micClip;
#endif
        private string micDeviceName;
        private bool micInitialized = false;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        private KeywordRecognizer keywordRecognizer;
        private readonly Dictionary<string, Action> keywordActions = new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);
#endif

        public static string[] GetAvailableMicrophoneDevices()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            try
            {
                return Microphone.devices ?? Array.Empty<string>();
            }
            catch
            {
                return Array.Empty<string>();
            }
#else
            return Array.Empty<string>();
#endif
        }

        private void Awake()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            sampleBuffer = new float[Mathf.Max(64, sampleWindow)];
#endif
            ApplySettingsFromSave();
        }

        private void OnEnable()
        {
            GameEvents.SettingsChanged += ApplySettingsFromSave;
            GameEvents.LanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            GameEvents.SettingsChanged -= ApplySettingsFromSave;
            GameEvents.LanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                WebGLVoice_SetLanguage((int)LocalizationManager.CurrentLanguage);
            }
            catch { }
#endif
        }

        private void Start()
        {
            InitializeMicrophone(SaveSystem.Settings.preferredMicDevice);
            InitializeSpeechRecognition();
        }

        private void ApplySettingsFromSave()
        {
            loudnessSensitivity = Mathf.Clamp(SaveSystem.Settings.micSensitivity, 5f, 100f);
            NoiseFloor = Mathf.Clamp(SaveSystem.Settings.micNoiseFloor, 0f, 0.35f);
        }

        public void SetActiveState(bool active)
        {
            IsActive = active;
            if (!active)
            {
                HorizontalInput = 0f;
                IsCrouching = false;
                jumpPending = false;
            }
        }

        public void RequestWebGLMicAndSpeech()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                WebGLVoice_Start((int)LocalizationManager.CurrentLanguage);
            }
            catch (Exception ex)
            {
                GameLog.Warn($"[VoiceControlManager] WebGL mic request failed: {ex.Message}");
            }
#endif
        }

        public void SelectMicrophoneDevice(string deviceName)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (micInitialized && !string.IsNullOrEmpty(micDeviceName))
            {
                Microphone.End(micDeviceName);
                micInitialized = false;
            }
            SaveSystem.Settings.preferredMicDevice = deviceName ?? "";
            SaveSystem.Save();
            InitializeMicrophone(deviceName);
#else
            RequestWebGLMicAndSpeech();
#endif
        }

        private void InitializeMicrophone(string preferredDevice = "")
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            try
            {
                string[] devices = Microphone.devices;
                if (devices.Length > 0)
                {
                    micDeviceName = devices[0];
                    if (!string.IsNullOrEmpty(preferredDevice))
                    {
                        for (int i = 0; i < devices.Length; i++)
                        {
                            if (string.Equals(devices[i], preferredDevice, StringComparison.OrdinalIgnoreCase))
                            {
                                micDeviceName = devices[i];
                                break;
                            }
                        }
                    }

                    micClip = Microphone.Start(micDeviceName, true, 2, AudioSettings.outputSampleRate);
                    micInitialized = true;
                    GameLog.Info($"[VoiceControlManager] Microphone initialized: {micDeviceName}");
                }
                else
                {
                    micInitialized = false;
                    GameLog.Warn("[VoiceControlManager] No microphone device detected.");
                }
            }
            catch (Exception ex)
            {
                micInitialized = false;
                GameLog.Warn($"[VoiceControlManager] Microphone init exception: {ex.Message}");
            }
#else
            micDeviceName = "Browser Mic";
            RequestWebGLMicAndSpeech();
#endif
        }

        public void StartNoiseFloorCalibration()
        {
            if (!micInitialized || IsCalibrating) return;
            StartCoroutine(CalibrateNoiseFloorRoutine());
        }

        private IEnumerator CalibrateNoiseFloorRoutine()
        {
            IsCalibrating = true;
            GameEvents.RaiseStatusToast(LocalizationManager.Get("toast_calibrating"), ToastSeverity.Info, 2.0f);

            float elapsed = 0f;
            float sum = 0f;
            int samples = 0;
            while (elapsed < 2.0f)
            {
                float raw = SampleRawRms() * loudnessSensitivity;
                sum += raw;
                samples++;
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            float measuredFloor = samples > 0 ? (sum / samples) * 1.25f : 0.04f;
            NoiseFloor = Mathf.Clamp(measuredFloor, 0.01f, 0.30f);
            SaveSystem.Settings.micNoiseFloor = NoiseFloor;
            SaveSystem.Save();

            IsCalibrating = false;
            GameEvents.RaiseStatusToast(LocalizationManager.Get("toast_calibrated"), ToastSeverity.Success, 2.2f);
        }

        private void InitializeSpeechRecognition()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                keywordActions.Clear();

                // Right / Forward (ID + EN synonyms)
                RegisterKeyword("kanan", () => SetMoveDirection(1f, "Kanan"));
                RegisterKeyword("maju", () => SetMoveDirection(1f, "Maju"));
                RegisterKeyword("jalan", () => SetMoveDirection(1f, "Jalan"));
                RegisterKeyword("right", () => SetMoveDirection(1f, "Right"));
                RegisterKeyword("go", () => SetMoveDirection(1f, "Go"));
                RegisterKeyword("forward", () => SetMoveDirection(1f, "Forward"));

                // Left / Back
                RegisterKeyword("kiri", () => SetMoveDirection(-1f, "Kiri"));
                RegisterKeyword("mundur", () => SetMoveDirection(-1f, "Mundur"));
                RegisterKeyword("left", () => SetMoveDirection(-1f, "Left"));
                RegisterKeyword("back", () => SetMoveDirection(-1f, "Back"));

                // Jump
                RegisterKeyword("lompat", () => TriggerJump("Lompat"));
                RegisterKeyword("loncat", () => TriggerJump("Loncat"));
                RegisterKeyword("jump", () => TriggerJump("Jump"));
                RegisterKeyword("up", () => TriggerJump("Up"));

                // Crouch / Hide
                RegisterKeyword("tunduk", () => TriggerCrouch("Tunduk"));
                RegisterKeyword("jongkok", () => TriggerCrouch("Jongkok"));
                RegisterKeyword("sembunyi", () => TriggerCrouch("Sembunyi"));
                RegisterKeyword("crouch", () => TriggerCrouch("Crouch"));
                RegisterKeyword("down", () => TriggerCrouch("Down"));
                RegisterKeyword("hide", () => TriggerCrouch("Hide"));

                // Stand / Stop
                RegisterKeyword("berdiri", () => TriggerStand("Berdiri"));
                RegisterKeyword("stand", () => TriggerStand("Stand"));
                RegisterKeyword("berhenti", () => TriggerStop("Berhenti"));
                RegisterKeyword("diam", () => TriggerStop("Diam"));
                RegisterKeyword("stop", () => TriggerStop("Stop"));
                RegisterKeyword("hold", () => TriggerStop("Hold"));

                string[] keywords = new string[keywordActions.Keys.Count];
                keywordActions.Keys.CopyTo(keywords, 0);

                keywordRecognizer = new KeywordRecognizer(keywords, ConfidenceLevel.Low);
                keywordRecognizer.OnPhraseRecognized += OnPhraseRecognized;
                keywordRecognizer.Start();

                GameLog.Info($"[VoiceControlManager] KeywordRecognizer started with {keywords.Length} commands.");
            }
            catch (Exception ex)
            {
                GameLog.Warn($"[VoiceControlManager] KeywordRecognizer failed to initialize: {ex.Message}");
            }
#else
            GameLog.Info("[VoiceControlManager] Speech recognition is only supported natively on Windows.");
#endif
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        private void RegisterKeyword(string word, Action action)
        {
            if (!keywordActions.ContainsKey(word)) keywordActions.Add(word, action);
        }

        private void OnPhraseRecognized(PhraseRecognizedEventArgs args)
        {
            if (!IsActive) return;

            string phrase = args.text.ToLowerInvariant();
            float confScore = args.confidence switch
            {
                ConfidenceLevel.High => 0.95f,
                ConfidenceLevel.Medium => 0.78f,
                _ => 0.60f
            };
            LastCommandConfidence = confScore;

            GameLog.Info($"[VoiceControlManager] Recognized Voice Command: '{phrase}' ({args.confidence})");

            if (keywordActions.TryGetValue(phrase, out Action action))
            {
                action.Invoke();
                GameEvents.RaiseVoiceCommandRecognized(LastCommand, confScore);
            }
        }
#endif

        private void SetMoveDirection(float dir, string commandName)
        {
            HorizontalInput = dir;
            moveExpiryTimer = commandDuration;
            LastCommand = commandName;
            LastCommandTime = Time.time;
        }

        private void TriggerJump(string commandName)
        {
            jumpPending = true;
            LastCommand = commandName;
            LastCommandTime = Time.time;
        }

        private void TriggerCrouch(string commandName)
        {
            IsCrouching = true;
            crouchExpiryTimer = commandDuration;
            LastCommand = commandName;
            LastCommandTime = Time.time;
        }

        private void TriggerStand(string commandName)
        {
            IsCrouching = false;
            crouchExpiryTimer = 0f;
            LastCommand = commandName;
            LastCommandTime = Time.time;
        }

        private void TriggerStop(string commandName)
        {
            HorizontalInput = 0f;
            IsCrouching = false;
            moveExpiryTimer = 0f;
            crouchExpiryTimer = 0f;
            LastCommand = commandName;
            LastCommandTime = Time.time;
        }

        private void Update()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PollWebGLVoiceBridge();
#endif
            UpdateMicrophoneLoudness();

            if (moveExpiryTimer > 0f)
            {
                moveExpiryTimer -= Time.deltaTime;
                if (moveExpiryTimer <= 0f) HorizontalInput = 0f;
            }

            if (crouchExpiryTimer > 0f)
            {
                crouchExpiryTimer -= Time.deltaTime;
                if (crouchExpiryTimer <= 0f) IsCrouching = false;
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private void PollWebGLVoiceBridge()
        {
            try
            {
                micInitialized = WebGLVoice_IsMicReady() != 0;

                int packed = WebGLVoice_PopCommandCode();
                while (packed > 0)
                {
                    int cmdId = packed / 1000;
                    float confScore = Mathf.Clamp01((packed % 1000) / 100f);
                    if (IsActive)
                    {
                        HandleWebGLVoiceCommand(cmdId, confScore);
                    }
                    packed = WebGLVoice_PopCommandCode();
                }
            }
            catch { }
        }

        private void HandleWebGLVoiceCommand(int cmdId, float confScore)
        {
            LastCommandConfidence = confScore;
            switch (cmdId)
            {
                case 1: SetMoveDirection(1f, "Kanan"); break;
                case 2: SetMoveDirection(1f, "Maju"); break;
                case 3: SetMoveDirection(1f, "Jalan"); break;
                case 4: SetMoveDirection(1f, "Right"); break;
                case 5: SetMoveDirection(1f, "Go"); break;
                case 6: SetMoveDirection(1f, "Forward"); break;
                case 7: SetMoveDirection(-1f, "Kiri"); break;
                case 8: SetMoveDirection(-1f, "Mundur"); break;
                case 9: SetMoveDirection(-1f, "Left"); break;
                case 10: SetMoveDirection(-1f, "Back"); break;
                case 11: TriggerJump("Lompat"); break;
                case 12: TriggerJump("Loncat"); break;
                case 13: TriggerJump("Jump"); break;
                case 14: TriggerJump("Up"); break;
                case 15: TriggerCrouch("Tunduk"); break;
                case 16: TriggerCrouch("Jongkok"); break;
                case 17: TriggerCrouch("Sembunyi"); break;
                case 18: TriggerCrouch("Crouch"); break;
                case 19: TriggerCrouch("Down"); break;
                case 20: TriggerCrouch("Hide"); break;
                case 21: TriggerStand("Berdiri"); break;
                case 22: TriggerStand("Stand"); break;
                case 23: TriggerStop("Berhenti"); break;
                case 24: TriggerStop("Diam"); break;
                case 25: TriggerStop("Stop"); break;
                case 26: TriggerStop("Hold"); break;
                default: return;
            }
            GameEvents.RaiseVoiceCommandRecognized(LastCommand, confScore);
        }
#endif

        private float SampleRawRms()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (!micInitialized || micClip == null) return 0f;
            try
            {
                int micPosition = Microphone.GetPosition(micDeviceName) - (sampleBuffer.Length + 1);
                if (micPosition < 0) return 0f;

                micClip.GetData(sampleBuffer, micPosition);
                float sum = 0f;
                for (int i = 0; i < sampleBuffer.Length; i++)
                {
                    sum += sampleBuffer[i] * sampleBuffer[i];
                }
                return Mathf.Sqrt(sum / sampleBuffer.Length);
            }
            catch
            {
                return 0f;
            }
#else
            if (!micInitialized) return 0f;
            try
            {
                return WebGLVoice_GetRms();
            }
            catch
            {
                return 0f;
            }
#endif
        }

        private void UpdateMicrophoneLoudness()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (!micInitialized || micClip == null)
#else
            if (!micInitialized)
#endif
            {
                MicLoudness = 0f;
                return;
            }

            float raw = SampleRawRms() * loudnessSensitivity;
            float adjusted = Mathf.Max(0f, raw - NoiseFloor) / Mathf.Max(0.1f, 1f - NoiseFloor);
            MicLoudness = Mathf.Lerp(MicLoudness, Mathf.Clamp01(adjusted), Time.unscaledDeltaTime * 16f);
        }

        public bool ConsumeJump()
        {
            if (jumpPending)
            {
                jumpPending = false;
                return true;
            }
            return false;
        }

        private void OnDestroy()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (keywordRecognizer != null)
            {
                keywordRecognizer.OnPhraseRecognized -= OnPhraseRecognized;
                if (keywordRecognizer.IsRunning) keywordRecognizer.Stop();
                keywordRecognizer.Dispose();
                keywordRecognizer = null;
            }
#endif
#if !UNITY_WEBGL || UNITY_EDITOR
            if (micInitialized && !string.IsNullOrEmpty(micDeviceName))
            {
                Microphone.End(micDeviceName);
                micInitialized = false;
            }
#else
            try
            {
                WebGLVoice_Stop();
            }
            catch { }
            micInitialized = false;
#endif
        }
    }
}
