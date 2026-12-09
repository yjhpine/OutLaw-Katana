using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OutlawKatana.Editor
{
    /// <summary>URP 에셋과 테스트 씬을 메뉴에서 생성한다. 여러 번 실행해도 안전하다.</summary>
    public static class ProjectSetup
    {
        private const string Root = "Assets/_Project";
        private const string SettingsFolder = Root + "/Settings";
        private const string MaterialFolder = Root + "/Art/Materials";
        private const string SceneFolder = Root + "/Scenes";
        private const string RendererPath = SettingsFolder + "/URP_Renderer.asset";
        private const string PipelinePath = SettingsFolder + "/URP_Asset.asset";
        private const string InputPath = Root + "/Input/GameInput.inputactions";
        private const string ScenePath = SceneFolder + "/Sandbox.unity";
        private const string PrefabFolder = Root + "/Prefabs";
        private const string BulletPath = PrefabFolder + "/Bullet.prefab";
        private const string LitShader = "Universal Render Pipeline/Lit";
        private const string UnlitShader = "Universal Render Pipeline/Unlit";

        private const float CameraPitch = 50f;
        private const float CameraDistance = 30f;
        private const float OrthographicSize = 6f;

        [MenuItem("OutlawKatana/Setup/Run All")]
        public static void RunAll()
        {
            ConfigureUrp();
            BuildSandboxScene();
        }

        [MenuItem("OutlawKatana/Setup/1. Configure URP")]
        public static void ConfigureUrp()
        {
            EnsureFolder(SettingsFolder);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rendererData, RendererPath);
                }

                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;

            int currentLevel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }

            QualitySettings.SetQualityLevel(currentLevel, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[OutlawKatana] URP 설정 완료: " + PipelinePath);
        }

        [MenuItem("OutlawKatana/Setup/2. Build Sandbox Scene")]
        public static void BuildSandboxScene()
        {
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (inputAsset == null)
            {
                Debug.LogError("[OutlawKatana] 입력 액션 에셋을 찾지 못했습니다: " + InputPath);
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolder(MaterialFolder);
            EnsureFolder(SceneFolder);
            EnsureFolder(PrefabFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 조명
            var lightObject = new GameObject("Directional Light");
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.color = new Color(1f, 0.95f, 0.84f);

            // 지면과 임시 장애물
            Material sand = GetOrCreateMaterial("Sand", new Color(0.76f, 0.6f, 0.42f));
            Material wood = GetOrCreateMaterial("Wood", new Color(0.45f, 0.29f, 0.17f));

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.GetComponent<Renderer>().sharedMaterial = sand;

            var props = new GameObject("Props");
            CreateBox(props.transform, wood, new Vector3(4f, 0.5f, 3f), Vector3.one, 15f);
            CreateBox(props.transform, wood, new Vector3(4.9f, 0.5f, 4.1f), Vector3.one, -10f);
            CreateBox(props.transform, wood, new Vector3(-5f, 0.75f, 2f), new Vector3(1.5f, 1.5f, 1.5f), 30f);
            CreateBox(props.transform, wood, new Vector3(-3f, 0.5f, -4f), new Vector3(3f, 1f, 0.4f), 0f);
            CreateBox(props.transform, wood, new Vector3(6f, 0.5f, -3f), new Vector3(0.4f, 1f, 3f), 0f);

            // 플레이어
            GameObject player = BuildPlayer(out Transform body);

            // 카메라
            Quaternion cameraRotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            Vector3 followOffset = cameraRotation * new Vector3(0f, 0f, -CameraDistance) + Vector3.up;

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetPositionAndRotation(followOffset, cameraRotation);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = OrthographicSize;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.18f, 0.13f, 0.12f);
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<CinemachineBrain>();
            var pixelCamera = cameraObject.AddComponent<PixelCamera>();

            var followObject = new GameObject("Follow Camera");
            followObject.transform.SetPositionAndRotation(followOffset, cameraRotation);
            var followCamera = followObject.AddComponent<CinemachineCamera>();
            followCamera.Follow = player.transform;
            LensSettings lens = followCamera.Lens;
            lens.OrthographicSize = OrthographicSize;
            followCamera.Lens = lens;
            var follow = followObject.AddComponent<CinemachineFollow>();
            follow.FollowOffset = followOffset;

            // 컴포넌트 연결
            var reader = player.AddComponent<PlayerInputReader>();
            SetReference(reader, "actions", inputAsset);

            var motor = player.AddComponent<PlayerMotor>();
            SetReference(motor, "input", reader);
            SetReference(motor, "viewCamera", cameraObject.transform);

            var aim = player.AddComponent<PlayerAim>();
            SetReference(aim, "input", reader);
            SetReference(aim, "pixelCamera", pixelCamera);
            SetReference(aim, "body", body);

            // 전투
            var playerHealth = player.AddComponent<Health>();
            SetEnum(playerHealth, "team", (int)Team.Player);
            SetFloat(playerHealth, "maxHealth", 5f);

            var slashObject = new GameObject("SlashArc");
            slashObject.transform.SetParent(body, false);
            slashObject.transform.localPosition = new Vector3(0f, 1f, 0f);
            slashObject.AddComponent<MeshFilter>();
            var slashRenderer = slashObject.AddComponent<MeshRenderer>();
            slashRenderer.sharedMaterial = GetOrCreateMaterial("Slash", new Color(1f, 1f, 1f), UnlitShader);
            slashRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var slash = slashObject.AddComponent<SlashArc>();
            slashObject.SetActive(false);

            var attack = player.AddComponent<PlayerAttack>();
            SetReference(attack, "input", reader);
            SetReference(attack, "aim", aim);
            SetReference(attack, "slashVisual", slash);

            // HitFlash는 비활성 상태인 SlashArc를 건드리지 않는다.
            player.AddComponent<HitFlash>();

            // 적
            Bullet bulletPrefab = GetOrCreateBulletPrefab();
            var enemies = new GameObject("Enemies");
            Health[] units =
            {
                playerHealth,
                BuildGunner(enemies.transform, bulletPrefab, new Vector3(0f, 0f, 6.5f)),
                BuildGunner(enemies.transform, bulletPrefab, new Vector3(-8f, 0f, -2f)),
                BuildGunner(enemies.transform, bulletPrefab, new Vector3(8.5f, 0f, 1f)),
            };

            var director = new GameObject("Sandbox Director").AddComponent<SandboxDirector>();
            SetReference(director, "player", playerHealth);
            SetReferenceArray(director, "units", units);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[OutlawKatana] 테스트 씬 생성 완료: " + ScenePath);
        }

        private static GameObject BuildPlayer(out Transform body)
        {
            Material cloth = GetOrCreateMaterial("PlayerCloth", new Color(0.16f, 0.18f, 0.24f));
            Material hat = GetOrCreateMaterial("PlayerHat", new Color(0.85f, 0.78f, 0.6f));
            Material steel = GetOrCreateMaterial("Steel", new Color(0.85f, 0.88f, 0.92f));

            var player = new GameObject("Player");
            var controller = player.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 1f, 0f);
            controller.height = 2f;
            controller.radius = 0.4f;

            // 루트는 회전하지 않고 Body만 조준 방향으로 돈다.
            body = new GameObject("Body").transform;
            body.SetParent(player.transform, false);

            CreateVisual(PrimitiveType.Capsule, "Torso", body, cloth,
                new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f));
            CreateVisual(PrimitiveType.Cylinder, "Hat", body, hat,
                new Vector3(0f, 2f, 0f), new Vector3(1.1f, 0.04f, 1.1f));
            CreateVisual(PrimitiveType.Cube, "Katana", body, steel,
                new Vector3(0.45f, 1.1f, 0.7f), new Vector3(0.08f, 0.08f, 1.3f));

            return player;
        }

        private static Health BuildGunner(Transform parent, Bullet bulletPrefab, Vector3 position)
        {
            Material cloth = GetOrCreateMaterial("EnemyCloth", new Color(0.55f, 0.13f, 0.12f));
            Material hat = GetOrCreateMaterial("EnemyHat", new Color(0.12f, 0.1f, 0.1f));
            Material steel = GetOrCreateMaterial("Steel", new Color(0.85f, 0.88f, 0.92f));
            Material lineMaterial = GetOrCreateMaterial("AimLine", new Color(1f, 0.1f, 0.1f), UnlitShader);

            var gunner = new GameObject("Gunner");
            gunner.transform.SetParent(parent, false);
            gunner.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-position.normalized, Vector3.up));

            var collider = gunner.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 1f, 0f);
            collider.height = 2f;
            collider.radius = 0.4f;

            CreateVisual(PrimitiveType.Capsule, "Torso", gunner.transform, cloth,
                new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f));
            CreateVisual(PrimitiveType.Cylinder, "Hat", gunner.transform, hat,
                new Vector3(0f, 2f, 0f), new Vector3(1.1f, 0.04f, 1.1f));
            CreateVisual(PrimitiveType.Cube, "Gun", gunner.transform, steel,
                new Vector3(0f, 1.1f, 0.6f), new Vector3(0.1f, 0.1f, 0.7f));

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(gunner.transform, false);
            muzzle.localPosition = new Vector3(0f, 1.1f, 1f);

            var lineObject = new GameObject("AimLine");
            lineObject.transform.SetParent(gunner.transform, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = 0.09f;
            line.sharedMaterial = lineMaterial;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;

            var health = gunner.AddComponent<Health>();
            SetEnum(health, "team", (int)Team.Enemy);
            SetFloat(health, "maxHealth", 3f);
            gunner.AddComponent<HitFlash>();

            var brain = gunner.AddComponent<GunnerEnemy>();
            SetReference(brain, "bulletPrefab", bulletPrefab);
            SetReference(brain, "muzzle", muzzle);
            SetReference(brain, "aimLine", line);

            return health;
        }

        private static Bullet GetOrCreateBulletPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Bullet>(BulletPath);
            if (existing != null)
            {
                return existing;
            }

            GameObject bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bullet.name = "Bullet";
            bullet.transform.localScale = new Vector3(0.25f, 0.25f, 0.6f);
            bullet.GetComponent<Collider>().isTrigger = true;
            var renderer = bullet.GetComponent<Renderer>();
            renderer.sharedMaterial = GetOrCreateMaterial("Bullet", new Color(1f, 0.85f, 0.3f), UnlitShader);
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            var body = bullet.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            bullet.AddComponent<Bullet>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(bullet, BulletPath);
            Object.DestroyImmediate(bullet);
            return prefab.GetComponent<Bullet>();
        }

        private static void CreateVisual(PrimitiveType type, string name, Transform parent, Material material,
            Vector3 localPosition, Vector3 localScale)
        {
            GameObject visual = GameObject.CreatePrimitive(type);
            visual.name = name;
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = localPosition;
            visual.transform.localScale = localScale;
            visual.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreateBox(Transform parent, Material material, Vector3 position, Vector3 scale, float yaw)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Box";
            box.transform.SetParent(parent, false);
            box.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Material GetOrCreateMaterial(string name, Color color, string shaderName = LitShader)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            material = new Material(Shader.Find(shaderName));
            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0f);
            }

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void SetReference(Object target, string propertyName, Object value)
        {
            Modify(target, propertyName, property => property.objectReferenceValue = value);
        }

        private static void SetReferenceArray(Object target, string propertyName, Object[] values)
        {
            Modify(target, propertyName, property =>
            {
                property.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                {
                    property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                }
            });
        }

        private static void SetEnum(Object target, string propertyName, int value)
        {
            Modify(target, propertyName, property => property.enumValueIndex = value);
        }

        private static void SetFloat(Object target, string propertyName, float value)
        {
            Modify(target, propertyName, property => property.floatValue = value);
        }

        private static void Modify(Object target, string propertyName, System.Action<SerializedProperty> change)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError("[OutlawKatana] " + target.GetType().Name + "에 " + propertyName + " 필드가 없습니다.");
                return;
            }

            change(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }
    }
}
