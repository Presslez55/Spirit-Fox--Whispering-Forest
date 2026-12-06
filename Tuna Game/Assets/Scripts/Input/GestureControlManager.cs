using System;
using System.Collections;
using UnityEngine;
using TunaGame.Core;

namespace TunaGame.InputSystem
{
    public enum HandGesture
    {
        None,
        OpenPalm,   // Walk Forward
        PeaceJump,  // Jump (Upper Zone)
        FistCrouch, // Crouch (Lower Zone)
        PointLeft,  // Move Left
        PointRight  // Move Right
    }

    public class GestureControlManager : MonoBehaviour
    {
        [Header("WebCam Settings")]
        [SerializeField] private int requestedWidth = 320;
        [SerializeField] private int requestedHeight = 240;
        [SerializeField] private int processWidth = 80;
        [SerializeField] private int processHeight = 60;
        [SerializeField] private float analysisInterval = 0.05f;

        [Header("Detection & Smoothing")]
        [SerializeField] private float minHandPixelRatio = 0.015f;
        [SerializeField] private float maxHandPixelRatio = 0.65f;
        [SerializeField] private float jumpHeightThreshold = 0.66f;
        [SerializeField] private float crouchHeightThreshold = 0.34f;
        [SerializeField] private float smoothingFactor = 0.42f;
        [SerializeField] private float jumpCooldown = 0.45f;

        // States
        public bool IsActive { get; private set; } = true;
        public HandGesture CurrentGesture { get; private set; } = HandGesture.None;
        public float HorizontalInput { get; private set; }
        public bool IsCrouching { get; private set; }
        public Rect HandBoundingBox { get; private set; }
        public Vector2 HandCenter { get; private set; }
        public string ActiveCameraDevice { get; private set; } = "";
        public string GestureName => CurrentGesture.ToString();

        // WebCam Resources
        public WebCamTexture CameraTexture { get; private set; }
        public Texture2D ProcessedPreviewTexture { get; private set; }
        public bool IsCameraAvailable { get; private set; }
        public bool IsPendingBrowserPermission { get; private set; }

        private bool jumpPending = false;
        private float lastJumpTime = -10f;
        private float lastAnalysisTime = 0f;
        private Vector2 smoothedCenter = new Vector2(0.5f, 0.5f);
        private bool hasSmoothedSample = false;
        private int missingFrames = 0;

        private Color32[] rawPixels;
        private Color32[] previewPixels;
        private Coroutine webCamInitRoutine;

        private void Start()
        {
            StartWebCamInit(SaveSystem.Settings.preferredWebCamDevice);
        }

        private void StartWebCamInit(string preferredDevice)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (webCamInitRoutine != null) StopCoroutine(webCamInitRoutine);
            webCamInitRoutine = StartCoroutine(InitializeWebCamWebGL(preferredDevice));
#else
            InitializeWebCam(preferredDevice);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private IEnumerator InitializeWebCamWebGL(string preferredDevice)
        {
            IsPendingBrowserPermission = true;
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            }
            IsPendingBrowserPermission = false;

            if (Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                InitializeWebCam(preferredDevice);
            }
            else
            {
                IsCameraAvailable = false;
                GameLog.Warn("[GestureControlManager] WebGL WebCam permission denied or unavailable.");
            }
            webCamInitRoutine = null;
        }
#endif

        public void SetActiveState(bool active)
        {
            IsActive = active;
            if (!active)
            {
                HorizontalInput = 0f;
                IsCrouching = false;
                jumpPending = false;
                CurrentGesture = HandGesture.None;
            }
        }

        public void SelectCameraDevice(string deviceName)
        {
            StopAndReleaseCamera();
            SaveSystem.Settings.preferredWebCamDevice = deviceName ?? "";
            SaveSystem.Save();
            StartWebCamInit(deviceName);
        }

