// 적 넷의 프리팹에 빛나는 눈이 둘씩 있고, 눈에 충돌체·조명이 없는지 본다(어느 장면에서 돌려도 된다).
using System.Text;
using UnityEngine;

var log = new StringBuilder();
foreach (string name in new[] { "Charger", "Spitter", "Brute", "Boss" })
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/" + name + ".prefab");
    int eyes = 0, colliders = 0, lights = 0;
    foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
    {
        if (!t.name.StartsWith("Eye")) continue;
        eyes++;
        colliders += t.GetComponents<Collider>().Length;
        lights += t.GetComponents<Light>().Length;
    }
    log.Append($"{name.ToLower()} eyes {eyes}, colliders {colliders}, lights {lights}\n");
}
return log.ToString();
