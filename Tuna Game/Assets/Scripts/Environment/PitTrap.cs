using UnityEngine;
using TunaGame.Player;
using TunaGame.Core;

namespace TunaGame.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class PitTrap : MonoBehaviour
    {
        [Header("Trap Settings")]
        [SerializeField] private bool killInstantly = true;
        [SerializeField] private ParticleSystem splashParticles;

        public bool KillInstantly => killInstantly;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        public void BuildAbyssVisuals(float width)
        {
            float visualWidth = Mathf.Max(40f, width + 36f);

            // Dark shadow gradient rising from the abyss below platforms
            GameObject abyssObj = new GameObject("AbyssDarkness");
            abyssObj.transform.SetParent(transform);
            abyssObj.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            abyssObj.transform.localScale = new Vector3(visualWidth / 0.25f, 3.2f, 1f);
            SpriteRenderer abyssSr = abyssObj.AddComponent<SpriteRenderer>();
            abyssSr.sprite = SpriteLibrary.Instance.GetGradientFadeSprite();
            abyssSr.color = new Color(0.01f, 0.03f, 0.05f, 0.94f);
            abyssSr.sortingOrder = 3;

            // Eerie low teal chasm mist
            GameObject mistObj = new GameObject("AbyssMist");
            mistObj.transform.SetParent(transform);
            mistObj.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            SpriteRenderer mistSr = mistObj.AddComponent<SpriteRenderer>();
            mistSr.sprite = SpriteLibrary.Instance.GetFogBandSprite();
            mistSr.drawMode = SpriteDrawMode.Tiled;
            mistSr.size = new Vector2(visualWidth, 2.2f);
            mistSr.color = new Color(0.06f, 0.34f, 0.36f, 0.45f);
            mistSr.sortingOrder = 4;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            PlayerController2D player = collision.GetComponent<PlayerController2D>();
            if (player != null)
            {
                GameLog.Info("[PitTrap] Player fell into the pit!");
                if (splashParticles != null)
                {
                    splashParticles.transform.position = player.transform.position;
                    splashParticles.Play();
                }

                GameManager.Instance?.OnPlayerFellInPit();
                player.RespawnAtCheckpoint();
            }
        }
    }
}
