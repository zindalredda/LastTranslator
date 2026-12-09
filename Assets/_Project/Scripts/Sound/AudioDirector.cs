using System.Collections;
using System.Collections.Generic;
using LastTranslator.Save;
using LastTranslator.UI;
using UnityEngine;

namespace LastTranslator.Sound
{
    /// <summary>
    /// 소리 담당. 음악과 환경음은 각각 두 소스를 엇갈려 부드럽게 바꾸고, 효과음은 소스 몇 개를 돌려 쓴다.
    ///   음악·환경음: 장면(# scene:)이 바뀔 때 AudioCues 표대로
    ///   효과음: Ink # sfx:, 소리가 있는 # fx:, 버튼, 퍼즐, 알림
    ///   자아 드론: 자아가 흔들릴수록 커지는 낮은 공명 (EgoBandPresenter.Intensity를 따른다)
    /// 메뉴가 열려 Time.timeScale이 0이어도 소리는 이어진다 (페이드는 unscaled 시간).
    /// 음량: 전체 = AudioListener.volume, 음악 / 효과음·환경음 = GameSettings.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        [SerializeField] SoundLibrary library;
        [SerializeField] int sfxVoices = 10;
        [SerializeField, Range(0, 1)] float musicLevel = 0.55f;
        [SerializeField, Range(0, 1)] float ambienceLevel = 0.5f;
        [SerializeField, Range(0, 1)] float droneLevel = 0.45f;

        sealed class Fader
        {
            public AudioSource Source;
            public float Level;   // 0~1 지금
            public float Target;  // 0~1 목표
            public float Speed;   // 초당 변화
        }

        readonly List<Fader> _music = new List<Fader>();
        readonly List<Fader> _amb = new List<Fader>();
        readonly List<AudioSource> _sfx = new List<AudioSource>();
        AudioSource _drone;
        float _droneLevel;
        int _nextSfx;
        string _musicId, _ambId;
        Coroutine _rhythmHere, _rhythmNear;

        /// <summary>이야기 진행 중에만 자아 드론을 낸다.</summary>
        public bool StoryActive { get; set; }

