using System;
using System.Collections.Generic;

namespace Colony.Core
{
    // 기록 조각 하나: 식민지 주민이나 앞서 투입된 해병이 남긴 짧은 글.
    public sealed class RecordEntry
    {
        public int Id;          // 1부터. 번호 순서대로 읽으면 이야기가 드러난다
        public string Title;
        public string Author;
        public string Body;
    }

    // 게임 속 글: 출동 안내(처음 켤 때), 기록 조각 12개, 엔딩 글, 제작진 목록.
    // 다른 작품의 이름, 회사, 부대, 괴물을 쓰지 않는다. 글은 Jay가 읽어 보고 고친다.
    public static class Story
    {
        public const int RecordCount = Progress.RecordCount;

        public const string BriefingTitle = "출동 명령";

        public const string Briefing =
            "채굴 식민지 베른 광구와의 연락이 열하루째 끊겼다.\n" +
            "마지막 신호는 지하 깊은 갱도에서 온 짧은 구조 요청 하나뿐이었다.\n" +
            "해병 대원은 식민지로 강하해 무슨 일이 있었는지 확인하고, 길을 막는 것은 모두 소탕한다.\n" +
            "대원이 쓰러지면 궤도의 수송선에서 다음 대원이 이어서 투입된다.";

        // 이야기 인트로(6단계): 출동 안내 글의 네 줄을 장면 네 장에 나눠 담는다. 장면 그림은 IntroScreen이 Shot에 맞춰 그린다.
        public static readonly IReadOnlyList<IntroPage> IntroPages = MakeIntroPages();

        static IReadOnlyList<IntroPage> MakeIntroPages()
        {
            var shots = new[] { IntroShot.FarPlanet, IntroShot.CloseUp, IntroShot.Nest, IntroShot.Ship };
            var lines = Briefing.Split('\n');
            var pages = new IntroPage[lines.Length];
            for (int i = 0; i < lines.Length; i++)
                pages[i] = new IntroPage { Text = lines[i], Shot = shots[Math.Min(i, shots.Length - 1)] };
            return pages;
        }

        const string Supervisor = "채굴 감독 한서진";
        const string Geologist = "지질 기술자 오민재";
        const string Medic = "의무관 윤채령";
        const string Marine = "1차 투입 해병 리온 상병";

        public static readonly IReadOnlyList<RecordEntry> Records = new[]
        {
            Record(1, "새 광맥", Supervisor,
                "7번 갱도 아래에서 새 광맥이 나왔다. 빛깔이 이제까지 본 어떤 광석과도 다르다. " +
                "짙은 청록색인데, 손에 쥐면 이상하게 따뜻하다. 정련 시험 결과만 좋으면 올해 생산량은 걱정하지 않아도 된다. " +
                "다들 오랜만에 웃었다."),
            Record(2, "측정 오류", Geologist,
                "새 광석 표본을 진동 계측기에 올려 두었더니 바늘이 일정하게 흔들린다. 1분에 열두 번쯤, 아주 약하게. " +
                "계측기를 바꿔도 같다. 근처 굴착기의 진동이 바닥을 타고 오는 것이겠지. 보고서에는 장비 오류라고 적었다."),
            Record(3, "손등의 반점", Medic,
                "이번 주에만 광부 여섯 명이 손등에 청록색 반점이 생겼다며 의무실을 찾았다. 아프지도 가렵지도 않다고 한다. " +
                "피부 검사에서도 이상한 것은 나오지 않았다. 광석 가루에 물든 것으로 보고 장갑을 꼭 끼라고만 일렀다. " +
                "그래도 반점이 지워지지 않는 것은 마음에 걸린다."),
            Record(4, "할당량", Supervisor,
                "식민지 운영단이 생산 할당량을 두 배로 올렸다. 새 광석 값이 그만큼 좋다는 뜻이다. " +
                "7번 갱도를 120미터 더 내려 파기로 했다. 오 기술자는 아래쪽 암반이 무르다며 반대했지만, " +
                "무른 암반은 파기 쉽다는 뜻이기도 하다. 교대를 세 번으로 늘린다."),
            Record(5, "숨소리", "광부 강태호",
                "오늘 아래쪽 막장에서 박 씨가 돌아오지 않았다. 마지막으로 본 사람은, 박 씨가 벽에 귀를 대고 서 있었다고 했다. " +
                "우리도 가서 귀를 대 봤다. 벽 안에서 무언가가 천천히 들이쉬고 내쉬는 소리가 났다. " +
                "아무도 그 이야기를 감독에게 하지 않았다."),
            Record(6, "바뀌는 길", "통신 기사 서하은",
                "밤사이 3번 통로가 막히고, 없던 굴이 그 옆에 뚫렸다. 굴 벽은 매끈하고 축축하며 희미하게 빛난다. " +
                "바깥 중계기와 연결이 끊긴 지 사흘째다. 남은 전력을 모아 궤도로 구조 요청을 보냈다. " +
                "누군가 이걸 듣는다면, 지도를 믿지 말 것."),
            Record(7, "찾았다", Medic,
                "실종된 박 씨를 찾았다. 막장 안쪽, 벽에서 자라난 빛나는 덩굴에 감싸인 채였다. " +
                "숨은 쉬고 있었고, 맥박은 1분에 열두 번이었다. 덩굴을 자르려 하자 벽 전체가 움찔했다. " +
                "우리는 그를 데려오지 못했다."),
            Record(8, "첫 분대", Marine,
                "분대 여섯 명이 강하했다. 첫 갱도까지는 조용했다. 문을 지나자 벽 틈에서 작은 것들이 쏟아져 나왔고, " +
                "등 뒤의 문이 저절로 닫혔다. 지금은 셋 남았다. " +
                "이 기록을 보는 대원에게: 문이 잠기면 다 쓰러뜨려야 열린다."),
            Record(9, "핏줄", Geologist,
                "광맥 탐사 지도를 전부 겹쳐 보았다. 광맥들은 한 점을 향해 가지를 뻗으며 모인다. 나무뿌리가 아니라 핏줄 모양이다. " +
                "그 한 점은 7번 갱도 맨 아래, 우리가 지금 파 들어가는 곳이다. " +
                "내일 아침 감독에게 굴착을 멈추자고 말할 것이다."),
            Record(10, "샘플 명령", Marine,
                "궤도에서 새 명령이 왔다. 쓰러뜨린 생물의 조직을 샘플로 모아 올려 보내라고 한다. 수송선에서 그걸로 장비를 만든다고. " +
                "쓸모가 있으니 모으긴 하겠다. 하지만 이 조직은 갱도 벽의 광석과 똑같은 청록색이다. " +
                "아무도 그 점을 묻지 않는다."),
            Record(11, "광석이 아니었다", Supervisor,
                "오 기술자가 옳았다. 7번 갱도 맨 아래에서 굴착기 날이 부러졌다. 돌이 아니라 질기고 따뜻한 무언가에 걸렸다. " +
                "날을 빼내자 틈에서 청록색 진액이 흘러나왔고, 그날 밤 처음으로 그것들이 올라왔다. " +
                "우리가 판 것은 광석이 아니었다."),
            Record(12, "뒤에 올 대원에게", Medic,
                "의무실 문을 잠그고 이 글을 쓴다. 샘플을 다룬 내 손등에도 청록 반점이 생겼다. 광부들과 똑같은 반점이다. " +
                "뒤에 올 대원에게: 당신들이 모아 가는 샘플은 광석과 같은 것이다. " +
                "그것이 무엇인지 알기 전에는 너무 많이 가져가지 말라. 둥지 중심에 답이 있다."),
        };

