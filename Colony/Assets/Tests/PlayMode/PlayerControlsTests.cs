using System.Linq;
using NUnit.Framework;

namespace Colony.Game.Tests
{
    // 조작법 화면의 키는 게임의 실제 입력 설정과 같아야 한다(E는 단말기, Esc는 멈춤 메뉴가 따로 듣는다).
    public class PlayerControlsTests
    {
        [Test]
        public void Controls_page_keys_are_the_real_bindings()
        {
            using var controls = new PlayerControls();
            var paths = controls.BindingPaths.ToList();
            foreach (var path in new[]
            {
                "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d", "<Mouse>/leftButton", "<Keyboard>/r",
                "<Keyboard>/leftShift", "<Keyboard>/space", "<Keyboard>/f", "<Keyboard>/1", "<Keyboard>/2", "<Keyboard>/3",
                "<Keyboard>/minus", "<Keyboard>/equals", "<Mouse>/rightButton", "<Keyboard>/g", "<Keyboard>/4", "<Keyboard>/m",
            })
                CollectionAssert.Contains(paths, path);
        }
    }
}
