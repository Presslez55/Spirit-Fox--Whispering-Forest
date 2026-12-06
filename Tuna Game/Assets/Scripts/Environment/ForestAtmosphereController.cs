using UnityEngine;
using TunaGame.Core;
using TunaGame.Levels;

namespace TunaGame.Environment
{
    /// <summary>
    /// Orchestrates multi-layer Elven Forest parallax (Far, Mid Trees, Near Foliage, Drifting Mist),
    /// ambient fireflies/spores particle effects, and subtle per-zone biome lighting tints.
    /// </summary>
    public class ForestAtmosphereController : MonoBehaviour
    {
        private ParallaxBackground farLayer;
        private ParallaxBackground midLayer;
        private ParallaxBackground nearLayer;
        private ParallaxBackground mistLayer;
        private ParticleSystem firefliesPs;
        private Material particleMat;

        private Color currentFarTint = Color.white;
        private Color targetFarTint = Color.white;

        private void Awake()
        {
            SetupParallaxLayers();
            SetupFireflies();
        }

        private void OnEnable()
        {
            GameEvents.LevelLoaded += HandleLevelLoaded;
        }

        private void OnDisable()
        {
            GameEvents.LevelLoaded -= HandleLevelLoaded;
        }

        private void OnDestroy()
        {
            if (particleMat != null) Destroy(particleMat);
        }

        private void SetupParallaxLayers()
        {
            SpriteLibrary lib = SpriteLibrary.Instance;

            // 1. Far Background (reuse existing Parallax_Forest_Background if present in scene)
            GameObject existingBg = GameObject.Find("Parallax_Forest_Background");
            if (existingBg != null)
            {
                farLayer = existingBg.GetComponent<ParallaxBackground>();
                if (farLayer == null) farLayer = existingBg.AddComponent<ParallaxBackground>();
                SpriteRenderer sr = existingBg.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    if (sr.sprite == null) sr.sprite = lib.GetForestBackground();
                    sr.sortingOrder = -20;
                }
                existingBg.transform.position = new Vector3(12f, 2.2f, 12f);
                existingBg.transform.localScale = new Vector3(2.8f, 2.5f, 1f);
                farLayer.Configure(0.82f, 0.25f, 0f, true);
            }
            else
            {
                farLayer = CreateLayer("Parallax_Far_Forest", lib.GetForestBackground(), new Vector3(12f, 2.2f, 12f), new Vector3(2.8f, 2.5f, 1f), -20, Color.white, 0.82f, 0.25f, 0f);
            }

            // 2. Drifting Mystical Forest Mist Band (cleanly preserves painterly Elven castle & trees)
            Sprite fogSprite = lib.GetFogBandSprite();
            if (fogSprite != null)
            {
                mistLayer = CreateLayer("Parallax_Mist_Band", fogSprite, new Vector3(12f, -2.2f, 6f), new Vector3(6.5f, 2.4f, 1f), -10, new Color(0.14f, 0.68f, 0.65f, 0.24f), 0.45f, 0.15f, -0.32f);
            }

            // 3. Soft low foreground mist/foliage tint near chasm floor
            Sprite nearSprite = lib.GetSprite("Art/Backgrounds/bg_near_foliage");
            if (nearSprite != null)
            {
                nearLayer = CreateLayer("Parallax_Near_Foliage", nearSprite, new Vector3(12f, -4.2f, 4f), new Vector3(2.4f, 1.5f, 1f), -8, new Color(0.65f, 0.92f, 0.88f, 0.52f), 0.30f, 0.2f, 0f);
            }
        }

        private ParallaxBackground CreateLayer(string name, Sprite sprite, Vector3 pos, Vector3 scale, int sortingOrder, Color tint, float hFactor, float vFactor, float drift)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform);
            go.transform.position = pos;
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingOrder = sortingOrder;

            ParallaxBackground pb = go.AddComponent<ParallaxBackground>();
            pb.Configure(hFactor, vFactor, drift, true);
            return pb;
        }

        private void SetupFireflies()
        {
            particleMat = new Material(Shader.Find("Sprites/Default"));
            Sprite glow = SpriteLibrary.Instance.GetRadialGlowSprite();

            GameObject psObj = new GameObject("Ambient_Fireflies");
            psObj.transform.SetParent(transform);
            firefliesPs = psObj.AddComponent<ParticleSystem>();

            var main = firefliesPs.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 45;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.22f, 1f, 0.85f, 0.75f),
                new Color(1f, 0.9f, 0.45f, 0.75f)
            );
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = firefliesPs.emission;
            emission.rateOverTime = 6f;

            var shape = firefliesPs.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 11f, 1f);

            var noise = firefliesPs.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.4f;

            var colOverLife = firefliesPs.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0.7f, 0.75f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = g;

            var renderer = psObj.GetComponent<ParticleSystemRenderer>();
            renderer.material = particleMat;
            renderer.sortingOrder = 7;

            if (glow != null)
            {
                var tsa = firefliesPs.textureSheetAnimation;
                tsa.enabled = true;
                tsa.mode = ParticleSystemAnimationMode.Sprites;
                tsa.AddSprite(glow);
            }
        }

        private void HandleLevelLoaded(int levelIndex, LevelDefinition def)
        {
            // Biome progression across the 15 levels:
            // 1-5: Lush Emerald Grove | 6-10: Moonlit Ancient Ruins | 11-15: Golden Heart of the Eldertree
            if (levelIndex <= 5)
            {
                targetFarTint = new Color(0.95f, 1.0f, 0.98f, 1f);
            }
            else if (levelIndex <= 10)
            {
                targetFarTint = new Color(0.76f, 0.88f, 1.0f, 1f);
            }
            else
            {
                targetFarTint = new Color(1.0f, 0.92f, 0.80f, 1f);
            }
        }

        private void LateUpdate()
        {
            if (Camera.main != null && firefliesPs != null)
            {
                Vector3 camPos = Camera.main.transform.position;
                firefliesPs.transform.position = new Vector3(camPos.x, camPos.y, 0f);
            }

            if (farLayer != null && currentFarTint != targetFarTint)
            {
                currentFarTint = Color.Lerp(currentFarTint, targetFarTint, Time.deltaTime * 2f);
                farLayer.SetTint(currentFarTint);
            }
        }
    }
}
