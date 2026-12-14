using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 게임 속 글의 모양: 기록 조각 12개(번호 1~12, 제목·글쓴이·본문), 엔딩 4~6장. 한 조각은 한 화면에 읽히는 길이.
    public class StoryTests
    {
        [Test]
        public void Story_has_twelve_records_with_short_bodies()
        {
            Assert.AreEqual(12, Story.RecordCount);
            Assert.AreEqual(Story.RecordCount, Story.Records.Count);
            for (int i = 0; i < Story.Records.Count; i++)
            {
                var record = Story.Records[i];
                Assert.AreEqual(i + 1, record.Id);
                Assert.IsNotEmpty(record.Title);
                Assert.IsNotEmpty(record.Author);
                Assert.IsNotEmpty(record.Body);
                Assert.LessOrEqual(record.Body.Length, 400, record.Title);
                Assert.AreSame(record, Story.Get(record.Id));
            }
            Assert.GreaterOrEqual(Story.EndingPages.Count, 4);
            Assert.LessOrEqual(Story.EndingPages.Count, 6);
            foreach (var page in Story.EndingPages) Assert.IsNotEmpty(page);
        }
    }
}
