// 겉모습 입히기: 구역 프리팹(12종 + 둥지 중심)과 수송선 장면의 상자에 크기에 맞는 UV 메시(BoxUv)와 재질을 입히고,
// 구역에는 벽 위 띠와 천장을 더한다(천장 6m — 두 층 저장고의 위층에서도 머리가 닿지 않게, 통로 천장 4m).
// 방의 충돌과 길 찾기는 바꾸지 않는다(천장·벽 띠는 굽기 뒤에 더하며, 걷는 곳에 닿지 않는다).
// ZoneBuilder로 구역을 다시 만들면 이것도 다시 돌려야 한다(ZoneBuilder → DressingBuilder → RunBuilder → ShipBuilder 순).
// 실행: unity command script run --file AgentScripts/DressingBuilder.cs --entry DressingBuilder.DressAll --project-path <프로젝트>
using System.Collections.Generic;
using Colony.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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

    static readonly string[] Zones =
    {
        "Zone01", "Zone02", "Zone03", "Zone04", "Zone05", "Zone06", "Zone07", "Zone08", "Zone09", "Zone10", "Zone11", "Zone12", "NestCore",
    };

    // 재질 이름 → (텍스처 묶음, 색 곱, 금속성, 매끄러움)
    static readonly Dictionary<string, (string set, Color tint, float metallic, float smoothness)> Recipes =
        new Dictionary<string, (string, Color, float, float)>
        {
            { "Floor", ("MetalWalkway010", Color.white, 0.6f, 0.35f) },
            { "Walkway", ("MetalWalkway014", Color.white, 0.5f, 0.3f) },
            { "Hull", ("Metal063", new Color(0.8f, 0.82f, 0.85f), 0.55f, 0.4f) },
            { "Ceiling", ("Metal063", new Color(0.45f, 0.46f, 0.5f), 0.5f, 0.3f) },
            { "Concrete", ("Concrete034", new Color(0.75f, 0.75f, 0.75f), 0f, 0.15f) },
            { "Rust", ("Rust009", Color.white, 0.4f, 0.25f) },
            { "Door", ("MetalPlates017A", new Color(0.85f, 0.75f, 0.55f), 0.6f, 0.4f) },
            { "Danger", ("PaintedMetal017", Color.white, 0.3f, 0.3f) },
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
            AddCeiling(root.transform);
            int boxes = Dress(root.transform, meshes);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            lines.Add($"{name}: 상자 {boxes}");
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
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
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