        // 보스를 쓰러뜨린 뒤의 마지막 진실. 한 장씩 넘겨 읽는다.
        public static readonly IReadOnlyList<string> EndingPages = new[]
        {
            "둥지 여왕이 쓰러지자 둥지 중심 전체가 길게 숨을 내쉬었다.\n벽을 덮은 빛이 하나씩 꺼져 갔다.",
            "빛이 꺼진 벽 너머로, 대원은 그것을 보았다.\n갱도보다 깊고 식민지보다 큰, 땅속에 웅크려 잠든 하나의 몸.\n" +
            "광맥이라 부르던 청록색 줄기는 모두 그 몸의 핏줄이었다.",
            "베른 광구 사람들이 캐낸 \"광석\"은 그 몸의 살이었다.\n생물들은 침입자가 아니었다.\n" +
            "상처 입은 몸이 스스로를 지키려고 길을 막고, 새 굴을 뚫고, 파고드는 것들을 쫓아낸 것이다.\n" +
            "여왕은 그 상처를 지키던 문지기였다.",
            "대원들이 쓰러뜨린 생물에서 모아 올린 샘플도,\n수송선이 장비로 바꾼 그 조직도,\n모두 같은 몸에서 나온 것이었다.\n" +
            "식민지가 한 일을, 해병대도 똑같이 하고 있었다.",
            "대원은 궤도로 마지막 보고를 보냈다.\n\"7번 갱도를 무너뜨린다. 샘플은 더 보내지 않는다.\"\n" +
            "폭약이 터지고, 잠든 몸 위로 흙과 바위가 덮였다.\n땅속 깊은 곳에서 숨소리가 조금씩 느려졌다.\n\n— 베른 광구 작전 종료",
        };

        // 엔딩 끝의 제작진 장 둘(외부 재료의 출처 표기 포함). Credits가 만든다.
        public static IReadOnlyList<string> CreditPages => Colony.Core.Credits.Pages();

        public static RecordEntry Get(int id)
        {
            foreach (var record in Records)
                if (record.Id == id) return record;
            return null;
        }

        static RecordEntry Record(int id, string title, string author, string body)
        {
            return new RecordEntry { Id = id, Title = title, Author = author, Body = body };
        }
    }

    // 인트로 장면의 그림: 멀리 보이는 행성, 가까이 다가간 행성, 초록 빛이 보이는 행성, 궤도의 수송선 쪽(어둠).
    public enum IntroShot { FarPlanet, CloseUp, Nest, Ship }

    public sealed class IntroPage
    {
        public string Text;
        public IntroShot Shot;
    }
}
