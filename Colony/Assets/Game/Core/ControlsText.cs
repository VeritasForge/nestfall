using System.Collections.Generic;
using System.Text;

namespace Colony.Core
{
    // 조작법 한 장(처음 켰을 때 출동 안내 다음, 멈춤 메뉴의 "조작법"). 표는 설계 4절 그대로이고,
    // 키는 게임의 실제 입력 설정(PlayerControls, 단말기의 E, 멈춤 메뉴의 Esc)과 같아야 한다.
    // 화면에는 한 줄에 두 항목씩(둘째 항목은 가운데부터) 왼쪽 맞춤으로 8줄을 놓는다(TextMesh Pro 태그).
    // 6단계에 조준(오른쪽 클릭)·수류탄(G)·칼(4)·근접 공격(F: 총을 들면 총으로 때리고 칼을 들면 칼로 벤다)·더블 점프·지도(M)를 더했다.
    public static class ControlsText
    {
        public const string Title = "조작법";

        public static readonly IReadOnlyList<(string Action, string Keys)> Rows = new[]
        {
            ("이동", "W A S D"),
            ("둘러보기", "마우스"),
            ("사격", "왼쪽 클릭"),
            ("조준", "오른쪽 클릭"),
            ("재장전", "R"),
            ("수류탄", "G"),
            ("대시", "Shift"),
            ("점프", "Space (공중에서 한 번 더)"),
            ("근접 공격", "F"),
            ("칼", "4"),
            ("무기 바꾸기", "1 · 2 · 3"),
            ("사용", "E"),
            ("지도", "M"),
            ("마우스 감도", "- / ="),
            ("멈춤", "Esc"),
        };

        public static string Body { get; } = MakeBody();

        static string MakeBody()
        {
            var text = new StringBuilder("<align=left><line-height=108%>");
            for (int i = 0; i < Rows.Count; i += 2)
            {
                if (i > 0) text.Append('\n');
                text.Append("<indent=6%>").Append(Item(Rows[i]));
                if (i + 1 < Rows.Count) text.Append("<pos=50%>").Append(Item(Rows[i + 1]));
            }
            return text.ToString();
        }

        static string Item((string Action, string Keys) row) => $"{row.Action}  <b>{row.Keys}</b>";
    }
}
