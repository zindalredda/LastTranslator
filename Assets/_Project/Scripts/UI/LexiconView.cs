using System;
using LastTranslator.Localization;
using System.Collections.Generic;
using System.Linq;
using LastTranslator.Core.Glyphs;
using LastTranslator.Glyphs;
using LastTranslator.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 공명어 도감. 퍼즐 중에 열어(도감 버튼, Tab) 문양의 모양을 찾아 뜻을 읽는 사전이다.
    /// 위쪽 탭(핵/자리/흐름/세기/결/특수)으로 칸을 바꾸고, 칸에는 이름 대신 모양이 그려져 있다.
    /// 칸을 누르면 오른쪽에 큰 문양, 뜻, 해원이 처음 해독한 장과 그때 옮긴 말이 나온다.
    ///   오른쪽 큰 문양은 해석 노트(지금까지 고른 층을 겹친 것)를 그린다.
    ///   해원이 해독한 칸: 이름이 청록, "해독" 표시
    ///   아직 해독하지 않은 칸: 사전의 뜻만
    ///   특수 울림(부정, [어울림]): 해독하기 전에는 "· · ·"와 흐린 그림자
    /// 해석 노트: 칸을 고를 때마다 그 층이 노트에 들어가 한 울림으로 겹쳐 그려지고, 사전 뜻을 이은 직역이 나온다.
    ///   같은 칸을 다시 고르면 빠진다. 핵은 둘까지(셋째는 둘째를 바꿈), 나머지 층은 하나씩.
    ///   퍼즐에서 열었으면 노트가 지금 울림과 같은 모양이 될 때 알려 준다.
    /// 첫 퍼즐 안내(StartCoach): 지금 울림의 층을 하나씩 짚는다. 짚은 칸과 탭에 ▶가 붙어 깜빡이고,
    ///   그 칸이 노트에 들어가면 다음 층으로 넘어간다. 다 맞추면 퍼즐로 돌아가라고 안내한다.
    /// </summary>
    public sealed class LexiconView : MonoBehaviour
    {
        [SerializeField] TMP_Text heading;
        [SerializeField] TMP_Text guide;           // 퍼즐에서 열었을 때 한 줄 안내
        [SerializeField] Transform tabContainer;
        [SerializeField] Button tabTemplate;
        [SerializeField] Transform grid;
        [SerializeField] Button entryTemplate;     // 자식: Icon(Image), Label(TMP_Text)
        [SerializeField] GlyphLibrary library;     // 칸 그림용 (없으면 글자만)
        [SerializeField] GlyphView glyph;          // 선택 (문양 그림이 없으면 비어 있음)
        [SerializeField] CanvasGroup glyphGroup;
        [SerializeField] TMP_Text entryName;
        [SerializeField] TMP_Text entryFamily;
        [SerializeField] TMP_Text entryMeaning;
        [SerializeField] TMP_Text entryRecord;
        [SerializeField] Button backButton;
        [SerializeField] GlyphView currentGlyph;   // 퍼즐에서 열었을 때 지금 울림 (작게)
        [SerializeField] GameObject currentRoot;
        [Header("해석 노트")]
        [SerializeField] TMP_Text noteLayers;
        [SerializeField] TMP_Text noteReading;
        [SerializeField] TMP_Text noteMatch;
        [SerializeField] Button noteClear;

        static readonly Color Teal = new Color32(0x3F, 0xD1, 0xC4, 0xFF);
        static readonly Color Paper = new Color32(0xF2, 0xEF, 0xE8, 0xFF);
        static readonly Color Dim = new Color32(0x5A, 0x64, 0x6E, 0xFF);
        static readonly Color Gold = new Color32(0xE8, 0xC1, 0x5A, 0xFF);

        readonly List<Button> _tabs = new List<Button>();
        readonly List<Button> _entries = new List<Button>();
        readonly List<LexiconEntry> _entryData = new List<LexiconEntry>();
        Utterance _note = new Utterance();
        Utterance _current;
        bool _blind; // 무한 해독: 모양 일치를 알려 주지 않는다
        Utterance _currentA; // A·B 퍼즐이면 A 울림 (_current는 B)
        Action _onBack;

        // A·B 퍼즐: "지금 울림" 칸을 하나 더 복제해 셋(노트 · A · B)을 나란히 놓는다
        GameObject _currentRootA;
        GlyphView _currentGlyphA;
        TMP_Text _currentLabel, _currentLabelA;
        bool _layoutSaved;
        Vector2 _glyphPos0, _glyphSize0, _curPos0, _curSize0;
        const float PairGlyphSize = 214f, PairGlyphStep = 238f, PairGlyphDrop = 24f; // 작아진 만큼 내려 '비우기' 버튼과 띄운다
        LexiconSection _section = LexiconSection.Core;
        LexiconEntry _selected;

        sealed class CoachStep
        {
            public LexiconSection Section;
            public string Key;
            public string Text;
        }
        readonly List<CoachStep> _coach = new List<CoachStep>();
        int _coachAt = -1; // -1 안내 없음, Count면 다 끝남
        bool Coaching => _coachAt >= 0 && _coachAt < _coach.Count;
        CoachStep Step => Coaching ? _coach[_coachAt] : null;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            tabTemplate.gameObject.SetActive(false);
            entryTemplate.gameObject.SetActive(false);
            backButton.onClick.AddListener(Back);
            if (noteClear != null) noteClear.onClick.AddListener(() => { _note = new Utterance(); RefreshNote(); });
        }

        /// <summary>fromPuzzle이면 퍼즐 위에 겹쳐 열린다. 닫으면 퍼즐로 돌아간다. 마지막에 보던 탭을 기억한다.</summary>
        /// <param name="current">지금 울림 (A·B 퍼즐이면 B)</param>
        /// <param name="currentA">A·B 퍼즐의 A 울림. 주면 노트 · A · B 셋을 나란히 보인다</param>
        /// <param name="blind">무한 해독: 노트가 지금 울림과 같은 모양인지 알려 주지 않는다.</param>
        public void Show(Action onBack, bool fromPuzzle = false, Utterance current = null, Utterance currentA = null, bool blind = false)
        {
            bool compare = current != null && currentGlyph != null;
            bool pair = compare && currentA != null && currentRoot != null;
            if (currentRoot != null) currentRoot.SetActive(compare);
            LayoutCompare(compare, pair);
            if (current != null && currentGlyph != null) currentGlyph.Show(current);
            if (pair && _currentGlyphA != null) _currentGlyphA.Show(currentA);
            _currentA = pair ? currentA : null;
            if (current != _current)
            {
                _note = new Utterance(); // 다른 퍼즐이면 노트를 비운다
                _coachAt = -1;
            }
            _current = current;
            _blind = blind;
            _onBack = onBack;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            heading.text = Loc.T("공명어 도감") + "  <size=60%><color=#3FD1C4>" + Loc.F("해독 {0} / {1}", Lexicon.LearnedCount, Lexicon.All.Count) + "</color></size>";
            if (guide != null)
                guide.text = blind
                    ? "칸을 고를 때마다 해석 노트에 겹쳐진다. 지금 울림과 같은지는 알려 주지 않는다. 눈으로 견줘 읽는다."
                    : fromPuzzle
                    ? "칸을 고를 때마다 해석 노트에 겹쳐진다. 지금 울림과 같은 모양을 만들어 뜻을 읽는다."
                    : "연구소의 공명어 사전. 칸을 고르면 해석 노트에 겹쳐진다. 청록 이름은 해원이 직접 해독한 말이다.";
            var backLabel = backButton.GetComponentInChildren<TMP_Text>();
            if (backLabel != null) backLabel.text = Game.Platform.Keys(fromPuzzle ? "퍼즐로 (Esc)" : "돌아가기 (Esc)");
            BuildTabs();
            Select(_section);
            RefreshNote();
            if (_coachAt >= 0) ShowCoach();
        }

        /// <summary>
        /// 노트 문양과 지금 울림의 자리. 비교 없음: 노트만 가운데 / 하나: 노트 · 지금 울림 /
        /// A·B: 조금 작게 노트 · A · B.
        /// </summary>
        void LayoutCompare(bool compare, bool pair)
        {
            if (glyph == null) return;
            var g = (RectTransform)glyph.transform;
            var c = currentRoot != null ? (RectTransform)currentRoot.transform : null;
            if (!_layoutSaved)
            {
                _layoutSaved = true;
                _glyphPos0 = g.anchoredPosition;
                _glyphSize0 = g.sizeDelta;
                if (c != null)
                {
                    _curPos0 = c.anchoredPosition;
                    _curSize0 = c.sizeDelta;
                    _currentLabel = FindLabel(c);
                }
            }
            if (pair && _currentRootA == null)
            {
                _currentRootA = Instantiate(currentRoot, currentRoot.transform.parent);
                _currentRootA.name = "CurrentA";
                _currentGlyphA = _currentRootA.GetComponentInChildren<GlyphView>(true);
                _currentLabelA = FindLabel(_currentRootA.transform);
            }
            if (_currentRootA != null) _currentRootA.SetActive(pair);

            if (pair)
            {
                var size = new Vector2(PairGlyphSize, PairGlyphSize);
                g.sizeDelta = size;
                g.anchoredPosition = new Vector2(-PairGlyphStep, _glyphPos0.y - PairGlyphDrop);
                var a = (RectTransform)_currentRootA.transform;
                a.sizeDelta = c.sizeDelta = size;
                a.anchoredPosition = new Vector2(0f, _curPos0.y - PairGlyphDrop);
                c.anchoredPosition = new Vector2(PairGlyphStep, _curPos0.y - PairGlyphDrop);
                if (_currentLabelA != null) _currentLabelA.text = "지금 울림 A";
                if (_currentLabel != null) _currentLabel.text = "지금 울림 B";
                return;
            }
            g.sizeDelta = _glyphSize0;
            // 지금 울림이 있으면 노트 문양을 왼쪽으로 비켜 나란히 놓는다
            g.anchoredPosition = new Vector2(compare ? -175f : 0f, _glyphPos0.y);
            if (c != null)
            {
                c.sizeDelta = _curSize0;
                c.anchoredPosition = _curPos0;
            }
            if (_currentLabel != null) _currentLabel.text = "지금 울림";
        }

        static TMP_Text FindLabel(Transform root)
        {
            var t = root.Find("Label");
            return t != null ? t.GetComponent<TMP_Text>() : null;
        }

        // ── 첫 퍼즐 안내 ─────────────────────────────

        /// <summary>
        /// 지금 울림을 층마다 짚어 주는 짧은 안내. Show(…, current) 뒤에 부른다.
        /// 핵 → 자리 → 흐름 → 세기 → 결 순서로, 울림에 있는 층만.
        /// </summary>
        public void StartCoach(Utterance u)
        {
            if (u == null) return;
            _coach.Clear();
            foreach (var c in u.Cores.Distinct())
                _coach.Add(new CoachStep { Section = LexiconSection.Core, Key = Lexicon.Key(c),
                    Text = "가운데 문양은 <b>핵</b>, 무엇이 있는지를 말한다. 짚은 칸이 지금 울림의 핵과 같은 모양이다. 눌러서 해석 노트에 넣는다." });
            if (u.Places.Count > 0)
                _coach.Add(new CoachStep { Section = LexiconSection.Place, Key = Lexicon.Key(u.Places[0]),
                    Text = "바깥 테두리는 <b>자리</b>, 어디인지를 말한다. 「자리」 탭에서 같은 테두리를 눌러 노트에 겹친다." });
            if (u.Flow != Flow.None)
                _coach.Add(new CoachStep { Section = LexiconSection.Flow, Key = Lexicon.Key(u.Flow),
                    Text = "테두리 바깥 곡선은 <b>흐름</b>이다. 「흐름」 탭에서 같은 곡선을 눌러 노트에 겹친다." });
            if (u.Intensity > 0)
                _coach.Add(new CoachStep { Section = LexiconSection.Intensity, Key = Lexicon.IntensityKey(u.Intensity),
                    Text = "바깥 고리의 수는 <b>세기</b>다. 「세기」 탭에서 같은 수를 눌러 노트에 겹친다." });
            if (u.Tone != Tone.None)
                _coach.Add(new CoachStep { Section = LexiconSection.Tone, Key = Lexicon.Key(u.Tone),
                    Text = "핵의 색과 움직임은 <b>결</b>이다. 「결」 탭에서 같은 색을 눌러 노트에 겹친다." });
            _coachAt = 0;
            AdvanceCoach();
            if (Coaching) Select(Step.Section);
            ShowCoach();
        }

        /// <summary>이미 노트에 들어간 층은 건너뛴다.</summary>
        void AdvanceCoach()
        {
            while (Coaching)
            {
                var e = Lexicon.All.FirstOrDefault(x => x.Key == Step.Key);
                if (e == null || !InNote(e)) break;
                _coachAt++;
            }
        }

        void ShowCoach()
        {
            if (_coachAt < 0) return;
            if (guide != null)
            {
                guide.text = Coaching
                    ? $"<color=#E8C15A>▶ {_coachAt + 1} / {_coach.Count}</color>  {Loc.T(Step.Text)}"
                    : Game.Platform.Keys(Loc.Rich("<color=#E8C15A>▶ 다 겹쳤다.</color>  노트 모양이 지금 울림과 같다. 아래 직역을 보고 퍼즐로 돌아가 뜻을 고른다 (Esc)"));
                guide.richText = true;
            }
            RefreshTabs();
            RefreshLabels();
        }

        void Update()
        {
            // 짚은 칸과 탭이 숨 쉬듯 커졌다 작아진다
            var step = Step;
            float pulse = 1f + 0.07f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
            for (int i = 0; i < _entries.Count; i++)
            {
                bool target = step != null && _entryData[i].Key == step.Key;
                _entries[i].transform.localScale = Vector3.one * (target ? pulse : 1f);
            }
            int t = 0;
            foreach (LexiconSection s in Enum.GetValues(typeof(LexiconSection)))
            {
                if (t >= _tabs.Count) break;
                bool target = step != null && s == step.Section && s != _section;
                _tabs[t++].transform.localScale = Vector3.one * (target ? pulse : 1f);
            }
        }

        public void Hide() => gameObject.SetActive(false);

        public void Back()
        {
            Hide();
            _onBack?.Invoke();
        }

        void BuildTabs()
        {
            foreach (var b in _tabs) Destroy(b.gameObject);
            _tabs.Clear();
            foreach (LexiconSection s in Enum.GetValues(typeof(LexiconSection)))
            {
                var section = s;
                var b = Instantiate(tabTemplate, tabContainer);
                b.gameObject.SetActive(true);
                b.onClick.AddListener(() => Select(section));
                _tabs.Add(b);
            }
        }

        void Select(LexiconSection section)
        {
            _section = section;
            RefreshTabs();

            foreach (var b in _entries) Destroy(b.gameObject);
            _entries.Clear();
            _entryData.Clear();
            LexiconEntry first = null;
            foreach (var e in Lexicon.In(section))
            {
                var entry = e;
                bool visible = Lexicon.IsVisible(e);
                bool learned = Lexicon.IsLearned(e);
                var b = Instantiate(entryTemplate, grid);
                b.gameObject.SetActive(true);
                var label = b.transform.Find("Label")?.GetComponent<TMP_Text>() ?? b.GetComponentInChildren<TMP_Text>();
                label.text = visible ? Loc.Compose(e.Name) : "· · ·";
                label.color = learned ? Teal : visible ? Paper : Dim;
                label.richText = true;
                var icon = b.transform.Find("Icon")?.GetComponent<Image>();
                if (icon != null) SetIcon(icon, e, visible);
                b.onClick.AddListener(() => { ShowEntry(entry); Toggle(entry); });
                _entries.Add(b);
                _entryData.Add(e);
                if (first == null || (_selected != null && _selected.Key == e.Key)) first = e;
            }
            ShowEntry(first);
            RefreshLabels();
        }

        void RefreshTabs()
        {
            int i = 0;
            var step = Step;
            foreach (LexiconSection s in Enum.GetValues(typeof(LexiconSection)))
            {
                if (i >= _tabs.Count) break;
                var label = _tabs[i++].GetComponentInChildren<TMP_Text>();
                if (!label.enableAutoSizing)
                {
                    // 영어 탭 이름(Intensity, Special)이 칸보다 길면 접지 않고 줄인다
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.fontSizeMax = label.fontSize;
                    label.fontSizeMin = label.fontSize * 0.6f;
                    label.enableAutoSizing = true;
                }
                bool point = step != null && step.Section == s && s != _section;
                label.text = point ? "▶ " + Lexicon.SectionLabel(s) : Lexicon.SectionLabel(s);
                label.color = point ? Gold : s == _section ? Teal : Paper;
            }
        }

        // ── 해석 노트 ─────────────────────────────

        /// <summary>칸 하나를 노트에 넣거나 뺀다.</summary>
        void Toggle(LexiconEntry e)
        {
            if (!Lexicon.IsVisible(e)) return;
            var s = e.Sample;
            switch (e.Section)
            {
                case LexiconSection.Core:
                    ToggleCore(s.Cores[0]);
                    break;
                case LexiconSection.Place:
                    var p = s.Places[0];
                    if (_note.Places.Contains(p)) _note.Places.Remove(p);
                    else { _note.Places.Clear(); _note.Places.Add(p); }
                    break;
                case LexiconSection.Flow:
                    _note.Flow = _note.Flow == s.Flow ? Flow.None : s.Flow;
                    break;
                case LexiconSection.Intensity:
                    _note.Intensity = _note.Intensity == s.Intensity ? 0 : s.Intensity;
                    break;
                case LexiconSection.Tone:
                    _note.Tone = _note.Tone == s.Tone ? Tone.None : s.Tone;
                    break;
                default:
                    if (e.Key == Lexicon.NegationKey) ToggleCore(CoreGlyph.Silence);
                    else if (_note.IsHarmony) { _note.Cores.Clear(); _note.Places.Clear(); }
                    else
                    {
                        _note.Cores = new List<CoreGlyph> { CoreGlyph.Different, CoreGlyph.Gather };
                        _note.Places = new List<Place> { Place.Here, Place.Near };
                    }
                    break;
            }
            RefreshNote();
        }

        void ToggleCore(CoreGlyph c)
        {
            if (_note.Cores.Contains(c)) _note.Cores.Remove(c);
            else if (_note.Cores.Count < 2) _note.Cores.Add(c);
            else _note.Cores[1] = c;
            // [어울림]이 깨지면 두 번째 자리는 남길 수 없다
            if (_note.Places.Count > 1 && !_note.IsHarmony) _note.Places.RemoveRange(1, _note.Places.Count - 1);
        }

        bool InNote(LexiconEntry e)
        {
            var s = e.Sample;
            switch (e.Section)
            {
                case LexiconSection.Core: return _note.Cores.Contains(s.Cores[0]);
                case LexiconSection.Place: return _note.Places.Contains(s.Places[0]);
                case LexiconSection.Flow: return _note.Flow == s.Flow;
                case LexiconSection.Intensity: return _note.Intensity == s.Intensity;
                case LexiconSection.Tone: return _note.Tone == s.Tone;
                default: return e.Key == Lexicon.NegationKey ? _note.IsNegation && !_note.IsRepetition : _note.IsHarmony;
            }
        }

        /// <summary>노트에 들어간 칸은 금색 이름에 점을 붙인다.</summary>
        void RefreshLabels()
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entryData[i];
                if (!Lexicon.IsVisible(e)) continue;
                var label = _entries[i].transform.Find("Label")?.GetComponent<TMP_Text>() ?? _entries[i].GetComponentInChildren<TMP_Text>();
                bool on = InNote(e);
                bool point = !on && Step != null && Step.Key == e.Key;
                label.text = on ? "● " + Loc.Compose(e.Name) : point ? "▶ " + Loc.Compose(e.Name) : Loc.Compose(e.Name);
                label.color = on || point ? Gold : Lexicon.IsLearned(e) ? Teal : Paper;
            }
        }

        void RefreshNote()
        {
            if (Coaching)
            {
                int before = _coachAt;
                AdvanceCoach();
                if (_coachAt != before) ShowCoach();
            }
            RefreshLabels();
            bool empty = NoteEmpty;
            DrawGlyph();
            if (noteLayers != null)
            {
                string Slot(string label, string value) =>
                    value == null ? $"<color=#5A646E>{Loc.T(label)} —</color>" : $"<color=#3FD1C4>{Loc.T(label)}</color> {Loc.T(value)}";
                noteLayers.text = string.Join("    ", new[]
                {
                    Slot("핵", _note.Cores.Count == 0 ? null : string.Join(" + ", _note.Cores.Select(c => "[" + Loc.T(GlyphNames.Of(c)) + "]"))),
                    Slot("자리", _note.Places.Count == 0 ? null : string.Join("·", _note.Places.Select(p => Loc.T(GlyphNames.Of(p))))),
                    Slot("흐름", _note.Flow == Flow.None ? null : GlyphNames.Of(_note.Flow)),
                    Slot("세기", _note.Intensity == 0 ? null : _note.Intensity.ToString()),
                    Slot("결", _note.Tone == Tone.None ? null : GlyphNames.Of(_note.Tone)),
                });
            }
            if (noteReading != null)
                noteReading.text = empty
                    ? "<color=#5A646E>도감에서 칸을 고르면 여기에 겹쳐진다.</color>"
                    : "<color=#E8C15A>직역</color>  " + Lexicon.Reading(_note);
            if (noteMatch != null)
                noteMatch.text = _current == null || empty || _blind ? ""
                    : _currentA != null && SameShape(_note, _currentA) ? "지금 울림 A와 모양이 같다"
                    : SameShape(_note, _current) ? (_currentA != null ? "지금 울림 B와 모양이 같다" : "지금 울림과 모양이 같다")
                    : "";
        }

        bool NoteEmpty => _note.Cores.Count == 0 && _note.Places.Count == 0 && _note.Flow == Flow.None
                          && _note.Intensity == 0 && _note.Tone == Tone.None;

        /// <summary>오른쪽 큰 문양: 노트에 겹친 울림. 노트가 비었으면 고른 칸의 본보기를 흐리게.</summary>
        void DrawGlyph()
        {
            if (glyph == null) return;
            glyph.gameObject.SetActive(true);
            if (!NoteEmpty)
            {
                glyph.Show(_note);
                if (glyphGroup != null) glyphGroup.alpha = 1f;
            }
            else if (_selected != null)
            {
                glyph.Show(_selected.Sample);
                if (glyphGroup != null) glyphGroup.alpha = Lexicon.IsVisible(_selected) ? 0.35f : 0.12f;
            }
        }

        static bool SameShape(Utterance a, Utterance b) =>
            a.Cores.Count == b.Cores.Count && a.Cores.OrderBy(x => x).SequenceEqual(b.Cores.OrderBy(x => x)) &&
            a.Places.Count == b.Places.Count && a.Places.OrderBy(x => x).SequenceEqual(b.Places.OrderBy(x => x)) &&
            a.Flow == b.Flow && a.Intensity == b.Intensity && a.Tone == b.Tone;

        /// <summary>칸 그림: 그 층만 따로 그린다. 결은 [닿음]에 결의 색을 입힌다.</summary>
        void SetIcon(Image icon, LexiconEntry e, bool visible)
        {
            Sprite sprite = null;
            Color color = Teal;
            if (library != null)
            {
                var u = e.Sample;
                switch (e.Section)
                {
                    case LexiconSection.Core:
                        sprite = library.CoreSprite(u.Cores[0]);
                        color = Paper;
                        break;
                    case LexiconSection.Place:
                        sprite = library.Rim(u.Places[0]); // 모두는 테두리가 없어 빈 칸
                        break;
                    case LexiconSection.Flow:
                        sprite = library.FlowArrow(u.Flow);
                        break;
                    case LexiconSection.Intensity:
                        sprite = library.Ring(u.Intensity - 1); // 가장 바깥 고리. 겹친 모습은 오른쪽 큰 문양에서
                        break;
                    case LexiconSection.Tone:
                        sprite = library.CoreSprite(u.Cores[0]);
                        color = Palette.Of(u.Tone);
                        break;
                    default:
                        sprite = library.CoreSprite(u.Cores[0]);
                        color = Paper;
                        break;
                }
            }
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.preserveAspect = true;
            icon.color = visible ? color : new Color(color.r, color.g, color.b, 0.12f);
            // 결 칸은 색만으로는 갈리지 않으니 결의 몸짓(떨림, 옅어짐, 떠오름)을 그대로 보여 준다
            if (e.Section == LexiconSection.Tone && sprite != null)
                icon.gameObject.AddComponent<ToneIcon>().Init(e.Sample.Tone, color, visible ? 1f : 0.12f);
        }

        void ShowEntry(LexiconEntry e)
        {
            if (e == null) return;
            _selected = e;
            bool visible = Lexicon.IsVisible(e);
            var record = MetaProgress.Word(e.Key);

            DrawGlyph();

            if (!visible)
            {
                entryName.text = "? ? ?";
                entryFamily.text = Lexicon.SectionLabel(e.Section);
                entryMeaning.text = "사전에 없는 울림이다. 아직 아무도 읽지 못했다.";
                entryRecord.text = "";
                return;
            }

            entryName.text = Loc.Compose(e.Name);
            entryFamily.text = Loc.Compose(e.Family);
            entryMeaning.text = Loc.T(e.Meaning);
            if (record == null)
            {
                entryRecord.text = "<color=#6B757F>아직 해원이 직접 해독하지 않았다.</color>";
            }
            else
            {
                string where = record.chapter > 0 ? Loc.F("{0}장에서 해원이 해독", record.chapter) : Loc.T("해원이 해독");
                entryRecord.text = string.IsNullOrEmpty(record.example)
                    ? $"<color=#3FD1C4>{where}</color>"
                    : $"<color=#3FD1C4>{where}</color>\n<color=#E8C15A>{Loc.T("해원이 옮긴 말")}</color>  “{Loc.T(record.example)}”";
            }
        }
    }
}
