using System;
using System.Collections.Generic;

namespace Colony.Core
{
    // 저장 파일의 모양. 공개 필드만 둔다(Game의 SaveStore가 JSON으로 바꾼다).
    [Serializable]
    public sealed class ProgressData
    {
        public int version = 1;
        public int samples;
        public int[] unlockLevels;    // UnlockId 순서
        public int[] foundRecords;    // 찾은 기록 번호(1부터)
        public int sorties;           // 출동한 횟수(끝난 판의 수)
        public bool endingSeen;
        public float bestClearSeconds; // 0이면 아직 없음
    }

    // 끝난 판 하나의 결과. 판이 끝날 때(전사, 승리) 진행에 더한다.
    public sealed class RunResult
    {
        public int Samples { get; set; }
        public IReadOnlyList<int> Records { get; set; }   // 이번 판에 찾은 기록
        public bool Won { get; set; }
        public float Seconds { get; set; }
        public int Depth { get; set; }                     // 마지막으로 들어간 깊이(둥지 중심은 10)
        public bool AtNestCore { get; set; }
        public bool Abandoned { get; set; }                // 판을 포기했다(멈춤 메뉴, 판 도중에 끔). 전사처럼 센다
    }

    // 해금 단계로 정해지는, 판을 시작할 때의 장비.
    public readonly struct Loadout
    {
        public Loadout(int maxHealthBonus, int extraDashCharges, bool startWithShotgun, bool startWithLauncher,
            bool advanceSupply, int rerolls)
        {
            MaxHealthBonus = maxHealthBonus;
            ExtraDashCharges = extraDashCharges;
            StartWithShotgun = startWithShotgun;
            StartWithLauncher = startWithLauncher;
            AdvanceSupply = advanceSupply;
            Rerolls = rerolls;
        }

        public int MaxHealthBonus { get; }
        public int ExtraDashCharges { get; }
        public bool StartWithShotgun { get; }
        public bool StartWithLauncher { get; }
        public bool AdvanceSupply { get; }
        public int Rerolls { get; }
    }

    // 판과 판 사이에 이어지는 진행: 가진 샘플, 해금 단계, 찾은 기록, 출동 횟수, 엔딩, 가장 빠른 완주.
    public sealed class Progress
    {
        public const int RecordCount = 12;

        readonly int[] _levels = new int[UnlockCatalog.All.Count];
        readonly SortedSet<int> _found = new SortedSet<int>();

        public int Samples { get; private set; }
        public int Sorties { get; private set; }
        public bool EndingSeen { get; private set; }
        public float BestClearSeconds { get; private set; }
        public IReadOnlyCollection<int> FoundRecords => _found;

        public int Level(UnlockId id) => _levels[(int)id];

        // 다음 단계에 필요한 샘플. 최고 단계면 -1.
        public int NextCost(UnlockId id)
        {
            var unlock = UnlockCatalog.Get(id);
            int level = Level(id);
            return level >= unlock.MaxLevel ? -1 : unlock.Costs[level];
        }

        // 샘플이 충분하면 쓰고 한 단계 올린다.
        public bool TryUnlock(UnlockId id)
        {
            int cost = NextCost(id);
            if (cost < 0 || Samples < cost) return false;
            Samples -= cost;
            _levels[(int)id]++;
            return true;
        }

        public Loadout Loadout => new Loadout(
            UnlockCatalog.HealthPerArmoredVest * Level(UnlockId.ArmoredVest),
            Level(UnlockId.AuxThruster),
            Level(UnlockId.CarryShotgun) > 0,
            Level(UnlockId.CarryLauncher) > 0,
            Level(UnlockId.AdvanceSupply) > 0,
            Level(UnlockId.Resupply));

        // 끝난 판의 결과를 더한다. 이긴 판만 가장 빠른 완주 기록이 된다.
        public void RecordRun(RunResult result)
        {
            Samples += Math.Max(0, result.Samples);
            if (result.Records != null)
                foreach (int id in result.Records) AddRecord(id);
            Sorties++;
            if (!result.Won) return;
            EndingSeen = true;
            if (result.Seconds > 0f && (BestClearSeconds <= 0f || result.Seconds < BestClearSeconds))
                BestClearSeconds = result.Seconds;
        }

        public ProgressData ToData()
        {
            var records = new int[_found.Count];
            _found.CopyTo(records);
            return new ProgressData
            {
                samples = Samples,
                unlockLevels = (int[])_levels.Clone(),
                foundRecords = records,
                sorties = Sorties,
                endingSeen = EndingSeen,
                bestClearSeconds = BestClearSeconds,
            };
        }

        // 저장된 값을 읽는다. null이면 처음 상태. 범위 밖 값(음수, 최고 단계 넘음, 없는 기록 번호)은 고친다.
        public static Progress FromData(ProgressData data)
        {
            var progress = new Progress();
            if (data == null) return progress;
            progress.Samples = Math.Max(0, data.samples);
            progress.Sorties = Math.Max(0, data.sorties);
            progress.EndingSeen = data.endingSeen;
            progress.BestClearSeconds = Math.Max(0f, data.bestClearSeconds);
            if (data.unlockLevels != null)
                for (int i = 0; i < progress._levels.Length && i < data.unlockLevels.Length; i++)
                    progress._levels[i] = Math.Max(0, Math.Min(UnlockCatalog.All[i].MaxLevel, data.unlockLevels[i]));
            if (data.foundRecords != null)
                foreach (int id in data.foundRecords) progress.AddRecord(id);
            return progress;
        }

        // 같은 저장 파일을 두 곳(에디터의 ▶와 만든 앱)이 함께 쓸 때: 파일에 지금 있는 진행(onDisk)에, 이쪽이 마지막으로 읽거나 쓴 뒤(before)부터
        // 지금(now)까지 바뀐 것만 더한다 — 샘플·출동·해금 단계는 늘거나 준 만큼, 기록은 합치고, 엔딩과 가장 빠른 완주는 좋은 쪽.
        // 범위 밖 값(음수, 최고 단계 넘음)은 FromData처럼 고친다.
        public static ProgressData Merge(ProgressData onDisk, ProgressData before, ProgressData now)
        {
            var levels = new int[UnlockCatalog.All.Count];
            for (int i = 0; i < levels.Length; i++)
                levels[i] = At(onDisk.unlockLevels, i) + At(now.unlockLevels, i) - At(before.unlockLevels, i);
            var records = new List<int>();
            if (onDisk.foundRecords != null) records.AddRange(onDisk.foundRecords);
            if (now.foundRecords != null) records.AddRange(now.foundRecords);
            float best = onDisk.bestClearSeconds;
            if (now.bestClearSeconds > 0f && (best <= 0f || now.bestClearSeconds < best)) best = now.bestClearSeconds;
            return FromData(new ProgressData
            {
                samples = onDisk.samples + now.samples - before.samples,
                unlockLevels = levels,
                foundRecords = records.ToArray(),
                sorties = onDisk.sorties + now.sorties - before.sorties,
                endingSeen = onDisk.endingSeen || now.endingSeen,
                bestClearSeconds = best,
            }).ToData();
        }

        static int At(int[] values, int index) => values != null && index < values.Length ? values[index] : 0;

        void AddRecord(int id)
        {
            if (id >= 1 && id <= RecordCount) _found.Add(id);
        }
    }
}
