using System;
using UnityEngine;

namespace Colony.Game
{
    // 수송선의 단말기 하나(기록, 장비, 강하정). 바라보면 안내 문구가 뜨고, E를 누르면 쓰임을 알린다.
    // 충돌체가 있어야 바라보는 것을 알 수 있다(Interactor가 광선으로 찾는다).
    public sealed class Terminal : MonoBehaviour
    {
        [SerializeField] string prompt = "사용";

        public string Prompt => prompt;
        public event Action Used;

        public void Use()
        {
            SoundBoard.Play2D(SoundCue.UiClick);
            Used?.Invoke();
        }
    }
}
