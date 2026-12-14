// 구역 모양 프리팹을 만든다. 구역마다 길 찾기 지도를 문이 닫힌 모양으로 구워 함께 저장한다.
// 실행: unity command script run --file AgentScripts/ZoneBuilder.cs --entry ZoneBuilder.BuildAllZones --project-path <프로젝트>
//
// 모든 구역의 공통 틀 (가로 W, 세로 D, 단위 m):
//   남쪽 벽 가운데 4m 입구 문(z -0.5, 처음엔 열림) / 북쪽 벽 가운데 4m 출구 문(z D+0.5, 처음엔 닫힘)
//   출구 뒤 폭 4m·길이 6m 통로, 통로 끝(z D+7)이 출구 기준점. 다음 구역이 붙기 전까지 통로 끝은 막혀 있다.
//   입구 기준점은 남쪽 벽 바깥 면(z -1). 다음 구역의 입구 기준점을 앞 구역의 출구 기준점에 맞춰 잇는다.
//   입구 안쪽 3~5m가 시작 감지 상자, 플레이어 시작 자리는 입구 안 1.5m.
using System;
using Colony.Game;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class ZoneBuilder
{
    const string ZonesFolder = "Assets/Game/Zones";
    const float WallHeight = 4f;
    const float DoorWidth = 4f;
    const float CorridorLength = 6f;
    const int IgnoreRaycastLayer = 2;

    // 01 격납고: 1단계의 방(30×20, 기둥 4, 상자 2).
    public static string BuildZone01()
    {
        return BuildZone("Zone01", "격납고", 30f, 20f, room =>
        {
            Box(room, "Pillar NE", new Vector3(7f, 2f, 14f), new Vector3(1.5f, 4f, 1.5f));
            Box(room, "Pillar NW", new Vector3(-7f, 2f, 14f), new Vector3(1.5f, 4f, 1.5f));
            Box(room, "Pillar SE", new Vector3(7f, 2f, 6f), new Vector3(1.5f, 4f, 1.5f));
            Box(room, "Pillar SW", new Vector3(-7f, 2f, 6f), new Vector3(1.5f, 4f, 1.5f));
            Box(room, "Crate North", new Vector3(0f, 0.5f, 14f), new Vector3(2f, 1f, 2f));
            Box(room, "Crate Center", new Vector3(0f, 0.5f, 9f), new Vector3(2f, 1f, 2f));
        },
        spawns: new[]
        {
            new Vector3(-13f, 0f, 18f), new Vector3(13f, 0f, 18f), new Vector3(-13f, 0f, 10f),
            new Vector3(13f, 0f, 10f), new Vector3(-6f, 0f, 18.5f), new Vector3(6f, 0f, 18.5f),
        },
        weaponSpots: new[] { new Vector3(-10f, 0f, 16f), new Vector3(10f, 0f, 16f) });
    }

    // 03 기둥 숲: 28×28, 기둥 12개가 4×3 격자로 서 있어 시야가 자주 끊긴다.
    public static string BuildZone03()
    {
        return BuildZone("Zone03", "기둥 숲", 28f, 28f, room =>
        {
            float[] xs = { -9f, -3f, 3f, 9f };
            float[] zs = { 8f, 14f, 20f };
            foreach (float z in zs)
                foreach (float x in xs)
                    Box(room, $"Pillar {x:0} {z:0}", new Vector3(x, 2f, z), new Vector3(1.5f, 4f, 1.5f));
        },
        spawns: new[]
        {
            new Vector3(-12f, 0f, 26f), new Vector3(12f, 0f, 26f), new Vector3(-6f, 0f, 26f), new Vector3(6f, 0f, 26f),
            new Vector3(0f, 0f, 26f), new Vector3(-12f, 0f, 14f), new Vector3(12f, 0f, 14f),
        },
        weaponSpots: new[] { new Vector3(-12f, 0f, 20f), new Vector3(12f, 0f, 20f) });
    }

    // 02 긴 복도: 폭 12m·길이 44m. 양옆 벽에 움푹한 곳 6개(4×4m)가 있어 적이 숨어 있다가 나온다.
    public static string BuildZone02()
    {
        return BuildZone("Zone02", "긴 복도", 20f, 44f, room =>
        {
            // 양옆 4m 두께의 벽을 세우되, 움푹한 곳(z 8~12, 20~24, 32~36)은 비운다.
            float[,] solid = { { 0f, 8f }, { 12f, 20f }, { 24f, 32f }, { 36f, 44f } };
            for (int i = 0; i < solid.GetLength(0); i++)
            {
                float z0 = solid[i, 0], z1 = solid[i, 1];
                foreach (float x in new[] { -8f, 8f })
                    Box(room, $"Side {x:0} {z0:0}", new Vector3(x, 2f, (z0 + z1) * 0.5f), new Vector3(4f, 4f, z1 - z0));
            }
            Box(room, "Cover 1", new Vector3(0f, 0.6f, 16f), new Vector3(3f, 1.2f, 1f));
            Box(room, "Cover 2", new Vector3(-3f, 0.6f, 28f), new Vector3(2f, 1.2f, 1f));
            Box(room, "Cover 3", new Vector3(3f, 0.6f, 38f), new Vector3(2f, 1.2f, 1f));
        },
        spawns: new[]
        {
            new Vector3(-8f, 0f, 22f), new Vector3(8f, 0f, 22f), new Vector3(-8f, 0f, 34f), new Vector3(8f, 0f, 34f),
            new Vector3(0f, 0f, 41f), new Vector3(-4f, 0f, 41f), new Vector3(4f, 0f, 41f),
        },
        weaponSpots: new[] { new Vector3(-8f, 0f, 10f), new Vector3(8f, 0f, 10f) });
    }

    // 04 L자 정비소: 30×30 방의 남동쪽을 큰 덩어리가 막아 ㄴ자로 꺾이고, 안쪽 모서리에서 벽이 북쪽으로 조금 더 나와
    // 북동쪽에 숨는 곳이 생긴다. 서쪽에 정비대(낮은 상자) 두 개.
    public static string BuildZone04()
    {
        return BuildZone("Zone04", "L자 정비소", 30f, 30f, room =>
        {
            Box(room, "Block", new Vector3(9.5f, 2f, 8.5f), new Vector3(11f, 4f, 17f));
            Box(room, "Inner Corner Wall", new Vector3(4.5f, 2f, 20f), new Vector3(1f, 4f, 6f));
            Box(room, "Bench South", new Vector3(-9f, 0.75f, 9f), new Vector3(3f, 1.5f, 2f));
            Box(room, "Bench North", new Vector3(-9f, 0.75f, 20f), new Vector3(2f, 1.5f, 3f));
        },
        spawns: new[]
        {
            new Vector3(-13f, 0f, 27f), new Vector3(-6f, 0f, 28f), new Vector3(6f, 0f, 28f), new Vector3(12f, 0f, 27f),
            new Vector3(11f, 0f, 20f), new Vector3(-13f, 0f, 15f), new Vector3(-13f, 0f, 4f),
        },
        weaponSpots: new[] { new Vector3(-13f, 0f, 9f), new Vector3(10f, 0f, 25f) });
    }

    // 05 두 층 저장고: 26×26. 동쪽과 서쪽에 높이 2m 단이 있고, 단마다 남쪽에서 오르는 경사로가 있다. 가운데에 상자 더미.
    public static string BuildZone05()
    {
        return BuildZone("Zone05", "두 층 저장고", 26f, 26f, room =>
        {
            foreach (float x in new[] { -9.5f, 9.5f })
            {
                Box(room, $"Deck {x:0}", new Vector3(x, 1f, 16f), new Vector3(7f, 2f, 12f));
                Ramp(room, $"Ramp {x:0}", new Vector3(x, 0f, 4f), new Vector3(x, 2f, 10f), 5f);
            }
            Box(room, "Crates", new Vector3(0f, 0.75f, 14f), new Vector3(3f, 1.5f, 3f));
        },
        spawns: new[]
        {
            new Vector3(-9.5f, 2f, 20f), new Vector3(9.5f, 2f, 20f), new Vector3(-9.5f, 2f, 14f), new Vector3(9.5f, 2f, 14f),
            new Vector3(-3f, 0f, 23f), new Vector3(3f, 0f, 23f), new Vector3(0f, 0f, 20f),
        },
        weaponSpots: new[] { new Vector3(-11f, 2f, 21f), new Vector3(11f, 2f, 21f) });
    }

    // 06 고리 통로: 30×30 방 가운데를 큰 덩어리가 막아, 덩어리를 도는 폭 6~7m의 사각 고리가 된다.
    public static string BuildZone06()
    {
        return BuildZone("Zone06", "고리 통로", 30f, 30f, room =>
        {
            Box(room, "Core", new Vector3(0f, 2f, 15f), new Vector3(18f, 4f, 16f));
        },
        spawns: new[]
        {
            new Vector3(-12f, 0f, 27f), new Vector3(12f, 0f, 27f), new Vector3(0f, 0f, 27f),
            new Vector3(-12f, 0f, 15f), new Vector3(12f, 0f, 15f), new Vector3(-12f, 0f, 4f), new Vector3(12f, 0f, 4f),
        },
        weaponSpots: new[] { new Vector3(-12f, 0f, 22f), new Vector3(12f, 0f, 8f) });
    }

    // 07 구덩이: 30×30 방 가운데(16×14m)가 1.5m 꺼져 있고, 남쪽과 북쪽 가장자리에서 경사로로 내려간다. 둘레는 평평한 길.
    public static string BuildZone07()
    {
        return BuildZone("Zone07", "구덩이", 30f, 30f, room =>
        {
            // 바닥을 구덩이 둘레의 두꺼운 판 넷으로 만든다(판의 옆면이 구덩이 벽이 된다).
            Box(room, "Floor South", new Vector3(0f, -1.5f, 3.5f), new Vector3(32f, 3f, 9f));
            Box(room, "Floor North", new Vector3(0f, -1.5f, 26.5f), new Vector3(32f, 3f, 9f));
            Box(room, "Floor West", new Vector3(-12f, -1.5f, 15f), new Vector3(8f, 3f, 14f));
            Box(room, "Floor East", new Vector3(12f, -1.5f, 15f), new Vector3(8f, 3f, 14f));
            Box(room, "Pit Floor", new Vector3(0f, -2.25f, 15f), new Vector3(16f, 1.5f, 14f));
            Ramp(room, "Ramp South", new Vector3(0f, 0f, 8f), new Vector3(0f, -1.5f, 12f), 4f);
            Ramp(room, "Ramp North", new Vector3(0f, -1.5f, 18f), new Vector3(0f, 0f, 22f), 4f);
        },
        spawns: new[]
        {
            new Vector3(-5f, -1.5f, 15f), new Vector3(5f, -1.5f, 15f), new Vector3(-12f, 0f, 26f), new Vector3(12f, 0f, 26f),
            new Vector3(-12f, 0f, 12f), new Vector3(12f, 0f, 12f), new Vector3(0f, 0f, 27f),
        },
        weaponSpots: new[] { new Vector3(0f, -1.5f, 15f), new Vector3(-13f, 0f, 20f) },
        flatFloor: false);
    }

    // 08 컨테이너 마당: 34×30 마당에 컨테이너(6×2.6×2.5m) 덩어리가 흩어져 있다. 하나는 두 단으로 쌓였다.
    public static string BuildZone08()
    {
        return BuildZone("Zone08", "컨테이너 마당", 34f, 30f, room =>
        {
            var along = new Vector3(6f, 2.6f, 2.5f);
            var across = new Vector3(2.5f, 2.6f, 6f);
            Box(room, "Container 1", new Vector3(-9f, 1.3f, 8f), along);
            Box(room, "Container 1 Top", new Vector3(-9f, 3.9f, 8f), along);
            Box(room, "Container 2", new Vector3(8f, 1.3f, 7f), across);
            Box(room, "Container 3", new Vector3(-3f, 1.3f, 15f), along);
            Box(room, "Container 4", new Vector3(10f, 1.3f, 17f), along);
            Box(room, "Container 5", new Vector3(-11f, 1.3f, 20f), across);
            Box(room, "Container 6", new Vector3(3f, 1.3f, 23f), across);
        },
        spawns: new[]
        {
            new Vector3(-15f, 0f, 27f), new Vector3(15f, 0f, 27f), new Vector3(-6f, 0f, 27f), new Vector3(8f, 0f, 27f),
            new Vector3(15f, 0f, 12f), new Vector3(-15f, 0f, 14f), new Vector3(0f, 0f, 28f), new Vector3(14f, 0f, 23f),
        },
        weaponSpots: new[] { new Vector3(-15f, 0f, 8f), new Vector3(6f, 0f, 15f) });
    }

    // 09 십자 교차로: 30×30 방의 네 모서리를 10×10 덩어리가 막아 폭 10m의 십자가 된다. 가운데에 낮은 상자.
    public static string BuildZone09()
    {
        return BuildZone("Zone09", "십자 교차로", 30f, 30f, room =>
        {
            foreach (float x in new[] { -10f, 10f })
                foreach (float z in new[] { 5f, 25f })
                    Box(room, $"Corner {x:0} {z:0}", new Vector3(x, 2f, z), new Vector3(10f, 4f, 10f));
            Box(room, "Center Crate", new Vector3(0f, 0.6f, 15f), new Vector3(2f, 1.2f, 2f));
        },
        spawns: new[]
        {
            new Vector3(-13f, 0f, 12f), new Vector3(-13f, 0f, 18f), new Vector3(13f, 0f, 12f), new Vector3(13f, 0f, 18f),
            new Vector3(0f, 0f, 27f), new Vector3(-3f, 0f, 27f), new Vector3(3f, 0f, 27f),
        },
        weaponSpots: new[] { new Vector3(-9f, 0f, 15f), new Vector3(9f, 0f, 15f) });
    }

    // 11 다리: 24×34 방의 남쪽·북쪽 끝은 높이 0의 단이고, 가운데 20m는 3m 아래층이다. 폭 3m 다리가 아래층 위를 지나고,
    // 남서쪽과 북동쪽의 경사로로 아래층에 내려갈 수 있다.
    public static string BuildZone11()
    {
        return BuildZone("Zone11", "다리", 24f, 34f, room =>
        {
            Box(room, "Deck South", new Vector3(0f, -2f, 3f), new Vector3(26f, 4f, 8f));
            Box(room, "Deck North", new Vector3(0f, -2f, 31f), new Vector3(26f, 4f, 8f));
            Box(room, "Lower Floor", new Vector3(0f, -3.5f, 17f), new Vector3(26f, 1f, 20f));
            Box(room, "Lower Wall West", new Vector3(-12.5f, -1.5f, 17f), new Vector3(1f, 3f, 20f));
            Box(room, "Lower Wall East", new Vector3(12.5f, -1.5f, 17f), new Vector3(1f, 3f, 20f));
            Box(room, "Bridge", new Vector3(0f, -0.25f, 17f), new Vector3(3f, 0.5f, 20f));
            Ramp(room, "Ramp South West", new Vector3(-9f, 0f, 7f), new Vector3(-9f, -3f, 14.5f), 4f);
            Ramp(room, "Ramp North East", new Vector3(9f, -3f, 19.5f), new Vector3(9f, 0f, 27f), 4f);
        },
        spawns: new[]
        {
            new Vector3(-6f, -3f, 17f), new Vector3(6f, -3f, 17f), new Vector3(-9f, -3f, 23f), new Vector3(9f, -3f, 11f),
            new Vector3(-8f, 0f, 31f), new Vector3(8f, 0f, 31f), new Vector3(0f, 0f, 32f),
        },
        weaponSpots: new[] { new Vector3(-5f, -3f, 21f), new Vector3(5f, -3f, 13f) },
        flatFloor: false);
    }

    // 12 둥지 입구: 30×30 방의 네 모서리를 비스듬한 벽 조각으로 깎아 둥근 방처럼 만들고, 굵은 기둥 셋을 세운다.
    public static string BuildZone12()
    {
        return BuildZone("Zone12", "둥지 입구", 30f, 30f, room =>
        {
            foreach (float x in new[] { -15f, 15f })
                foreach (float z in new[] { 0f, 30f })
                    Part(room, $"Corner {x:0} {z:0}", PrimitiveType.Cube, new Vector3(x, 2f, z), new Vector3(10f, 4f, 10f),
                        new Vector3(0f, 45f, 0f));
            Part(room, "Pillar West", PrimitiveType.Cylinder, new Vector3(-6f, 2f, 13f), new Vector3(3f, 2f, 3f), Vector3.zero);
            Part(room, "Pillar East", PrimitiveType.Cylinder, new Vector3(6f, 2f, 17f), new Vector3(3f, 2f, 3f), Vector3.zero);
            Part(room, "Pillar North", PrimitiveType.Cylinder, new Vector3(0f, 2f, 22f), new Vector3(3f, 2f, 3f), Vector3.zero);
        },
        spawns: new[]
        {
            new Vector3(-10f, 0f, 24f), new Vector3(10f, 0f, 24f), new Vector3(-12f, 0f, 15f), new Vector3(12f, 0f, 15f),
            new Vector3(0f, 0f, 27f), new Vector3(-5f, 0f, 27f), new Vector3(5f, 0f, 27f),
        },
        weaponSpots: new[] { new Vector3(-11f, 0f, 8f), new Vector3(11f, 0f, 20f) });
    }

    // 10 넓은 광장: 36×30, 허리 높이(1.2m)의 낮은 엄폐물만 있어 멀리서 오는 적이 잘 보인다.
    public static string BuildZone10()
    {
        return BuildZone("Zone10", "넓은 광장", 36f, 30f, room =>
        {
            Box(room, "Cover W", new Vector3(-10f, 0.6f, 9f), new Vector3(4f, 1.2f, 1f));
            Box(room, "Cover E", new Vector3(10f, 0.6f, 9f), new Vector3(4f, 1.2f, 1f));
            Box(room, "Cover Center", new Vector3(0f, 0.6f, 15f), new Vector3(6f, 1.2f, 1f));
            Box(room, "Cover NW", new Vector3(-12f, 0.6f, 21f), new Vector3(1f, 1.2f, 4f));
            Box(room, "Cover NE", new Vector3(12f, 0.6f, 21f), new Vector3(1f, 1.2f, 4f));
            Box(room, "Crate North", new Vector3(0f, 0.6f, 23f), new Vector3(2f, 1.2f, 2f));
        },
        spawns: new[]
        {
            new Vector3(-16f, 0f, 28f), new Vector3(16f, 0f, 28f), new Vector3(-8f, 0f, 28.5f), new Vector3(8f, 0f, 28.5f),
            new Vector3(0f, 0f, 28.5f), new Vector3(-16f, 0f, 17f), new Vector3(16f, 0f, 17f),
        },
        weaponSpots: new[] { new Vector3(-15f, 0f, 10f), new Vector3(15f, 0f, 10f) });
    }

    // 지금 있는 구역 모양을 모두 만든다.
    // 둥지 중심(보스전): 34×34의 둥근 방(네 모서리를 10m 비스듬한 덩어리로 막음, 둥지 입구와 같은 방식), 점액을 피할 기둥 넷,
    // 동·서 벽과 북쪽 벽의 둥지 구멍 넷(불러낸 떼 생물이 나오는 곳 = 출현 지점). 무기 자리는 없고 출구는 열리지 않는다.
    // 보스는 (0, 0, 20)에 나온다. 마지막 구역 다음에 붙으므로 RunDirector의 shapes가 아니라 nestCore에 연결한다.
    // 먼저 ArenaBuilder.BuildBossPrefab을 실행해 두어야 한다.
    public static string BuildNestCore()
    {
        var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Boss.prefab").GetComponent<EnemyBoss>();
        var bossTuning = AssetDatabase.LoadAssetAtPath<BossTuning>("Assets/Game/Tuning/Boss.asset");
        return BuildZone("NestCore", "둥지 중심", 34f, 34f, room =>
        {
            foreach (float x in new[] { -17f, 17f })
                foreach (float z in new[] { 0f, 34f })
                    Part(room, $"Corner {x:0} {z:0}", PrimitiveType.Cube, new Vector3(x, 2f, z), new Vector3(10f, 4f, 10f),
                        new Vector3(0f, 45f, 0f));
            Part(room, "Pillar SW", PrimitiveType.Cylinder, new Vector3(-7f, 2f, 12f), new Vector3(2.5f, 2f, 2.5f), Vector3.zero);
            Part(room, "Pillar SE", PrimitiveType.Cylinder, new Vector3(7f, 2f, 12f), new Vector3(2.5f, 2f, 2.5f), Vector3.zero);
            Part(room, "Pillar NW", PrimitiveType.Cylinder, new Vector3(-10f, 2f, 25f), new Vector3(2.5f, 2f, 2.5f), Vector3.zero);
            Part(room, "Pillar NE", PrimitiveType.Cylinder, new Vector3(10f, 2f, 25f), new Vector3(2.5f, 2f, 2.5f), Vector3.zero);
            Part(room, "Nest Hole W", PrimitiveType.Sphere, new Vector3(-17.4f, 1.3f, 22f), new Vector3(1.6f, 2.6f, 2.6f), Vector3.zero);
            Part(room, "Nest Hole E", PrimitiveType.Sphere, new Vector3(17.4f, 1.3f, 22f), new Vector3(1.6f, 2.6f, 2.6f), Vector3.zero);
            Part(room, "Nest Hole NW", PrimitiveType.Sphere, new Vector3(-8f, 1.3f, 34.4f), new Vector3(2.6f, 2.6f, 1.6f), Vector3.zero);
            Part(room, "Nest Hole NE", PrimitiveType.Sphere, new Vector3(8f, 1.3f, 34.4f), new Vector3(2.6f, 2.6f, 1.6f), Vector3.zero);
        },
        spawns: new[] { new Vector3(-15f, 0f, 22f), new Vector3(15f, 0f, 22f), new Vector3(-8f, 0f, 32f), new Vector3(8f, 0f, 32f) },
        weaponSpots: new Vector3[0],
        beforeSave: (root, layout) =>
        {
            var fight = root.AddComponent<BossFight>();
            var so = new SerializedObject(fight);
            so.FindProperty("bossPrefab").objectReferenceValue = bossPrefab;
            so.FindProperty("tuning").objectReferenceValue = bossTuning;
            so.FindProperty("bossSpawn").objectReferenceValue = Point(root.transform, "Boss Spawn", new Vector3(0f, 0f, 20f));
            var holes = so.FindProperty("nestHoles");
            holes.arraySize = layout.SpawnPoints.Length;
            for (int i = 0; i < layout.SpawnPoints.Length; i++) holes.GetArrayElementAtIndex(i).objectReferenceValue = layout.SpawnPoints[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        });
    }

    public static string BuildAllZones()
    {
        return string.Join("\n", BuildZone01(), BuildZone02(), BuildZone03(), BuildZone04(), BuildZone05(), BuildZone06(),
            BuildZone07(), BuildZone08(), BuildZone09(), BuildZone10(), BuildZone11(), BuildZone12());
    }

    // 공통 틀을 만들고, interior로 안쪽 모양을 더한 뒤, 지도를 굽고 프리팹으로 저장한다.
    // flatFloor가 false면 평평한 바닥을 깔지 않는다(꺼진 바닥이나 아래층이 있는 모양은 interior가 바닥을 만든다).
    // beforeSave는 프리팹으로 저장하기 직전에 부른다(둥지 중심이 보스전을 붙인다).
    static string BuildZone(string file, string title, float width, float depth, Action<Transform> interior,
        Vector3[] spawns, Vector3[] weaponSpots, bool flatFloor = true, Action<GameObject, ZoneLayout> beforeSave = null)
    {
        var root = new GameObject(file + " " + title);
        var shape = new GameObject("Shape").transform;
        shape.SetParent(root.transform, false);
        float half = width * 0.5f;

        // 바닥(문 아래까지), 둘레 벽(남·북은 가운데 문 자리를 비움)
        if (flatFloor) Box(shape, "Floor", new Vector3(0f, -0.5f, depth * 0.5f), new Vector3(width + 2f, 1f, depth + 2f));
        WallWithDoorGap(shape, "Wall South", -0.5f, half);
        WallWithDoorGap(shape, "Wall North", depth + 0.5f, half);
        Box(shape, "Wall East", new Vector3(half + 0.5f, WallHeight * 0.5f, depth * 0.5f), new Vector3(1f, WallHeight, depth + 2f));
        Box(shape, "Wall West", new Vector3(-half - 0.5f, WallHeight * 0.5f, depth * 0.5f), new Vector3(1f, WallHeight, depth + 2f));

        // 출구 뒤 통로와 그 끝을 막는 판
        float corridorStart = depth + 1f;
        float corridorMid = corridorStart + CorridorLength * 0.5f;
        Box(shape, "Corridor Floor", new Vector3(0f, -0.5f, corridorMid), new Vector3(DoorWidth + 2f, 1f, CorridorLength));
        Box(shape, "Corridor Wall East", new Vector3(DoorWidth * 0.5f + 0.5f, WallHeight * 0.5f, corridorMid), new Vector3(1f, WallHeight, CorridorLength));
        Box(shape, "Corridor Wall West", new Vector3(-DoorWidth * 0.5f - 0.5f, WallHeight * 0.5f, corridorMid), new Vector3(1f, WallHeight, CorridorLength));
        var cap = Box(root.transform, "Corridor Cap", new Vector3(0f, WallHeight * 0.5f, corridorStart + CorridorLength), new Vector3(DoorWidth, WallHeight, 0.3f));
        cap.gameObject.isStatic = false;      // 다음 구역이 붙으면 끈다

        interior(shape);

        var entryDoor = MakeDoor(root.transform, "Entry Door", new Vector3(0f, 0f, -0.5f), startOpen: true);
        var exitDoor = MakeDoor(root.transform, "Exit Door", new Vector3(0f, 0f, depth + 0.5f), startOpen: false);

        var trigger = Point(root.transform, "Start Trigger", new Vector3(0f, 2f, 4f));
        trigger.gameObject.layer = IgnoreRaycastLayer;
        var box = trigger.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(width, 4f, 2f);
        box.isTrigger = true;
        var startTrigger = trigger.gameObject.AddComponent<ZoneTrigger>();

        // 길 찾기 지도: 문이 닫힌 모양 그대로, 감지 상자·플레이어·적은 빼고 굽는다.
        var surface = root.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~((1 << IgnoreRaycastLayer) | Layer("Player") | Layer("Enemy"));
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        EnsureFolder(ZonesFolder);
        string navPath = ZonesFolder + "/" + file + "-NavMesh.asset";
        AssetDatabase.DeleteAsset(navPath);
        AssetDatabase.CreateAsset(surface.navMeshData, navPath);
        int triangles = NavMesh.CalculateTriangulation().indices.Length / 3;

        var encounter = root.AddComponent<ZoneEncounter>();
        var layout = root.AddComponent<ZoneLayout>();
        var so = new SerializedObject(layout);
        so.FindProperty("entry").objectReferenceValue = Point(root.transform, "Entry", new Vector3(0f, 0f, -1f));
        so.FindProperty("exit").objectReferenceValue = Point(root.transform, "Exit", new Vector3(0f, 0f, corridorStart + CorridorLength));
        so.FindProperty("entryDoor").objectReferenceValue = entryDoor;
        so.FindProperty("exitDoor").objectReferenceValue = exitDoor;
        so.FindProperty("startTrigger").objectReferenceValue = startTrigger;
        SetPoints(so.FindProperty("spawnPoints"), root.transform, "Spawn", spawns);
        SetPoints(so.FindProperty("weaponSpots"), root.transform, "Weapon Spot", weaponSpots);
        so.FindProperty("playerStart").objectReferenceValue = Point(root.transform, "Player Start", new Vector3(0f, 0.05f, 1.5f));
        so.FindProperty("encounter").objectReferenceValue = encounter;
        so.FindProperty("corridorCap").objectReferenceValue = cap.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();
        beforeSave?.Invoke(root, layout);

        string prefabPath = ZonesFolder + "/" + file + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        NavMesh.RemoveAllNavMeshData();
        AssetDatabase.SaveAssets();
        return $"{prefabPath} ({title}, {width}×{depth}m, 길 찾기 삼각형 {triangles}, 출현 {spawns.Length}, 무기 자리 {weaponSpots.Length})";
    }

    static void WallWithDoorGap(Transform parent, string name, float z, float half)
    {
        float segment = half - DoorWidth * 0.5f + 1f;   // 벽 끝(모서리 1m 포함)부터 문 가장자리까지
        float center = DoorWidth * 0.5f + segment * 0.5f;
        Box(parent, name + " W", new Vector3(-center, WallHeight * 0.5f, z), new Vector3(segment, WallHeight, 1f));
        Box(parent, name + " E", new Vector3(center, WallHeight * 0.5f, z), new Vector3(segment, WallHeight, 1f));
    }

    static Door MakeDoor(Transform parent, string name, Vector3 position, bool startOpen)
    {
        var frame = new GameObject(name).transform;
        frame.SetParent(parent, false);
        frame.localPosition = position;
        var panel = Box(frame, "Panel", new Vector3(0f, WallHeight * 0.5f, 0f), new Vector3(DoorWidth, WallHeight, 0.3f));
        panel.GetComponent<Renderer>().sharedMaterial = DoorMaterial();
        panel.gameObject.isStatic = false;   // 움직이는 문짝
        var door = frame.gameObject.AddComponent<Door>();
        var so = new SerializedObject(door);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("startOpen").boolValue = startOpen;
        so.ApplyModifiedPropertiesWithoutUndo();
        return door;
    }

    static Material DoorMaterial()
    {
        const string path = "Assets/Game/Materials/Door.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.55f, 0.45f, 0.2f) };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void SetPoints(SerializedProperty list, Transform parent, string name, Vector3[] positions)
    {
        list.arraySize = positions.Length;
        for (int i = 0; i < positions.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = Point(parent, name + " " + (i + 1), positions[i]);
    }

    static Transform Point(Transform parent, string name, Vector3 position)
    {
        var point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.localPosition = position;
        return point;
    }

    static Transform Box(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        box.isStatic = true;
        return box.transform;
    }

    // from에서 to까지 오르내리는 폭 width의 경사로(남북 방향). 윗면이 두 점을 잇도록 판의 두께만큼 내려 놓는다.
    static void Ramp(Transform parent, string name, Vector3 from, Vector3 to, float width)
    {
        const float thickness = 0.3f;
        Vector3 run = to - from;
        float length = run.magnitude;
        float pitch = -Mathf.Atan2(run.y, run.z) * Mathf.Rad2Deg;   // +z 쪽이 올라가면 음수
        var rotation = Quaternion.Euler(pitch, 0f, 0f);
        Vector3 center = (from + to) * 0.5f - rotation * Vector3.up * (thickness * 0.5f);
        var ramp = Box(parent, name, center, new Vector3(width, thickness, length));
        ramp.localRotation = rotation;
    }

    // 회전하거나 상자가 아닌 모양(비스듬한 벽 조각, 둥근 기둥).
    static void Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Vector3 euler)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.transform.localEulerAngles = euler;
        part.isStatic = true;
    }

    static int Layer(string name)
    {
        int index = LayerMask.NameToLayer(name);
        return index < 0 ? 0 : 1 << index;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
