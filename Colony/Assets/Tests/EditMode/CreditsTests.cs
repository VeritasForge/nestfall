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
        public void Every_attribution_credit_is_in_the_ending_with_its_link()
        {
            var pages = Credits.Pages();
            string text = string.Join("\n", pages);
            foreach (var credit in Credits.All)
            {
                if (!Credits.RequiresAttribution(credit)) continue;
                StringAssert.Contains(credit.Title, text);
                StringAssert.Contains(credit.Author, text);
                StringAssert.Contains(credit.License, text);
                StringAssert.Contains(credit.Url, text);                       // 원래 페이지
                if (!string.IsNullOrEmpty(credit.Changes)) StringAssert.Contains(credit.Changes, text);   // 바꾼 점
            }
            StringAssert.Contains("https://creativecommons.org/licenses/by/4.0/", text);   // 사용 조건 원문
            StringAssert.Contains("https://creativecommons.org/licenses/by/3.0/", text);
            CollectionAssert.AreEqual(pages, Story.CreditPages);
        }

        [Test]
        public void MacLeod_tracks_use_the_wording_he_asks_for()
        {
            string text = string.Join("\n", Credits.Pages());
            int tracks = 0;
            foreach (var credit in Credits.All)
            {
                if (credit.Author != "Kevin MacLeod (incompetech.com)") continue;
                tracks++;
                StringAssert.Contains($"\"{credit.Title}\" Kevin MacLeod (incompetech.com)\nLicensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/", text);
            }
            Assert.AreEqual(3, tracks);
        }

        [Test]
        public void Credit_pages_fit_the_screen()
        {
            var pages = Credits.Pages();
            Assert.AreEqual(2, pages.Count);
            foreach (var page in pages) Assert.LessOrEqual(page.Split('\n').Length, 30, page);   // 가장 작은 글자 크기(20)에서도 한 화면
        }

        [Test]
        public void Credits_text_keeps_the_people()
        {
            string text = string.Join("\n", Credits.Pages());
            StringAssert.Contains("만든 사람   Jay", text);
            StringAssert.Contains("개발 도움   Claude", text);
            StringAssert.Contains("글꼴   Noto Sans KR (SIL Open Font License 1.1)", text);
        }

        // 6단계에 넣은 재료(칼, 팔, 칼 소리, 던지는 소리)가 출처 목록에 있고, 만든 사람 이름이 제작진 장(CC0 재료 줄)에 나온다.
        [Test]
        public void Stage6_assets_are_credited()
        {
            var urls = new System.Collections.Generic.List<string>();
            foreach (var credit in Credits.All) urls.Add(credit.Url);
            foreach (string url in new[]
            {
                "https://3dmodelscc0.itch.io/free-cc0-melee-weapons-pack", "https://grab3d.com/models/characters/space-marine/",
                "https://kenney.nl/assets/rpg-audio", "https://opengameart.org/content/swishes-sound-pack",
                "https://opengameart.org/content/underwater-or-space-engine-rumble",
            })
                CollectionAssert.Contains(urls, url);
            string text = string.Join("\n", Credits.Pages());
            foreach (string author in new[] { "3dmodelscc0", "Grab3D", "Kenney", "artisticdude", "gmason" })
                StringAssert.Contains(author, text);
        }
    }
}
