#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TunaGame.Core.Editor
{
    public static class GameSetupHelper
    {
        [MenuItem("Tuna Game/Setup Scene Hierarchy Now")]
        public static void SetupSceneHierarchy()
        {
            GameBootstrap existing = Object.FindObjectOfType<GameBootstrap>();
            if (existing == null)
            {
                GameObject boot = new GameObject("--- GAME BOOTSTRAP ---");
                boot.AddComponent<GameBootstrap>();
                Undo.RegisterCreatedObjectUndo(boot, "Setup Game Bootstrap");
                Debug.Log("[GameSetupHelper] Created '--- GAME BOOTSTRAP ---' GameObject in current scene!");
            }
            else
            {
                Debug.Log("[GameSetupHelper] Game Bootstrap already present in scene.");
            }
        }
    }
}
#endif
