using UnityEngine;
using TunaGame.InputSystem;
using TunaGame.Player;
using TunaGame.Levels;
using TunaGame.Audio;
using TunaGame.UI;
using TunaGame.Environment;

namespace TunaGame.Core
{
    public class GameBootstrap : MonoBehaviour
    {
        private static bool initialized = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void InitializeGame()
        {
            if (initialized) return;

            if (FindObjectOfType<GameBootstrap>() != null)
            {
                return;
            }

            GameObject bootObj = new GameObject("--- GAME BOOTSTRAP ---");
            bootObj.AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            if (initialized)
            {
                Destroy(gameObject);
                return;
            }
            initialized = true;
            DontDestroyOnLoad(gameObject);

            // Load saved settings & apply display preference
            SaveSystem.Load();

            // Ensure SpriteLibrary exists first
            _ = SpriteLibrary.Instance;

            SetupEnvironmentAndCamera();
            SetupCoreSystems();
            SetupPlayer();
            SetupLevelManager();
        }

        private void SetupEnvironmentAndCamera()
        {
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
            cam.backgroundColor = new Color(0.035f, 0.085f, 0.115f, 1f); // Mystical dark teal
            cam.clearFlags = CameraClearFlags.SolidColor;

            if (cam.GetComponent<CameraController2D>() == null)
            {
                cam.gameObject.AddComponent<CameraController2D>();
            }

            // Build or upgrade multi-layer parallax & ambient forest atmosphere
            if (FindObjectOfType<ForestAtmosphereController>() == null)
            {
                GameObject atmoObj = new GameObject("ForestAtmosphere");
                atmoObj.AddComponent<ForestAtmosphereController>();
            }
        }

        private void SetupCoreSystems()
        {
            if (FindObjectOfType<GameManager>() == null)
            {
                GameObject gmObj = new GameObject("GameManager");
                gmObj.AddComponent<GameManager>();
            }

            if (FindObjectOfType<ProceduralAudio>() == null)
            {
                GameObject audioObj = new GameObject("ProceduralAudio");
                audioObj.AddComponent<ProceduralAudio>();
            }

            if (FindObjectOfType<InputModeManager>() == null)
            {
                GameObject inputObj = new GameObject("InputModeManager");
                inputObj.AddComponent<InputModeManager>();

                GameObject voiceChild = new GameObject("VoiceControlManager");
                voiceChild.transform.SetParent(inputObj.transform);
                voiceChild.AddComponent<VoiceControlManager>();

                GameObject gestureChild = new GameObject("GestureControlManager");
                gestureChild.transform.SetParent(inputObj.transform);
                gestureChild.AddComponent<GestureControlManager>();
            }

            if (FindObjectOfType<GameHUD>() == null)
            {
                GameObject hudObj = new GameObject("GameHUD");
                hudObj.AddComponent<GameHUD>();
            }
        }

        private void SetupPlayer()
        {
            if (FindObjectOfType<PlayerController2D>() != null) return;

            GameObject playerObj = new GameObject("SpiritFox_Player");
            playerObj.tag = "Player";
            playerObj.transform.position = Vector3.zero;

            Rigidbody2D rb = playerObj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.freezeRotation = true;

            BoxCollider2D col = playerObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 1.0f);

            GameObject groundCheck = new GameObject("GroundCheck");
            groundCheck.transform.SetParent(playerObj.transform);
            groundCheck.transform.localPosition = new Vector3(0f, -0.52f, 0f);

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(playerObj.transform);
            visual.transform.localPosition = new Vector3(0f, 0.09f, 0f);

            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            Sprite foxSprite = SpriteLibrary.Instance.GetSprite("Art/Sprites/fox_idle");
            if (foxSprite != null)
            {
                sr.sprite = foxSprite;
                visual.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
            }
            else
            {
                sr.sprite = SpriteLibrary.Instance.CreateSolidBoxSprite(new Color(0.1f, 0.9f, 0.7f, 1f));
                visual.transform.localScale = new Vector3(0.9f, 1.1f, 1f);
            }
            sr.sortingOrder = 5;

            // Sound Wave Line Renderer
            GameObject waveObj = new GameObject("SoundWaveVisualizer");
            waveObj.transform.SetParent(playerObj.transform);
            waveObj.transform.localPosition = Vector3.zero;
            LineRenderer lr = waveObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.startWidth = 0.06f;
            lr.endWidth = 0.06f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = new Color(0.2f, 0.95f, 0.85f, 0.55f);
            lr.endColor = new Color(0.2f, 0.95f, 0.85f, 0.25f);
            lr.sortingOrder = 8;
            lr.enabled = false;

            playerObj.AddComponent<PlayerController2D>();
            playerObj.AddComponent<PlayerAnimation>();
        }

        private void SetupLevelManager()
        {
            if (FindObjectOfType<LevelManager>() == null)
            {
                GameObject lmObj = new GameObject("LevelManager");
                lmObj.AddComponent<LevelManager>();
            }
        }
    }
}