        private void InitializeWebCam(string preferredDevice = "")
        {
            try
            {
                WebCamDevice[] devices = WebCamTexture.devices;
                if (devices.Length > 0)
                {
                    string deviceName = devices[0].name;
                    if (!string.IsNullOrEmpty(preferredDevice))
                    {
                        for (int i = 0; i < devices.Length; i++)
                        {
                            if (string.Equals(devices[i].name, preferredDevice, StringComparison.OrdinalIgnoreCase))
                            {
                                deviceName = devices[i].name;
                                break;
                            }
                        }
                    }

                    ActiveCameraDevice = deviceName;
                    CameraTexture = new WebCamTexture(deviceName, requestedWidth, requestedHeight, 30);
                    CameraTexture.Play();
                    IsCameraAvailable = true;

                    if (ProcessedPreviewTexture == null)
                    {
                        ProcessedPreviewTexture = new Texture2D(processWidth, processHeight, TextureFormat.RGBA32, false)
                        {
                            filterMode = FilterMode.Bilinear
                        };
                        previewPixels = new Color32[processWidth * processHeight];
                    }

                    GameLog.Info($"[GestureControlManager] WebCam initialized: {deviceName}");
                }
                else
                {
                    GameLog.Warn("[GestureControlManager] No WebCam device detected.");
                    IsCameraAvailable = false;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn($"[GestureControlManager] WebCam init failed: {ex.Message}");
                IsCameraAvailable = false;
            }
        }

        private void Update()
        {
            if (!IsActive || !IsCameraAvailable || CameraTexture == null || !CameraTexture.didUpdateThisFrame)
            {
                return;
            }

            if (Time.unscaledTime - lastAnalysisTime >= analysisInterval)
            {
                lastAnalysisTime = Time.unscaledTime;
                AnalyzeHandGesture();
            }
        }

        private void AnalyzeHandGesture()
        {
            int camW = CameraTexture.width;
            int camH = CameraTexture.height;
            if (camW <= 16 || camH <= 16) return;

            if (rawPixels == null || rawPixels.Length != camW * camH)
            {
                rawPixels = new Color32[camW * camH];
            }
            CameraTexture.GetPixels32(rawPixels);

            int minX = processWidth, maxX = 0;
            int minY = processHeight, maxY = 0;
            long sumX = 0, sumY = 0;
            int handPixelCount = 0;

            float stepX = (float)camW / processWidth;
            float stepY = (float)camH / processHeight;

            int jumpLineY = Mathf.RoundToInt(jumpHeightThreshold * processHeight);
            int crouchLineY = Mathf.RoundToInt(crouchHeightThreshold * processHeight);
            int leftZoneX = Mathf.RoundToInt(0.38f * processWidth);
            int rightZoneX = Mathf.RoundToInt(0.62f * processWidth);

            for (int py = 0; py < processHeight; py++)
            {
                int srcY = Mathf.Clamp(Mathf.FloorToInt(py * stepY), 0, camH - 1);
                int rowOffset = py * processWidth;
                int srcRowOffset = srcY * camW;

                for (int px = 0; px < processWidth; px++)
                {
                    int srcX = Mathf.Clamp(Mathf.FloorToInt(px * stepX), 0, camW - 1);
                    Color32 c = rawPixels[srcRowOffset + srcX];

                    bool isSkin = IsSkinColor(c);
                    if (isSkin)
                    {
                        handPixelCount++;
                        sumX += px;
                        sumY += py;

                        if (px < minX) minX = px;
                        if (px > maxX) maxX = px;
                        if (py < minY) minY = py;
                        if (py > maxY) maxY = py;

                        previewPixels[rowOffset + px] = new Color32(25, 245, 195, 255);
                    }
                    else
                    {
                        previewPixels[rowOffset + px] = new Color32((byte)(c.r / 3), (byte)(c.g / 3), (byte)(c.b / 3), 215);
                    }

                    // Draw subtle zone overlay grid lines right into preview texture
                    if (py == jumpLineY)
                    {
                        previewPixels[rowOffset + px] = new Color32(255, 215, 70, 210);
                    }
                    else if (py == crouchLineY)
                    {
                        previewPixels[rowOffset + px] = new Color32(70, 190, 255, 210);
                    }
                    else if (py > crouchLineY && py < jumpLineY && (px == leftZoneX || px == rightZoneX))
                    {
                        previewPixels[rowOffset + px] = new Color32(100, 240, 190, 145);
                    }
                }
            }

            float totalPixels = processWidth * processHeight;
            float ratio = (float)handPixelCount / totalPixels;

            if (ratio >= minHandPixelRatio && ratio <= maxHandPixelRatio && maxX >= minX && maxY >= minY)
            {
                missingFrames = 0;
                Vector2 rawCenter = new Vector2(
                    (float)sumX / handPixelCount / processWidth,
                    (float)sumY / handPixelCount / processHeight
                );

                // Exponential moving average smoothing eliminates jitter & false triggers
                if (!hasSmoothedSample)
                {
                    smoothedCenter = rawCenter;
                    hasSmoothedSample = true;
                }
                else
                {
                    smoothedCenter = Vector2.Lerp(smoothedCenter, rawCenter, smoothingFactor);
                }

                HandCenter = smoothedCenter;
                HandBoundingBox = new Rect(
                    (float)minX / processWidth,
                    (float)minY / processHeight,
                    (float)(maxX - minX + 1) / processWidth,
                    (float)(maxY - minY + 1) / processHeight
                );

                // Draw smoothed hand centroid crosshair on preview
                int cx = Mathf.Clamp(Mathf.RoundToInt(smoothedCenter.x * processWidth), 1, processWidth - 2);
                int cy = Mathf.Clamp(Mathf.RoundToInt(smoothedCenter.y * processHeight), 1, processHeight - 2);
                Color32 crossCol = new Color32(255, 255, 255, 255);
                previewPixels[cy * processWidth + cx] = crossCol;
                previewPixels[cy * processWidth + (cx - 1)] = crossCol;
                previewPixels[cy * processWidth + (cx + 1)] = crossCol;
                previewPixels[(cy - 1) * processWidth + cx] = crossCol;
                previewPixels[(cy + 1) * processWidth + cx] = crossCol;

                ClassifyGesture(HandCenter);
            }
            else
            {
                missingFrames++;
                if (missingFrames >= 3) // Brief dropout tolerance
                {
                    hasSmoothedSample = false;
                    CurrentGesture = HandGesture.None;
                    HorizontalInput = 0f;
                    IsCrouching = false;
                    HandBoundingBox = Rect.zero;
                }
            }

            if (ProcessedPreviewTexture != null)
            {
                ProcessedPreviewTexture.SetPixels32(previewPixels);
                ProcessedPreviewTexture.Apply();
            }
        }

        private void ClassifyGesture(Vector2 center)
        {
            if (center.y > jumpHeightThreshold)
            {
                CurrentGesture = HandGesture.PeaceJump;
                if (Time.unscaledTime - lastJumpTime >= jumpCooldown)
                {
                    jumpPending = true;
                    lastJumpTime = Time.unscaledTime;
                }
                IsCrouching = false;
                HorizontalInput = 0f;
            }
            else if (center.y < crouchHeightThreshold)
            {
                CurrentGesture = HandGesture.FistCrouch;
                IsCrouching = true;
                HorizontalInput = 0f;
            }
            else
            {
                IsCrouching = false;
                if (center.x < 0.38f)
                {
                    CurrentGesture = HandGesture.PointRight;
                    HorizontalInput = 1f;
                }
                else if (center.x > 0.62f)
                {
                    CurrentGesture = HandGesture.PointLeft;
                    HorizontalInput = -1f;
                }
                else
                {
                    CurrentGesture = HandGesture.OpenPalm;
                    HorizontalInput = 1f;
                }
            }
        }

        private bool IsSkinColor(Color32 c)
        {
            if (c.r > 60 && c.g > 35 && c.b > 20 &&
                c.r > c.g && c.g >= c.b &&
                (c.r - c.g) >= 12 &&
                Mathf.Abs(c.r - c.b) >= 15)
            {
                return true;
            }

            Color.RGBToHSV(new Color(c.r / 255f, c.g / 255f, c.b / 255f), out float h, out float s, out float v);
            return (h < 0.14f || h > 0.90f) && (s > 0.18f && s < 0.85f) && (v > 0.25f && v < 0.95f);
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

        private void StopAndReleaseCamera()
        {
            if (CameraTexture != null)
            {
                if (CameraTexture.isPlaying) CameraTexture.Stop();
                Destroy(CameraTexture);
                CameraTexture = null;
            }
            IsCameraAvailable = false;
        }

        private void OnDestroy()
        {
            StopAndReleaseCamera();
            if (ProcessedPreviewTexture != null)
            {
                Destroy(ProcessedPreviewTexture);
                ProcessedPreviewTexture = null;
            }
        }
    }
}
