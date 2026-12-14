namespace Colony.Core
{
    // 게임 속 글: 출동 안내(처음 켤 때). 기록 조각과 엔딩 글은 뒤에 더한다.
    // 다른 작품의 이름, 회사, 부대, 괴물을 쓰지 않는다.
    public static class Story
    {
        public const string BriefingTitle = "출동 명령";

        public const string Briefing =
            "채굴 식민지 베른 광구와의 연락이 열하루째 끊겼다.\n" +
            "마지막 신호는 지하 깊은 갱도에서 온 짧은 구조 요청 하나뿐이었다.\n" +
            "해병 대원은 식민지로 강하해 무슨 일이 있었는지 확인하고, 길을 막는 것은 모두 소탕한다.\n" +
            "대원이 쓰러지면 궤도의 수송선에서 다음 대원이 이어서 투입된다.";
    }
}
