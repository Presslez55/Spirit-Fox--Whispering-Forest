using System.Collections.Generic;
using UnityEngine;

namespace TunaGame.Core
{
    /// <summary>
    /// Centralized build-safe sprite and procedural VFX texture library.
    /// Loads sprites strictly via Unity Resources (works in Editor and Standalone Builds)
    /// and caches procedural glow/particle/shadow/UI textures cleanly.
    /// </summary>
    public class SpriteLibrary : MonoBehaviour
    {
        private static SpriteLibrary instance;
        public static SpriteLibrary Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<SpriteLibrary>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("SpriteLibrary");
                        instance = go.AddComponent<SpriteLibrary>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();
        private readonly List<Object> proceduralAssets = new List<Object>();

        // Cached procedural sprites
        private Sprite radialGlowSprite;
        private Sprite softCircleSprite;
        private Sprite dropShadowSprite;
        private Sprite fogBandSprite;
        private Sprite sparkleSprite;
        private Sprite roundedPanelSprite;
        private Sprite roundedBorderSprite;
        private Sprite vignetteSprite;
        private Sprite gradientFadeSprite;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Loads a Sprite from Assets/Resources/&lt;resourcePath&gt; (without extension).
        /// </summary>
        public Sprite GetSprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            string cleanPath = NormalizeResourcePath(resourcePath);
            if (spriteCache.TryGetValue(cleanPath, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite loaded = Resources.Load<Sprite>(cleanPath);
            if (loaded != null)
            {
                spriteCache[cleanPath] = loaded;
                return loaded;
            }

            // Fallback: if texture imported as Default instead of Sprite, wrap it once
            Texture2D tex = Resources.Load<Texture2D>(cleanPath);
            if (tex != null)
            {
                Sprite wrapped = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                proceduralAssets.Add(wrapped);
                spriteCache[cleanPath] = wrapped;
                return wrapped;
            }

            GameLog.Warn($"[SpriteLibrary] Missing sprite at Resources/{cleanPath}");
            return null;
        }

        /// <summary>
        /// Loads a Texture2D from Assets/Resources/&lt;resourcePath&gt; (without extension).
        /// </summary>
        public Texture2D GetTexture(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            string cleanPath = NormalizeResourcePath(resourcePath);
            if (textureCache.TryGetValue(cleanPath, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            Texture2D loaded = Resources.Load<Texture2D>(cleanPath);
            if (loaded != null)
            {
                textureCache[cleanPath] = loaded;
                return loaded;
            }

            Sprite sp = GetSprite(cleanPath);
            if (sp != null && sp.texture != null)
            {
                textureCache[cleanPath] = sp.texture;
                return sp.texture;
            }

            return null;
        }

        public Sprite[] GetFoxIdleFrames()
        {
            var list = new List<Sprite>();
            Sprite s0 = GetSprite("Art/Sprites/fox_idle");
            Sprite s1 = GetSprite("Art/Sprites/fox_idle_alert");
            if (s0 != null) list.Add(s0);
            if (s1 != null) list.Add(s1);
            return list.ToArray();
        }

        public Sprite[] GetFoxWalkFrames()
        {
            var list = new List<Sprite>();
            for (int i = 0; i < 4; i++)
            {
                Sprite s = GetSprite($"Art/Sprites/fox_walk_{i}");
                if (s != null) list.Add(s);
            }
            return list.ToArray();
        }

        public Sprite GetFoxJumpSprite() => GetSprite("Art/Sprites/fox_jump");
        public Sprite GetFoxCrouchSprite() => GetSprite("Art/Sprites/fox_crouch");
        public Sprite GetFoxAlertSprite() => GetSprite("Art/Sprites/fox_idle_alert") ?? GetSprite("Art/Sprites/fox_idle");

        public Sprite[] GetEnemyWalkFrames()
        {
            var list = new List<Sprite>();
            for (int i = 0; i < 4; i++)
            {
                Sprite s = GetSprite($"Art/Sprites/enemy_walk_{i}");
                if (s != null) list.Add(s);
            }
            return list.ToArray();
        }

        public Sprite GetEnemyIdleSprite() => GetSprite("Art/Sprites/enemy_walk_0");
        public Sprite GetForestBackground() => GetSprite("Art/Backgrounds/forest_bg");
        public Sprite GetSolidPlatform() => GetSprite("Art/Sprites/platform_solid");
        public Sprite GetGroundFillSprite() => GetSprite("Art/Sprites/platform_ground_fill");
        public Sprite GetCollapsingPlatform() => GetSprite("Art/Sprites/platform_collapsing");
        public Sprite GetBushSprite() => GetSprite("Art/Sprites/prop_bush");
        public Sprite GetPortalSprite() => GetSprite("Art/Sprites/prop_portal");
        public Sprite GetCheckpointSprite() => GetSprite("Art/Sprites/prop_checkpoint");
        public Sprite GetMushroomSprite() => GetSprite("Art/Sprites/prop_mushroom");
        public Sprite GetLanternSprite() => GetSprite("Art/Sprites/prop_lantern");
        public Sprite GetRuinPillarSprite() => GetSprite("Art/Sprites/prop_ruin_pillar");

        // --- Procedural VFX & UI Sprites ---

        public Sprite GetRadialGlowSprite()
        {
            if (radialGlowSprite != null) return radialGlowSprite;
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * a; // smooth exponential falloff
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            radialGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            proceduralAssets.Add(tex);
            proceduralAssets.Add(radialGlowSprite);
            return radialGlowSprite;
        }

        public Sprite GetSoftCircleSprite()
        {
            if (softCircleSprite != null) return softCircleSprite;
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((d - 0.5f) / 0.5f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            softCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            proceduralAssets.Add(tex);
            proceduralAssets.Add(softCircleSprite);
            return softCircleSprite;
        }

        public Sprite GetDropShadowSprite()
        {
            if (dropShadowSprite != null) return dropShadowSprite;
            int w = 96, h = 32;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float hw = w * 0.5f, hh = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - hw + 0.5f) / hw;
                    float dy = (y - hh + 0.5f) / hh;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * 0.52f;
                    tex.SetPixel(x, y, new Color(0.02f, 0.05f, 0.07f, a));
                }
            }
            tex.Apply();
            dropShadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
            proceduralAssets.Add(tex);
            proceduralAssets.Add(dropShadowSprite);
            return dropShadowSprite;
        }

        public Sprite GetSparkleSprite()
        {
            if (sparkleSprite != null) return sparkleSprite;
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half + 0.5f) / half;
                    float dy = Mathf.Abs(y - half + 0.5f) / half;
                    float star = Mathf.Clamp01(1f - Mathf.Pow(dx, 0.45f) - Mathf.Pow(dy, 0.45f));
                    float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 1.4f);
                    float a = Mathf.Clamp01(Mathf.Max(star * 1.2f, core * core));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            sparkleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            proceduralAssets.Add(tex);
            proceduralAssets.Add(sparkleSprite);
            return sparkleSprite;
        }

