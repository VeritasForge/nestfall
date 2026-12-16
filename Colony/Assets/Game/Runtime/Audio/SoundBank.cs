using System;
using UnityEngine;

namespace Colony.Game
{
    // 소리 하나의 설정: 파일 여러 개(무작위로 하나), 크기, 높낮이와 그 떨림(같은 소리가 반복돼도 덜 기계적으로), 한 프레임 최대 횟수.
    [Serializable]
    public sealed class SoundEntry
    {
        public SoundCue cue;
        public AudioClip[] clips = new AudioClip[0];
        [Range(0f, 1f)] public float volume = 0.8f;
        public float pitch = 1f;            // 기본 높낮이(같은 파일을 낮춰 다른 소리로 쓸 때)
        public float pitchJitter = 0.05f;
        public int maxPerFrame = 4;
        public float maxDistance = 30f;     // 이 거리에서 소리가 0이 된다(2m부터 고르게 줄어든다)
    }

    // 사건(SoundCue)마다의 소리 설정 모음(Audio/SoundBank.asset, AudioBuilder가 채운다).
    [CreateAssetMenu(menuName = "Colony/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        public SoundEntry[] entries = new SoundEntry[0];

        // 22개를 차례로 본다. 저장해 두지 않는다 — 재생 사이에 도메인을 다시 읽지 않으므로, 다시 조립한 설정이 바로 보이게.
        public SoundEntry Get(SoundCue cue)
        {
            foreach (var entry in entries)
                if (entry != null && entry.cue == cue) return entry;
            return null;
        }
    }
}
