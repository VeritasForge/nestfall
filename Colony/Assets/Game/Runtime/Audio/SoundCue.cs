namespace Colony.Game
{
    // 게임에서 소리가 나는 사건. SoundBank가 사건마다 소리 파일·크기·떨림·한 프레임 최대 횟수를 가진다.
    public enum SoundCue
    {
        RifleShot, ShotgunShot, LauncherShot, Reload, DryFire, Explosion, Melee, Dash, PlayerHurt,
        EnemyHurt, EnemyDie, EnemyCall, Spit, BossRoar, DoorOpen, DoorClose, SupplyOpen, CardPick, Pickup,
        Steam, Footstep, UiClick,
        Throw, KnifeSlash,   // 6단계: 수류탄 던지기, 칼 베기
    }
}
