using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 외부 재료 목록: 공개 저장소에 올릴 수 있는 조건(CC0, CC BY)만 쓰고, 출처를 밝혀야 하는 재료는 엔딩의 제작진 장에 모두 나온다.
    public class CreditsTests
    {
        [Test]
        public void Credits_use_only_cc0_or_cc_by()
        {
            Assert.Greater(Credits.All.Count, 10);
            foreach (var credit in Credits.All)
                CollectionAssert.Contains(new[] { "CC0", "CC BY 3.0", "CC BY 4.0" }, credit.License, credit.Title);
        }

        [Test]
        public void Every_attribution_credit_is_in_the_ending()
        {
            string text = Credits.Text();
            foreach (var credit in Credits.All)
            {
                if (!Credits.RequiresAttribution(credit)) continue;
                StringAssert.Contains(credit.Title, text);
                StringAssert.Contains(credit.Author, text);
                StringAssert.Contains(credit.License, text);
            }
            Assert.AreEqual(text, Story.Credits);
        }

        [Test]
        public void Credits_text_keeps_the_people()
        {
            string text = Credits.Text();
            StringAssert.Contains("만든 사람   Jay", text);
            StringAssert.Contains("개발 도움   Claude", text);
            StringAssert.Contains("글꼴   Noto Sans KR (SIL Open Font License 1.1)", text);
        }
    }
}