        public Sprite GetFogBandSprite()
        {
            if (fogBandSprite != null) return fogBandSprite;
            int w = 256, h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                // Thick at bottom, wispy waves at top
                float vertFade = Mathf.Sin(ny * Mathf.PI);
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    // Seamless horizontal waves using integer multiples of 2*PI
                    float wave = 0.65f
                        + 0.2f * Mathf.Sin(nx * Mathf.PI * 2f)
                        + 0.15f * Mathf.Sin(nx * Mathf.PI * 4f + ny * 3f);
                    float a = Mathf.Clamp01(vertFade * wave * 0.7f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            fogBandSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
            proceduralAssets.Add(tex);
            proceduralAssets.Add(fogBandSprite);
            return fogBandSprite;
        }

        public Sprite GetGradientFadeSprite()
        {
            if (gradientFadeSprite != null) return gradientFadeSprite;
            int w = 8, h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                float a = Mathf.Pow(1f - ny, 1.5f); // opaque at bottom, transparent at top
                Color c = new Color(1f, 1f, 1f, a);
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            gradientFadeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
            proceduralAssets.Add(tex);
            proceduralAssets.Add(gradientFadeSprite);
            return gradientFadeSprite;
        }

        public Sprite GetRoundedPanelSprite()
        {
            if (roundedPanelSprite != null) return roundedPanelSprite;
            int size = 64;
            int radius = 12;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - (size - 1 - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - (size - 1 - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            roundedPanelSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius)
            );
            proceduralAssets.Add(tex);
            proceduralAssets.Add(roundedPanelSprite);
            return roundedPanelSprite;
        }

        /// <summary>
        /// Hollow 9-slice rounded rectangle border (2px stroke, fully transparent center)
        /// so borders stay crisp without tinting or muddying translucent dark panels.
        /// </summary>
        public Sprite GetRoundedBorderSprite()
        {
            if (roundedBorderSprite != null) return roundedBorderSprite;
            int size = 64;
            int radius = 12;
            float stroke = 2.2f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - (size - 1 - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - (size - 1 - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float outer = Mathf.Clamp01(radius - dist + 0.5f);
                    float inner = Mathf.Clamp01((radius - stroke) - dist + 0.5f);
                    float a = Mathf.Clamp01(outer - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            roundedBorderSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius)
            );
            proceduralAssets.Add(tex);
            proceduralAssets.Add(roundedBorderSprite);
            return roundedBorderSprite;
        }

        public Sprite GetVignetteSprite()
        {
            if (vignetteSprite != null) return vignetteSprite;
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 0.52f) / 0.72f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            vignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            proceduralAssets.Add(tex);
            proceduralAssets.Add(vignetteSprite);
            return vignetteSprite;
        }

        public Sprite CreateSolidBoxSprite(Color color)
        {
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16 * 16];
            for (int i = 0; i < cols.Length; i++) cols[i] = color;
            tex.SetPixels(cols);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            proceduralAssets.Add(tex);
            proceduralAssets.Add(sp);
            return sp;
        }

        private static string NormalizeResourcePath(string path)
        {
            string p = path.Replace("\\", "/");
            if (p.StartsWith("Assets/Resources/")) p = p.Substring("Assets/Resources/".Length);
            else if (p.StartsWith("Assets/")) p = p.Substring("Assets/".Length);
            int dot = p.LastIndexOf('.');
            if (dot > 0) p = p.Substring(0, dot);
            return p;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < proceduralAssets.Count; i++)
            {
                if (proceduralAssets[i] != null) Destroy(proceduralAssets[i]);
            }
            proceduralAssets.Clear();
            spriteCache.Clear();
            textureCache.Clear();
            if (instance == this) instance = null;
        }
    }
}
