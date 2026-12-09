using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace OutlawKatana
{
    /// <summary>
    /// 카메라를 저해상도 렌더 텍스처에 그린 뒤 포인트 필터로 화면에 확대해 도트 그래픽을 만든다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class PixelCamera : MonoBehaviour
    {
        [SerializeField, Min(64)] private int referenceHeight = 270;
        [Tooltip("직교 카메라 위치를 텍셀 격자에 맞춰 배경이 일렁이는 현상을 막는다.")]
        [SerializeField] private bool snapToPixelGrid = true;

        private Camera cam;
        private RenderTexture target;
        private GameObject outputRoot;
        private RawImage outputImage;
        private int screenWidth;
        private int screenHeight;
        private Vector3 unsnappedPosition;
        private bool snapped;

        public Camera Camera => cam;

        /// <summary>화면 좌표(마우스 등)를 저해상도 카메라 기준 레이로 바꾼다.</summary>
        public Ray ScreenPointToRay(Vector2 screenPoint)
        {
            if (target == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return cam.ScreenPointToRay(screenPoint);
            }

            float x = screenPoint.x * target.width / Screen.width;
            float y = screenPoint.y * target.height / Screen.height;
            return cam.ScreenPointToRay(new Vector3(x, y, 0f));
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            BuildOutput();
            RebuildTarget();
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;

            cam.targetTexture = null;
            ReleaseTarget();

            if (outputRoot != null)
            {
                Destroy(outputRoot);
                outputRoot = null;
            }
        }

        private void Update()
        {
            if (Screen.width != screenWidth || Screen.height != screenHeight)
            {
                RebuildTarget();
            }
        }

        private void BuildOutput()
        {
            outputRoot = new GameObject("PixelCamera Output") { hideFlags = HideFlags.DontSave };

            // 화면에 직접 그리는 카메라가 하나는 있어야 하므로 아무것도 그리지 않는 출력용 카메라를 둔다.
            var outputCamera = outputRoot.AddComponent<Camera>();
            outputCamera.cullingMask = 0;
            outputCamera.clearFlags = CameraClearFlags.SolidColor;
            outputCamera.backgroundColor = Color.black;
            outputCamera.depth = cam.depth + 1f;

            var canvasObject = new GameObject("Canvas");
            canvasObject.transform.SetParent(outputRoot.transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100; // HUD는 이 위에 그린다.

            var imageObject = new GameObject("Image");
            imageObject.transform.SetParent(canvasObject.transform, false);
            outputImage = imageObject.AddComponent<RawImage>();
            outputImage.raycastTarget = false;

            RectTransform rect = outputImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void RebuildTarget()
        {
            screenWidth = Screen.width;
            screenHeight = Screen.height;

            int height = referenceHeight;
            int width = Mathf.Max(1, Mathf.RoundToInt(height * (float)screenWidth / Mathf.Max(1, screenHeight)));

            ReleaseTarget();
            target = new RenderTexture(width, height, 24)
            {
                name = "PixelCamera Target",
                filterMode = FilterMode.Point,
                antiAliasing = 1,
            };

            cam.targetTexture = target;
            outputImage.texture = target;
        }

        private void ReleaseTarget()
        {
            if (target == null)
            {
                return;
            }

            target.Release();
            Destroy(target);
            target = null;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
        {
            if (renderingCamera != cam || !snapToPixelGrid || !cam.orthographic || target == null)
            {
                return;
            }

            unsnappedPosition = transform.position;
            float unitsPerPixel = 2f * cam.orthographicSize / target.height;
            Quaternion rotation = transform.rotation;

            Vector3 local = Quaternion.Inverse(rotation) * unsnappedPosition;
            local.x = Mathf.Round(local.x / unitsPerPixel) * unitsPerPixel;
            local.y = Mathf.Round(local.y / unitsPerPixel) * unitsPerPixel;

            transform.position = rotation * local;
            snapped = true;
        }

        private void OnEndCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
        {
            if (renderingCamera != cam || !snapped)
            {
                return;
            }

            transform.position = unsnappedPosition;
            snapped = false;
        }
    }
}
