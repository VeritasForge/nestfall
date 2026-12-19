using System.Collections.Generic;
using System.Text;

namespace Colony.Core
{
    // 외부 재료 하나: 제목, 작가, 원래 페이지, 사용 조건, 게임에서의 쓰임.
    public sealed class CreditEntry
    {
        public string Title;
        public string Author;
        public string Url;
        public string License;   // "CC0", "CC BY 3.0", "CC BY 4.0" 중 하나(공개 저장소에 올릴 수 있는 조건만)
        public string Use;
        public string Changes = "";   // CC BY 재료를 바꿔 썼으면 무엇을 바꿨는지(조건이 요구)
    }

    // 게임에 쓴 외부 재료의 목록(사용 조건은 원래 페이지에서 확인함, 2026-12-14). 엔딩의 제작진 장과 Art/CREDITS.md가 이 목록을 따른다.
    public static class Credits
    {
        const string HighPolyDensity = "HighPolyDensity";
        const string MacLeod = "Kevin MacLeod (incompetech.com)";
        const string Baradari = "Michel Baradari";

        public static readonly IReadOnlyList<CreditEntry> All = new[]
        {
            Entry("Blight Bug", HighPolyDensity, "https://sketchfab.com/3d-models/blight-bug-eca3cc1f85a64f70ba86cea09963d42c", "CC BY 4.0", "떼 생물"),
            Entry("Bile Siren", HighPolyDensity, "https://sketchfab.com/3d-models/bile-siren-79ce0ddfd96b49e88f3283bb1e7b3431", "CC BY 4.0", "점액 생물"),
            Entry("Pteran - Humanoid Beetle", HighPolyDensity, "https://sketchfab.com/3d-models/pteran-humanoid-beetle-6fe9ab8e42554c83bfc4ae1571007c0d", "CC BY 4.0", "큰 생물"),
            Entry("Fireborne Blight Queen", HighPolyDensity, "https://sketchfab.com/3d-models/fireborne-blight-queen-0f65f0ee9ae9425bb6154c4a95a9c62a", "CC BY 4.0", "둥지 여왕"),
            Entry("Double Barrel Shotgun", "ExodeCode", "https://exode.itch.io/double-barrel-shotgun", "CC BY 4.0", "산탄총"),
            Entry("FREE [Military Soldier] RIGGED", "BAMEN", "https://sketchfab.com/3d-models/free-military-soldier-rigged-e9c56308a67d4a3db62e914fafa4d198", "CC BY 4.0", "쓰러진 대원"),
            Entry("PBR material biomasse", "vjuhandkx", "https://sketchfab.com/3d-models/pbr-material-biomasse-a3503d87b5b04649855b4e4d47761a2b", "CC BY 4.0", "둥지 재질"),
            Entry("Living Flesh Blob", "Tim0", "https://sketchfab.com/3d-models/living-flesh-blob-free-organic-horror-asset-6357bbc094d54cf5ba150ef2951b3750", "CC BY 4.0", "둥지 소품"),
            Entry("2 High Quality Explosions", Baradari, "https://opengameart.org/content/2-high-quality-explosions", "CC BY 3.0", "폭발음"),
            Entry("Chaingun, pistol, rifle, shotgun shots", Baradari, "https://opengameart.org/content/chaingun-pistol-rifle-shotgun-shots", "CC BY 3.0", "총소리", "유탄 발사 소리는 권총 소리의 높낮이를 낮춰 씀"),
            Entry("Ossuary 6 - Air", MacLeod, "https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1500048", "CC BY 4.0", "수송선 음악"),
            Entry("Industrial Cinematic", MacLeod, "https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1600047", "CC BY 4.0", "전투 음악"),
            Entry("Lasting Hope", MacLeod, "https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100178", "CC BY 4.0", "엔딩 음악"),
            Entry("MetalPlates017A, MetalWalkway010, MetalWalkway014, PaintedMetal017, Rust009, Metal063, Concrete034", "ambientCG", "https://ambientcg.com", "CC0", "벽·바닥 재질"),
            Entry("Modular Sci-Fi MegaKit [Standard]", "Quaternius", "https://opengameart.org/content/modular-sci-fi-megakit", "CC0", "소품"),
            Entry("modular_industrial_pipes_01", "Poly Haven", "https://polyhaven.com/a/modular_industrial_pipes_01", "CC0", "배관"),
            Entry("M4A1 Assault Rifle", "3dmodelscc0.com (OpenGameArt: nisu)", "https://opengameart.org/content/m4a1-assault-rifle", "CC0", "소총"),
            Entry("Grenade Launcher", "CreativeTrio", "https://poly.pizza/m/phmPZCnGOA", "CC0", "유탄 발사기"),
            Entry("Combat Knife (Free CC0 Melee Weapons Pack)", "3dmodelscc0", "https://3dmodelscc0.itch.io/free-cc0-melee-weapons-pack", "CC0", "칼"),
            Entry("Space Marine", "Grab3D", "https://grab3d.com/models/characters/space-marine/", "CC0", "주먹(팔), 칼을 쥔 팔", "만든 이가 AI 도구(Meshy)로 만들었다고 밝힘. 오른팔만 떼어 손가락을 접어 고치고, 주먹은 좌우를 뒤집어 씀"),
            Entry("RPG Audio", "Kenney", "https://kenney.nl/assets/rpg-audio", "CC0", "칼 소리"),
            Entry("Swishes Sound Pack", "artisticdude", "https://opengameart.org/content/swishes-sound-pack", "CC0", "던지는 소리"),
            Entry("underwater or space engine rumble", "gmason", "https://opengameart.org/content/underwater-or-space-engine-rumble", "CC0", "수송선 엔진 소리"),
            Entry("Sci-fi Sounds, Impact Sounds, Interface Sounds", "Kenney", "https://kenney.nl/assets", "CC0", "효과음"),
            Entry("80 CC0 creature SFX, 80 CC0 creature SFX #2", "rubberduck", "https://opengameart.org/content/80-cc0-creature-sfx", "CC0", "괴물 소리"),
            Entry("Steam release sounds", "bart", "https://opengameart.org/content/steam-release-sounds", "CC0", "증기 소리"),
        };

