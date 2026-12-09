using UnityEngine;

namespace OutlawKatana
{
    /// <summary>히트스캔 사격의 궤적을 잠깐 보여 준다.</summary>
    public static class ShotTracer
    {
        public static void Spawn(Vector3 start, Vector3 end, Material material, float width, float duration)
        {
            var tracer = new GameObject("ShotTracer");
            var line = tracer.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.widthMultiplier = width;
            line.sharedMaterial = material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            // 히트스톱 중에는 시간이 멈춰 궤적이 화면에 남는다.
            Object.Destroy(tracer, duration);
        }
    }
}
