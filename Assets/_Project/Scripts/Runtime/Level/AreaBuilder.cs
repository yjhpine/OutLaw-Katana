using System;
using System.Collections.Generic;
using UnityEngine;

namespace OutlawKatana
{
    /// <summary>구역을 만들 때 쓰는 머티리얼 묶음.</summary>
    [Serializable]
    public sealed class AreaKit
    {
        public Material ground;
        public Material wall;
        public Material prop;
        public Material portalOpen;
        public Material portalLocked;
    }

    /// <summary>런타임에 만든 구역 하나. 좌표는 모두 Root 기준 로컬 좌표다.</summary>
    public sealed class Area
    {
        public GameObject Root;
        public Vector3 Spawn;
        public Vector3 ExitSlot;
        public Vector3 BossSlot;
        public readonly List<Vector3> PortalSlots = new List<Vector3>();
        public readonly List<Vector3> EnemySlots = new List<Vector3>();
        public readonly List<Portal> Portals = new List<Portal>();
    }

    /// <summary>마을, 미로 스테이지, 보스룸, 휴식 구역을 기본 도형으로 조립한다.</summary>
    public static class AreaBuilder
    {
        private const float WallHeight = 1.4f;
        private const float WallThickness = 0.6f;
        private const float CellSize = 7f;

        public static Area BuildTown(AreaKit kit)
        {
            Area area = Begin("Town", kit, 24f, 16f);
            Box(area, kit.prop, new Vector3(5f, 1.5f, 12f), new Vector3(4f, 3f, 4f));
            Box(area, kit.prop, new Vector3(11f, 1.5f, 13f), new Vector3(5f, 3f, 3f));
            Box(area, kit.prop, new Vector3(3f, 0.5f, 3f), new Vector3(1f, 1f, 1f));
            Box(area, kit.prop, new Vector3(14f, 0.5f, 3.5f), new Vector3(2.5f, 1f, 0.5f));

            area.Spawn = new Vector3(6f, 0f, 6f);
            area.PortalSlots.Add(new Vector3(20f, 0f, 5f));
            area.PortalSlots.Add(new Vector3(20f, 0f, 11f));
            return area;
        }

        public static Area BuildRest(AreaKit kit)
        {
            Area area = Begin("Rest", kit, 16f, 12f);
            Box(area, kit.prop, new Vector3(8f, 0.2f, 6f), new Vector3(1.2f, 0.4f, 1.2f));

            area.Spawn = new Vector3(8f, 0f, 2.5f);
            area.PortalSlots.Add(new Vector3(12.5f, 0f, 9f));
            area.PortalSlots.Add(new Vector3(3.5f, 0f, 9f));
            return area;
        }

        public static Area BuildBossRoom(AreaKit kit, int extraEnemies)
        {
            Area area = Begin("BossRoom", kit, 24f, 18f);
            var pillar = new Vector3(1.5f, WallHeight, 1.5f);
            Box(area, kit.wall, new Vector3(7f, WallHeight * 0.5f, 6f), pillar);
            Box(area, kit.wall, new Vector3(17f, WallHeight * 0.5f, 6f), pillar);
            Box(area, kit.wall, new Vector3(7f, WallHeight * 0.5f, 12f), pillar);
            Box(area, kit.wall, new Vector3(17f, WallHeight * 0.5f, 12f), pillar);

            area.Spawn = new Vector3(12f, 0f, 2.5f);
            area.BossSlot = new Vector3(12f, 0f, 13f);
            area.ExitSlot = new Vector3(12f, 0f, 16f);

            for (int i = 0; i < extraEnemies; i++)
            {
                float x = i % 2 == 0 ? 3.5f : 20.5f;
                area.EnemySlots.Add(new Vector3(x, 0f, 14f - (i / 2) * 3f));
            }

            return area;
        }

        public static Area BuildMaze(AreaKit kit, int columns, int rows, int enemyCount, System.Random rng)
        {
            MazeLayout maze = MazeLayout.Generate(columns, rows, rng, 0.12);
            float width = columns * CellSize;
            float depth = rows * CellSize;
            Area area = Begin("Maze", kit, width, depth);

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    if (x < columns - 1 && !maze.IsOpenEast(x, y))
                    {
                        Box(area, kit.wall,
                            new Vector3((x + 1) * CellSize, WallHeight * 0.5f, (y + 0.5f) * CellSize),
                            new Vector3(WallThickness, WallHeight, CellSize + WallThickness));
                    }

                    if (y < rows - 1 && !maze.IsOpenNorth(x, y))
                    {
                        Box(area, kit.wall,
                            new Vector3((x + 0.5f) * CellSize, WallHeight * 0.5f, (y + 1) * CellSize),
                            new Vector3(CellSize + WallThickness, WallHeight, WallThickness));
                    }
                }
            }

