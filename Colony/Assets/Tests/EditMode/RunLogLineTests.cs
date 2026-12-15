using System;
using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 판 기록 파일(runs.log)의 한 줄: 날짜, 결과, 도달, 시간, 구역별 시간, 샘플, 강화, 무기, 체력, 탄약을 탭으로 나눈다.
    // 도우미가 이 줄을 읽고 난이도를 맞춘다.
    public class RunLogLineTests
    {
        static readonly DateTime At = new DateTime(2026, 12, 15, 21, 4, 5);

        static RunSnapshot Snapshot() => new RunSnapshot
        {
            ZoneSeconds = new[] { 80f, 105f, 130f },
            Upgrades = new[] { "QuickBolt×2", "LightGear" },
            Weapons = new[] { "Rifle", "Shotgun" },
            Health = 0,
            MaxHealth = 120,
            Ammo = new[] { "Rifle 12+90", "Shotgun 4+16" },
        };

        static string[] Cells(string line) => line.Split('\t');

        [Test]
        public void Died_run_line()
        {
            var result = new RunResult { Depth = 4, Seconds = 751f, Samples = 63 };
            Assert.AreEqual(
                "2026-12-15 21:04:05\t전사\t구역 4\t12:31\t구역별 1:20,1:45,2:10\t샘플 63\t강화 QuickBolt×2,LightGear\t무기 Rifle,Shotgun\t체력 0/120\t탄약 Rifle 12+90,Shotgun 4+16",
                RunLogLine.Format(At, result, Snapshot()));
        }

        [Test]
        public void Outcomes_read_won_and_retreat()
        {
            Assert.AreEqual("승리", Cells(RunLogLine.Format(At, new RunResult { Won = true, Depth = 10, AtNestCore = true }, Snapshot()))[1]);
            Assert.AreEqual("철수", Cells(RunLogLine.Format(At, new RunResult { Abandoned = true, Depth = 2 }, Snapshot()))[1]);
            Assert.AreEqual("둥지 중심", Cells(RunLogLine.Format(At, new RunResult { Depth = 10, AtNestCore = true }, Snapshot()))[2]);
        }

        [Test]
        public void Empty_lists_read_none()
        {
            var empty = new RunSnapshot
            {
                ZoneSeconds = new float[0], Upgrades = new string[0], Weapons = new string[0], Ammo = new string[0],
                Health = 100, MaxHealth = 100,
            };
            var cells = Cells(RunLogLine.Format(At, new RunResult { Depth = 1 }, empty));
            Assert.AreEqual("구역별 없음", cells[4]);
            Assert.AreEqual("강화 없음", cells[6]);
            Assert.AreEqual("무기 없음", cells[7]);
            Assert.AreEqual("탄약 없음", cells[9]);
        }

        [Test]
        public void Start_over_line()
        {
            Assert.AreEqual("2026-12-15 21:04:05\t새로 시작", RunLogLine.StartOver(At));
        }

        [Test]
        public void Line_has_no_newline()
        {
            StringAssert.DoesNotContain("\n", RunLogLine.Format(At, new RunResult { Depth = 3 }, Snapshot()));
        }
    }
}
