// 구역 모양 12종 점검(재생하지 않고 에디터에서 돌린다: unity command script eval --file AgentScripts/checks/zones.cs).
// 구역 프리팹마다 멀리 떨어진 곳에 하나씩 꺼내 길 찾기 지도를 올린 뒤 확인한다:
//   출현 지점 6~8곳, 무기 자리 2곳이 모두 지도 위(1m 안)에 있다
//   플레이어 시작 자리에서 출구 문 안쪽까지 길이 이어진다
//   출현 지점마다 플레이어 시작 자리까지 길이 이어진다(적이 플레이어에게 올 수 있다)
//   시작 감지 상자에서 8m 넘게 떨어진 출현 지점이 3곳 이상이다(가까운 출현 지점은 쓰지 않으므로)
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Colony.Game;

var lines = new List<string>();
int failed = 0;
for (int number = 1; number <= 12; number++)
{
    string path = $"Assets/Game/Zones/Zone{number:00}.prefab";
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    if (prefab == null)
    {
        lines.Add($"Zone{number:00}: 없음");
        failed++;
        continue;
    }
    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
    instance.transform.position = new Vector3(2000f + number * 200f, 0f, 2000f);
    instance.SetActive(false);
    instance.SetActive(true);   // 길 찾기 지도를 새 자리에 올린다
    var zone = instance.GetComponent<ZoneLayout>();
    var problems = new List<string>();

    int spawns = zone.SpawnPoints.Length;
    if (spawns < 6 || spawns > 8) problems.Add($"출현 지점 {spawns}곳");
    if (zone.WeaponSpots.Length != 2) problems.Add($"무기 자리 {zone.WeaponSpots.Length}곳");
    foreach (var point in zone.SpawnPoints)
        if (!NavMesh.SamplePosition(point.position, out _, 1f, NavMesh.AllAreas)) problems.Add($"지도 밖 출현 {point.name}");
    foreach (var point in zone.WeaponSpots)
        if (!NavMesh.SamplePosition(point.position, out _, 1f, NavMesh.AllAreas)) problems.Add($"지도 밖 무기 자리 {point.name}");

    var navPath = new NavMeshPath();
    Vector3 start = zone.PlayerStart.position;
    NavMesh.SamplePosition(start, out NavMeshHit startHit, 1f, NavMesh.AllAreas);
    Vector3 exitInside = zone.ExitDoor.transform.position + new Vector3(0f, 0f, -1.5f);
    NavMesh.SamplePosition(exitInside, out NavMeshHit exitHit, 1.5f, NavMesh.AllAreas);
    if (!NavMesh.CalculatePath(startHit.position, exitHit.position, NavMesh.AllAreas, navPath) || navPath.status != NavMeshPathStatus.PathComplete)
        problems.Add("입구→출구 길 없음");
    foreach (var point in zone.SpawnPoints)
    {
        NavMesh.SamplePosition(point.position, out NavMeshHit spawnHit, 1f, NavMesh.AllAreas);
        if (!NavMesh.CalculatePath(spawnHit.position, startHit.position, NavMesh.AllAreas, navPath) || navPath.status != NavMeshPathStatus.PathComplete)
            problems.Add($"{point.name}→플레이어 길 없음");
    }
    Vector3 trigger = zone.StartTrigger.transform.position;
    int far = 0;
    foreach (var point in zone.SpawnPoints)
    {
        Vector3 offset = point.position - trigger;
        offset.y = 0f;
        if (offset.magnitude > 8f) far++;
    }
    if (far < 3) problems.Add($"먼 출현 지점 {far}곳");

    lines.Add($"Zone{number:00} {prefab.name}: " + (problems.Count == 0 ? $"통과(출현 {spawns}, 먼 곳 {far})" : string.Join(", ", problems)));
    if (problems.Count > 0) failed++;
    Object.DestroyImmediate(instance);
}
lines.Add(failed == 0 ? "모두 통과" : $"문제 있는 구역 {failed}개");
// 겉모습: 프로젝트 재질(Assets/Game/)이 아닌 기본 재질을 쓰는 렌더러와, 늘어난 기본 상자 메시를 센다(둘 다 0이어야 회색 상자가 없다).
int defaults = 0, rawCubes = 0, mostLights = 0;
foreach (var zoneName in new[] { "Zone01", "Zone02", "Zone03", "Zone04", "Zone05", "Zone06", "Zone07", "Zone08", "Zone09", "Zone10", "Zone11", "Zone12", "NestCore" })
{
    var zone = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Zones/{zoneName}.prefab");
    mostLights = Mathf.Max(mostLights, zone.GetComponentsInChildren<Light>(true).Length);
    foreach (var renderer in zone.GetComponentsInChildren<MeshRenderer>(true))
    {
        if (renderer.sharedMaterial == null || !AssetDatabase.GetAssetPath(renderer.sharedMaterial).StartsWith("Assets/Game/")) defaults++;
        var filter = renderer.GetComponent<MeshFilter>();
        if (filter != null && filter.sharedMesh != null && filter.sharedMesh.name == "Cube") rawCubes++;
    }
}
lines.Add($"겉모습: 기본 재질 {defaults}, 기본 상자 메시 {rawCubes}, 구역당 조명 최대 {mostLights}(12 이하)");
// 소품 프리팹(탄약·무기 상자·기록)과 수송선 장면: 기본 재질과 원시 도형(기본 Cube·Capsule·Sphere·Cylinder 메시) 수.
int propDefaults = 0, propPrimitives = 0;
var primitiveNames = new HashSet<string> { "Cube", "Capsule", "Sphere", "Cylinder" };
void CountLook(GameObject root)
{
    foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
    {
        if (renderer is ParticleSystemRenderer) continue;
        foreach (var material in renderer.sharedMaterials)
            if (material == null || !AssetDatabase.GetAssetPath(material).StartsWith("Assets/Game/")) propDefaults++;
        var filter = renderer.GetComponent<MeshFilter>();
        if (filter != null && filter.sharedMesh != null && primitiveNames.Contains(filter.sharedMesh.name)) propPrimitives++;
    }
}
foreach (var prefabName in new[] { "AmmoPickup", "WeaponCache", "RecordPickup" })
    CountLook(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefabName}.prefab"));
var shipScene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Scenes/Ship.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
foreach (var root in shipScene.GetRootGameObjects())
    if (root.name == "Ship Room") CountLook(root);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(shipScene, true);
lines.Add($"소품·수송선: 기본 재질 {propDefaults}, 원시 도형 {propPrimitives}(빛기둥 2개는 남는다)");
return string.Join("\n", lines);
