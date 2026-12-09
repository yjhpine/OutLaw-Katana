using UnityEngine;

namespace OutlawKatana
{
    /// <summary>베기 범위를 초승달 모양 메시로 보여 준다. 로컬 +Z가 베는 방향이다.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SlashArc : MonoBehaviour
    {
        private const int Segments = 12;

        [SerializeField, Range(0f, 1f)] private float innerRatio = 0.55f;

        private Mesh mesh;
        private float builtRange;
        private float builtAngle;

        public void Show(float range, float arcAngle)
        {
            if (mesh == null || !Mathf.Approximately(range, builtRange) || !Mathf.Approximately(arcAngle, builtAngle))
            {
                Build(range, arcAngle);
            }

            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void Build(float range, float arcAngle)
        {
            if (mesh == null)
            {
                mesh = new Mesh { name = "SlashArc" };
                GetComponent<MeshFilter>().sharedMesh = mesh;
            }

            var vertices = new Vector3[(Segments + 1) * 2];
            var triangles = new int[Segments * 12];
            float inner = range * innerRatio;

            for (int i = 0; i <= Segments; i++)
            {
                float angle = Mathf.Lerp(-arcAngle * 0.5f, arcAngle * 0.5f, i / (float)Segments) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                vertices[i * 2] = dir * inner;
                vertices[i * 2 + 1] = dir * range;
            }

            int t = 0;
            for (int i = 0; i < Segments; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;

                // 양면으로 그린다.
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                triangles[t++] = c; triangles[t++] = b; triangles[t++] = d;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = c; triangles[t++] = d; triangles[t++] = b;
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();

            builtRange = range;
            builtAngle = arcAngle;
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                Destroy(mesh);
            }
        }
    }
}
