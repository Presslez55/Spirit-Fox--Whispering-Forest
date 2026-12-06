using System;
using UnityEngine;
using TunaGame.Core;

namespace TunaGame.InputSystem
{
    public enum ControlMode
    {
        Voice,
        Gesture,
        Hybrid,
        KeyboardFallback
    }

    public class InputModeManager : MonoBehaviour
    {
        public static InputModeManager Instance { get; private set; }

        [Header("Mode Configuration")]
        [SerializeField] private ControlMode currentMode = ControlMode.Hybrid;

        [Header("Subsystems")]
        [SerializeField] private VoiceControlManager voiceManager;
        [SerializeField] private GestureControlManager gestureManager;

        public event Action<ControlMode> OnControlModeChanged;

        // Unified Action Properties
        public float MoveDirection { get; private set; }
        public bool JumpRequested { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool IsCrouchRequested { get; private set; }
        public float NoiseLevel { get; private set; }

        public ControlMode CurrentMode => currentMode;
        public VoiceControlManager VoiceManager => voiceManager;
        public GestureControlManager GestureManager => gestureManager;

        private bool fallbackChecked = false;
        private float hardwareWaitTimer = 0f;
        private const float WebGLPermissionWaitLimit = 6.0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (voiceManager == null) voiceManager = GetComponentInChildren<VoiceControlManager>();
            if (gestureManager == null) gestureManager = GetComponentInChildren<GestureControlManager>();

            int savedMode = SaveSystem.Settings.preferredControlMode;
            if (savedMode >= 0 && savedMode < Enum.GetValues(typeof(ControlMode)).Length)
            {
                currentMode = (ControlMode)savedMode;
            }
        }

        private void Start()
        {
            ApplySubsystemStates();
        }

        private void Update()
        {
            if (!fallbackChecked)
            {
                bool pendingPermission =
                    (voiceManager != null && voiceManager.IsPendingBrowserPermission) ||
                    (gestureManager != null && gestureManager.IsPendingBrowserPermission);

                if (pendingPermission && hardwareWaitTimer < WebGLPermissionWaitLimit)
                {
                    hardwareWaitTimer += Time.unscaledDeltaTime;
                }
                else
                {
                    fallbackChecked = true;
                    ValidateHardwareAvailability();
                }
            }

            HandleModeSwitchInput();
            AggregateInputs();
        }

        private void ValidateHardwareAvailability()
        {
            bool micOk = voiceManager != null && voiceManager.IsMicAvailable;
            bool camOk = gestureManager != null && gestureManager.IsCameraAvailable;

            if (currentMode == ControlMode.Voice && !micOk)
            {
                GameEvents.RaiseStatusToast(LocalizationManager.Get("toast_mic_fallback"), ToastSeverity.Warning, 3.0f);
                SetMode(ControlMode.KeyboardFallback, notifyHardwareFallback: false);
            }
            else if (currentMode == ControlMode.Gesture && !camOk)
            {
                GameEvents.RaiseStatusToast(LocalizationManager.Get("toast_cam_fallback"), ToastSeverity.Warning, 3.0f);
                SetMode(ControlMode.KeyboardFallback, notifyHardwareFallback: false);
            }
            else if (currentMode == ControlMode.Hybrid && !micOk && !camOk)
            {
                SetMode(ControlMode.KeyboardFallback, notifyHardwareFallback: false);
            }
        }

        private void HandleModeSwitchInput()
        {
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.F1))
            {
                CycleMode();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                SetMode(ControlMode.Voice);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                SetMode(ControlMode.Gesture);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                SetMode(ControlMode.Hybrid);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                SetMode(ControlMode.KeyboardFallback);
            }
        }

        public void CycleMode()
        {
            int next = ((int)currentMode + 1) % Enum.GetValues(typeof(ControlMode)).Length;
            SetMode((ControlMode)next);
        }

        public void SetMode(ControlMode newMode, bool notifyHardwareFallback = true)
        {
            if (notifyHardwareFallback)
            {
                if (newMode == ControlMode.Voice && (voiceManager == null || !voiceManager.IsMicAvailable))
                {
                    GameEvents.RaiseStatusToast(LocalizationManager.Get("toast_mic_fallback"), ToastSeverity.Warning, 2.8f);
                    newMode = ControlMode.KeyboardFallback;
                }
                else if (newMode == ControlMode.Gesture && (gestureManager == null || !gestureManager.IsCameraAvailable))
                {
                    GameEvents.RaiseStatusToast(LocalizationManager.Get("toast_cam_fallback"), ToastSeverity.Warning, 2.8f);
                    newMode = ControlMode.KeyboardFallback;
                }
            }

            if (currentMode == newMode)
            {
                ApplySubsystemStates();
                return;
            }

            currentMode = newMode;
            SaveSystem.Settings.preferredControlMode = (int)currentMode;
            SaveSystem.Save();

            ApplySubsystemStates();
            OnControlModeChanged?.Invoke(currentMode);
            GameLog.Info($"[InputModeManager] Switched control mode to: {currentMode}");
        }

        private void ApplySubsystemStates()
        {
            if (voiceManager != null)
            {
                voiceManager.SetActiveState(currentMode == ControlMode.Voice || currentMode == ControlMode.Hybrid);
            }
            if (gestureManager != null)
            {
                gestureManager.SetActiveState(currentMode == ControlMode.Gesture || currentMode == ControlMode.Hybrid);
            }
        }

        private void AggregateInputs()
        {
            float horizontal = 0f;
            bool jump = false;
            bool jumpHold = false;
            bool crouch = false;
            float noise = 0f;

            // 1. Voice Inputs
            if ((currentMode == ControlMode.Voice || currentMode == ControlMode.Hybrid) && voiceManager != null && voiceManager.IsActive)
            {
                horizontal += voiceManager.HorizontalInput;
                if (voiceManager.ConsumeJump())
                {
                    jump = true;
                    jumpHold = true;
                }
                if (voiceManager.IsCrouching) crouch = true;
                noise = Mathf.Max(noise, voiceManager.MicLoudness);
            }

            // 2. Gesture Inputs
            if ((currentMode == ControlMode.Gesture || currentMode == ControlMode.Hybrid) && gestureManager != null && gestureManager.IsActive)
            {
                horizontal += gestureManager.HorizontalInput;
                if (gestureManager.ConsumeJump())
                {
                    jump = true;
                    jumpHold = true;
                }
                if (gestureManager.IsCrouching) crouch = true;
            }

            // 3. Keyboard (always available seamlessly)
            float kbHorizontal = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(kbHorizontal) > 0.1f) horizontal = kbHorizontal;

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                jump = true;
            }
            if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            {
                jumpHold = true;
            }

            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.LeftControl))
            {
                crouch = true;
            }

            MoveDirection = Mathf.Clamp(horizontal, -1f, 1f);
            if (jump) JumpRequested = true;
            JumpHeld = jumpHold;
            IsCrouchRequested = crouch;
            NoiseLevel = Mathf.Clamp01(noise);
        }

        public bool ConsumeJumpRequest()
        {
            if (JumpRequested)
            {
                JumpRequested = false;
                return true;
            }
            return false;
        }
    }
}