        public static void Play(string id, float volume = 1f, float pitch = 1f)
        {
            if (Instance != null) Instance.PlaySfx(id, volume, pitch);
        }

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < 2; i++)
            {
                _music.Add(new Fader { Source = MakeSource("Music" + i, true) });
                _amb.Add(new Fader { Source = MakeSource("Ambience" + i, true) });
            }
            for (int i = 0; i < sfxVoices; i++) _sfx.Add(MakeSource("Sfx" + i, false));
            _drone = MakeSource("EgoDrone", true);
            if (library == null)
                Debug.LogError("[Audio] AudioDirector에 SoundLibrary가 연결되지 않았습니다. Last Translator → Build Game Scene을 다시 누르세요.");
            _drone.clip = library != null ? library.Find(AudioCues.EgoDrone) : null;
            _drone.volume = 0;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        AudioSource MakeSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0;
            s.ignoreListenerPause = true;
            return s;
        }

        // ── 음악, 환경음 ─────────────────────────────

        public void PlayMusic(string id, float fade = 2.5f) => Switch(_music, ref _musicId, id, fade);

        public void PlayAmbience(string id, float fade = 2f) => Switch(_amb, ref _ambId, id, fade);

        void Switch(List<Fader> pair, ref string current, string id, float fade)
        {
            if (id == null) return;           // 그대로
            if (id == current) return;
            current = id;
            float speed = 1f / Mathf.Max(0.05f, fade);
            foreach (var f in pair)
            {
                f.Target = 0;
                f.Speed = speed;
            }
            var clip = library != null ? library.Find(id) : null;
            if (clip == null)
            {
                if (id.Length > 0 && library != null) Debug.LogWarning($"[Audio] 소리 없음: {id}. python Tools/AudioGen/gen_audio.py 를 실행하고 Build Game Scene을 다시 누르세요.");
                return;
            }
            // 조용한 쪽 소스를 새 곡에 쓴다
            var next = pair[0].Level <= pair[1].Level ? pair[0] : pair[1];
            next.Source.clip = clip;
            next.Source.time = 0;
            next.Source.Play();
            next.Target = 1;
        }

        /// <summary># scene: 이 바뀔 때.</summary>
        public void OnScene(string scene)
        {
            var (amb, music) = AudioCues.ForScene(scene);
            PlayAmbience(amb);
            PlayMusic(music);
        }

        /// <summary># fx: 연출 중 소리가 있는 것.</summary>
        public void OnFx(string fx)
        {
            var id = AudioCues.ForFx(fx);
            if (id != null) PlaySfx(id);
        }

        /// <summary># title: 장 제목 카드와 엔딩 제목.</summary>
        public void OnTitleCard(string title)
        {
            PlaySfx("title_card", 0.8f);
            if (title != null && title.StartsWith("엔딩"))
                PlayMusic(title.Trim().EndsWith("E") ? "bgm_harmony" : "bgm_ending", 4f);
        }

        public void OnTitleScreen()
        {
            StoryActive = false;
            PlayAmbience("", 1.5f);
            PlayMusic(AudioCues.TitleMusic, 2f);
        }

        /// <summary>새 게임이나 불러오기 직전. 첫 장면이 환경음·음악을 새로 정한다.</summary>
        public void BeginStory()
        {
            StoryActive = true;
            PlayMusic("", 1.5f);
            PlayAmbience("", 1.0f);
        }

        // ── 효과음 ─────────────────────────────

        public void PlaySfx(string id, float volume = 1f, float pitch = 1f)
        {
            var clip = library != null ? library.Find(id) : null;
            if (clip == null)
            {
                if (library != null) Debug.Log($"[SFX] {id} (소리 파일 없음)");
                return;
            }
            // 쉬고 있는 소스를 먼저, 없으면 차례로 빼앗는다
            AudioSource src = null;
            for (int i = 0; i < _sfx.Count; i++)
            {
                var s = _sfx[(_nextSfx + i) % _sfx.Count];
                if (!s.isPlaying) { src = s; break; }
            }
            if (src == null) src = _sfx[_nextSfx];
            _nextSfx = (_nextSfx + 1) % _sfx.Count;
            src.clip = clip;
            src.pitch = pitch;
            src.volume = Mathf.Clamp01(volume) * GameSettings.SfxVolume;
            src.Play();
        }

        public void Ui() => PlaySfx("ui_click", 0.5f);

        /// <summary>
        /// 5장 리듬 퍼즐: 자리마다 리듬을 들려준다. pattern 0 없음, 1 한 번, 2 두 번 길게, 3 세 번 짧게.
        /// 여기 = 낮은 소리, 곁 = 4도 위.
        /// </summary>
        public void PlayRhythm(int pattern, bool near)
        {
            if (near)
            {
                if (_rhythmNear != null) StopCoroutine(_rhythmNear);
                _rhythmNear = StartCoroutine(Rhythm(pattern, 1.335f, 0f));
            }
            else
            {
                if (_rhythmHere != null) StopCoroutine(_rhythmHere);
                _rhythmHere = StartCoroutine(Rhythm(pattern, 1f, 0f));
            }
        }

        /// <summary>두 자리를 함께 울린다 (어울림이 맞물리는 순간).</summary>
        public void PlayRhythmTogether(int here, int near)
        {
            PlayRhythm(here, false);
            PlayRhythm(near, true);
        }

        IEnumerator Rhythm(int pattern, float pitch, float delay)
        {
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            switch (pattern)
            {
                case 1:
                    PlaySfx("rhythm_short", 0.8f, pitch);
                    break;
                case 2:
                    for (int i = 0; i < 2; i++)
                    {
                        PlaySfx("rhythm_long", 0.8f, pitch);
                        yield return new WaitForSecondsRealtime(0.85f);
                    }
                    break;
                case 3:
                    for (int i = 0; i < 3; i++)
                    {
                        PlaySfx("rhythm_short", 0.8f, pitch);
                        yield return new WaitForSecondsRealtime(0.3f);
                    }
                    break;
            }
        }

        // ── 매 프레임: 페이드, 음량, 자아 드론 ─────────────────────────────

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Step(_music, dt, musicLevel * GameSettings.MusicVolume);
            Step(_amb, dt, ambienceLevel * GameSettings.SfxVolume);

            float want = 0f;
            if (StoryActive && _drone.clip != null)
            {
                // 흔들림 중반부터 들리기 시작해 위험 구간 깊이만큼 더 커진다
                float i = Mathf.InverseLerp(0.25f, 1f, EgoBandPresenter.Intensity);
                want = Mathf.Clamp01(i * i * 0.7f + EgoBandPresenter.Depth * 0.3f);
            }
            _droneLevel = Mathf.MoveTowards(_droneLevel, want, dt * 0.25f);
            if (_droneLevel > 0.001f && !_drone.isPlaying && _drone.clip != null) _drone.Play();
            if (_droneLevel <= 0.001f && _drone.isPlaying) _drone.Stop();
            _drone.volume = _droneLevel * droneLevel * GameSettings.SfxVolume;
        }

        static void Step(List<Fader> pair, float dt, float scale)
        {
            foreach (var f in pair)
            {
                f.Level = Mathf.MoveTowards(f.Level, f.Target, f.Speed * dt);
                f.Source.volume = f.Level * f.Level * scale; // 귀에 고르게 들리도록 제곱
                if (f.Level <= 0f && f.Target <= 0f && f.Source.isPlaying) f.Source.Stop();
            }
        }
    }
}
