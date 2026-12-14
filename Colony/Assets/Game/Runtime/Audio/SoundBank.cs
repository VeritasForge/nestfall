using System;
using System.Collections.Generic;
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
    }

    // 사건(SoundCue)마다의 소리 설정 모음(Audio/SoundBank.asset, AudioBuilder가 채운다).
    [CreateAssetMenu(menuName = "Colony/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        public SoundEntry[] entries = new SoundEntry[0];

        Dictionary<SoundCue, SoundEntry> _byCue;

        public SoundEntry Get(SoundCue cue)
        {
            if (_byCue == null || _byCue.Count != entries.Length)
            {
                _byCue = new Dictionary<SoundCue, SoundEntry>();
                foreach (var entry in entries)
                    if (entry != null) _byCue[entry.cue] = entry;
            }
            return _byCue.TryGetValue(cue, out var found) ? found : null;
        }
    }
}
