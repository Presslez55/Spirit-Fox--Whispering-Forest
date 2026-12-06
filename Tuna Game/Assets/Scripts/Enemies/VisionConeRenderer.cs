using UnityEngine;
using TunaGame.Player;

namespace TunaGame.Enemies
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class VisionConeRenderer : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private int rayCount = 32;
        [SerializeField] private LayerMask obstacleLayer;
        [SerializeField] private Color calmColor = new Color(0.1f, 0.92f, 0.68f, 0.34f);
        [SerializeField] private Color suspiciousColor = new Color(1f, 0.82f, 0.15f, 0.46f);
        [SerializeField] private Color alertColor = new Color(1f, 0.18f, 0.18f, 0.56f);

        private ForestGuardianAI guardian;
        private Mesh mesh;
        private Material coneMaterial;
        private Collider2D guardianCollider;

        private Vector3[] vertices;
        private Color[] colors;
        private int[] triangles;
        private Color currentBaseColor;

        private void Awake()
        {
            guardian = GetComponentInParent<ForestGuardianAI>();
            if (guardian != null) guardianCollider = guardian.GetComponent<Collider2D>();

            if (obstacleLayer.value == 0)
            {
                obstacleLayer = LayerMask.GetMask("Default");
            }

            mesh = new Mesh { name = "VisionConeMesh" };
            GetComponent<MeshFilter>().mesh = mesh;

            MeshRenderer mr = GetComponent<MeshRenderer>();
            coneMaterial = new Material(Shader.Find("Sprites/Default"));
            coneMaterial.color = Color.white; // Vertex colors drive smooth radial gradient
            mr.material = coneMaterial;
            mr.sortingOrder = 2;
            currentBaseColor = calmColor;
        }

        private void LateUpdate()
        {
            if (guardian == null) return;

            UpdateConeColor();
            GenerateConeMesh();
        }

        private void UpdateConeColor()
        {
            Color targetColor = calmColor;
            if (guardian.CurrentState == EnemyState.AlertChase)
            {
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 12f);
                targetColor = new Color(alertColor.r, alertColor.g, alertColor.b, alertColor.a * pulse);
            }
            else if (guardian.CurrentState == EnemyState.Suspicious)
            {
                targetColor = Color.Lerp(suspiciousColor, alertColor, guardian.AlertMeter);
            }
            else
            {
                targetColor = Color.Lerp(calmColor, suspiciousColor, guardian.AlertMeter);
            }

            currentBaseColor = Color.Lerp(currentBaseColor, targetColor, Time.deltaTime * 10f);
        }

        private void GenerateConeMesh()
        {
            Vector3 origin = guardian.EyePoint.position;
            float fov = guardian.ViewAngle;
            float maxDist = guardian.ViewDistance;
            int dir = guardian.FacingDirection;

            float baseAngle = dir > 0 ? 0f : 180f;
            float startingAngle = baseAngle - fov * 0.5f;
            float angleIncrease = fov / rayCount;

            int vertCount = rayCount + 2;
            if (vertices == null || vertices.Length != vertCount)
            {
                vertices = new Vector3[vertCount];
                colors = new Color[vertCount];
                triangles = new int[rayCount * 3];
            }

            vertices[0] = transform.InverseTransformPoint(origin);
            colors[0] = currentBaseColor;

            int vertexIndex = 1;
            int triangleIndex = 0;

            for (int i = 0; i <= rayCount; i++)
            {
                float currentAngle = startingAngle + angleIncrease * i;
                float rad = currentAngle * Mathf.Deg2Rad;
                Vector2 rayDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                // Raycast against solid platforms (ignore triggers, self, and player)
                float hitDist = maxDist;
                RaycastHit2D[] hits = Physics2D.RaycastAll(origin, rayDir, maxDist, obstacleLayer);
                for (int h = 0; h < hits.Length; h++)
                {
                    Collider2D col = hits[h].collider;
                    if (col == null || col.isTrigger || col == guardianCollider) continue;
                    if (col.GetComponent<PlayerController2D>() != null) continue;
                    if (hits[h].distance < hitDist) hitDist = hits[h].distance;
                }

                Vector3 worldHitPoint = origin + (Vector3)rayDir * hitDist;
                vertices[vertexIndex] = transform.InverseTransformPoint(worldHitPoint);

                // Soft feathered outer edge & angular edge fade
                float edgeNorm = Mathf.Abs(((float)i / rayCount) * 2f - 1f); // 0 at center, 1 at outer cone rim
                float edgeFade = 1f - edgeNorm * edgeNorm * 0.65f;
                float distFade = hitDist < maxDist * 0.98f ? 0.35f : 0.04f; // slight glow where cone hits a wall
                colors[vertexIndex] = new Color(
                    currentBaseColor.r,
                    currentBaseColor.g,
                    currentBaseColor.b,
                    currentBaseColor.a * distFade * edgeFade
                );

                if (i > 0)
                {
                    triangles[triangleIndex] = 0;
                    triangles[triangleIndex + 1] = vertexIndex - 1;
                    triangles[triangleIndex + 2] = vertexIndex;
                    triangleIndex += 3;
                }

                vertexIndex++;
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (coneMaterial != null) Destroy(coneMaterial);
            if (mesh != null) Destroy(mesh);
        }
    }
}
