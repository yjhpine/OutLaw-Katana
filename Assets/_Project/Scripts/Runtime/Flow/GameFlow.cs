using UnityEngine;

namespace OutlawKatana
{
    /// <summary>
    /// 코어 루프. 마을 → 스테이지 1~3(미로) → 스테이지 4(보스) → 휴식 구역 → 다음 월드 또는 마을.
    /// 휴식 구역에 도착하면 다음 월드가 이어하기 지점으로 남고, 죽으면 이어하기 지점이 초기화된다.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] private Health player;
        [SerializeField] private GunnerEnemy gunnerPrefab;
        [SerializeField] private GunnerEnemy bossPrefab;
        [SerializeField] private AreaKit kit;

        [Header("진행")]
        [SerializeField, Min(2)] private int stagesPerWorld = 4;
        [Tooltip("켜면 적을 모두 잡아야 출구가 열린다.")]
        [SerializeField] private bool exitRequiresClear = true;

        [Header("미로")]
        [SerializeField, Min(2)] private int mazeColumns = 5;
        [SerializeField, Min(2)] private int mazeRows = 4;
        [SerializeField] private int baseEnemyCount = 3;

        private System.Random rng;
        private Portal exit;
        private int checkpointWorld = 1;

        public Area CurrentArea { get; private set; }
        public string AreaName { get; private set; } = string.Empty;
        public int EnemiesLeft { get; private set; }
        public int World { get; private set; } = 1;
        public int Stage { get; private set; } = 1;
        public Portal Exit => exit;

        private void Start()
        {
            rng = new System.Random();
            player.Died += OnPlayerDied;
            EnterTown();
        }

        private void OnDestroy()
        {
            if (player != null)
            {
                player.Died -= OnPlayerDied;
            }
        }

        private void EnterTown()
        {
            Area area = AreaBuilder.BuildTown(kit);
            Replace(area, "마을");
            player.Restore();

            Portal entrance = AreaBuilder.AddPortal(area, kit, area.PortalSlots[0], "던전 입구 (1-1)", true, false);
            entrance.Entered += () => EnterStage(1, 1);

            if (checkpointWorld > 1)
            {
                int resumeWorld = checkpointWorld;
                Portal resume = AreaBuilder.AddPortal(area, kit, area.PortalSlots[1],
                    "이어하기 (" + resumeWorld + "-1)", true, false);
                resume.Entered += () => EnterStage(resumeWorld, 1);
            }

            Physics.SyncTransforms();
        }

        private void EnterStage(int world, int stage)
        {
            World = world;
            Stage = stage;
            bool isBoss = stage >= stagesPerWorld;

            Area area;
            if (isBoss)
            {
                area = AreaBuilder.BuildBossRoom(kit, world - 1);
            }
            else
            {
                int rows = mazeRows + Mathf.Min(world - 1, 2);
                int enemyCount = baseEnemyCount + (stage - 1) + (world - 1) * 2;
                area = AreaBuilder.BuildMaze(kit, mazeColumns, rows, enemyCount, rng);
            }

            Replace(area, world + "-" + stage + (isBoss ? " 보스" : string.Empty));

            foreach (Vector3 slot in area.EnemySlots)
            {
                SpawnEnemy(area, gunnerPrefab, slot);
            }

            if (isBoss)
            {
                SpawnEnemy(area, bossPrefab, area.BossSlot);
            }

            bool open = !exitRequiresClear || EnemiesLeft == 0;
            exit = AreaBuilder.AddPortal(area, kit, area.ExitSlot, isBoss ? "휴식 구역으로" : "출구", open, true);

            if (isBoss)
            {
                exit.Entered += EnterRest;
            }
            else
            {
                exit.Entered += () => EnterStage(world, stage + 1);
            }

            Physics.SyncTransforms();
        }

        private void EnterRest()
        {
            int nextWorld = World + 1;
            checkpointWorld = nextWorld;

            Area area = AreaBuilder.BuildRest(kit);
            Replace(area, "휴식 구역");
            player.Restore();

            Portal next = AreaBuilder.AddPortal(area, kit, area.PortalSlots[0],
                "다음 구역 (" + nextWorld + "-1)", true, false);
            next.Entered += () => EnterStage(nextWorld, 1);

            Portal town = AreaBuilder.AddPortal(area, kit, area.PortalSlots[1], "마을로 돌아가기", true, false);
            town.Entered += EnterTown;

            Physics.SyncTransforms();
        }

        // 플레이어를 옮기지 않고, 새 구역의 시작 지점이 플레이어 발밑에 오도록 구역을 놓는다.
        private void Replace(Area next, string areaName)
        {
            if (CurrentArea != null)
            {
                CurrentArea.Root.SetActive(false);
                Destroy(CurrentArea.Root);
            }

            Vector3 playerPosition = player.transform.position;
            next.Root.transform.position = new Vector3(playerPosition.x, 0f, playerPosition.z) - next.Spawn;

            CurrentArea = next;
            AreaName = areaName;
            EnemiesLeft = 0;
            exit = null;
        }

        private void SpawnEnemy(Area area, GunnerEnemy prefab, Vector3 localPosition)
        {
            Transform root = area.Root.transform;
            Quaternion rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            GunnerEnemy enemy = Instantiate(prefab, root.TransformPoint(localPosition), rotation, root);

            var health = enemy.GetComponent<Health>();
            health.Died += () => OnEnemyDied(area, health);
            EnemiesLeft++;
        }

        private void OnEnemyDied(Area area, Health enemy)
        {
            Destroy(enemy.gameObject);

            if (area != CurrentArea)
            {
                return;
            }

            EnemiesLeft--;
            if (EnemiesLeft <= 0 && exit != null)
            {
                exit.SetOpen(true);
            }
        }

        private void OnPlayerDied()
        {
            checkpointWorld = 1;
            EnterTown();
        }
    }
}
