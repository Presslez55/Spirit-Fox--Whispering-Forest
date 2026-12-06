using System.Collections;
using UnityEngine;
using TunaGame.Player;
using TunaGame.Core;
using TunaGame.Audio;

namespace TunaGame.Environment
{
    public class CollapsingPlatform : MonoBehaviour
    {
        [Header("Timing")]
        [SerializeField] private float shakeDuration = 1.35f;
        [SerializeField] private float shakeMagnitude = 0.065f;
        [SerializeField] private float fallDuration = 0.85f;
        [SerializeField] private float respawnDelay = 2.4f;

        private Vector3 initialPosition;
        private Collider2D col;
        private SpriteRenderer sr;
        private SpriteRenderer warningGlowSr;
        private ParticleSystem debrisParticles;
        private Material particleMat;
        private bool isTriggered = false;

        private void Awake()
        {
            initialPosition = transform.position;
            col = GetComponent<Collider2D>();
            sr = GetComponent<SpriteRenderer>();

            CreateWarningVisuals();
        }

        private void CreateWarningVisuals()
        {
            // Pulsing amber hazard glow underneath/around platform
            GameObject glowObj = new GameObject("HazardGlow");
            glowObj.transform.SetParent(transform);
            glowObj.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            glowObj.transform.localScale = new Vector3(2.4f, 0.85f, 1f);
            warningGlowSr = glowObj.AddComponent<SpriteRenderer>();
            warningGlowSr.sprite = SpriteLibrary.Instance.GetRadialGlowSprite();
            warningGlowSr.color = new Color(1f, 0.62f, 0.16f, 0.14f);
            warningGlowSr.sortingOrder = -2;

            // Debris dust/splinter particle system
            particleMat = new Material(Shader.Find("Sprites/Default"));
            GameObject psObj = new GameObject("CollapseDebris");
            psObj.transform.SetParent(transform);
            psObj.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            debrisParticles = psObj.AddComponent<ParticleSystem>();
            var main = debrisParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.gravityModifier = 1.6f;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.68f, 0.48f, 0.28f, 0.9f),
                new Color(0.36f, 0.62f, 0.25f, 0.9f)
            );
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = debrisParticles.emission;
            em.enabled = false;
            var shape = debrisParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.2f, 0.2f, 0.1f);
            var rend = psObj.GetComponent<ParticleSystemRenderer>();
            rend.material = particleMat;
            rend.sortingOrder = 4;
        }

        private void OnDestroy()
        {
            if (particleMat != null) Destroy(particleMat);
        }

        private void Update()
        {
            // Subtle idle amber pulse so player can identify fragile bridges at a glance
            if (!isTriggered && warningGlowSr != null && warningGlowSr.enabled)
            {
                float pulse = 0.12f + 0.08f * Mathf.Sin(Time.time * 3.5f);
                warningGlowSr.color = new Color(1f, 0.64f, 0.18f, pulse);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isTriggered) return;

            PlayerController2D player = collision.gameObject.GetComponent<PlayerController2D>();
            if (player != null && collision.contacts.Length > 0 && collision.contacts[0].normal.y < -0.5f)
            {
                StartCoroutine(CollapseSequence());
            }
        }

        private IEnumerator CollapseSequence()
        {
            isTriggered = true;
            ProceduralAudio.Instance?.PlayPlatformCrack();

            // 1. Escalating shake + warning amber/red pulse + falling splinters
            float elapsed = 0f;
            float nextDust = 0f;
            while (elapsed < shakeDuration)
            {
                float progress = elapsed / shakeDuration;
                float currentMag = Mathf.Lerp(shakeMagnitude * 0.45f, shakeMagnitude * 1.45f, progress);
                float xOffset = Random.Range(-currentMag, currentMag);
                float yOffset = Random.Range(-currentMag * 0.6f, currentMag * 0.6f);
                transform.position = initialPosition + new Vector3(xOffset, yOffset, 0f);

                if (sr != null)
                {
                    float flash = 0.5f + 0.5f * Mathf.Sin(elapsed * (12f + progress * 24f));
                    sr.color = Color.Lerp(Color.white, new Color(1f, 0.68f, 0.45f, 1f), flash * progress);
                }

                if (warningGlowSr != null)
                {
                    warningGlowSr.color = new Color(1f, 0.35f, 0.12f, 0.25f + 0.35f * progress);
                }

                if (elapsed >= nextDust && debrisParticles != null)
                {
                    debrisParticles.Emit(3);
                    nextDust = elapsed + 0.16f;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // 2. Collapse drop + burst + subtle camera shake
            if (col != null) col.enabled = false;
            if (warningGlowSr != null) warningGlowSr.enabled = false;
            if (debrisParticles != null) debrisParticles.Emit(16);
            ProceduralAudio.Instance?.PlayPlatformCollapse();
            CameraController2D.Instance?.TriggerShake(0.14f, 0.10f);

            elapsed = 0f;
            Vector3 dropStart = transform.position;
            while (elapsed < fallDuration)
            {
                float t = elapsed / fallDuration;
                transform.position = dropStart + Vector3.down * (t * t * 7.5f);
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = Mathf.Lerp(1f, 0f, t);
                    sr.color = c;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (sr != null) sr.enabled = false;

            // 3. Wait for Respawn
            yield return new WaitForSeconds(respawnDelay);

            // 4. Smooth fade-in restore
            transform.position = initialPosition;
            if (sr != null)
            {
                sr.enabled = true;
                float fadeIn = 0f;
                while (fadeIn < 0.35f)
                {
                    fadeIn += Time.deltaTime;
                    sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(fadeIn / 0.35f));
                    yield return null;
                }
                sr.color = Color.white;
            }
            if (warningGlowSr != null) warningGlowSr.enabled = true;
            if (col != null) col.enabled = true;

            isTriggered = false;
        }
    }
}
