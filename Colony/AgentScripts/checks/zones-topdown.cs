// 구역 모양 12종을 위에서 내려다본 그림 한 장(4칸 × 3줄, 왼쪽 위부터 01~12)으로 저장한다: Temp/ZoneShots.png
// 재생하지 않고 에디터에서 돌린다. 그림의 아래쪽이 입구(남), 위쪽이 출구(북)다. 빨간 점은 출현 지점, 노란 점은 무기 자리.
// 부품은 윗면 높이로 칠한다: 아래층(어두운 파랑) < 바닥(회색) < 낮은 엄폐물(황토) < 2m 단·컨테이너(밝은 회색) < 벽·기둥(흰색).
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Colony.Game;

const int Tile = 400;
var sheet = new Texture2D(Tile * 4, Tile * 3, TextureFormat.RGB24, false);
var target = new RenderTexture(Tile, Tile, 24);
var temporary = new List<Object> { target };
var cameraObject = new GameObject("TopDown Camera");
temporary.Add(cameraObject);
var camera = cameraObject.AddComponent<Camera>();
camera.orthographic = true;
camera.clearFlags = CameraClearFlags.SolidColor;
camera.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
camera.targetTexture = target;
camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
var lightObject = new GameObject("TopDown Light");
temporary.Add(lightObject);
var light = lightObject.AddComponent<Light>();
light.type = LightType.Directional;
light.transform.rotation = Quaternion.Euler(60f, 30f, 0f);
var red = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(1f, 0.2f, 0.15f) };
var yellow = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(1f, 0.85f, 0.2f) };
temporary.Add(red);
temporary.Add(yellow);
Material Flat(Color color)
{
    var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = color };
    temporary.Add(material);
    return material;
}
var lower = Flat(new Color(0.2f, 0.27f, 0.4f));
var ground = Flat(new Color(0.42f, 0.42f, 0.42f));
var low = Flat(new Color(0.72f, 0.6f, 0.36f));
var deck = Flat(new Color(0.78f, 0.78f, 0.78f));
var tall = Flat(new Color(0.97f, 0.97f, 0.97f));

void Dot(Transform parent, Vector3 position, Material material)
{
    var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
    Object.DestroyImmediate(dot.GetComponent<Collider>());
    dot.transform.SetParent(parent, true);
    dot.transform.position = position + Vector3.up * 4.5f;   // 벽보다 위에 띄워 가리지 않게
    dot.transform.localScale = Vector3.one * 1.4f;
    dot.GetComponent<Renderer>().sharedMaterial = material;
}

for (int number = 1; number <= 12; number++)
{
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Zones/Zone{number:00}.prefab");
    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
    instance.transform.position = new Vector3(5000f + number * 300f, 0f, 5000f);
    var zone = instance.GetComponent<ZoneLayout>();
    foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
    {
        float top = renderer.bounds.max.y;
        renderer.sharedMaterial = top < -0.5f ? lower : top < 0.2f ? ground : top < 1.7f ? low : top < 3f ? deck : tall;
    }
    foreach (var point in zone.SpawnPoints) Dot(instance.transform, point.position, red);
    foreach (var point in zone.WeaponSpots) Dot(instance.transform, point.position, yellow);

    var bounds = new Bounds(zone.Entry.position, Vector3.zero);
    foreach (var renderer in instance.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
    camera.transform.position = new Vector3(bounds.center.x, 60f, bounds.center.z);
    camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.z) + 1f;
    camera.farClipPlane = 100f;
    var request = new RenderPipeline.StandardRequest { destination = target };
    if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
    else camera.Render();

    RenderTexture.active = target;
    int column = (number - 1) % 4, row = 2 - (number - 1) / 4;   // 텍스처는 아래에서 위로 쌓인다
    sheet.ReadPixels(new Rect(0, 0, Tile, Tile), column * Tile, row * Tile);
    RenderTexture.active = null;
    Object.DestroyImmediate(instance);
}
sheet.Apply();
string path = Path.Combine(Application.dataPath, "../Temp/ZoneShots.png");
File.WriteAllBytes(path, sheet.EncodeToPNG());
Object.DestroyImmediate(sheet);
foreach (var item in temporary) Object.DestroyImmediate(item);
return Path.GetFullPath(path);
