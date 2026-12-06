using System;
using System.Collections;
using UnityEngine;
using TunaGame.Player;
using TunaGame.Core;
using TunaGame.Audio;

namespace TunaGame.Enemies
{
    public enum EnemyState
    {
        Patrol,
        Suspicious,
        AlertChase,
        Return
    }

    public class ForestGuardianAI : MonoBehaviour
    {
        [Header("Patrol Configuration")]
        [SerializeField] private float moveSpeed = 2.0f;
        [SerializeField] private float chaseSpeed = 3.55f;
        [SerializeField] private float patrolDistance = 10.0f;
        [SerializeField] private float waitAtTurnDuration = 2.1f;
        [SerializeField] private bool alwaysChase = false;

        [Header("Vision Configuration")]
        [SerializeField] private float viewDistance = 4.8f;
        [SerializeField] private float viewAngle = 60f;
        [SerializeField] private LayerMask obstacleLayer;
        [SerializeField] private Transform eyePoint;

        [Header("Hearing Configuration")]
        [SerializeField] private float hearingMultiplier = 0.85f;
        [SerializeField] private float instantAlertNoiseThreshold = 6.5f;

        [Header("Alert Dynamics")]
        [SerializeField] private float alertBuildRate = 0.85f;
        [SerializeField] private float alertDecayRate = 1.15f;
        [SerializeField] private SpriteRenderer alertIconRenderer;

        [Header("Animation")]
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private float walkFps = 7f;
        [SerializeField] private float chaseFps = 11.5f;

        // References
        private PlayerController2D player;
        private Rigidbody2D rb;
        private Collider2D myCollider;
        private SpriteRenderer sr;
        private float animTimer = 0f;

        // Floating Alert UI Indicator (? / ! + detection meter bar)
        private GameObject indicatorRoot;
        private TextMesh indicatorText;
        private SpriteRenderer indicatorBg;
        private Transform meterFillBar;
        private SpriteRenderer meterFillSr;
        private float indicatorPopScale = 0f;
        private float footstepTimer = 0f;
        private bool isCatching = false;
        private EnemyState previousState = EnemyState.Patrol;

        // Runtime States
        public EnemyState CurrentState { get; private set; } = EnemyState.Patrol;
        public float AlertMeter { get; private set; } = 0f; // 0 to 1
        public int FacingDirection { get; private set; } = 1;
        public float ViewDistance => viewDistance;
        public float ViewAngle => viewAngle;
        public LayerMask ObstacleLayer => obstacleLayer;
        public Transform EyePoint => eyePoint != null ? eyePoint : transform;

        private Vector2 originPosition;
        private float leftBoundary;
        private float rightBoundary;
        private float turnTimer = 0f;
        private Vector2 lastHeardSoundPosition;
        private float suspiciousSearchTimer = 0f;
        private Vector3 baseVisualScale = Vector3.one;

        public event Action OnPlayerCaught;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            myCollider = GetComponent<Collider2D>();
            if (myCollider != null) myCollider.isTrigger = true;

            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.constraints = RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation;
            }

            if (obstacleLayer.value == 0)
            {
                obstacleLayer = LayerMask.GetMask("Default");
            }

            sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null) baseVisualScale = sr.transform.localScale;

            originPosition = transform.position;
            RecalculatePatrolBounds();
            LoadEnemySpritesFromLibrary();
            CreateVisualAccessories();
        }

        public void Configure(float patrolDist, float viewDist, bool highSoundSens, bool forceChase)
        {
            patrolDistance = patrolDist;
            viewDistance = viewDist;
            hearingMultiplier = highSoundSens ? 1.2f : 0.85f;
            instantAlertNoiseThreshold = highSoundSens ? 4.8f : 6.5f;
            alwaysChase = forceChase;

            originPosition = transform.position;
            RecalculatePatrolBounds();

            if (alwaysChase)
            {
                AlertMeter = 1.0f;
                CurrentState = EnemyState.AlertChase;
            }
        }

        private void RecalculatePatrolBounds()
        {
            leftBoundary = originPosition.x - patrolDistance * 0.5f;
            rightBoundary = originPosition.x + patrolDistance * 0.5f;
        }

        private void CreateVisualAccessories()
        {
            // 1. Drop shadow under guardian
            if (transform.Find("DropShadow") == null)
            {
                GameObject shadow = new GameObject("DropShadow");
                shadow.transform.SetParent(transform);
                shadow.transform.localPosition = new Vector3(0f, -0.88f, 0f);
                shadow.transform.localScale = new Vector3(1.3f, 0.55f, 1f);
                SpriteRenderer shadowSr = shadow.AddComponent<SpriteRenderer>();
                shadowSr.sprite = SpriteLibrary.Instance.GetDropShadowSprite();
                shadowSr.sortingOrder = 0;
            }

            // 2. Floating ? / ! status indicator + detection meter bar
            if (transform.Find("AlertIndicator") == null)
            {
                indicatorRoot = new GameObject("AlertIndicator");
                indicatorRoot.transform.SetParent(transform);
                indicatorRoot.transform.localPosition = new Vector3(0f, 1.38f, 0f);

                // Soft circular badge behind symbol
                GameObject bg = new GameObject("BadgeBg");
                bg.transform.SetParent(indicatorRoot.transform);
                bg.transform.localPosition = Vector3.zero;
                bg.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                indicatorBg = bg.AddComponent<SpriteRenderer>();
                indicatorBg.sprite = SpriteLibrary.Instance.GetSoftCircleSprite();
                indicatorBg.color = new Color(0.05f, 0.1f, 0.14f, 0.82f);
                indicatorBg.sortingOrder = 15;

                // ? / ! text mesh
                GameObject txtObj = new GameObject("Symbol");
                txtObj.transform.SetParent(indicatorRoot.transform);
                txtObj.transform.localPosition = new Vector3(0f, 0.02f, -0.01f);
                txtObj.transform.localScale = Vector3.one * 0.085f;
                indicatorText = txtObj.AddComponent<TextMesh>();
                indicatorText.anchor = TextAnchor.MiddleCenter;
                indicatorText.alignment = TextAlignment.Center;
                indicatorText.fontSize = 48;
                indicatorText.fontStyle = FontStyle.Bold;
                indicatorText.text = "?";
                MeshRenderer tmRenderer = txtObj.GetComponent<MeshRenderer>();
                tmRenderer.sortingOrder = 16;

                // Detection meter bar background
                GameObject barBg = new GameObject("MeterBg");
                barBg.transform.SetParent(indicatorRoot.transform);
                barBg.transform.localPosition = new Vector3(0f, -0.34f, 0f);
                barBg.transform.localScale = new Vector3(0.85f, 0.11f, 1f);
                SpriteRenderer barBgSr = barBg.AddComponent<SpriteRenderer>();
                barBgSr.sprite = SpriteLibrary.Instance.CreateSolidBoxSprite(new Color(0.05f, 0.08f, 0.1f, 0.85f));
                barBgSr.sortingOrder = 15;

                // Detection meter fill
                GameObject fill = new GameObject("MeterFill");
                fill.transform.SetParent(indicatorRoot.transform);
                fill.transform.localPosition = new Vector3(0f, -0.34f, -0.01f);
                fill.transform.localScale = new Vector3(0.8f, 0.07f, 1f);
                meterFillBar = fill.transform;
                meterFillSr = fill.AddComponent<SpriteRenderer>();
                meterFillSr.sprite = SpriteLibrary.Instance.CreateSolidBoxSprite(Color.white);
                meterFillSr.sortingOrder = 16;

                indicatorRoot.SetActive(false);
            }
        }

        private void Start()
        {
            player = FindObjectOfType<PlayerController2D>();
            IgnoreCollisionsWithPlayer();
        }

        private void IgnoreCollisionsWithPlayer()
        {
            if (myCollider == null || player == null) return;
            Collider2D[] playerColliders = player.GetComponentsInChildren<Collider2D>();
            foreach (var pCol in playerColliders)
            {
                if (pCol != null) Physics2D.IgnoreCollision(myCollider, pCol, true);
            }
        }

        private void Update()
        {
            if (isCatching) return;

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GamePlayState.Playing)
            {
                if (rb != null) rb.velocity = Vector2.zero;
                UpdateVisualFeedback();
                return;
            }

            if (player == null)
            {
                player = FindObjectOfType<PlayerController2D>();
                if (player == null) return;
                IgnoreCollisionsWithPlayer();
            }

            SensePerceptions();
            UpdateStateMachine();
            UpdateSpatialFootsteps();
            UpdateVisualFeedback();
        }

        private void SensePerceptions()
        {
            if (player.IsInvulnerable)
            {
                if (!alwaysChase) AlertMeter = Mathf.MoveTowards(AlertMeter, 0f, alertDecayRate * 2f * Time.deltaTime);
                return;
            }

            if (alwaysChase)
            {
                if (!player.IsHiddenFromSight)
                {
                    AlertMeter = 1.0f;
                    lastHeardSoundPosition = player.transform.position;
                    return;
                }
            }

            bool canSeePlayer = CheckLineOfSight();
            bool canHearPlayer = CheckHearing(out Vector2 soundOrigin);

            if (canSeePlayer)
            {
                // Detection builds faster when player is closer
                float dist = Vector2.Distance(EyePoint.position, player.transform.position);
                float proximityBoost = Mathf.Lerp(1.8f, 0.85f, Mathf.Clamp01(dist / Mathf.Max(1f, viewDistance)));
                AlertMeter += alertBuildRate * proximityBoost * Time.deltaTime;
                lastHeardSoundPosition = player.transform.position;
            }
            else if (canHearPlayer)
            {
                lastHeardSoundPosition = soundOrigin;
                AlertMeter = Mathf.Max(AlertMeter, 0.42f);
                if (player.CurrentNoiseRadius >= instantAlertNoiseThreshold)
                {
                    AlertMeter = 1.0f;
                }
            }
            else
            {
                AlertMeter = Mathf.MoveTowards(AlertMeter, 0f, alertDecayRate * Time.deltaTime);
            }

            AlertMeter = Mathf.Clamp01(AlertMeter);
        }

        private bool CheckLineOfSight()
        {
            if (player == null || player.IsHiddenFromSight) return false;

            Vector2 eyePos = EyePoint.position;
            Vector2 toPlayer = (Vector2)player.transform.position - eyePos;
            float distance = toPlayer.magnitude;

            if (distance > viewDistance) return false;

            Vector2 forward = FacingDirection > 0 ? Vector2.right : Vector2.left;
            float angle = Vector2.Angle(forward, toPlayer);
            if (angle > viewAngle * 0.5f) return false;

            // Check solid platforms/obstacles between eye and player
            RaycastHit2D[] hits = Physics2D.RaycastAll(eyePos, toPlayer.normalized, distance, obstacleLayer);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger || c == myCollider) continue;
                if (c.GetComponent<PlayerController2D>() != null) continue;
                return false; // View obstructed by solid world geometry
            }

            return true;
        }

        private bool CheckHearing(out Vector2 soundOrigin)
        {
            soundOrigin = Vector2.zero;
            if (player == null || player.CurrentNoiseRadius < 0.1f) return false;

            float distance = Vector2.Distance(transform.position, player.transform.position);
            float effectiveHearingRange = player.CurrentNoiseRadius * hearingMultiplier;

            if (distance <= effectiveHearingRange)
            {
                soundOrigin = player.transform.position;
                return true;
            }

            return false;
        }

        private void UpdateStateMachine()
        {
            if (AlertMeter >= 1.0f)
            {
                CurrentState = EnemyState.AlertChase;
            }
            else if (AlertMeter >= 0.30f)
            {
                CurrentState = EnemyState.Suspicious;
            }
            else if (CurrentState == EnemyState.Suspicious || CurrentState == EnemyState.AlertChase)
            {
                CurrentState = EnemyState.Return;
            }

            // State transition audio & bounce cues
            if (CurrentState != previousState)
            {
                if (CurrentState == EnemyState.Suspicious && previousState == EnemyState.Patrol)
                {
                    ProceduralAudio.Instance?.PlaySuspicious();
                    indicatorPopScale = 1.45f;
                }
                else if (CurrentState == EnemyState.AlertChase)
                {
                    ProceduralAudio.Instance?.PlayAlert();
                    indicatorPopScale = 1.65f;
                }
                previousState = CurrentState;
            }

            switch (CurrentState)
            {
                case EnemyState.Patrol:
                    HandlePatrol();
                    break;
                case EnemyState.Suspicious:
                    HandleSuspicious();
                    break;
                case EnemyState.AlertChase:
                    HandleChase();
                    break;
                case EnemyState.Return:
                    HandleReturn();
                    break;
            }
        }

        private void HandlePatrol()
        {
            if (turnTimer > 0f)
            {
                turnTimer -= Time.deltaTime;
                rb.velocity = new Vector2(0f, rb.velocity.y);
                return;
            }

            float currentX = transform.position.x;
            if (FacingDirection > 0 && currentX >= rightBoundary)
            {
                TurnAround();
                return;
            }
            else if (FacingDirection < 0 && currentX <= leftBoundary)
            {
                TurnAround();
                return;
            }

            rb.velocity = new Vector2(FacingDirection * moveSpeed, rb.velocity.y);
        }

        private void HandleSuspicious()
        {
            float dirToSound = lastHeardSoundPosition.x - transform.position.x;
            if (Mathf.Abs(dirToSound) > 0.5f)
            {
                FacingDirection = dirToSound > 0 ? 1 : -1;
            }

            rb.velocity = new Vector2(FacingDirection * (moveSpeed * 0.52f), rb.velocity.y);

            suspiciousSearchTimer += Time.deltaTime;
            if (suspiciousSearchTimer > 3.2f)
            {
                suspiciousSearchTimer = 0f;
                CurrentState = EnemyState.Return;
            }
        }

        private void HandleChase()
        {
            if (player == null) return;

            float dirToPlayer = player.transform.position.x - transform.position.x;
            FacingDirection = dirToPlayer >= 0 ? 1 : -1;

            rb.velocity = new Vector2(FacingDirection * chaseSpeed, rb.velocity.y);

            if (!player.IsInvulnerable && Vector2.Distance(transform.position, player.transform.position) < 1.1f)
            {
                StartCoroutine(CatchSequenceRoutine());
            }
        }

        private void HandleReturn()
        {
            float dirToOrigin = originPosition.x - transform.position.x;
            if (Mathf.Abs(dirToOrigin) > 0.5f)
            {
                FacingDirection = dirToOrigin > 0 ? 1 : -1;
                rb.velocity = new Vector2(FacingDirection * moveSpeed, rb.velocity.y);
            }
            else
            {
                CurrentState = EnemyState.Patrol;
            }
        }

        private void TurnAround()
        {
            FacingDirection = -FacingDirection;
            turnTimer = waitAtTurnDuration;
            rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        private IEnumerator CatchSequenceRoutine()
        {
            isCatching = true;
            if (rb != null) rb.velocity = Vector2.zero;

            GameLog.Info("[ForestGuardianAI] Player caught by forest guardian!");
            OnPlayerCaught?.Invoke();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPlayerDetectedByEnemy();
            }

            // Hitstop freeze-frame + flash for tactile impact
            float prevScale = Time.timeScale;
            Time.timeScale = 0.05f;
            if (sr != null) sr.color = new Color(1f, 0.45f, 0.45f, 1f);
            yield return new WaitForSecondsRealtime(0.20f);
            Time.timeScale = prevScale > 0f ? prevScale : 1f;
            if (sr != null) sr.color = Color.white;

            if (player != null)
            {
                player.RespawnAtCheckpoint();
            }

            // Reset enemy back to origin so it never spawn-camps
            transform.position = originPosition;
            if (rb != null) rb.velocity = Vector2.zero;

            if (alwaysChase)
            {
                AlertMeter = 1.0f;
                CurrentState = EnemyState.AlertChase;
            }
            else
            {
                AlertMeter = 0f;
                CurrentState = EnemyState.Patrol;
            }
            isCatching = false;
        }

        private void UpdateSpatialFootsteps()
        {
            if (rb == null || player == null || Mathf.Abs(rb.velocity.x) < 0.2f) return;

            float interval = CurrentState == EnemyState.AlertChase ? 0.30f : 0.52f;
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f)
            {
                footstepTimer = interval;
                ProceduralAudio.Instance?.PlayEnemyFootstep(transform.position, player.transform.position);
            }
        }

        private void UpdateVisualFeedback()
        {
            if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.flipX = FacingDirection < 0;

                bool isMoving = rb != null && Mathf.Abs(rb.velocity.x) > 0.1f;
                if (isMoving && walkFrames != null && walkFrames.Length > 0)
                {
                    float fps = (CurrentState == EnemyState.AlertChase) ? chaseFps : walkFps;
                    animTimer += Time.deltaTime * fps;
                    int frame = Mathf.FloorToInt(animTimer) % walkFrames.Length;
                    sr.sprite = walkFrames[frame];
                }
                else if (idleSprite != null)
                {
                    sr.sprite = idleSprite;
                }

                // Subtle idle/turn-around look-around squash & lean
                float scaleX = baseVisualScale.x;
                float scaleY = baseVisualScale.y;
                if (turnTimer > 0f)
                {
                    float sway = Mathf.Sin(turnTimer * 5f) * 0.04f;
                    scaleX *= (1f + sway);
                    scaleY *= (1f - sway * 0.5f);
                }
                else if (CurrentState == EnemyState.AlertChase)
                {
                    float pulse = Mathf.Sin(Time.time * 14f) * 0.03f;
                    scaleY *= (1f + pulse);
                }
                sr.transform.localScale = new Vector3(scaleX, scaleY, baseVisualScale.z);
            }

            // Update floating ? / ! status indicator & detection progress bar
            if (indicatorRoot != null)
            {
                bool showIndicator = AlertMeter > 0.05f || CurrentState == EnemyState.Suspicious || CurrentState == EnemyState.AlertChase;
                indicatorRoot.SetActive(showIndicator);

                if (showIndicator)
                {
                    indicatorPopScale = Mathf.Lerp(indicatorPopScale, 1f, Time.deltaTime * 10f);
                    float bob = Mathf.Sin(Time.time * (CurrentState == EnemyState.AlertChase ? 14f : 6f)) * 0.05f;
                    indicatorRoot.transform.localPosition = new Vector3(0f, 1.38f + bob, 0f);
                    indicatorRoot.transform.localScale = Vector3.one * Mathf.Max(0.85f, indicatorPopScale);

                    if (CurrentState == EnemyState.AlertChase)
                    {
                        indicatorText.text = "!";
                        indicatorText.color = new Color(1f, 0.22f, 0.22f, 1f);
                        indicatorBg.color = new Color(0.28f, 0.04f, 0.05f, 0.9f);
                        meterFillSr.color = new Color(1f, 0.2f, 0.2f, 1f);
                    }
                    else
                    {
                        indicatorText.text = "?";
                        indicatorText.color = new Color(1f, 0.86f, 0.22f, 1f);
                        indicatorBg.color = new Color(0.12f, 0.14f, 0.08f, 0.88f);
                        meterFillSr.color = Color.Lerp(new Color(0.2f, 0.9f, 0.6f), new Color(1f, 0.8f, 0.15f), AlertMeter);
                    }

                    float fillRatio = Mathf.Clamp01(AlertMeter);
                    meterFillBar.localScale = new Vector3(0.8f * fillRatio, 0.07f, 1f);
                    meterFillBar.localPosition = new Vector3(-0.4f * (1f - fillRatio), -0.34f, -0.01f);
                }
            }

            if (alertIconRenderer != null)
            {
                alertIconRenderer.enabled = CurrentState == EnemyState.AlertChase || CurrentState == EnemyState.Suspicious;
                alertIconRenderer.color = CurrentState == EnemyState.AlertChase ? Color.red : Color.yellow;
            }
        }

        private void LoadEnemySpritesFromLibrary()
        {
            SpriteLibrary lib = SpriteLibrary.Instance;
            if (lib == null) return;

            if (idleSprite == null)
                idleSprite = lib.GetEnemyIdleSprite();

            if (walkFrames == null || walkFrames.Length == 0)
                walkFrames = lib.GetEnemyWalkFrames();

            if (sr != null && idleSprite != null)
            {
                sr.sprite = idleSprite;
                sr.color = Color.white;
            }
        }
    }
}
