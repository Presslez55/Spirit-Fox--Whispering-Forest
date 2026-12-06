using System;
using System.Collections;
using UnityEngine;
using TunaGame.InputSystem;
using TunaGame.Core;
using TunaGame.Audio;

namespace TunaGame.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Movement Attributes")]
        [SerializeField] private float moveSpeed = 6.6f;
        [SerializeField] private float crouchSpeedMultiplier = 0.48f;
        [SerializeField] private float acceleration = 48f;
        [SerializeField] private float deceleration = 58f;
        [SerializeField] private float airControlMultiplier = 0.85f;

        [Header("Jumping Attributes")]
        [SerializeField] private float jumpForce = 12.6f;
        [SerializeField] private float fallGravityMultiplier = 2.45f;
        [SerializeField] private float lowJumpMultiplier = 2.15f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Ground Check")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private float groundCheckRadius = 0.24f;
        [SerializeField] private LayerMask groundLayer;

        [Header("Collider Sizing for Crouch")]
        [SerializeField] private Vector2 normalColliderSize = new Vector2(0.8f, 1.0f);
        [SerializeField] private Vector2 crouchColliderSize = new Vector2(0.8f, 0.55f);
        [SerializeField] private Vector2 normalColliderOffset = new Vector2(0f, 0f);
        [SerializeField] private Vector2 crouchColliderOffset = new Vector2(0f, -0.22f);

        [Header("Stealth & Sound Generation")]
        [SerializeField] private float normalFootstepNoiseRadius = 2.3f;
        [SerializeField] private float crouchFootstepNoiseRadius = 0.25f;
        [SerializeField] private float micNoiseAmplifier = 5.5f;
        [SerializeField] private LineRenderer soundWaveRenderer;

        [Header("Respawn Polish")]
        [SerializeField] private float respawnInvulnerabilityDuration = 1.25f;

        // Components
        private Rigidbody2D rb;
        private BoxCollider2D boxCol;
        private CapsuleCollider2D capsuleCol;
        private Collider2D selfCollider;
        private readonly Collider2D[] groundHits = new Collider2D[8];
        private Material runtimeWaveMaterial;

        // Runtime States
        public bool IsGrounded { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsMoving => rb != null && Mathf.Abs(rb.velocity.x) > 0.12f;
        public float CurrentNoiseRadius { get; private set; }
        public bool IsInvulnerable { get; private set; }

        private bool isHiddenInBush;
        public bool IsHiddenInBush
        {
            get => isHiddenInBush;
            set
            {
                if (isHiddenInBush != value)
                {
                    isHiddenInBush = value;
                    GameEvents.RaisePlayerStealthStateChanged(IsHiddenFromSight);
                }
            }
        }

        public bool IsHiddenFromSight => isHiddenInBush || IsCrouching;
        public Vector2 Velocity => rb != null ? rb.velocity : Vector2.zero;
        public int FacingDirection { get; private set; } = 1;

        // Timers & smoothing
        private float coyoteCounter = 0f;
        private float jumpBufferCounter = 0f;
        private float visualWaveRadius = 0f;
        private float footstepTimer = 0f;
        private float invulnerabilityTimer = 0f;
        private Vector3 checkpointPosition;
        private bool wasHiddenLastFrame = false;

        // Events
        public event Action OnJumped;
        public event Action OnLanded;
        public event Action<bool> OnCrouchChanged;
        public event Action OnRespawned;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            boxCol = GetComponent<BoxCollider2D>();
            capsuleCol = GetComponent<CapsuleCollider2D>();
            selfCollider = GetComponent<Collider2D>();
            checkpointPosition = transform.position;

            if (groundCheck == null)
            {
                Transform gc = transform.Find("GroundCheck");
                if (gc != null) groundCheck = gc;
            }

            // Ensure groundLayer is valid even if instantiated purely from code
            if (groundLayer.value == 0)
            {
                groundLayer = ~LayerMask.GetMask("Ignore Raycast");
            }

            if (soundWaveRenderer == null)
            {
                soundWaveRenderer = GetComponentInChildren<LineRenderer>();
            }
            if (soundWaveRenderer != null)
            {
                soundWaveRenderer.loop = true;
                soundWaveRenderer.sortingOrder = 8;
                if (soundWaveRenderer.sharedMaterial == null)
                {
                    runtimeWaveMaterial = new Material(Shader.Find("Sprites/Default"));
                    soundWaveRenderer.material = runtimeWaveMaterial;
                }
            }

            EnsureSpiritVisualAccessories();
        }

        private void EnsureSpiritVisualAccessories()
        {
            // Soft drop shadow below fox
            if (transform.Find("DropShadow") == null)
            {
                GameObject shadow = new GameObject("DropShadow");
                shadow.transform.SetParent(transform);
                shadow.transform.localPosition = new Vector3(0f, -0.50f, 0f);
                shadow.transform.localScale = new Vector3(1.15f, 0.55f, 1f);
                SpriteRenderer sr = shadow.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteLibrary.Instance.GetDropShadowSprite();
                sr.sortingOrder = 3;
            }

            // Soft cyan spirit aura halo
            if (transform.Find("SpiritAura") == null)
            {
                GameObject aura = new GameObject("SpiritAura");
                aura.transform.SetParent(transform);
                aura.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                aura.transform.localScale = new Vector3(1.45f, 1.35f, 1f);
                SpriteRenderer sr = aura.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteLibrary.Instance.GetRadialGlowSprite();
                sr.color = new Color(0.15f, 0.95f, 0.82f, 0.22f);
                sr.sortingOrder = 4;
            }
        }

        private void OnDestroy()
        {
            if (runtimeWaveMaterial != null)
            {
                Destroy(runtimeWaveMaterial);
            }
        }

        private void Update()
        {
            CheckGround();

            if (invulnerabilityTimer > 0f)
            {
                invulnerabilityTimer -= Time.deltaTime;
                if (invulnerabilityTimer <= 0f) IsInvulnerable = false;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GamePlayState.Playing)
            {
                CurrentNoiseRadius = 0f;
                RenderSoundWave();
                return;
            }

            HandleInputBuffer();
            CalculateNoiseRadius();
            UpdateFootstepAudio();
            RenderSoundWave();

            bool hiddenNow = IsHiddenFromSight;
            if (hiddenNow != wasHiddenLastFrame)
            {
                wasHiddenLastFrame = hiddenNow;
                GameEvents.RaisePlayerStealthStateChanged(hiddenNow);
            }
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GamePlayState.Playing)
            {
                rb.velocity = new Vector2(0f, rb.velocity.y);
                return;
            }
            ApplyMovement();
            ApplyJumpPhysics();
        }

        private void CheckGround()
        {
            Vector2 checkPos = groundCheck != null ? (Vector2)groundCheck.position : (Vector2)transform.position + Vector2.down * 0.5f;
            bool wasGrounded = IsGrounded;

            int count = Physics2D.OverlapCircleNonAlloc(checkPos, groundCheckRadius, groundHits, groundLayer);
            bool foundGround = false;
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = groundHits[i];
                if (hit != null && hit != selfCollider && !hit.isTrigger)
                {
                    foundGround = true;
                    break;
                }
            }

            IsGrounded = foundGround;

            if (IsGrounded)
            {
                coyoteCounter = coyoteTime;
                if (!wasGrounded && rb.velocity.y <= 0.5f)
                {
                    OnLanded?.Invoke();
                }
            }
            else
            {
                coyoteCounter -= Time.deltaTime;
            }
        }

        private void HandleInputBuffer()
        {
            InputModeManager input = InputModeManager.Instance;
            if (input == null) return;

            if (input.ConsumeJumpRequest())
            {
                jumpBufferCounter = jumpBufferTime;
            }
            else
            {
                jumpBufferCounter -= Time.deltaTime;
            }

            bool targetCrouch = input.IsCrouchRequested;
            if (targetCrouch != IsCrouching)
            {
                SetCrouchState(targetCrouch);
            }
        }

        private void SetCrouchState(bool crouch)
        {
            IsCrouching = crouch;

            if (boxCol != null)
            {
                boxCol.size = crouch ? crouchColliderSize : normalColliderSize;
                boxCol.offset = crouch ? crouchColliderOffset : normalColliderOffset;
            }
            else if (capsuleCol != null)
            {
                capsuleCol.size = crouch ? crouchColliderSize : normalColliderSize;
                capsuleCol.offset = crouch ? crouchColliderOffset : normalColliderOffset;
            }

            OnCrouchChanged?.Invoke(crouch);
        }

        private void ApplyMovement()
        {
            float targetDir = InputModeManager.Instance != null ? InputModeManager.Instance.MoveDirection : 0f;

            if (targetDir > 0.1f) FacingDirection = 1;
            else if (targetDir < -0.1f) FacingDirection = -1;

            float speed = moveSpeed * (IsCrouching ? crouchSpeedMultiplier : 1.0f);
            float targetVelocityX = targetDir * speed;
            float baseRate = Mathf.Abs(targetVelocityX) > 0.01f ? acceleration : deceleration;
            float accelRate = IsGrounded ? baseRate : baseRate * airControlMultiplier;

            float newVelX = Mathf.MoveTowards(rb.velocity.x, targetVelocityX, accelRate * Time.fixedDeltaTime);
            rb.velocity = new Vector2(newVelX, rb.velocity.y);

            if (jumpBufferCounter > 0f && coyoteCounter > 0f)
            {
                ExecuteJump();
            }
        }

        private void ExecuteJump()
        {
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            rb.velocity = new Vector2(rb.velocity.x, jumpForce);
            OnJumped?.Invoke();
        }

        private void ApplyJumpPhysics()
        {
            if (rb.velocity.y < 0f)
            {
                rb.velocity += Vector2.up * (Physics2D.gravity.y * (fallGravityMultiplier - 1f) * Time.fixedDeltaTime);
            }
            else if (rb.velocity.y > 0f && !(InputModeManager.Instance != null && InputModeManager.Instance.JumpHeld))
            {
                rb.velocity += Vector2.up * (Physics2D.gravity.y * (lowJumpMultiplier - 1f) * Time.fixedDeltaTime);
            }
        }

        private void CalculateNoiseRadius()
        {
            if (isHiddenInBush)
            {
                CurrentNoiseRadius = 0f;
                return;
            }

            float footstepNoise = 0f;
            if (IsGrounded && IsMoving)
            {
                footstepNoise = IsCrouching ? crouchFootstepNoiseRadius : normalFootstepNoiseRadius;
            }

            float micNoise = 0f;
            if (InputModeManager.Instance != null)
            {
                float rawNoise = InputModeManager.Instance.NoiseLevel;
                if (rawNoise > 0.55f)
                {
                    micNoise = (rawNoise - 0.4f) * micNoiseAmplifier;
                }
            }

            CurrentNoiseRadius = Mathf.Max(footstepNoise, micNoise);
        }

        private void UpdateFootstepAudio()
        {
            if (IsGrounded && IsMoving)
            {
                float stepInterval = IsCrouching ? 0.48f : 0.28f;
                footstepTimer -= Time.deltaTime;
                if (footstepTimer <= 0f)
                {
                    footstepTimer = stepInterval;
                    ProceduralAudio.Instance?.PlayFootstep(IsCrouching);
                }
            }
            else
            {
                footstepTimer = 0.08f;
            }
        }

        private void RenderSoundWave()
        {
            if (soundWaveRenderer == null) return;

            float targetRadius = CurrentNoiseRadius > 0.3f ? CurrentNoiseRadius : 0f;
            visualWaveRadius = Mathf.Lerp(visualWaveRadius, targetRadius, Time.deltaTime * 10f);

            if (visualWaveRadius > 0.25f)
            {
                soundWaveRenderer.enabled = true;
                int points = 36;
                soundWaveRenderer.positionCount = points;
                float angleStep = 360f / points;
                float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.04f;
                float r = visualWaveRadius * pulse;

                // Color encodes noise threat: soft teal (low) -> amber (medium) -> danger red (high)
                Color waveCol;
                if (CurrentNoiseRadius >= 4.2f)
                    waveCol = new Color(1f, 0.25f, 0.25f, 0.65f);
                else if (CurrentNoiseRadius >= 2.0f)
                    waveCol = new Color(1f, 0.78f, 0.22f, 0.45f);
                else
                    waveCol = new Color(0.18f, 0.92f, 0.85f, 0.35f);

                soundWaveRenderer.startColor = waveCol;
                soundWaveRenderer.endColor = new Color(waveCol.r, waveCol.g, waveCol.b, waveCol.a * 0.5f);
                soundWaveRenderer.startWidth = CurrentNoiseRadius >= 4.2f ? 0.09f : 0.055f;
                soundWaveRenderer.endWidth = soundWaveRenderer.startWidth;

                for (int i = 0; i < points; i++)
                {
                    float angle = i * angleStep * Mathf.Deg2Rad;
                    Vector3 pos = new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f);
                    soundWaveRenderer.SetPosition(i, transform.position + pos);
                }
            }
            else
            {
                soundWaveRenderer.enabled = false;
            }
        }

        public void SetCheckpoint(Vector3 pos)
        {
            checkpointPosition = pos;
        }

        public void RespawnAtCheckpoint()
        {
            rb.velocity = Vector2.zero;
            transform.position = checkpointPosition;
            IsInvulnerable = true;
            invulnerabilityTimer = respawnInvulnerabilityDuration;
            OnRespawned?.Invoke();
            GameLog.Info("[PlayerController2D] Player respawned at checkpoint.");
        }

        private void OnDrawGizmosSelected()
        {
            Vector2 checkPos = groundCheck != null ? (Vector2)groundCheck.position : (Vector2)transform.position + Vector2.down * 0.5f;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(checkPos, groundCheckRadius);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, CurrentNoiseRadius);
        }
    }
}
