#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TunaGame.Core;
using TunaGame.InputSystem;
using TunaGame.Player;
using TunaGame.Levels;
using TunaGame.Audio;
using TunaGame.UI;
using TunaGame.Environment;

namespace TunaGame.Core.Editor
{
    [InitializeOnLoad]
    public static class GameSceneSetup
    {
        static GameSceneSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                {
                    return;
                }
                SetupGameScene(false);
            };
        }

        [MenuItem("Tuna Game/Setup & Populate Game Scene Now")]
        public static void MenuSetupGameScene()
        {
            SetupGameScene(true);
        }

        public static void SetupGameScene(bool forceOpen)
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            {
                if (forceOpen)
                {
                    Debug.LogWarning("[GameSceneSetup] Cannot setup or save Game Scene during Play Mode or while building.");
                }
                return;
            }

            string scenePath = "Assets/Scenes/Game.unity";
            Scene currentScene = SceneManager.GetActiveScene();

            if (!forceOpen)
            {
                // Avoid modifying or dirtying scenes automatically when Game scene is already populated
                if (currentScene.path != scenePath)
                {
                    return;
                }
                bool alreadyPopulated =
                    Object.FindObjectOfType<GameManager>() != null &&
                    Object.FindObjectOfType<GameBootstrap>() != null &&
                    Object.FindObjectOfType<PlayerController2D>() != null;
                if (alreadyPopulated)
                {
                    return;
                }
            }

            if (forceOpen || currentScene.path != scenePath)
            {
                if (File.Exists(scenePath))
                {
                    currentScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                }
                else
                {
                    currentScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                    EditorSceneManager.SaveScene(currentScene, scenePath);
                }
            }

            Debug.Log($"[GameSceneSetup] Populating Game Scene: {currentScene.name} ({currentScene.path})...");

            // 1. Setup Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.backgroundColor = new Color(0.04f, 0.1f, 0.13f, 1f); // Mystical dark teal
            cam.clearFlags = CameraClearFlags.SolidColor;

            CameraController2D camCtrl = cam.GetComponent<CameraController2D>();
            if (camCtrl == null)
            {
                camCtrl = cam.gameObject.AddComponent<CameraController2D>();
            }

            // 2. Setup Background
            GameObject bgObj = GameObject.Find("Parallax_Forest_Background");
            if (bgObj == null)
            {
                bgObj = new GameObject("Parallax_Forest_Background");
                SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
                Sprite bgSprite = LoadSpriteAsset("Assets/Resources/Art/Backgrounds/forest_bg.png");
                if (bgSprite != null)
                {
                    bgSr.sprite = bgSprite;
                    bgObj.transform.localScale = new Vector3(3.5f, 3.5f, 1f);
                }
                else
                {
                    bgSr.sprite = CreateBoxSprite(new Color(0.08f, 0.22f, 0.18f, 1f));
                    bgObj.transform.localScale = new Vector3(100f, 40f, 1f);
                }
                bgSr.sortingOrder = -10;
                bgObj.transform.position = new Vector3(15f, 5f, 10f);
                bgObj.AddComponent<ParallaxBackground>();
                Undo.RegisterCreatedObjectUndo(bgObj, "Create Parallax Background");
            }

            // 3. Setup Core Systems Container
            GameObject systemsRoot = GameObject.Find("--- GAME SYSTEMS ---");
            if (systemsRoot == null)
            {
                systemsRoot = new GameObject("--- GAME SYSTEMS ---");
                Undo.RegisterCreatedObjectUndo(systemsRoot, "Create Game Systems");
            }

            // GameManager
            if (systemsRoot.GetComponent<GameManager>() == null && Object.FindObjectOfType<GameManager>() == null)
            {
                systemsRoot.AddComponent<GameManager>();
            }

            // ProceduralAudio
            if (systemsRoot.GetComponent<ProceduralAudio>() == null && Object.FindObjectOfType<ProceduralAudio>() == null)
            {
                systemsRoot.AddComponent<ProceduralAudio>();
            }

            // GameHUD
            if (systemsRoot.GetComponent<GameHUD>() == null && Object.FindObjectOfType<GameHUD>() == null)
            {
                systemsRoot.AddComponent<GameHUD>();
            }

            // LevelManager
            if (systemsRoot.GetComponent<LevelManager>() == null && Object.FindObjectOfType<LevelManager>() == null)
            {
                systemsRoot.AddComponent<LevelManager>();
            }

            // GameBootstrap
            if (systemsRoot.GetComponent<GameBootstrap>() == null && Object.FindObjectOfType<GameBootstrap>() == null)
            {
                systemsRoot.AddComponent<GameBootstrap>();
            }

            // Input Systems
            GameObject inputRoot = GameObject.Find("InputModeManager");
            if (inputRoot == null)
            {
                inputRoot = new GameObject("InputModeManager");
                inputRoot.transform.SetParent(systemsRoot.transform);

                InputModeManager imm = inputRoot.AddComponent<InputModeManager>();

                GameObject voiceChild = new GameObject("VoiceControlManager");
                voiceChild.transform.SetParent(inputRoot.transform);
                voiceChild.AddComponent<VoiceControlManager>();

                GameObject gestureChild = new GameObject("GestureControlManager");
                gestureChild.transform.SetParent(inputRoot.transform);
                gestureChild.AddComponent<GestureControlManager>();

                Undo.RegisterCreatedObjectUndo(inputRoot, "Create Input Mode Manager");
            }

            // 4. Setup Player
            GameObject playerObj = GameObject.Find("SpiritFox_Player");
            if (playerObj == null && Object.FindObjectOfType<PlayerController2D>() == null)
            {
                playerObj = new GameObject("SpiritFox_Player");
                playerObj.tag = "Player";
                playerObj.transform.position = Vector3.zero;

                Rigidbody2D rb = playerObj.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3.2f;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.freezeRotation = true;

                BoxCollider2D col = playerObj.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.9f, 1.1f);

                // GroundCheck
                GameObject groundCheck = new GameObject("GroundCheck");
                groundCheck.transform.SetParent(playerObj.transform);
                groundCheck.transform.localPosition = new Vector3(0f, -0.55f, 0f);

                // Visual
                GameObject visual = new GameObject("Visual");
                visual.transform.SetParent(playerObj.transform);
                visual.transform.localPosition = new Vector3(0f, 0.09f, 0f);

                SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
                Sprite foxSprite = LoadSpriteAsset("Assets/Resources/Art/Sprites/fox_idle.png");
                if (foxSprite != null)
                {
                    sr.sprite = foxSprite;
                    visual.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
                }
                else
                {
                    sr.sprite = CreateBoxSprite(new Color(0.1f, 0.9f, 0.7f, 1f));
                    visual.transform.localScale = new Vector3(0.9f, 1.1f, 1f);
                }
                sr.sortingOrder = 5;

                // Sound Wave Line Renderer
                GameObject waveObj = new GameObject("SoundWaveVisualizer");
                waveObj.transform.SetParent(playerObj.transform);
                waveObj.transform.localPosition = Vector3.zero;
                LineRenderer lr = waveObj.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.startWidth = 0.08f;
                lr.endWidth = 0.08f;
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.startColor = new Color(0.2f, 0.9f, 1f, 0.5f);
                lr.endColor = new Color(0.2f, 0.9f, 1f, 0.2f);
                lr.enabled = false;

                // Controllers
                playerObj.AddComponent<PlayerController2D>();
                playerObj.AddComponent<PlayerAnimation>();

                Undo.RegisterCreatedObjectUndo(playerObj, "Create Spirit Fox Player");
            }

            if (camCtrl != null && playerObj != null)
            {
                camCtrl.SetTarget(playerObj.transform);
            }

            // Save Scene
            EditorSceneManager.MarkSceneDirty(currentScene);
            EditorSceneManager.SaveScene(currentScene);

            Debug.Log($"[GameSceneSetup] Successfully populated and saved {currentScene.name}!");
        }

        private static Sprite LoadSpriteAsset(string path)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp != null) return sp;

            // If texture needs sprite importer settings
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
                sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return sp;
        }

        private static Sprite CreateBoxSprite(Color c)
        {
            Texture2D tex = new Texture2D(32, 32);
            Color[] colors = new Color[32 * 32];
            for (int i = 0; i < colors.Length; i++) colors[i] = c;
            tex.SetPixels(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
        }
    }
}
#endif
