using System;
using System.Collections.Generic;
using UnityEngine;
using TunaGame.Player;
using TunaGame.Enemies;
using TunaGame.Environment;
using TunaGame.Core;

namespace TunaGame.Levels
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("Prefabs / Templates (Optional Overrides)")]
        [SerializeField] private GameObject solidPlatformPrefab;
        [SerializeField] private GameObject collapsingPlatformPrefab;
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private GameObject bushPrefab;
        [SerializeField] private GameObject goalPrefab;
        [SerializeField] private GameObject checkpointPrefab;
        [SerializeField] private GameObject pitTrapPrefab;

        [Header("Optional ScriptableObject Level Overrides")]
        [SerializeField] private List<LevelDefinitionAsset> customLevelAssets = new List<LevelDefinitionAsset>();

        [Header("State")]
        [SerializeField] private int currentLevelIndex = 1;
        public const int MaxLevels = 15;

        private Transform currentLevelContainer;
        private List<LevelDefinition> allLevels = new List<LevelDefinition>();

        // Cached Sprite References from SpriteLibrary (build-safe!)
        private Sprite solidPlatformSprite;
        private Sprite groundFillSprite;
        private Sprite collapsingPlatformSprite;
        private Sprite bushSprite;
        private Sprite enemySprite;
        private Sprite goalSprite;
        private Sprite checkpointSprite;
        private Sprite mushroomSprite;
        private Sprite lanternSprite;
        private Sprite pillarSprite;

        public int CurrentLevelIndex => currentLevelIndex;
        public LevelDefinition CurrentLevelData => (currentLevelIndex >= 1 && currentLevelIndex <= allLevels.Count) ? allLevels[currentLevelIndex - 1] : null;
        public IReadOnlyList<LevelDefinition> AllLevels => allLevels;

        public event Action<int, LevelDefinition> OnLevelLoaded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            LoadSpritesFromLibrary();
            LoadLevelDefinitions();
        }

        private void LoadSpritesFromLibrary()
        {
            SpriteLibrary lib = SpriteLibrary.Instance;
            solidPlatformSprite = lib.GetSolidPlatform();
            groundFillSprite = lib.GetGroundFillSprite();
            collapsingPlatformSprite = lib.GetCollapsingPlatform();
            bushSprite = lib.GetBushSprite();
            enemySprite = lib.GetEnemyIdleSprite();
            goalSprite = lib.GetPortalSprite();
            checkpointSprite = lib.GetCheckpointSprite();
            mushroomSprite = lib.GetMushroomSprite();
            lanternSprite = lib.GetLanternSprite();
            pillarSprite = lib.GetRuinPillarSprite();
        }

        private void LoadLevelDefinitions()
        {
            allLevels = LevelCatalog.BuildAll15Levels();

            // Apply any inspector-assigned ScriptableObject level overrides
            if (customLevelAssets != null)
            {
                for (int i = 0; i < customLevelAssets.Count; i++)
                {
                    var asset = customLevelAssets[i];
                    if (asset != null && asset.definition != null &&
                        asset.definition.levelNumber >= 1 && asset.definition.levelNumber <= allLevels.Count)
                    {
                        allLevels[asset.definition.levelNumber - 1] = asset.definition;
                    }
                }
            }
        }

        private void Start()
        {
            LoadLevel(currentLevelIndex);
        }

        public void LoadLevel(int levelNum)
        {
            currentLevelIndex = Mathf.Clamp(levelNum, 1, allLevels.Count);

            if (currentLevelContainer != null)
            {
                Destroy(currentLevelContainer.gameObject);
            }

            GameObject containerObj = new GameObject($"Level_{currentLevelIndex}_Container");
            currentLevelContainer = containerObj.transform;

            LevelDefinition def = allLevels[currentLevelIndex - 1];
            SpawnLevelObjects(def);

            // Position Player & configure camera bounds
            PlayerController2D player = FindObjectOfType<PlayerController2D>();
            if (player != null)
            {
                player.transform.position = def.playerSpawnPoint;
                player.SetCheckpoint(def.checkpointPoint);
                player.IsHiddenInBush = false;
            }

            if (CameraController2D.Instance != null)
            {
                CameraController2D.Instance.SetLevelBounds(-8f, def.levelWidth + 4f, -1.0f, 8f);
                CameraController2D.Instance.SnapToTarget();
            }

            OnLevelLoaded?.Invoke(currentLevelIndex, def);
            GameEvents.RaiseLevelLoaded(currentLevelIndex, def);
            GameLog.Info($"[LevelManager] Loaded Level {currentLevelIndex}: {def.levelName}");
        }

        public void LoadNextLevel()
        {
            if (currentLevelIndex < allLevels.Count)
            {
                LoadLevel(currentLevelIndex + 1);
            }
            else
            {
                GameLog.Info("[LevelManager] Completed all 15 levels! Victory!");
                GameManager.Instance?.TriggerGameWon();
            }
        }

        public void RestartCurrentLevel()
        {
            LoadLevel(currentLevelIndex);
        }

        private void SpawnLevelObjects(LevelDefinition def)
        {
            // 1. Pit Trap + visible abyss mist
            SpawnPitTrap(def.levelWidth, def.pitY);

            // 2. Platforms
            foreach (var p in def.platforms)
            {
                GameObject prefab = (p.type == PlatformType.Collapsing && collapsingPlatformPrefab != null)
                    ? collapsingPlatformPrefab : solidPlatformPrefab;

                GameObject obj;
                if (prefab != null)
                {
                    obj = Instantiate(prefab, p.position, Quaternion.identity, currentLevelContainer);
                    obj.transform.localScale = new Vector3(p.size.x, p.size.y, 1f);
                }
                else
                {
                    obj = CreateDefaultPlatformObject(p.position, p.size, p.type == PlatformType.Collapsing);
                    obj.transform.SetParent(currentLevelContainer);
                }
            }

            // 2b. Biome-weighted Decorative Props (Mushrooms, Interactive Lanterns, Ruin Pillars)
            SpawnDecorativeProps(def);

            // 2c. Contextual World Tutorial Signs (Levels 1-4)
            SpawnWorldSigns(def);

            // 3. Hiding Bushes
            foreach (var bushPos in def.bushes)
            {
                if (bushPrefab != null)
                {
                    Instantiate(bushPrefab, bushPos, Quaternion.identity, currentLevelContainer);
                }
                else
                {
                    GameObject b = CreateDefaultBushObject(bushPos);
                    b.transform.SetParent(currentLevelContainer);
                }
            }

            // 4. Enemies
            foreach (var enemyDef in def.enemies)
            {
                GameObject enemyObj;
                if (enemyPrefab != null)
                {
                    enemyObj = Instantiate(enemyPrefab, enemyDef.position, Quaternion.identity, currentLevelContainer);
                }
                else
                {
                    enemyObj = CreateDefaultEnemyObject(enemyDef.position);
                    enemyObj.transform.SetParent(currentLevelContainer);
                }

                ForestGuardianAI ai = enemyObj.GetComponent<ForestGuardianAI>();
                if (ai != null)
                {
                    ai.Configure(enemyDef.patrolDistance, enemyDef.viewDistance, enemyDef.highSoundSensitivity, enemyDef.alwaysChase);
                }
            }

            // 5. Checkpoint
            if (checkpointPrefab != null)
            {
                Instantiate(checkpointPrefab, def.checkpointPoint, Quaternion.identity, currentLevelContainer);
            }
            else
            {
                GameObject cp = CreateDefaultCheckpointObject(def.checkpointPoint);
                cp.transform.SetParent(currentLevelContainer);
            }

            // 6. Goal Portal
            if (goalPrefab != null)
            {
                Instantiate(goalPrefab, def.goalPoint, Quaternion.identity, currentLevelContainer);
            }
            else
            {
                GameObject g = CreateDefaultGoalObject(def.goalPoint);
                g.transform.SetParent(currentLevelContainer);
            }
        }

        private void SpawnDecorativeProps(LevelDefinition def)
        {
            // Biome-weighted prop variety so levels 1-5 (Grove), 6-10 (Ruins), 11-15 (Eldertree) feel distinct
            int seed = def.levelNumber * 31 + 7;

            foreach (var p in def.platforms)
            {
                if (p.type != PlatformType.Solid || p.size.x < 5f) continue;

                float startX = p.position.x - p.size.x * 0.5f + 2.4f;
                float endX = p.position.x + p.size.x * 0.5f - 2.4f;
                float topY = p.position.y + p.size.y * 0.5f;

                for (float x = startX; x <= endX; x += 5.2f)
                {
                    // Avoid overlapping goal, checkpoint, or hiding bushes
                    if (Mathf.Abs(x - def.goalPoint.x) < 2.4f) continue;
                    if (Mathf.Abs(x - def.checkpointPoint.x) < 1.8f) continue;

                    bool nearBush = false;
                    for (int b = 0; b < def.bushes.Count; b++)
                    {
                        if (Mathf.Abs(x - def.bushes[b].x) < 1.8f)
                        {
                            nearBush = true;
                            break;
                        }
                    }
                    if (nearBush) continue;

                    // Deterministic weighted pick per biome
                    seed = (seed * 1103515245 + 12345) & 0x7fffffff;
                    int roll = seed % 100;

                    Sprite chosen = null;
                    bool isLantern = false;

                    if (def.levelNumber <= 5)
                    {
                        // Lush Grove: 45% Mushroom, 40% Lantern, 15% Ruin Pillar
                        if (roll < 45) chosen = mushroomSprite;
                        else if (roll < 85) { chosen = lanternSprite; isLantern = true; }
                        else chosen = pillarSprite;
                    }
                    else if (def.levelNumber <= 10)
                    {
                        // Ancient Ruins: 20% Mushroom, 35% Lantern, 45% Ruin Pillar
                        if (roll < 20) chosen = mushroomSprite;
                        else if (roll < 55) { chosen = lanternSprite; isLantern = true; }
                        else chosen = pillarSprite;
                    }
                    else
                    {
                        // Eldertree Sanctuary: 25% Mushroom, 45% Lantern, 30% Ruin Pillar
                        if (roll < 25) chosen = mushroomSprite;
                        else if (roll < 70) { chosen = lanternSprite; isLantern = true; }
                        else chosen = pillarSprite;
                    }

                    if (chosen == null) continue;

                    GameObject propObj = new GameObject(isLantern ? "ElvenLanternProp" : "ElvenDecorProp");
                    propObj.transform.SetParent(currentLevelContainer);
                    propObj.transform.position = new Vector3(x, topY, 0f);

                    SpriteRenderer sr = propObj.AddComponent<SpriteRenderer>();
                    sr.sprite = chosen;
                    sr.color = new Color(0.92f, 0.96f, 1f, 0.96f);
                    sr.sortingOrder = -2;
                    sr.flipX = (seed % 2 == 0);

                    if (isLantern)
                    {
                        propObj.AddComponent<InteractiveLanternProp>();
                    }
                }
            }
        }

        private void SpawnWorldSigns(LevelDefinition def)
        {
            if (def.worldSigns == null || def.worldSigns.Count == 0) return;

            bool isId = LocalizationManager.CurrentLanguage == GameLanguage.Indonesian;
            foreach (var sign in def.worldSigns)
            {
                GameObject signObj = new GameObject("WorldTutorialHint");
                signObj.transform.SetParent(currentLevelContainer);
                signObj.transform.position = new Vector3(sign.position.x, sign.position.y, 0f);

                // Subtle glowing backing plaque
                GameObject bg = new GameObject("Plaque");
                bg.transform.SetParent(signObj.transform);
                bg.transform.localPosition = new Vector3(0f, 0f, 0.05f);
                bg.transform.localScale = new Vector3(5.6f, 0.72f, 1f);
                SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
                bgSr.sprite = SpriteLibrary.Instance.CreateSolidBoxSprite(new Color(0.04f, 0.11f, 0.15f, 0.76f));
                bgSr.sortingOrder = -1;

                // Crisp world-space text
                GameObject txtObj = new GameObject("Text");
                txtObj.transform.SetParent(signObj.transform);
                txtObj.transform.localPosition = Vector3.zero;
                txtObj.transform.localScale = Vector3.one * 0.036f;
                TextMesh tm = txtObj.AddComponent<TextMesh>();
                tm.text = isId ? sign.textId : sign.textEn;
                tm.fontSize = 68;
                tm.fontStyle = FontStyle.Bold;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.95f, 1f, 0.98f, 1f);
                txtObj.GetComponent<MeshRenderer>().sortingOrder = 0;
            }
        }

        private void SpawnPitTrap(float width, float yPos)
        {
            GameObject pit = new GameObject("PitTrap_Trigger");
            pit.transform.SetParent(currentLevelContainer);
            pit.transform.position = new Vector3(width * 0.5f - 5f, yPos, 0f);

            BoxCollider2D col = pit.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width + 30f, 3f);

            PitTrap trap = pit.AddComponent<PitTrap>();
            trap.BuildAbyssVisuals(width);
        }

        private GameObject CreateDefaultPlatformObject(Vector2 pos, Vector2 size, bool collapsing)
        {
            GameObject p = new GameObject(collapsing ? "CollapsingPlatform" : "SolidPlatform");
            p.transform.position = pos;
            p.layer = LayerMask.NameToLayer("Default");

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            Sprite platSprite = collapsing ? collapsingPlatformSprite : solidPlatformSprite;
            if (platSprite != null)
            {
                sr.sprite = platSprite;
                sr.color = Color.white;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = size;
                sr.sortingOrder = -1;
            }
            else
            {
                sr.sprite = SpriteLibrary.Instance.CreateSolidBoxSprite(Color.white);
                sr.color = collapsing ? new Color(0.72f, 0.55f, 0.35f, 1f) : new Color(0.18f, 0.45f, 0.28f, 1f);
                p.transform.localScale = new Vector3(size.x, size.y, 1f);
            }

            BoxCollider2D col = p.AddComponent<BoxCollider2D>();
            col.size = platSprite != null ? size : Vector2.one;

            if (collapsing)
            {
                p.AddComponent<CollapsingPlatform>();
            }
            else
            {
                BuildSolidPlatformFoundation(p.transform, size);
            }

            return p;
        }

        /// <summary>
        /// Fills the empty void beneath solid platforms with deep mossy stone/earth cliff walls,
        /// overhang shadow, and carved Elven support pillars so levels feel grounded and monumental.
        /// </summary>
        private void BuildSolidPlatformFoundation(Transform platformTransform, Vector2 size)
        {
            const float wallDepth = 6.5f;
            float topEdgeLocalY = -size.y * 0.45f;

            // 1. Deep tiled mossy stone & earth cliff wall extending downward
            GameObject wallObj = new GameObject("GroundEarthFoundation");
            wallObj.transform.SetParent(platformTransform);
            wallObj.transform.localPosition = new Vector3(0f, topEdgeLocalY - wallDepth * 0.5f, 0f);
            SpriteRenderer wallSr = wallObj.AddComponent<SpriteRenderer>();
            Sprite fillSp = groundFillSprite != null ? groundFillSprite : solidPlatformSprite;
            if (fillSp != null)
            {
                wallSr.sprite = fillSp;
                wallSr.drawMode = SpriteDrawMode.Tiled;
                wallSr.size = new Vector2(Mathf.Max(0.5f, size.x - 0.12f), wallDepth);
                wallSr.color = new Color(0.82f, 0.92f, 0.88f, 0.98f);
            }
            else
            {
                wallSr.sprite = SpriteLibrary.Instance.CreateSolidBoxSprite(new Color(0.08f, 0.20f, 0.18f, 1f));
                wallObj.transform.localScale = new Vector3(size.x, wallDepth, 1f);
            }
            wallSr.sortingOrder = -4;

            // 2. Soft overhang shadow strip right beneath the mossy ledge cap
            GameObject shadowObj = new GameObject("LedgeShadow");
            shadowObj.transform.SetParent(platformTransform);
            shadowObj.transform.localPosition = new Vector3(0f, topEdgeLocalY - 0.32f, 0f);
            shadowObj.transform.localScale = new Vector3(size.x / 0.25f, 0.42f, 1f);
            SpriteRenderer shSr = shadowObj.AddComponent<SpriteRenderer>();
            shSr.sprite = SpriteLibrary.Instance.GetGradientFadeSprite();
            shSr.flipY = true; // dark at top, fading smoothly down
            shSr.color = new Color(0.01f, 0.04f, 0.05f, 0.72f);
            shSr.sortingOrder = -2;

            // 3. Carved Elven Support Pillars spaced along the underside and flanking chasm edges
            if (pillarSprite != null)
            {
                float halfW = size.x * 0.5f;
                float edgeInset = Mathf.Min(1.1f, halfW * 0.35f);
                float leftX = -halfW + edgeInset;
                float rightX = halfW - edgeInset;
                int pillarCount = Mathf.Max(2, Mathf.RoundToInt(size.x / 5.5f) + 1);

                for (int i = 0; i < pillarCount; i++)
                {
                    float t = pillarCount == 1 ? 0.5f : (float)i / (pillarCount - 1);
                    float px = Mathf.Lerp(leftX, rightX, t);

                    // Stack two inverted/upright pillar segments to reach deep into the foundation
                    for (int seg = 0; seg < 2; seg++)
                    {
                        GameObject colObj = new GameObject($"SupportPillar_{i}_{seg}");
                        colObj.transform.SetParent(platformTransform);
                        float py = topEdgeLocalY - 2.15f - seg * 2.15f;
                        colObj.transform.localPosition = new Vector3(px, py, 0f);
                        colObj.transform.localScale = new Vector3(1.12f, 1.05f, 1f);

                        SpriteRenderer colSr = colObj.AddComponent<SpriteRenderer>();
                        colSr.sprite = pillarSprite;
                        colSr.color = seg == 0
                            ? new Color(0.68f, 0.80f, 0.78f, 0.96f)
                            : new Color(0.42f, 0.54f, 0.54f, 0.92f);
                        colSr.sortingOrder = -3;
                        colSr.flipX = (i % 2 == 1);
                    }
                }
            }
        }

        private GameObject CreateDefaultBushObject(Vector2 pos)
        {
            GameObject b = new GameObject("HidingBush");
            b.transform.position = pos;
            SpriteRenderer sr = b.AddComponent<SpriteRenderer>();
            if (bushSprite != null)
            {
                sr.sprite = bushSprite;
                sr.color = Color.white;
            }
            else
            {
                sr.sprite = SpriteLibrary.Instance.CreateSolidBoxSprite(new Color(0.12f, 0.65f, 0.32f, 0.85f));
                b.transform.localScale = new Vector3(2.2f, 1.4f, 1f);
            }
            sr.sortingOrder = 2;

            BoxCollider2D col = b.AddComponent<BoxCollider2D>();
            col.size = bushSprite != null ? new Vector2(2.2f, 1.4f) : Vector2.one;
            col.isTrigger = true;
            b.AddComponent<HidingBush>();
            return b;
        }

        private GameObject CreateDefaultEnemyObject(Vector2 pos)
        {
            GameObject e = new GameObject("ForestGuardianEnemy");
            e.transform.position = new Vector3(pos.x, 0.4f, 0f);

            SpriteRenderer sr = e.AddComponent<SpriteRenderer>();
            if (enemySprite != null)
            {
                sr.sprite = enemySprite;
                sr.color = Color.white;
            }
            else
            {
                sr.sprite = SpriteLibrary.Instance.CreateSolidBoxSprite(new Color(0.85f, 0.35f, 0.2f, 1f));
                e.transform.localScale = new Vector3(1.2f, 1.8f, 1f);
            }
            sr.sortingOrder = 1;

            Rigidbody2D rb = e.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation;

            BoxCollider2D col = e.AddComponent<BoxCollider2D>();
            col.size = enemySprite != null ? new Vector2(1.2f, 1.8f) : Vector2.one;
            col.isTrigger = true;

            GameObject cone = new GameObject("VisionCone");
            cone.transform.SetParent(e.transform);
            cone.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            cone.AddComponent<MeshFilter>();
            cone.AddComponent<MeshRenderer>();
            cone.AddComponent<VisionConeRenderer>();

            e.AddComponent<ForestGuardianAI>();
            return e;
        }

        private GameObject CreateDefaultGoalObject(Vector2 pos)
        {
            GameObject g = new GameObject("LevelGoalPortal");
            g.transform.position = pos;
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            if (goalSprite != null)
            {
                sr.sprite = goalSprite;
                sr.color = Color.white;
            }
            else
            {
                sr.sprite = SpriteLibrary.Instance.CreateSolidBoxSprite(new Color(0.2f, 0.95f, 0.85f, 0.9f));
                g.transform.localScale = new Vector3(1.6f, 2.8f, 1f);
            }
            sr.sortingOrder = -1;

            BoxCollider2D col = g.AddComponent<BoxCollider2D>();
            col.size = goalSprite != null ? new Vector2(1.6f, 2.8f) : Vector2.one;
            col.isTrigger = true;
            g.AddComponent<LevelGoal>();
            return g;
        }

        private GameObject CreateDefaultCheckpointObject(Vector2 pos)
        {
            GameObject cp = new GameObject("CheckpointPillar");
            cp.transform.position = pos;
            SpriteRenderer sr = cp.AddComponent<SpriteRenderer>();
            if (checkpointSprite != null)
            {
                sr.sprite = checkpointSprite;
                sr.color = Color.white;
            }
            else
            {
                sr.sprite = SpriteLibrary.Instance.CreateSolidBoxSprite(new Color(0.4f, 0.7f, 0.9f, 0.8f));
                cp.transform.localScale = new Vector3(0.7f, 1.6f, 1f);
            }
            sr.sortingOrder = -1;

            BoxCollider2D col = cp.AddComponent<BoxCollider2D>();
            col.size = checkpointSprite != null ? new Vector2(0.9f, 1.8f) : Vector2.one;
            col.isTrigger = true;
            cp.AddComponent<Checkpoint>();
            return cp;
        }
    }
}