        public static bool RequiresAttribution(CreditEntry credit) => credit.License.StartsWith("CC BY");

        const int AttributionsPerPage = 10;   // 한 장에 출처 표기 10개(가장 작은 글자에서도 한 화면)
        const string LicenseLinks = "사용 조건   CC BY 4.0 https://creativecommons.org/licenses/by/4.0/\n            CC BY 3.0 https://creativecommons.org/licenses/by/3.0/";

        // 엔딩의 제작진 장(두 장). CC BY 재료는 제목·작가·조건·원래 페이지(바꿨으면 바꾼 점)를 적고, 장마다 조건 원문 링크를 붙인다.
        // Kevin MacLeod의 곡은 그가 요구하는 문구 그대로. CC0 재료는 작가 이름만 한 줄로 고마움을 적는다.
        public static IReadOnlyList<string> Pages()
        {
            var attributed = new List<CreditEntry>();
            foreach (var credit in All)
                if (RequiresAttribution(credit)) attributed.Add(credit);

            var first = new StringBuilder("제작진\n\n만든 사람   Jay\n개발 도움   Claude\n\n");
            for (int i = 0; i < attributed.Count && i < AttributionsPerPage; i++) Attribution(first, attributed[i]);
            first.Append('\n').Append(LicenseLinks);

            var second = new StringBuilder("제작진\n\n");
            for (int i = AttributionsPerPage; i < attributed.Count; i++) Attribution(second, attributed[i]);
            var thanks = new List<string>();
            foreach (var credit in All)
                if (!RequiresAttribution(credit) && !thanks.Contains(credit.Author)) thanks.Add(credit.Author);
            second.Append("\nCC0 재료   ").Append(string.Join(", ", thanks)).Append("\n\n");
            second.Append("글꼴   Noto Sans KR (SIL Open Font License 1.1)\n엔진   Unity\n\n").Append(LicenseLinks);
            return new[] { first.ToString(), second.ToString() };
        }

        static void Attribution(StringBuilder text, CreditEntry credit)
        {
            if (credit.Author == MacLeod)
                text.Append('"').Append(credit.Title).Append("\" ").Append(MacLeod)
                    .Append("\nLicensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/\n");
            else
                text.Append('"').Append(credit.Title).Append("\" — ").Append(credit.Author).Append(" (").Append(credit.License).Append(")\n");
            text.Append("  ").Append(credit.Url).Append('\n');
            if (!string.IsNullOrEmpty(credit.Changes)) text.Append("  바꾼 점: ").Append(credit.Changes).Append('\n');
        }

        static CreditEntry Entry(string title, string author, string url, string license, string use, string changes = "")
        {
            return new CreditEntry { Title = title, Author = author, Url = url, License = license, Use = use, Changes = changes };
        }
    }
}