            area.Spawn = CellCenter(maze.StartX, maze.StartY);
            area.ExitSlot = CellCenter(maze.ExitX, maze.ExitY);

            // 시작 칸 근처를 뺀 칸에 적을 흩어 놓는다.
            var candidates = new List<Vector3>();
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    bool isExit = x == maze.ExitX && y == maze.ExitY;
                    if (maze.DistanceFromStart(x, y) >= 2 && !isExit)
                    {
                        candidates.Add(CellCenter(x, y));
                    }
                }
            }

            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            float jitter = CellSize * 0.25f;
            for (int i = 0; i < enemyCount && candidates.Count > 0; i++)
            {
                Vector3 cell = candidates[i % candidates.Count];
                var offset = new Vector3(
                    (float)(rng.NextDouble() * 2.0 - 1.0) * jitter, 0f,
                    (float)(rng.NextDouble() * 2.0 - 1.0) * jitter);
                area.EnemySlots.Add(cell + offset);
            }

            return area;
        }

        /// <summary>구역에 포탈을 놓는다. beacon이 켜지면 멀리서도 보이는 기둥을 세운다.</summary>
        public static Portal AddPortal(Area area, AreaKit kit, Vector3 localPosition, string label, bool open, bool beacon)
        {
            var portalObject = new GameObject("Portal");
            portalObject.transform.SetParent(area.Root.transform, false);
            portalObject.transform.localPosition = localPosition;

            var visuals = new List<Renderer>
            {
                Visual(PrimitiveType.Cylinder, portalObject.transform, new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.03f, 2.4f)),
            };

            if (beacon)
            {
                visuals.Add(Visual(PrimitiveType.Cylinder, portalObject.transform,
                    new Vector3(0f, 3f, 0f), new Vector3(0.25f, 3f, 0.25f)));
            }

            var portal = portalObject.AddComponent<Portal>();
            portal.Setup(label, visuals.ToArray(), kit.portalOpen, kit.portalLocked, open);
            area.Portals.Add(portal);
            return portal;
        }

        private static Vector3 CellCenter(int x, int y)
        {
            return new Vector3((x + 0.5f) * CellSize, 0f, (y + 0.5f) * CellSize);
        }

        // 바닥과 외벽을 만든다. 구역의 로컬 원점은 남서쪽 모서리다.
        private static Area Begin(string name, AreaKit kit, float width, float depth)
        {
            var area = new Area { Root = new GameObject(name) };

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.SetParent(area.Root.transform, false);
            floor.transform.localPosition = new Vector3(width * 0.5f, 0f, depth * 0.5f);
            floor.transform.localScale = new Vector3(width / 10f, 1f, depth / 10f);
            floor.GetComponent<Renderer>().sharedMaterial = kit.ground;

            float y = WallHeight * 0.5f;
            Box(area, kit.wall, new Vector3(width * 0.5f, y, 0f), new Vector3(width + WallThickness, WallHeight, WallThickness));
            Box(area, kit.wall, new Vector3(width * 0.5f, y, depth), new Vector3(width + WallThickness, WallHeight, WallThickness));
            Box(area, kit.wall, new Vector3(0f, y, depth * 0.5f), new Vector3(WallThickness, WallHeight, depth + WallThickness));
            Box(area, kit.wall, new Vector3(width, y, depth * 0.5f), new Vector3(WallThickness, WallHeight, depth + WallThickness));
            return area;
        }

        private static void Box(Area area, Material material, Vector3 localPosition, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Box";
            box.transform.SetParent(area.Root.transform, false);
            box.transform.localPosition = localPosition;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Renderer Visual(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale)
        {
            GameObject visual = GameObject.CreatePrimitive(type);
            UnityEngine.Object.Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = localPosition;
            visual.transform.localScale = localScale;

            var renderer = visual.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }
    }
}
