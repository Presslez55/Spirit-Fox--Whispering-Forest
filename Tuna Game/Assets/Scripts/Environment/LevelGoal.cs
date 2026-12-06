using UnityEngine;
using TunaGame.Player;
using TunaGame.Core;

namespace TunaGame.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class LevelGoal : MonoBehaviour
    {
        [SerializeField] private ParticleSystem portalParticles;
        [SerializeField] private float pulseSpeed = 2.8f;

        private bool reached = false;
        private Vector3 initialScale;
        private Transform swirlAura;
        private Material particleMat;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            initialScale = transform.localScale;
            CreatePortalVFX();
        }

        private void CreatePortalVFX()
        {
            // Glowing rotating halo behind portal arch
            GameObject auraObj = new GameObject("PortalEnergyAura");
            auraObj.transform.SetParent(transform);
            auraObj.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            auraObj.transform.localScale = new Vector3(2.8f, 3.2f, 1f);
            SpriteRenderer auraSr = auraObj.AddComponent<SpriteRenderer>();
            auraSr.sprite = SpriteLibrary.Instance.GetRadialGlowSprite();
            auraSr.color = new Color(0.14f, 0.92f, 1f, 0.42f);
            auraSr.sortingOrder = -2;
            swirlAura = auraObj.transform;

            if (portalParticles == null)
            {
                particleMat = new Material(Shader.Find("Sprites/Default"));
                GameObject psObj = new GameObject("PortalSwirlParticles");
                psObj.transform.SetParent(transform);
                psObj.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                portalParticles = psObj.AddComponent<ParticleSystem>();

                var main = portalParticles.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.8f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.18f, 0.96f, 1f, 0.9f),
                    new Color(1f, 0.88f, 0.4f, 0.9f)
                );

                var em = portalParticles.emission;
                em.rateOverTime = 10f;

                var shape = portalParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Donut;
                shape.radius = 0.75f;
                shape.donutRadius = 0.2f;

                var orbital = portalParticles.velocityOverLifetime;
                orbital.enabled = true;
                orbital.orbitalZ = 1.8f;

                var rend = psObj.GetComponent<ParticleSystemRenderer>();
                rend.material = particleMat;
                rend.sortingOrder = 4;

                Sprite sparkle = SpriteLibrary.Instance.GetSparkleSprite();
                if (sparkle != null)
                {
                    var tsa = portalParticles.textureSheetAnimation;
                    tsa.enabled = true;
                    tsa.mode = ParticleSystemAnimationMode.Sprites;
                    tsa.AddSprite(sparkle);
                }
            }
        }

        private void OnDestroy()
        {
            if (particleMat != null) Destroy(particleMat);
        }

        private void Update()
        {
            float scaleMod = 1f + Mathf.Sin(Time.time * pulseSpeed) * 0.055f;
            transform.localScale = initialScale * scaleMod;

            if (swirlAura != null)
            {
                swirlAura.Rotate(0f, 0f, 22f * Time.deltaTime);
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (reached) return;

            PlayerController2D player = collision.GetComponent<PlayerController2D>();
            if (player != null)
            {
                reached = true;
                if (portalParticles != null) portalParticles.Emit(30);

                GameLog.Info("[LevelGoal] Level goal portal reached!");
                GameManager.Instance?.CompleteCurrentLevel();
            }
        }
    }
}
