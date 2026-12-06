using UnityEngine;
using TunaGame.Core;
using TunaGame.Enemies;

namespace TunaGame.Player
{
    public class PlayerAnimation : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController2D controller;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform visualTransform;

        [Header("Animation Frames")]
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private Sprite jumpSprite;
        [SerializeField] private Sprite crouchSprite;
        [SerializeField] private Sprite alertIdleSprite;

        [Header("Frame Rates")]
        [SerializeField] private float walkFps = 9.5f;
        [SerializeField] private float crouchWalkFps = 5.5f;
        [SerializeField] private float idleFps = 2.2f;

        [Header("Procedural Tuning")]
        [SerializeField] private float walkBobSpeed = 12f;
        [SerializeField] private float walkBobAmount = 0.045f;
        [SerializeField] private float jumpSquash = 0.82f;
        [SerializeField] private float jumpStretch = 1.18f;
        [SerializeField] private float crouchScaleY = 0.86f;
        [SerializeField] private float returnToNormalSpeed = 11f;

        private Vector3 defaultScale;
        private Vector3 defaultLocalPos;
        private float currentSquashStretchY = 1f;
        private float bobTimer = 0f;
        private float animTimer = 0f;
        private float respawnFlashTimer = 0f;

        private ParticleSystem dustParticles;
        private ParticleSystem spiritBurstParticles;
        private Material particleMat;

        private void Awake()
        {
            if (controller == null) controller = GetComponentInParent<PlayerController2D>();
            if (spriteRenderer == null)
            {
                Transform vis = transform.Find("Visual");
                spriteRenderer = vis != null ? vis.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
            }
            if (visualTransform == null) visualTransform = spriteRenderer != null ? spriteRenderer.transform : transform;

            defaultScale = visualTransform.localScale;
            defaultLocalPos = visualTransform.localPosition;

            LoadAnimationFramesFromLibrary();
            CreateParticles();
        }

        private void LoadAnimationFramesFromLibrary()
        {
            SpriteLibrary lib = SpriteLibrary.Instance;
            if (lib == null) return;

            if (walkFrames == null || walkFrames.Length == 0)
                walkFrames = lib.GetFoxWalkFrames();

            if (idleFrames == null || idleFrames.Length == 0)
                idleFrames = lib.GetFoxIdleFrames();

            if (jumpSprite == null)
                jumpSprite = lib.GetFoxJumpSprite();

            if (crouchSprite == null)
                crouchSprite = lib.GetFoxCrouchSprite();

            if (alertIdleSprite == null)
                alertIdleSprite = lib.GetFoxAlertSprite();
        }

        private void CreateParticles()
        {
            particleMat = new Material(Shader.Find("Sprites/Default"));
            Sprite softCircle = SpriteLibrary.Instance.GetSoftCircleSprite();
            Sprite sparkle = SpriteLibrary.Instance.GetSparkleSprite();

            // 1. Dust puffs on jump & landing
            GameObject dustObj = new GameObject("FootstepDustVFX");
            dustObj.transform.SetParent(transform);
            dustObj.transform.localPosition = new Vector3(0f, -0.48f, 0f);
            dustParticles = dustObj.AddComponent<ParticleSystem>();
            var main = dustParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.startColor = new Color(0.68f, 0.92f, 0.86f, 0.65f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = dustParticles.emission;
            emission.enabled = false;
            var shape = dustParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.25f;
            var sizeOverLife = dustParticles.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = dustObj.GetComponent<ParticleSystemRenderer>();
            renderer.material = particleMat;
            renderer.sortingOrder = 6;
            if (softCircle != null)
            {
                var tsa = dustParticles.textureSheetAnimation;
                tsa.enabled = true;
                tsa.mode = ParticleSystemAnimationMode.Sprites;
                tsa.AddSprite(softCircle);
            }

            // 2. Spirit burst on respawn
            GameObject burstObj = new GameObject("SpiritRespawnVFX");
            burstObj.transform.SetParent(transform);
            burstObj.transform.localPosition = Vector3.zero;
            spiritBurstParticles = burstObj.AddComponent<ParticleSystem>();
            var bMain = spiritBurstParticles.main;
            bMain.playOnAwake = false;
            bMain.loop = false;
            bMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            bMain.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            bMain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            bMain.startColor = new Color(0.2f, 1f, 0.85f, 0.9f);
            bMain.simulationSpace = ParticleSystemSimulationSpace.World;
            var bEm = spiritBurstParticles.emission;
            bEm.enabled = false;
            var bShape = spiritBurstParticles.shape;
            bShape.shapeType = ParticleSystemShapeType.Circle;
            bShape.radius = 0.3f;
            var bCol = spiritBurstParticles.colorOverLifetime;
            bCol.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.3f, 1f, 0.9f), 0f), new GradientColorKey(new Color(1f, 0.9f, 0.5f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            bCol.color = g;
            var bRend = burstObj.GetComponent<ParticleSystemRenderer>();
            bRend.material = particleMat;
            bRend.sortingOrder = 9;
            if (sparkle != null)
            {
                var tsa = spiritBurstParticles.textureSheetAnimation;
                tsa.enabled = true;
                tsa.mode = ParticleSystemAnimationMode.Sprites;
                tsa.AddSprite(sparkle);
            }
        }

        private void OnEnable()
        {
            if (controller != null)
            {
                controller.OnJumped += HandleJump;
                controller.OnLanded += HandleLand;
                controller.OnRespawned += HandleRespawn;
            }
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.OnJumped -= HandleJump;
                controller.OnLanded -= HandleLand;
                controller.OnRespawned -= HandleRespawn;
            }
        }

        private void OnDestroy()
        {
            if (particleMat != null) Destroy(particleMat);
        }

