using UnityEngine;
using TunaGame.Player;
using TunaGame.Enemies;

namespace TunaGame.Core
{
    public class CameraController2D : MonoBehaviour
    {
        public static CameraController2D Instance { get; private set; }

        [Header("Target & Offsets")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(1.8f, 1.4f, -10f);
        [SerializeField] private float smoothSpeed = 6.0f;
        [SerializeField] private float verticalDeadZone = 0.6f;

        [Header("Lookahead")]
        [SerializeField] private float lookaheadDistance = 2.4f;
        [SerializeField] private float lookaheadSpeed = 3.8f;

        [Header("Dynamic Zoom")]
        [SerializeField] private float baseOrthoSize = 5.5f;
        [SerializeField] private float chaseOrthoSize = 5.05f;
        [SerializeField] private float zoomLerpSpeed = 2.8f;

        [Header("Bounds")]
        [SerializeField] private bool useBounds = true;
        [SerializeField] private float minX = -6f;
        [SerializeField] private float maxX = 48f;
        [SerializeField] private float minY = -1.0f;
        [SerializeField] private float maxY = 8f;

        private Camera cam;
        private float currentLookahead = 0f;
        private float smoothY;
        private float targetOrthoSize;

        // Screen shake state
        private float shakeTimer = 0f;
        private float shakeDuration = 0f;
        private float shakeMagnitude = 0f;
        private Vector3 lastShakeOffset = Vector3.zero;

        private void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            targetOrthoSize = baseOrthoSize;
            smoothY = transform.position.y;
        }

        private void OnEnable()
        {
            GameEvents.HighestEnemyAlertChanged += HandleEnemyAlertChanged;
        }

        private void OnDisable()
        {
            GameEvents.HighestEnemyAlertChanged -= HandleEnemyAlertChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (target == null)
            {
                PlayerController2D p = FindObjectOfType<PlayerController2D>();
                if (p != null) target = p.transform;
            }
            if (cam != null)
            {
                baseOrthoSize = cam.orthographicSize > 0.1f ? cam.orthographicSize : 5.5f;
                targetOrthoSize = baseOrthoSize;
            }
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        public void SetLevelBounds(float levelMinX, float levelMaxX, float levelMinY = -1.0f, float levelMaxY = 8f)
        {
            minX = levelMinX;
            maxX = levelMaxX;
            minY = levelMinY;
            maxY = levelMaxY;
            useBounds = true;
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            Vector3 p = target.position + offset;
            p.z = -10f;
            if (useBounds)
            {
                p.x = Mathf.Clamp(p.x, minX, maxX);
                p.y = Mathf.Clamp(p.y, minY, maxY);
            }
            smoothY = p.y;
            transform.position = p;
        }

        public void TriggerShake(float duration, float magnitude)
        {
            if (magnitude >= shakeMagnitude || shakeTimer <= 0f)
            {
                shakeDuration = Mathf.Max(0.05f, duration);
                shakeTimer = shakeDuration;
                shakeMagnitude = magnitude;
            }
        }

        private void HandleEnemyAlertChanged(EnemyState state)
        {
            if (state == EnemyState.AlertChase)
            {
                targetOrthoSize = chaseOrthoSize;
            }
            else if (state == EnemyState.Suspicious)
            {
                targetOrthoSize = Mathf.Lerp(baseOrthoSize, chaseOrthoSize, 0.4f);
            }
            else
            {
                targetOrthoSize = baseOrthoSize;
            }
        }

        private void LateUpdate()
        {
            // Remove previous frame's shake offset before computing follow
            transform.position -= lastShakeOffset;
            lastShakeOffset = Vector3.zero;

            if (target == null)
            {
                PlayerController2D p = FindObjectOfType<PlayerController2D>();
                if (p != null) target = p.transform;
                else return;
            }

            PlayerController2D player = target.GetComponent<PlayerController2D>();
            int facing = player != null ? player.FacingDirection : 1;

            float targetLookahead = facing * lookaheadDistance;
            currentLookahead = Mathf.MoveTowards(currentLookahead, targetLookahead, lookaheadSpeed * Time.unscaledDeltaTime);

            // Vertical deadzone prevents jitter on small hops
            float desiredY = target.position.y + offset.y;
            if (Mathf.Abs(desiredY - smoothY) > verticalDeadZone)
            {
                smoothY = Mathf.Lerp(smoothY, desiredY, smoothSpeed * Time.unscaledDeltaTime);
            }

            Vector3 desiredPosition = new Vector3(
                target.position.x + offset.x + currentLookahead,
                smoothY,
                -10f
            );

            if (useBounds)
            {
                float halfW = cam != null ? cam.orthographicSize * cam.aspect : 9.7f;
                float clampedMinX = minX + halfW * 0.35f;
                float clampedMaxX = Mathf.Max(clampedMinX, maxX - halfW * 0.35f);
                desiredPosition.x = Mathf.Clamp(desiredPosition.x, clampedMinX, clampedMaxX);
                desiredPosition.y = Mathf.Clamp(desiredPosition.y, minY, maxY);
            }

            float dt = Time.timeScale > 0f ? Time.deltaTime : Time.unscaledDeltaTime;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, Mathf.Clamp01(smoothSpeed * dt));

            // Smooth dynamic zoom (plus subtle ultrawide compensation so vertical framing stays readable)
            if (cam != null)
            {
                float aspectComp = cam.aspect > 2.0f ? 0.92f : 1.0f;
                cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetOrthoSize * aspectComp, zoomLerpSpeed * Time.unscaledDeltaTime);
            }

            // Apply screen shake using unscaled time so it still shakes during hitstop
            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                float damper = Mathf.Clamp01(shakeTimer / Mathf.Max(0.01f, shakeDuration));
                float mag = shakeMagnitude * damper * damper;
                lastShakeOffset = new Vector3(
                    Random.Range(-mag, mag),
                    Random.Range(-mag, mag),
                    0f
                );
                transform.position += lastShakeOffset;
            }
        }
    }
}
