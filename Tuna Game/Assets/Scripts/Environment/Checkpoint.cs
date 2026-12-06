using UnityEngine;
using TunaGame.Player;
using TunaGame.Core;
using TunaGame.Audio;

namespace TunaGame.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer runeGlowRenderer;
        [SerializeField] private Color inactiveColor = new Color(0.68f, 0.78f, 0.86f, 0.9f);
        [SerializeField] private Color activeColor = Color.white;

        private bool isActivated = false;
        private SpriteRenderer auraRenderer;
        private ParticleSystem activateParticles;
        private Material particleMat;
        private float flareTimer = 0f;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (runeGlowRenderer == null) runeGlowRenderer = GetComponentInChildren<SpriteRenderer>();
            if (runeGlowRenderer != null) runeGlowRenderer.color = inactiveColor;

            CreateCheckpointVFX();
        }

        private void CreateCheckpointVFX()
        {
            GameObject auraObj = new GameObject("CheckpointAura");
            auraObj.transform.SetParent(transform);
            auraObj.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            auraObj.transform.localScale = new Vector3(1.6f, 2.2f, 1f);
            auraRenderer = auraObj.AddComponent<SpriteRenderer>();
            auraRenderer.sprite = SpriteLibrary.Instance.GetRadialGlowSprite();
            auraRenderer.color = new Color(0.25f, 0.75f, 0.9f, 0.08f);
            auraRenderer.sortingOrder = -2;

            particleMat = new Material(Shader.Find("Sprites/Default"));
            GameObject psObj = new GameObject("CheckpointBurst");
            psObj.transform.SetParent(transform);
            psObj.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            activateParticles = psObj.AddComponent<ParticleSystem>();
            var main = activateParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.88f, 0.35f, 0.95f),
                new Color(0.2f, 1f, 0.88f, 0.95f)
            );
            var em = activateParticles.emission;
            em.enabled = false;
            var shape = activateParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;
            var rend = psObj.GetComponent<ParticleSystemRenderer>();
            rend.material = particleMat;
            rend.sortingOrder = 6;
            Sprite sparkle = SpriteLibrary.Instance.GetSparkleSprite();
            if (sparkle != null)
            {
                var tsa = activateParticles.textureSheetAnimation;
                tsa.enabled = true;
                tsa.mode = ParticleSystemAnimationMode.Sprites;
                tsa.AddSprite(sparkle);
            }
        }

        private void OnDestroy()
        {
            if (particleMat != null) Destroy(particleMat);
        }

        private void Update()
        {
            if (auraRenderer == null) return;

            if (isActivated)
            {
                if (flareTimer > 0f) flareTimer -= Time.deltaTime;
                float pulse = 0.35f + 0.14f * Mathf.Sin(Time.time * 4f) + flareTimer * 0.45f;
                auraRenderer.color = new Color(0.25f, 1f, 0.82f, Mathf.Clamp01(pulse));
                float scale = 2.0f + 0.2f * Mathf.Sin(Time.time * 3f) + flareTimer * 0.8f;
                auraRenderer.transform.localScale = new Vector3(scale, scale * 1.25f, 1f);
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (isActivated) return;

            PlayerController2D player = collision.GetComponent<PlayerController2D>();
            if (player != null)
            {
                isActivated = true;
                flareTimer = 0.8f;
                player.SetCheckpoint(transform.position);
                if (runeGlowRenderer != null) runeGlowRenderer.color = activeColor;
                if (activateParticles != null) activateParticles.Emit(20);

                ProceduralAudio.Instance?.PlayCheckpoint();
                GameEvents.RaiseCheckpointActivated(transform.position);
                GameEvents.RaiseStatusToast(LocalizationManager.Get("toast_checkpoint"), ToastSeverity.Success, 1.8f);
                GameLog.Info($"[Checkpoint] Checkpoint activated at {transform.position}");
            }
        }
    }
}
