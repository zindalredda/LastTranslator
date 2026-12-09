using System.Collections.Generic;
using UnityEngine;

namespace LastTranslator.Sound
{
    /// <summary>
    /// 소리 묶음. ScriptableObjects/SoundLibrary.asset 하나만 둔다.
    /// Build Game Scene이 Audio/SFX, Audio/Ambience, Audio/BGM의 WAV(Tools/AudioGen/gen_audio.py로 생성)로 채운다.
    /// 소리는 파일 이름으로 찾는다: Ink "# sfx: glass_tap_3" → SFX/glass_tap_3.wav
    /// </summary>
    [CreateAssetMenu(menuName = "Last Translator/Sound Library")]
    public sealed class SoundLibrary : ScriptableObject
    {
        public AudioClip[] sfx = new AudioClip[0];
        public AudioClip[] ambience = new AudioClip[0];
        public AudioClip[] music = new AudioClip[0];

        [System.NonSerialized] Dictionary<string, AudioClip> _map;
        [System.NonSerialized] int _mapCount = -1;

        public AudioClip Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            // Play Mode에서 도메인 재로드를 끈 설정이라 캐시가 플레이를 넘어 남는다. 목록이 바뀌면 다시 만든다
            int count = sfx.Length + ambience.Length + music.Length;
            if (_map == null || _mapCount != count)
            {
                _mapCount = count;
                _map = new Dictionary<string, AudioClip>();
                foreach (var group in new[] { sfx, ambience, music })
                    foreach (var c in group)
                        if (c != null) _map[c.name] = c;
            }
            return _map.TryGetValue(id, out var clip) ? clip : null;
        }

        void OnValidate() => _map = null;
        void OnEnable() => _map = null;
    }
}
