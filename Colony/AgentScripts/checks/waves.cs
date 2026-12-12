// 웨이브가 시작되어 적이 나오고, 다 없애면 다음 웨이브가 오는지, 탄약 없이 근접 타격이 되고 탄약을 주우면 다시 채워지는지 확인한다.
using UnityEngine;
using Colony.Game;

var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var waves = Object.FindAnyObjectByType<WaveSpawner>();
float end = Time.time + 2.5f;
await Wait.Until(() => waves.Alive >= 4 || Time.time > end);
int wave1Alive = waves.Alive;
int wave1 = waves.Wave;

// 탄약을 전부 비운다
var ammo = p.Weapon.Ammo;
while (!ammo.IsEmpty) { while (ammo.TryConsume()) { } ammo.Reload(); }
p.Weapon.SetFireHeld(true);
p.Weapon.RequestReload();

// 한 마리만 남기고 없앤 뒤(가만히 서서 네 마리를 상대하면 2초 만에 전사한다),
// 남은 한 마리가 다가오면 근접 타격으로 잡는다 (적 체력 50, 근접 40 → 두 번)
var all = Object.FindObjectsByType<EnemyCharger>(FindObjectsSortMode.None);
for (int i = 1; i < all.Length; i++) all[i].GetComponent<Damageable>().ApplyDamage(1000);
int meleeKills = 0;
int healthBefore = p.Body.Health.Current;
end = Time.time + 9f;
await Wait.Until(() =>
{
    foreach (var enemy in Object.FindObjectsByType<EnemyCharger>(FindObjectsSortMode.None))
    {
        Vector3 to = enemy.transform.position - p.transform.position; to.y = 0f;
        if (to.magnitude > 1.8f) continue;
        p.transform.rotation = Quaternion.LookRotation(to);
        int alive = waves.Alive;
        p.Weapon.RequestMelee();
        if (waves.Alive < alive) meleeKills++;
        break;
    }
    return waves.Alive == 0 || Time.time > end;
});
p.Weapon.SetFireHeld(false);
int aliveAfterMelee = waves.Alive;
int pickups = Object.FindObjectsByType<AmmoPickup>(FindObjectsSortMode.None).Length;

// 떨어진 탄약 위로 간다
int reserveBefore = ammo.Reserve;
var pickup = Object.FindAnyObjectByType<AmmoPickup>();
if (pickup != null)
{
    var controller = p.GetComponent<CharacterController>();
    controller.enabled = false;
    p.transform.position = new Vector3(pickup.transform.position.x, 0.1f, pickup.transform.position.z);
    controller.enabled = true;
    end = Time.time + 0.5f;
    await Wait.Until(() => Time.time > end);
}
int reserveAfter = ammo.Reserve;

end = Time.time + 4f;
await Wait.Until(() => waves.Wave >= 2 || Time.time > end);
return "웨이브 " + wave1 + "의 적=" + wave1Alive + " 근접 처치=" + meleeKills + " 남은 적=" + aliveAfterMelee
     + " 받은 피해=" + (healthBefore - p.Body.Health.Current) + " 떨어진 탄약=" + pickups
     + " 예비 탄약 " + reserveBefore + "→" + reserveAfter + " 다음 웨이브=" + waves.Wave;