        private void HandleJump()
        {
            currentSquashStretchY = jumpStretch;
            if (dustParticles != null) dustParticles.Emit(7);
        }

        private void HandleLand()
        {
            currentSquashStretchY = jumpSquash;
            if (dustParticles != null) dustParticles.Emit(10);
        }

        private void HandleRespawn()
        {
            respawnFlashTimer = 0.35f;
            currentSquashStretchY = 1.25f;
            if (spiritBurstParticles != null) spiritBurstParticles.Emit(22);
        }

        private void Update()
        {
            if (controller == null || visualTransform == null) return;

            UpdateSpriteFrame();
            UpdateProceduralMotion();
            UpdateStealthAndStatusTint();
        }

        private void UpdateSpriteFrame()
        {
            if (spriteRenderer == null) return;

            if (controller.FacingDirection != 0)
            {
                spriteRenderer.flipX = controller.FacingDirection < 0;
            }

            // 1. Crouch (with subtle crouch-walk frame alternation when moving)
            if (controller.IsCrouching)
            {
                if (controller.IsMoving && walkFrames != null && walkFrames.Length > 0 && crouchSprite != null)
                {
                    animTimer += Time.deltaTime * crouchWalkFps;
                    int idx = Mathf.FloorToInt(animTimer) % 2;
                    spriteRenderer.sprite = (idx == 0) ? crouchSprite : walkFrames[idx % walkFrames.Length];
                }
                else if (crouchSprite != null)
                {
                    spriteRenderer.sprite = crouchSprite;
                }
                return;
            }

            // 2. Airborne (Jump / Fall)
            if (!controller.IsGrounded)
            {
                if (jumpSprite != null) spriteRenderer.sprite = jumpSprite;
                return;
            }

            // 3. Walk / Run
            if (controller.IsMoving && walkFrames != null && walkFrames.Length > 0)
            {
                animTimer += Time.deltaTime * walkFps;
                int frame = Mathf.FloorToInt(animTimer) % walkFrames.Length;
                spriteRenderer.sprite = walkFrames[frame];
                return;
            }

            // 4. Idle — automatically use alert fox pose when any enemy is suspicious or chasing
            bool dangerNearby = GameManager.Instance != null &&
                (GameManager.Instance.HighestEnemyAlert == EnemyState.Suspicious ||
                 GameManager.Instance.HighestEnemyAlert == EnemyState.AlertChase);

            if (dangerNearby && alertIdleSprite != null)
            {
                spriteRenderer.sprite = alertIdleSprite;
            }
            else if (idleFrames != null && idleFrames.Length > 0)
            {
                animTimer += Time.deltaTime * idleFps;
                int frame = Mathf.FloorToInt(animTimer) % idleFrames.Length;
                spriteRenderer.sprite = idleFrames[frame];
            }
        }

        private void UpdateProceduralMotion()
        {
            currentSquashStretchY = Mathf.Lerp(currentSquashStretchY, 1f, Time.deltaTime * returnToNormalSpeed);

            float bobOffset = 0f;
            if (controller.IsGrounded && controller.IsMoving)
            {
                float speedMult = controller.IsCrouching ? 0.6f : 1f;
                bobTimer += Time.deltaTime * walkBobSpeed * speedMult;
                bobOffset = Mathf.Sin(bobTimer) * walkBobAmount * speedMult;
            }
            else
            {
                // Gentle breathing motion while idle
                bobTimer += Time.deltaTime * 2.5f;
                bobOffset = Mathf.Sin(bobTimer) * 0.012f;
            }

            float crouchFactor = controller.IsCrouching ? crouchScaleY : 1f;
            float crouchPosDrop = controller.IsCrouching ? -0.09f : 0f;

            float targetScaleY = defaultScale.y * currentSquashStretchY * crouchFactor;
            float targetScaleX = defaultScale.x * (2f - currentSquashStretchY) * (controller.IsCrouching ? 1.06f : 1f);

            visualTransform.localScale = new Vector3(targetScaleX, targetScaleY, defaultScale.z);
            visualTransform.localPosition = new Vector3(defaultLocalPos.x, defaultLocalPos.y + bobOffset + crouchPosDrop, defaultLocalPos.z);

            // Subtle velocity-based tilt when jumping/falling
            float targetTilt = 0f;
            if (!controller.IsGrounded)
            {
                targetTilt = Mathf.Clamp(controller.Velocity.y * 1.4f, -12f, 12f) * controller.FacingDirection;
            }
            Quaternion targetRot = Quaternion.Euler(0f, 0f, targetTilt);
            visualTransform.localRotation = Quaternion.Lerp(visualTransform.localRotation, targetRot, Time.deltaTime * 10f);
        }

        private void UpdateStealthAndStatusTint()
        {
            if (spriteRenderer == null) return;

            Color targetColor = Color.white;
            if (controller.IsHiddenInBush)
            {
                targetColor = new Color(0.72f, 1f, 0.94f, 0.56f);
            }
            else if (controller.IsCrouching)
            {
                targetColor = new Color(0.88f, 0.98f, 1f, 0.88f);
            }

            if (respawnFlashTimer > 0f)
            {
                respawnFlashTimer -= Time.deltaTime;
                targetColor = Color.Lerp(targetColor, new Color(0.4f, 1f, 0.95f, 1f), respawnFlashTimer / 0.35f);
            }

            if (controller.IsInvulnerable)
            {
                float blink = 0.55f + 0.45f * Mathf.Sin(Time.time * 28f);
                targetColor.a *= blink;
            }

            spriteRenderer.color = Color.Lerp(spriteRenderer.color, targetColor, Time.deltaTime * 12f);
        }
    }
}
