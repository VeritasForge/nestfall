using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 시간 글자: "m:ss"(초 아래는 버림)와 엔딩의 판 기록(걸린 시간, 구역별, 마지막은 둥지 중심).
    public class TimeTextTests
    {
        [Test]
        public void Clock_formats_minutes_and_seconds()
        {
            Assert.AreEqual("0:00", TimeText.Clock(0f));
            Assert.AreEqual("1:05", TimeText.Clock(65.9f));
            Assert.AreEqual("12:05", TimeText.Clock(725f));
            Assert.AreEqual("0:00", TimeText.Clock(-3f));
        }

        [Test]
        public void Run_record_lists_zones_and_the_nest_core()
        {
            string record = TimeText.RunRecord(725f, new[] { 42f, 65f, 610f });
            StringAssert.Contains("걸린 시간  12:05", record);
            StringAssert.Contains("구역 1  0:42", record);
            StringAssert.Contains("구역 2  1:05", record);
            StringAssert.Contains("둥지 중심  10:10", record);
            Assert.IsFalse(record.Contains("구역 3"));
        }
    }
}
