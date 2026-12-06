using UnityEngine;
using TunaGame.Core;
using TunaGame.Player;

namespace TunaGame.Environment
{
    /// <summary>
    /// Interactive Elven lantern prop that emits a warm ambient glow and brightens gently
    /// when the Spirit Fox approaches within proximityRadius.
    /// </summary>
    public class InteractiveLanternProp : MonoBehaviour
    {
        [SerializeField] private float proximityRadius = 3.5f;
        [SerializeField] private Color glowColor = new Color(1f, 0.82f, 0.35f, 1f);

        private SpriteRenderer glowSr;
        private Transform playerTransform;
        private float currentIntensity = 0.24f;

        private void Awake()
        {
            GameObject glow = new GameObject("LanternGlow");
            glow.transform.SetParent(transform);
            glow.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            glow.transform.localScale = new Vector3(2.1f, 2.1f, 1f);
            glowSr = glow.AddComponent<SpriteRenderer>();
            glowSr.sprite = SpriteLibrary.Instance.GetRadialGlowSprite();
            glowSr.color = new Color(glowColor.r, glowColor.g, glowColor.b, currentIntensity);
            glowSr.sortingOrder = -1;
        }

        private void Update()
        {
            if (glowSr == null) return;

            if (playerTransform == null)
            {
                PlayerController2D p = FindObjectOfType<PlayerController2D>();
                if (p != null) playerTransform = p.transform;
            }

            float targetIntensity = 0.22f + 0.05f * Mathf.Sin(Time.time * 3.2f + transform.position.x);
            float targetScale = 2.0f;

            if (playerTransform != null)
            {
                float dist = Vector2.Distance(transform.position, playerTransform.position);
                if (dist < proximityRadius)
                {
                    float proximity = 1f - (dist / proximityRadius);
                    targetIntensity += proximity * 0.34f;
                    targetScale += proximity * 0.9f;
                }
            }

            currentIntensity = Mathf.Lerp(currentIntensity, targetIntensity, Time.deltaTime * 6f);
            glowSr.color = new Color(glowColor.r, glowColor.g, glowColor.b, Mathf.Clamp01(currentIntensity));
            float s = Mathf.Lerp(glowSr.transform.localScale.x, targetScale, Time.deltaTime * 6f);
            glowSr.transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
