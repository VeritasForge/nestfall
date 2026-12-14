// 겉모습 입히기: 구역 프리팹(12종 + 둥지 중심)과 수송선 장면의 상자에 크기에 맞는 UV 메시(BoxUv)와 재질을 입히고,
// 구역에는 벽 위 띠와 천장을 더한다(천장 6m — 두 층 저장고의 위층에서도 머리가 닿지 않게, 통로 천장 4m).
// 방마다 비상등·작업등, 소품(상자·배럴·전선·환기구), 천장 배관, 둥지 덮개, 바닥 증기도 놓는다(ZoneDressing이 깊이별 분위기로 켜고 끈다).
// 방의 충돌과 길 찾기는 바꾸지 않는다(천장·벽 띠는 굽기 뒤에 더하며 걷는 곳에 닿지 않고, 소품·덮개에는 충돌체가 없다).
// ZoneBuilder로 구역을 다시 만들면 이것도 다시 돌려야 한다(ZoneBuilder → DressingBuilder → RunBuilder → ShipBuilder 순).
// 실행: unity command script run --file AgentScripts/DressingBuilder.cs --entry DressingBuilder.DressAll --project-path <프로젝트>
using System.Collections.Generic;
using Colony.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class DressingBuilder
{
    const string MaterialsFolder = "Assets/Game/Art/Materials";
    const string TexturesFolder = "Assets/Game/Art/Textures";
    const string MeshesPath = "Assets/Game/Art/BoxMeshes.asset";
    const string ShipScenePath = "Assets/Game/Scenes/Ship.unity";
    const string RunScenePath = "Assets/Game/Scenes/Run.unity";
    const float TileMeters = 2f;
    const float WallHeight = 4f;
    const float CeilingHeight = 6f;
    const float CorridorCeiling = 4f;
    const float Slab = 0.3f;
    const string ModelsFolder = "Assets/Game/Art/Models";
    const float LampHeight = 3.4f;
    const float DoorHalf = 2f;
    const float KeepOut = 2f;          // 출현 지점·무기 자리·시작 자리·문에서 이만큼은 비운다
    const int MaxProps = 12;

    static readonly string[] Zones =
    {
        "Zone01", "Zone02", "Zone03", "Zone04", "Zone05", "Zone06", "Zone07", "Zone08", "Zone09", "Zone10", "Zone11", "Zone12", "NestCore",
    };

    // 재질 이름 → (텍스처 묶음, 색 곱, 금속성, 매끄러움)
    static readonly Dictionary<string, (string set, Color tint, float metallic, float smoothness)> Recipes =
        new Dictionary<string, (string, Color, float, float)>
        {
            // 금속성은 낮게: 실내라 비칠 하늘이 없어(판 장면은 반사를 끈다) 금속성이 높으면 조명이 닿지 않는 곳이 새까매진다.
            { "Floor", ("MetalWalkway010", new Color(1.3f, 1.3f, 1.35f), 0.25f, 0.35f) },
            { "Walkway", ("MetalWalkway014", Color.white, 0.3f, 0.3f) },
            { "Hull", ("Metal063", new Color(0.8f, 0.82f, 0.85f), 0.3f, 0.4f) },
            { "Ceiling", ("Metal063", new Color(0.45f, 0.46f, 0.5f), 0.3f, 0.3f) },
            { "Concrete", ("Concrete034", new Color(0.75f, 0.75f, 0.75f), 0f, 0.15f) },
            { "Rust", ("Rust009", Color.white, 0.2f, 0.25f) },
            { "Door", ("MetalPlates017A", new Color(0.85f, 0.75f, 0.55f), 0.35f, 0.4f) },
            { "Danger", ("PaintedMetal017", Color.white, 0.2f, 0.3f) },
            { "Nest", (null, new Color(0.16f, 0.07f, 0.2f), 0f, 0.6f) },   // 둥지(임시): 텍스처 없이 짙은 보라에 빛(4단계 Task 12에서 실제 재질)
        };

    public static string DressAll()
    {
        return DressZones() + "\n" + DressShip();
    }

    public static string DressZones()
    {
        var meshes = new MeshLibrary();
        var lines = new List<string>();
        foreach (var name in Zones)
        {
            string path = $"Assets/Game/Zones/{name}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var old = root.transform.Find("Dressing");
            if (old != null) Object.DestroyImmediate(old.gameObject);   // 다시 돌리면 꾸밈을 새로 만든다
            AddCeiling(root.transform);
            int boxes = Dress(root.transform, meshes);
            string decor = Decorate(root, name);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            lines.Add($"{name}: 상자 {boxes}, {decor}");
        }
        meshes.Save();
        AssetDatabase.SaveAssets();
        return string.Join(", ", lines) + $" (메시 {meshes.Count}종)";
    }

    public static string DressShip()
    {
        var meshes = new MeshLibrary();
        var scene = EditorSceneManager.OpenScene(ShipScenePath, OpenSceneMode.Single);
        int boxes = 0;
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "Ship Room") boxes += Dress(root.transform, meshes);
        meshes.Save();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"Ship: 상자 {boxes}";
    }

    // 상자(기본 Cube 메시)마다 크기에 맞는 메시와 이름에 맞는 재질을 입힌다. 그 밖의 도형(원기둥 등)은 재질만.
    static int Dress(Transform root, MeshLibrary meshes)
    {
        int boxes = 0;
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;
            string material = MaterialFor(renderer.transform);
            if (material == null) continue;
            if (filter.sharedMesh.name == "Cube" || filter.sharedMesh.name.StartsWith("BoxUv"))
            {
                filter.sharedMesh = meshes.Get(renderer.transform.lossyScale);
                boxes++;
            }
            renderer.sharedMaterial = Material(material);
        }
        return boxes;
    }

    // 이름으로 재질을 고른다. 고르지 않는 것(빛기둥, 화면, 표시 등)은 null.
    static string MaterialFor(Transform part)
    {
        string name = part.name;
        if (name == "Corridor Cap") return "Danger";
        if (name == "Panel" && part.parent != null && part.parent.name.EndsWith("Door")) return "Door";
        if (name.StartsWith("Ceiling")) return "Ceiling";
        if (name.StartsWith("Upper ")) return "Hull";
        if (name.Contains("Deck") || name.Contains("Bridge") || name.Contains("Ramp")) return "Walkway";
        if (name.StartsWith("Pit Floor") || name.StartsWith("Lower")) return "Concrete";
        if (name.Contains("Floor")) return "Floor";
        if (name.Contains("Wall")) return "Hull";
        if (name.StartsWith("Nest Hole")) return "Nest";
        if (name.StartsWith("Pillar") || name.StartsWith("Corner") || name.StartsWith("Column") || name.StartsWith("Block")
            || name.StartsWith("Side") || name == "Core") return "Concrete";
        if (name.Contains("Crate") || name.StartsWith("Cover") || name.StartsWith("Container") || name.StartsWith("Bench")) return "Rust";
        if (name == "Body" || name == "Shell") return "Hull";      // 수송선의 단말기 몸통, 강하정 껍데기
        return null;
    }

    // 둘레 벽 위(4m → 6m)의 띠와 방 천장(6m), 통로 천장(4m). 방 크기는 둘레 벽의 자리에서 읽는다.
    static void AddCeiling(Transform root)
    {
        var shape = root.Find("Shape");
        if (shape == null || shape.Find("Ceiling") != null) return;
        var east = shape.Find("Wall East");
        var west = shape.Find("Wall West");
        float half = east.localPosition.x - 0.5f;
        float depth = east.localScale.z - 2f;
        float outer = half * 2f + 2f;
        float band = CeilingHeight - WallHeight;
        float bandY = WallHeight + band * 0.5f;
        Box(shape, "Upper Wall South", new Vector3(0f, bandY, -0.5f), new Vector3(outer, band, 1f));
        Box(shape, "Upper Wall North", new Vector3(0f, bandY, depth + 0.5f), new Vector3(outer, band, 1f));
        Box(shape, "Upper Wall East", new Vector3(east.localPosition.x, bandY, depth * 0.5f), new Vector3(1f, band, depth + 2f));
        Box(shape, "Upper Wall West", new Vector3(west.localPosition.x, bandY, depth * 0.5f), new Vector3(1f, band, depth + 2f));
        Box(shape, "Ceiling", new Vector3(0f, CeilingHeight + Slab * 0.5f, depth * 0.5f), new Vector3(outer, Slab, depth + 2f));
        var corridorEast = shape.Find("Corridor Wall East");
        if (corridorEast != null)
        {
            float width = corridorEast.localPosition.x * 2f + 1f;
            Box(shape, "Ceiling Corridor", new Vector3(0f, CorridorCeiling + Slab * 0.5f, corridorEast.localPosition.z),
                new Vector3(width, Slab, corridorEast.localScale.z));
        }
    }

    // ── 꾸밈: 조명, 소품, 배관, 둥지 덮개, 증기 ──

    // 방 안의 모양: 바닥(높이를 읽는다), 가로막는 것(소품이 겹치지 않게), 비워 둘 자리.
    sealed class Room
    {
        public float Half, Depth;
        public readonly List<Bounds> Walkable = new List<Bounds>();
        public readonly List<Bounds> Blockers = new List<Bounds>();
        public readonly List<Vector3> Keep = new List<Vector3>();

        public float FloorAt(float x, float z)
        {
            float top = float.NaN;
            foreach (var floor in Walkable)
                if (x > floor.min.x + 0.05f && x < floor.max.x - 0.05f && z > floor.min.z + 0.05f && z < floor.max.z - 0.05f)
                    top = float.IsNaN(top) ? floor.max.y : Mathf.Max(top, floor.max.y);
            return top;
        }

        public bool Free(Bounds box)
        {
            foreach (var point in Keep)
                if (new Vector2(point.x - box.center.x, point.z - box.center.z).magnitude < KeepOut + box.extents.x) return false;
            if (Mathf.Abs(box.center.x) < DoorHalf + 1.5f && (box.center.z < 2.5f || box.center.z > Depth - 2.5f)) return false;
            foreach (var blocker in Blockers) if (blocker.Intersects(box)) return false;
            foreach (var floor in Walkable) if (floor.max.y > box.min.y + 0.05f && floor.Intersects(box)) return false;   // 옆의 더 높은 바닥
            return true;
        }

        // 긴 벽(side: +1 동쪽, -1 서쪽)을 따라 z 가까이에서 벽 앞 0.6m가 막히지 않은 곳(구석 덩어리 속이 아닌 곳)을 찾는다.
        public float FreeAlongWall(float side, float z, float height)
        {
            for (int step = 0; step <= Depth * 2f; step++)
            {
                float candidate = z + (step % 2 == 0 ? step / 2 : -(step + 1) / 2);
                if (candidate < 1f || candidate > Depth - 1f) continue;
                var point = new Vector3(side * (Half - 0.6f), height, candidate);
                bool blocked = false;
                foreach (var blocker in Blockers) if (blocker.Contains(point)) blocked = true;
                foreach (var floor in Walkable) if (floor.Contains(point)) blocked = true;
                if (!blocked) return candidate;
            }
            return z;
        }
    }

    static Room ReadRoom(GameObject root)
    {
        var shape = root.transform.Find("Shape");
        var east = shape.Find("Wall East");
        var room = new Room { Half = east.localPosition.x - 0.5f, Depth = east.localScale.z - 2f };
        foreach (var renderer in shape.GetComponentsInChildren<MeshRenderer>(true))
        {
            string name = renderer.name;
            if (name.StartsWith("Corridor") || name.StartsWith("Ceiling") || name.StartsWith("Upper ")) continue;
            if (name.Contains("Floor") || name.Contains("Deck") || name.Contains("Bridge")) room.Walkable.Add(renderer.bounds);
            else if (name.StartsWith("Wall ")) continue;
            else room.Blockers.Add(renderer.bounds);   // 기둥, 상자, 경사로, 아래층 벽, 구석 덩어리, 둥지 구멍 …
        }
        var layout = root.GetComponent<ZoneLayout>();
        foreach (var point in layout.SpawnPoints) room.Keep.Add(point.position);
        foreach (var point in layout.WeaponSpots) room.Keep.Add(point.position);
        room.Keep.Add(layout.PlayerStart.position);
        room.Keep.Add(layout.Entry.position);
        room.Keep.Add(layout.Exit.position);
        var boss = root.transform.Find("Boss Spawn");
        if (boss != null) room.Keep.Add(boss.position);
        return room;
    }

    static string Decorate(GameObject root, string zoneName)
    {
        var room = ReadRoom(root);
        var dressing = new GameObject("Dressing").transform;
        dressing.SetParent(root.transform, false);
        var random = new System.Random(StableHash(zoneName));
        var emergency = new List<Light>();
        var work = new List<Light>();
        var steam = new List<ParticleSystem>();

        // 비상등: 긴 두 벽에 둘씩(빨강, 깜빡임은 ZoneDressing이). 작업등: 천장에 2×2(흰색, 아래로).
        var lights = Group(dressing, "Lights");
        foreach (float side in new[] { 1f, -1f })
            foreach (float t in new[] { 0.25f, 0.75f })
            {
                var normal = new Vector3(-side, 0f, 0f);
                var at = new Vector3(side * room.Half, LampHeight, room.FreeAlongWall(side, room.Depth * t, LampHeight));
                Model("Prop_Light_Small", lights, at + normal * 0.02f, WallMount(normal, Vector3.forward));
                emergency.Add(Lamp(lights, "Emergency Light", at + normal * 0.6f, Quaternion.identity, LightType.Point,
                    new Color(1f, 0.12f, 0.05f), 9f));
            }
        foreach (float sx in new[] { -0.5f, 0.5f })
            foreach (float t in new[] { 0.25f, 0.75f })
            {
                var at = new Vector3(sx * room.Half, CeilingHeight, room.Depth * t);
                Model("Prop_Light_Wide", lights, at - Vector3.up * 0.02f, WallMount(Vector3.down, Vector3.forward));
                var spot = Lamp(lights, "Work Light", at - Vector3.up * 0.3f, Quaternion.Euler(90f, 0f, 0f), LightType.Spot,
                    new Color(1f, 0.95f, 0.88f), 14f);
                spot.spotAngle = 130f;
                spot.innerSpotAngle = 70f;
                work.Add(spot);
            }

        // 소품: 벽을 따라 3m마다 자리를 보고, 비워 둘 자리와 가로막는 것을 피해 최대 12개. 처음 둘은 증기가 오르는 바닥 환기구.
        var props = Group(dressing, "Props");
        var spots = new List<(Vector3 at, Vector3 normal, Vector3 along)>();
        for (float z = 3f; z <= room.Depth - 3f; z += 3f)
        {
            spots.Add((new Vector3(room.Half - 0.8f, 0f, z), Vector3.left, Vector3.forward));
            spots.Add((new Vector3(-room.Half + 0.8f, 0f, z), Vector3.right, Vector3.forward));
        }
        for (float x = -room.Half + 3f; x <= room.Half - 3f; x += 3f)
        {
            spots.Add((new Vector3(x, 0f, 0.8f), Vector3.forward, Vector3.right));
            spots.Add((new Vector3(x, 0f, room.Depth - 0.8f), Vector3.back, Vector3.right));
        }
        Shuffle(spots, random);
        int placed = 0;
        foreach (var spot in spots)
        {
            if (placed >= MaxProps) break;
            float floor = room.FloorAt(spot.at.x, spot.at.z);
            if (float.IsNaN(floor)) continue;
            var at = new Vector3(spot.at.x, floor, spot.at.z);
            if (!room.Free(new Bounds(at + Vector3.up * 0.7f, new Vector3(1.4f, 1.3f, 1.4f)))) continue;
            string kind = placed < 2 ? "Prop_Vent_Small" : Pick(random);
            var yaw = Quaternion.Euler(0f, random.Next(4) * 90f + (float)(random.NextDouble() * 16.0 - 8.0), 0f);
            if (kind == "Prop_Vent_Wide")
            {
                var wall = at + spot.normal * -0.76f;
                Model(kind, props, new Vector3(wall.x, floor + 0.35f, wall.z), WallMount(spot.normal, spot.along));
            }
            else
            {
                var model = Model(kind, props, at, kind == "Prop_Vent_Small" ? Quaternion.LookRotation(spot.along) : yaw);
                SitOn(model, floor + (kind == "Prop_Vent_Small" ? 0.01f : 0f));
                if (kind == "Prop_Vent_Small") steam.Add(Steam(props, at + Vector3.up * 0.05f));
            }
            placed++;
        }

        // 배관: 긴 두 벽의 천장 가까이에 두 줄씩(Poly Haven 곧은 관을 4m 남짓으로 늘려 이어 놓는다).
        PipeRuns(Group(dressing, "Pipes"), room);

        // 둥지 덮개: 긴 벽 6, 먼 구석 2, 천장 4. 입구에서 먼 것부터 켜진다(덮임 비율만큼). 셋은 빛을 낸다.
        var nest = Group(dressing, "Nest");
        var growth = new List<(GameObject blob, float distance)>();
        var entry = root.GetComponent<ZoneLayout>().Entry.position;
        foreach (float side in new[] { 1f, -1f })
            foreach (float t in new[] { 0.2f, 0.5f, 0.8f })
                growth.Add(Blob(nest, new Vector3(side * room.Half, 1.5f + (float)random.NextDouble() * 3f, room.FreeAlongWall(side, room.Depth * t, 2.5f)),
                    new Vector3(0.9f, 2f + (float)random.NextDouble() * 1.5f, 3f + (float)random.NextDouble() * 2f), entry, false));
        foreach (float side in new[] { 1f, -1f })
            growth.Add(Blob(nest, new Vector3(side * room.Half, 3f, room.Depth), new Vector3(3.5f, 7f, 3.5f), entry, true));
        foreach (float sx in new[] { -0.2f, 0.2f })
            foreach (float t in new[] { 0.5f, 0.92f })
                growth.Add(Blob(nest, new Vector3(sx * room.Half, CeilingHeight, room.Depth * t), new Vector3(5f, 0.8f, 4f), entry, t > 0.9f && sx < 0f));
        growth.Sort((a, b) => b.distance.CompareTo(a.distance));

        var zoneDressing = root.GetComponent<ZoneDressing>();
        if (zoneDressing == null) zoneDressing = root.AddComponent<ZoneDressing>();
        var so = new SerializedObject(zoneDressing);
        SetArray(so.FindProperty("emergencyLights"), emergency);
        SetArray(so.FindProperty("workLights"), work);
        SetArray(so.FindProperty("nestGrowth"), growth.ConvertAll(g => g.blob));
        SetArray(so.FindProperty("steam"), steam);
        so.ApplyModifiedPropertiesWithoutUndo();
        int lightCount = root.GetComponentsInChildren<Light>(true).Length;
        return $"소품 {placed}, 조명 {lightCount}, 덮개 {growth.Count}";
    }

    static readonly (string kind, int weight)[] PropKinds =
    {
        ("Prop_Crate3", 3), ("Prop_Crate4", 2), ("Prop_Barrel_Large", 3), ("Prop_Cable_1", 2), ("Prop_Vent_Wide", 1),
    };

    static string Pick(System.Random random)
    {
        int total = 0;
        foreach (var kind in PropKinds) total += kind.weight;
        int roll = random.Next(total);
        foreach (var kind in PropKinds)
        {
            if (roll < kind.weight) return kind.kind;
            roll -= kind.weight;
        }
        return PropKinds[0].kind;
    }

    static void Shuffle<T>(List<T> list, System.Random random)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    static int StableHash(string text)
    {
        int hash = 17;
        foreach (char c in text) hash = unchecked(hash * 31 + c);
        return hash;
    }

    static Transform Group(Transform parent, string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    // 벽(또는 천장)에 붙이는 납작한 모델의 방향: 모델의 위(+Y)가 방 쪽(normal), 긴 축(+X)이 벽을 따라(along).
    static Quaternion WallMount(Vector3 normal, Vector3 along) => Quaternion.LookRotation(Vector3.Cross(along, normal), normal);

    static GameObject Model(string name, Transform parent, Vector3 position, Quaternion rotation)
    {
        string folder = name.StartsWith("Prop_") ? "MegaKit" : "Pipes";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsFolder}/{folder}/{name}.fbx");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        model.transform.SetPositionAndRotation(position, rotation);
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true)) renderer.shadowCastingMode = ShadowCastingMode.Off;
        return model;
    }

    // 모델의 바닥이 floor 높이에 닿게 올리거나 내린다.
    static void SitOn(GameObject model, float floor)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        model.transform.position += Vector3.up * (floor - bounds.min.y);
    }

    static Light Lamp(Transform parent, string name, Vector3 position, Quaternion rotation, LightType type, Color color, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);
        var light = go.AddComponent<Light>();
        light.type = type;
        light.color = color;
        light.range = range;
        light.intensity = 1f;
        light.shadows = LightShadows.None;
        light.lightmapBakeType = LightmapBakeType.Realtime;
        return light;
    }

    static (GameObject, float) Blob(Transform parent, Vector3 position, Vector3 scale, Vector3 entry, bool glows)
    {
        var blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        blob.name = "Nest Growth";
        Object.DestroyImmediate(blob.GetComponent<Collider>());
        blob.transform.SetParent(parent, false);
        blob.transform.position = position;
        blob.transform.localScale = scale;
        var renderer = blob.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = Material("Nest");
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        if (glows)
        {
            var light = Lamp(blob.transform, "Nest Light", position + Vector3.up * 0.5f, Quaternion.identity, LightType.Point,
                new Color(0.45f, 0.25f, 0.95f), 10f);
            light.intensity = 8f;
            light.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        }
        blob.SetActive(false);   // 분위기가 켠다
        return (blob, new Vector2(position.x - entry.x, position.z - entry.z).magnitude);
    }

    static void SetArray<T>(SerializedProperty list, List<T> items) where T : Object
    {
        list.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    // 바닥 틈 증기: 부드러운 점 하나를 천천히 올려 퍼뜨린다(Task 4에서 연기 텍스처로 바꾼다).
    static ParticleSystem Steam(Transform parent, Vector3 position)
    {
        var go = new GameObject("Steam");
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(-90f, 0f, 0f));
        var steam = go.AddComponent<ParticleSystem>();
        var main = steam.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = 2.6f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.75f, 0.75f, 0.78f, 0.22f);
        main.maxParticles = 40;
        main.gravityModifier = -0.03f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = steam.emission;
        emission.rateOverTime = 7f;
        var shape = steam.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = 0.25f;
        var size = steam.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
        var color = steam.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = SteamMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return steam;
    }

    static Material SteamMaterial()
    {
        const string path = "Assets/Game/Art/Materials/Steam.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        material.SetTexture("_BaseMap", SoftDot());
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // 가운데가 진하고 가장자리로 갈수록 투명한 흰 점(64×64). 증기와 효과가 함께 쓴다.
    static Texture2D SoftDot()
    {
        const string path = TexturesFolder + "/Effects/SoftDot.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder(TexturesFolder + "/Effects")) AssetDatabase.CreateFolder(TexturesFolder, "Effects");
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
            }
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // 긴 두 벽을 따라 천장 아래 두 줄씩 놓는 배관. 모델 파일 안의 곧은 관(1.95m) 메시를 그대로 가리키고 길이 방향으로 늘린다
    // (합친 메시를 따로 저장하면 구역마다 수 MB라 저장소가 무거워진다). 같은 재질이라 한꺼번에 그려진다.
    static void PipeRuns(Transform parent, Room room)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsFolder}/Pipes/modular_industrial_pipes_01_1k.fbx");
        var piece = model.transform.Find("modular_industrial_pipes_01_pipe02");
        var source = piece.GetComponent<MeshFilter>().sharedMesh;
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Materials/Props/Pipe01.mat");
        var scale = piece.lossyScale;
        float length = source.bounds.size.z * scale.z;
        int count = Mathf.Max(1, Mathf.RoundToInt(room.Depth / (length * 2f)));
        var pieceScale = new Vector3(scale.x, scale.y, scale.z * room.Depth / (count * length));
        var offset = Vector3.Scale(source.bounds.center, pieceScale);
        foreach (float side in new[] { 1f, -1f })
            foreach (var (inset, drop) in new[] { (0.3f, 0.45f), (0.62f, 0.7f) })
                for (int i = 0; i < count; i++)
                {
                    var pipe = new GameObject("Pipe");
                    pipe.transform.SetParent(parent, false);
                    pipe.transform.localPosition = new Vector3(side * (room.Half - inset), CeilingHeight - drop, (i + 0.5f) * room.Depth / count) - offset;
                    pipe.transform.localScale = pieceScale;
                    pipe.AddComponent<MeshFilter>().sharedMesh = source;
                    var renderer = pipe.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
    }

    static void Box(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        box.isStatic = true;
    }

    static Material Material(string name)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var recipe = Recipes[name];
        if (material == null)
        {
            if (!AssetDatabase.IsValidFolder(MaterialsFolder)) AssetDatabase.CreateFolder("Assets/Game/Art", "Materials");
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        string set = recipe.set;
        if (set == null)
        {
            material.SetColor("_BaseColor", recipe.tint);
            material.SetColor("_EmissionColor", new Color(0.45f, 0.12f, 0.7f) * 1.5f);
            // URP 17.7은 이 표시(RealtimeDirectEmission)가 있어야 빛나는 면을 켠다. 없으면 재질을 다시 검사할 때 빛을 끈다.
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            material.EnableKeyword("_EMISSION");
            material.SetFloat("_Smoothness", recipe.smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }
        material.SetTexture("_BaseMap", Texture($"{set}/{set}_Color"));
        material.SetColor("_BaseColor", recipe.tint);
        var normal = Texture($"{set}/{set}_NormalGL");
        material.SetTexture("_BumpMap", normal);
        if (normal != null) material.EnableKeyword("_NORMALMAP");
        var occlusion = Texture($"{set}/{set}_AmbientOcclusion");
        material.SetTexture("_OcclusionMap", occlusion);
        if (occlusion != null) material.EnableKeyword("_OCCLUSIONMAP");
        material.SetFloat("_Metallic", recipe.metallic);
        material.SetFloat("_Smoothness", recipe.smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D Texture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{name}.jpg");

    // 크기마다 한 번 만든 메시를 자산 하나에 모아 둔다(프리팹·장면이 이 자산의 메시를 가리킨다).
    sealed class MeshLibrary
    {
        readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();
        Object _asset;

        public int Count => _meshes.Count;

        public MeshLibrary()
        {
            _asset = AssetDatabase.LoadMainAssetAtPath(MeshesPath);
            if (_asset == null)
            {
                _asset = new Mesh { name = "BoxUv Library" };
                AssetDatabase.CreateAsset(_asset, MeshesPath);
            }
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(MeshesPath))
                if (item is Mesh mesh && mesh.name.StartsWith("BoxUv ")) _meshes[mesh.name] = mesh;
        }

        public Mesh Get(Vector3 scale)
        {
            var size = new Vector3(Round(scale.x), Round(scale.y), Round(scale.z));
            var mesh = BoxUv.Make(size, TileMeters);
            if (_meshes.TryGetValue(mesh.name, out var existing)) return existing;
            AssetDatabase.AddObjectToAsset(mesh, _asset);
            _meshes[mesh.name] = mesh;
            return mesh;
        }

        public void Save() => EditorUtility.SetDirty(_asset);

        static float Round(float value) => Mathf.Round(Mathf.Abs(value) * 100f) / 100f;
    }
}
