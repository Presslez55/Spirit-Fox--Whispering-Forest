using UnityEngine;
using TunaGame.Player;
using TunaGame.Core;
using TunaGame.Audio;

namespace TunaGame.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class HidingBush : MonoBehaviour
    {
        [Header("Visual Tint")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color hidingColor = new Color(0.75f, 1f, 0.94f, 0.72f);

        private SpriteRenderer sr;
        private SpriteRenderer glowSr;
        private Vector3 baseScale;
        private float rustleTimer = 0f;
        private bool playerInside = false;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
            sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.color = normalColor;
            baseScale = transform.localScale;

            // Subtle bioluminescent ground aura behind bush
            GameObject glowObj = new GameObject("BushAura");
            glowObj.transform.SetParent(transform);
            glowObj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            glowObj.transform.localScale = new Vector3(2.4f, 1.7f, 1f);
            glowSr = glowObj.AddComponent<SpriteRenderer>();
            glowSr.sprite = SpriteLibrary.Instance.GetRadialGlowSprite();
            glowSr.color = new Color(0.1f, 0.95f, 0.88f, 0.18f);
            glowSr.sortingOrder = 1;
        }

        private void Update()
        {
            if (rustleTimer > 0f)
            {
                rustleTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(rustleTimer / 0.45f);
                float wobble = Mathf.Sin(rustleTimer * 32f) * 0.08f * t;
                transform.localScale = new Vector3(baseScale.x * (1f + wobble), baseScale.y * (1f - wobble * 0.6f), baseScale.z);
                transform.localRotation = Quaternion.Euler(0f, 0f, wobble * 45f);
            }
            else
            {
                transform.localScale = Vector3.Lerp(transform.localScale, baseScale, Time.deltaTime * 8f);
                transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.identity, Time.deltaTime * 8f);
            }

            if (glowSr != null)
            {
                float targetAlpha = playerInside ? 0.36f : (0.14f + 0.06f * Mathf.Sin(Time.time * 2.5f + transform.position.x));
                Color c = glowSr.color;
                c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 6f);
                glowSr.color = c;
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            PlayerController2D player = collision.GetComponent<PlayerController2D>();
            if (player != null)
            {
                playerInside = true;
                player.IsHiddenInBush = true;
                rustleTimer = 0.45f;
                if (sr != null) sr.color = hidingColor;
                ProceduralAudio.Instance?.PlayBushRustle();
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            PlayerController2D player = collision.GetComponent<PlayerController2D>();
            if (player != null)
            {
                playerInside = false;
                player.IsHiddenInBush = false;
                rustleTimer = 0.32f;
                if (sr != null) sr.color = normalColor;
                ProceduralAudio.Instance?.PlayBushRustle();
            }
        }
    }
}
