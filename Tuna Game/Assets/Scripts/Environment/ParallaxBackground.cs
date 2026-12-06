using UnityEngine;

namespace TunaGame.Environment
{
    /// <summary>
    /// Seamless infinite horizontal parallax layer.
    /// Automatically spawns left/right neighbor clones so wide levels never show edges or seams.
    /// </summary>
    public class ParallaxBackground : MonoBehaviour
    {
        [SerializeField] private float parallaxEffect = 0.8f;
        [SerializeField] private float verticalParallaxFactor = 0.35f;
        [SerializeField] private float autoDriftSpeed = 0f;
        [SerializeField] private bool infiniteHorizontal = true;

        private Transform cameraTransform;
        private Vector3 lastCameraPosition;
        private float tileWidth = 0f;
        private bool neighborsCreated = false;

        public void Configure(float horizontalFactor, float verticalFactor = 0.35f, float drift = 0f, bool infinite = true)
        {
            parallaxEffect = horizontalFactor;
            verticalParallaxFactor = verticalFactor;
            autoDriftSpeed = drift;
            infiniteHorizontal = infinite;
        }

        private void Start()
        {
            InitializeCamera();
            EnsureSeamlessTiles();
        }

        private void InitializeCamera()
        {
            if (Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
                lastCameraPosition = cameraTransform.position;
            }
        }

        private void EnsureSeamlessTiles()
        {
            if (!infiniteHorizontal || neighborsCreated) return;
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;

            tileWidth = sr.bounds.size.x;
            if (tileWidth < 1f) return;

            neighborsCreated = true;
            CreateNeighborClone("Tile_Left", -tileWidth, sr);
            CreateNeighborClone("Tile_Right", tileWidth, sr);
        }

        private void CreateNeighborClone(string cloneName, float xOffset, SpriteRenderer sourceSr)
        {
            GameObject clone = new GameObject(cloneName);
            clone.transform.SetParent(transform);
            clone.transform.localScale = Vector3.one;
            // Offset in local space accounting for parent scale
            float scaleX = Mathf.Max(0.001f, Mathf.Abs(transform.localScale.x));
            clone.transform.localPosition = new Vector3(xOffset / scaleX, 0f, 0f);

            SpriteRenderer csr = clone.AddComponent<SpriteRenderer>();
            csr.sprite = sourceSr.sprite;
            csr.color = sourceSr.color;
            csr.sortingLayerID = sourceSr.sortingLayerID;
            csr.sortingOrder = sourceSr.sortingOrder;
            csr.flipX = true; // Mirror alternating tiles so non-seamless artwork tiles invisibly!
        }

        public void SetTint(Color tint)
        {
            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].color = tint;
            }
        }

        private void LateUpdate()
        {
            if (cameraTransform == null)
            {
                InitializeCamera();
                if (cameraTransform == null) return;
            }

            Vector3 deltaMovement = cameraTransform.position - lastCameraPosition;
            float dx = deltaMovement.x * parallaxEffect + autoDriftSpeed * Time.deltaTime;
            float dy = deltaMovement.y * (parallaxEffect * verticalParallaxFactor);
            transform.position += new Vector3(dx, dy, 0f);
            lastCameraPosition = cameraTransform.position;

            // Wrap seamlessly around camera X
            if (infiniteHorizontal && tileWidth > 1f)
            {
                float distFromCam = cameraTransform.position.x - transform.position.x;
                if (Mathf.Abs(distFromCam) >= tileWidth)
                {
                    float shift = Mathf.Sign(distFromCam) * tileWidth;
                    transform.position += new Vector3(shift, 0f, 0f);
                }
            }
        }
    }
}
