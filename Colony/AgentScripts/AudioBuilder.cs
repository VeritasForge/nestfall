// 소리 조립: Assets/Game/Audio/Sfx/<소리 이름>/ 폴더의 파일들로 SoundBank.asset을 채우고, 가져오기 설정을 맞춘다.
// 폴더 이름이 SoundCue 이름이다(예: Sfx/RifleShot/rifle.wav). 크기·떨림·한 프레임 최대 횟수는 아래 표.
// 받은 원본은 Colony/Imports/(git 제외)에 있고, 쓰는 파일만 Sfx/로 복사해 둔다(셸에서).
// 실행: unity command script run --file AgentScripts/AudioBuilder.cs --entry AudioBuilder.BuildBank --project-path <프로젝트>
using System.Collections.Generic;
using System.IO;
using Colony.Game;
using UnityEditor;
using UnityEngine;

public static class AudioBuilder
{
    const string SfxFolder = "Assets/Game/Audio/Sfx";
    const string BankPath = "Assets/Game/Audio/SoundBank.asset";

    // 소리가 0이 되는 거리(m). 없으면 30.
    static readonly Dictionary<SoundCue, float> FarDistance = new Dictionary<SoundCue, float>
    {
        { SoundCue.EnemyDie, 40f },
    };

    // 소리마다 (크기, 높낮이, 떨림, 한 프레임 최대). 없으면 (0.8, 1, 0.05, 4).
    static readonly Dictionary<SoundCue, (float volume, float pitch, float jitter, int perFrame)> Mix =
        new Dictionary<SoundCue, (float, float, float, int)>
        {
            // 총소리는 6단계에서 줄였다(0.55·0.8·0.7 → 아래): 늘 같은 크기로 겹쳐 울려 적이 죽는 소리를 덮었다.
            { SoundCue.RifleShot, (0.35f, 1f, 0.06f, 2) },
            { SoundCue.ShotgunShot, (0.55f, 1f, 0.04f, 1) },
            { SoundCue.LauncherShot, (0.5f, 0.55f, 0.04f, 1) },   // 권총 소리를 낮춰 '퉁'
            { SoundCue.Reload, (0.5f, 1f, 0.05f, 1) },
            { SoundCue.DryFire, (0.6f, 1f, 0.02f, 1) },
            { SoundCue.Explosion, (1f, 1f, 0.08f, 3) },
            { SoundCue.Melee, (0.7f, 1f, 0.08f, 1) },
            { SoundCue.Dash, (0.45f, 1.2f, 0.06f, 1) },
            { SoundCue.PlayerHurt, (0.7f, 1f, 0.06f, 1) },
            { SoundCue.EnemyHurt, (0.5f, 1f, 0.12f, 3) },
            { SoundCue.EnemyDie, (1f, 1f, 0.12f, 4) },            // 0.7 → 1.0, 들리는 거리도 40m(FarDistance)
            { SoundCue.EnemyCall, (0.45f, 1f, 0.15f, 1) },
            { SoundCue.Spit, (0.6f, 1f, 0.1f, 2) },
            { SoundCue.BossRoar, (1f, 0.8f, 0.05f, 1) },
            { SoundCue.DoorOpen, (0.7f, 1f, 0.03f, 2) },
            { SoundCue.DoorClose, (0.7f, 1f, 0.03f, 2) },
            { SoundCue.SupplyOpen, (0.6f, 1f, 0f, 1) },
            { SoundCue.CardPick, (0.7f, 1f, 0f, 1) },
            { SoundCue.Pickup, (0.6f, 1f, 0.03f, 2) },
            { SoundCue.Steam, (0.35f, 1f, 0.1f, 1) },
            { SoundCue.Footstep, (0.25f, 1f, 0.08f, 1) },
            { SoundCue.Throw, (0.5f, 1f, 0.08f, 1) },             // 6단계: 수류탄 던지기
            { SoundCue.KnifeSlash, (0.45f, 1f, 0.1f, 1) },        // 6단계: 칼 베기(총소리 0.35~0.55와 맞춤)
            { SoundCue.UiClick, (0.5f, 1f, 0.02f, 1) },
        };

    public static string BuildBank()
    {
        var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
        if (bank == null)
        {
            bank = ScriptableObject.CreateInstance<SoundBank>();
            AssetDatabase.CreateAsset(bank, BankPath);
        }
        var entries = new List<SoundEntry>();
        var missing = new List<string>();
        int clips = 0;
        foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue)))
        {
            string folder = $"{SfxFolder}/{cue}";
            var found = new List<AudioClip>();
            if (AssetDatabase.IsValidFolder(folder))
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    Configure(path);
                    found.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
                }
            if (found.Count == 0) missing.Add(cue.ToString());
            found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var mix = Mix.TryGetValue(cue, out var m) ? m : (0.8f, 1f, 0.05f, 4);
            entries.Add(new SoundEntry
            {
                cue = cue, clips = found.ToArray(), volume = mix.Item1, pitch = mix.Item2, pitchJitter = mix.Item3, maxPerFrame = mix.Item4,
                maxDistance = FarDistance.TryGetValue(cue, out float far) ? far : 30f,
            });
            clips += found.Count;
        }
        bank.entries = entries.ToArray();
        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssets();
        return $"소리 {entries.Count}종, 파일 {clips}개" + (missing.Count > 0 ? ", 파일 없음: " + string.Join(", ", missing) : "");
    }

    // 짧은 효과음: 한 통로(3D 소리는 어차피 한 통로로 섞인다), 불러올 때 풀어 두기(지연 없음), Vorbis 압축.
    static void Configure(string path)
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        var settings = importer.defaultSampleSettings;
        bool changed = !importer.forceToMono || settings.loadType != AudioClipLoadType.DecompressOnLoad
                       || settings.compressionFormat != AudioCompressionFormat.Vorbis;
        if (!changed) return;
        importer.forceToMono = true;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.6f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    // 음악 프리팹(Audio/Music.prefab): 수송선·전투·엔딩 곡 셋을 가진 MusicPlayer. ShipBuilder·RunBuilder가 장면에 하나씩 놓는다.
    // 곡은 128kbps로 다시 줄인 mp3(셸에서 lame), 길어서 불러올 때 풀지 않고 흘려 읽는다(Streaming).
    const string MusicFolder = "Assets/Game/Audio/Music";
    const string MusicPrefabPath = "Assets/Game/Audio/Music.prefab";

    public static string BuildMusic()
    {
        var clips = new[] { "Ossuary 6 - Air", "Industrial Cinematic", "Lasting Hope" };
        var loaded = new AudioClip[clips.Length];
        for (int i = 0; i < clips.Length; i++)
        {
            string path = $"{MusicFolder}/{clips[i]}.mp3";
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new System.InvalidOperationException("곡이 없다: " + path);
            var settings = importer.defaultSampleSettings;
            if (settings.loadType != AudioClipLoadType.Streaming)
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.5f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = false;
                importer.SaveAndReimport();
            }
            loaded[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        var holder = new GameObject("Music");
        var so = new SerializedObject(holder.AddComponent<MusicPlayer>());
        so.FindProperty("ship").objectReferenceValue = loaded[0];
        so.FindProperty("combat").objectReferenceValue = loaded[1];
        so.FindProperty("ending").objectReferenceValue = loaded[2];
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(holder, MusicPrefabPath);
        Object.DestroyImmediate(holder);
        AssetDatabase.SaveAssets();
        return "음악 프리팹: " + MusicPrefabPath;
    }
}
