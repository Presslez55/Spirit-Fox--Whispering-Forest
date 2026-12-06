using System;
using System.Collections.Generic;
using UnityEngine;

namespace TunaGame.Levels
{
    public enum PlatformType
    {
        Solid,
        Collapsing
    }

    [Serializable]
    public class PlatformDef
    {
        public Vector2 position;
        public Vector2 size = new Vector2(3f, 1f);
        public PlatformType type = PlatformType.Solid;

        public PlatformDef(float x, float y, float w = 3f, float h = 1f, PlatformType t = PlatformType.Solid)
        {
            position = new Vector2(x, y);
            size = new Vector2(w, h);
            type = t;
        }
    }

    [Serializable]
    public class EnemyDef
    {
        public Vector2 position;
        public float patrolDistance = 4f;
        public float viewDistance = 4.5f;
        public bool highSoundSensitivity = false;
        public bool alwaysChase = false;

        public EnemyDef(float x, float y, float patrolDist = 10f, float viewDist = 4.5f, bool soundSens = false, bool chase = false)
        {
            position = new Vector2(x, y);
            patrolDistance = patrolDist;
            viewDistance = viewDist;
            highSoundSensitivity = soundSens;
            alwaysChase = chase;
        }
    }

    [Serializable]
    public class WorldSignDef
    {
        public Vector2 position;
        public string textId;
        public string textEn;

        public WorldSignDef(float x, float y, string idText, string enText)
        {
            position = new Vector2(x, y);
            textId = idText;
            textEn = enText;
        }
    }

    [Serializable]
    public class LevelDefinition
    {
        public int levelNumber;
        public string levelName;
        public string hintText;
        public Vector2 playerSpawnPoint;
        public Vector2 goalPoint;
        public Vector2 checkpointPoint;
        public List<PlatformDef> platforms = new List<PlatformDef>();
        public List<Vector2> bushes = new List<Vector2>();
        public List<EnemyDef> enemies = new List<EnemyDef>();
        public List<WorldSignDef> worldSigns = new List<WorldSignDef>();
        public float pitY = -6f;
        public float levelWidth = 40f;
    }

    /// <summary>
    /// Optional ScriptableObject asset wrapper so designers can author/override any level in Unity Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_01", menuName = "Tuna Game/Level Definition Asset")]
    public class LevelDefinitionAsset : ScriptableObject
    {
        public LevelDefinition definition = new LevelDefinition();
    }
}
