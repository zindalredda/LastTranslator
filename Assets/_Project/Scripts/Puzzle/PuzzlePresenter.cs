using System;
using LastTranslator.Localization;
using System.Collections.Generic;
using System.Linq;
using LastTranslator.Core.Glyphs;
using LastTranslator.Sound;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.Puzzle
{
    /// <summary>
    /// 퍼즐 화면. 왼쪽에 문양(GlyphView)만 보여 준다. 뜻을 적어 주지 않는다:
    /// 플레이어가 "도감" 버튼(Tab)으로 공명어 도감을 열어 모양을 찾아보며 해석한다.
    /// 문양 아래 줄(utteranceText)에는 읽는 법 안내만 쓴다.
    /// 조립 퍼즐에서는 고른 조각이 바로 문양으로 그려진다.
    ///   해독: 선택지 중 하나. result "wrong"은 불협화음 후 다시 고르기
    ///   조립: 핵 조각을 골라(최대 2개) 보내기. 정답 울림과 맞아야 통과.
    ///         freeForm이면 문법 안의 조합은 무엇이든 통과하고 결과는 "Touch+Silence" 같은 핵 이름
    ///   리듬: 5장 어울림. 자리마다 리듬을 골라 함께 울린다. 정답: 여기 = 두 번 길게, 곁 = 세 번 짧게.
    ///         세 번 틀리면 아버지 힌트를 다시 보여 준다. 그만두면 giveUpResult
    /// 해독에 성공하면 그 울림의 층을 공명어 도감(Lexicon)에 기록한다.
    /// 오답("wrong"), 결을 놓친 답("missed"), 그만두기는 기록하지 않고, "partial"은 핵과 자리만 기록한다.
    /// </summary>
    public sealed class PuzzlePresenter : MonoBehaviour
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text utteranceText;
        [SerializeField] TMP_Text promptText;
        [SerializeField] TMP_Text feedbackText;
        [SerializeField] Transform optionContainer;
        [SerializeField] Button optionTemplate;
        [SerializeField] Button sendButton;
        [SerializeField] Glyphs.GlyphView glyphView; // 선택
        [SerializeField] Button lexiconButton;       // 선택: 도감 열기
        [SerializeField] TMP_Text headingLeft;       // 선택: "들어온 말"
        [SerializeField] TMP_Text headingRight;      // 선택: "어떻게 옮길까?"
        [SerializeField] bool promptBesideOptions;   // 안내문(해원의 메모)이 보기 칸 위가 아니라 옆 단에 있다

        public event Action<string> Completed;
        /// <summary>도감 버튼이나 Tab. GameController가 MenuController로 넘긴다.</summary>
        public event Action<Utterance> LexiconRequested; // 지금 화면의 울림 (없으면 null)
        /// <summary>도감에 새 어휘가 기록됐다 (새로 채운 칸 수).</summary>
        public event Action<int> Learned;
        public bool IsOpen => gameObject.activeSelf;

        readonly List<Button> _spawned = new List<Button>();
        readonly List<CoreGlyph> _selected = new List<CoreGlyph>();
        PuzzleDefinition _def;
        Utterance _shown; // 지금 문양으로 그려진 울림
        Utterance _shownA; // A·B 퍼즐이면 A 울림 (_shown은 B)
        /// <summary>A·B 퍼즐이면 A 울림 (도감에 B와 함께 보인다). 아니면 null.</summary>
        public Utterance ShownA => _shownA;

        // 리듬 퍼즐
        static readonly string[] Rhythms = { "없음", "한 번", "두 번 길게", "세 번 짧게" };
        int _rhythmHere, _rhythmNear, _rhythmFails;

        // A·B 퍼즐: 두 번째 문양은 첫 문양을 복제해 만든다 (씬 다시 만들 필요 없음)
        Glyphs.GlyphView _glyphB;
        TMP_Text _labelA, _labelB;
        Vector2 _glyphPos, _glyphSize;
        const float PairSize = 250f, PairGap = 20f;

        void Awake()
        {
            if (glyphView != null)
            {
                var rt = (RectTransform)glyphView.transform;
                _glyphPos = rt.anchoredPosition;
                _glyphSize = rt.sizeDelta;
                _glyphB = Instantiate(glyphView, glyphView.transform.parent);
                _glyphB.name = "GlyphViewB";
                _glyphB.gameObject.SetActive(false);
                _labelA = PairLabel(glyphView.transform, "A");
                _labelB = PairLabel(_glyphB.transform, "B");
            }
            optionTemplate.gameObject.SetActive(false);
            sendButton.onClick.AddListener(OnSend);
            if (lexiconButton != null) lexiconButton.onClick.AddListener(() => LexiconRequested?.Invoke(_shown));
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame && Time.timeScale > 0f) LexiconRequested?.Invoke(_shown);
        }

        const string ReadGuide = "모양을 도감에서 찾아 읽는다  (Tab)";

        public void Show(PuzzleDefinition def)
        {
            _def = def;
            _coreStep = false;
            SendLabel("보내기");
            gameObject.SetActive(true);
            Clear();
            _selected.Clear();
            _shown = def.kind == PuzzleKind.Compose ? null : def.utterance;

            bool endless = def.id == EndlessPuzzles.Id;
            titleText.text = (endless ? "무한 해독" : KindLabel(def.kind)) +
                             (Debug.isDebugBuild ? $"  ·  <color=#6B757F>{def.id}</color>" : "");
            if (headingLeft != null)
                headingLeft.text = def.kind == PuzzleKind.Compose ? "보낼 울림" : def.kind == PuzzleKind.Rhythm ? (def.TwoRings ? "두 테두리" : "테두리") : "들어온 말";
            if (headingRight != null)
                headingRight.text = def.kind == PuzzleKind.Compose ? "어떤 조각을 고를까?" : def.kind == PuzzleKind.Rhythm ? "어떤 리듬으로 울릴까?" : "어떻게 옮길까?";
            AudioDirector.Play("puzzle_open", 0.8f);
            feedbackText.text = "";
            promptText.text = Game.Platform.Keys(Loc.T(def.prompt));
            bool paired = def.paired && def.kind == PuzzleKind.Decode;
            _shownA = paired ? def.utterance : null;
            if (paired) _shown = def.utteranceB; // 도감에는 A와 B를 함께 견줘 보인다 (노트는 B 기준)
            if (glyphView != null)
            {
                Pair(paired);
                glyphView.gameObject.SetActive(def.kind != PuzzleKind.Compose);
                if (def.kind != PuzzleKind.Compose)
                {
                    glyphView.Show(def.utterance);
                    glyphView.RevealOverlap(); // 겹친 핵이면 잠깐 벌렸다 포갠다
                }
                if (paired && _glyphB != null)
                {
                    _glyphB.Show(def.utteranceB);
                    _glyphB.RevealOverlap();
                }
            }

            switch (def.kind)
            {
                case PuzzleKind.Decode:
                    utteranceText.text = Game.Platform.Keys(ReadGuide);
                    sendButton.gameObject.SetActive(false);
                    if (UsesCoreStep(def)) ShowCoreStep(def);
                    else SpawnDecodeOptions(def, paired, endless);
                    break;

                case PuzzleKind.Compose:
                    utteranceText.text = "핵 조각을 골라 울림을 만든다 (최대 2개)";
                    sendButton.interactable = true;
                    promptText.text = string.IsNullOrEmpty(def.prompt) ? "" : Loc.F("입력: \"{0}\"", Loc.T(def.prompt));
                    sendButton.gameObject.SetActive(true);
                    if (def.freeForm) promptText.text = Loc.T(def.prompt);
                    _coreButtons.Clear();
                    foreach (var core in def.availableCores)
                    {
                        var c = core;
                        Button b = null;
                        b = Spawn("[" + GlyphNames.Of(c) + "]", () => Toggle(c, b));
                        _coreButtons[c] = b;
                    }
                    break;

                default: // Rhythm
                    _rhythmHere = _rhythmNear = _rhythmFails = 0;
                    sendButton.gameObject.SetActive(true);
                    Button here = null, near = null;
                    if (def.rhythmHere >= 0)
                        here = Spawn("", () => { _rhythmHere = (_rhythmHere + 1) % Rhythms.Length; RhythmLabels(here, near); PreviewRhythm(_rhythmHere, false); });
                    if (def.rhythmNear >= 0)
                        near = Spawn("", () => { _rhythmNear = (_rhythmNear + 1) % Rhythms.Length; RhythmLabels(here, near); PreviewRhythm(_rhythmNear, true); });
                    RhythmLabels(here, near);
                    ShowRhythmGlyph(false);
                    break;
            }

            if (!string.IsNullOrEmpty(def.giveUpLabel))
                Spawn(def.giveUpLabel, () => Finish(def.giveUpResult));
            ArrangeOptions();
        }

        void SpawnDecodeOptions(PuzzleDefinition def, bool paired, bool endless)
        {
                foreach (var option in Shuffled(def.options)) // 정답 자리를 외울 수 없게 열 때마다 순서를 섞는다
                {
                    var o = option;
                    Button b = null;
                    // A·B 퍼즐은 B를 둘째 줄 첫머리에 둔다 (줄 끝에 "B"만 매달리지 않게)
                    b = Spawn(paired ? Loc.T(o.text).Replace(" · B ", "\nB ") : Loc.T(o.text), () =>
                    {
                        if (o.result == "wrong")
                        {
                            feedbackText.text = "<color=#E0564B>울림에 불협화음이 섞인다.</color>" +
                                (string.IsNullOrEmpty(o.feedback) ? "" : "\n<size=85%><color=#C9CED4>" + Loc.T(o.feedback) + "</color></size>");
                            AudioDirector.Play("puzzle_wrong");
                            b.interactable = false;
                            var struck = b.GetComponentInChildren<TMP_Text>();
                            if (struck != null) struck.text = "<s>" + struck.text + "</s>"; // 틀린 답은 그어 둔다
                            return;
                        }
                        // "partial"은 흐름과 결을 버린 번역이라 핵과 자리만 기록한다
                        if (endless) { } // 무한 해독은 도감에 기록하지 않는다
                        else if (o.result == "partial")
                            Learn(new Utterance { Cores = new List<CoreGlyph>(def.utterance.Cores), Places = new List<Place>(def.utterance.Places) }, o.text);
                        else if (o.result != "missed")
                        {
                            Learn(def.utterance, o.text);
                            if (paired) Learn(def.utteranceB, o.text);
                        }
                        Finish(o.result);
                    });
                }
                if (!string.IsNullOrEmpty(def.hint))
                    Spawn("힌트", () => feedbackText.text = Loc.T(def.hint));
        }

        // ── 핵 먼저 짚기 (3장부터의 한 문양 해독) ─────────────────────────────
        // 번역 보기를 바로 주지 않고, 먼저 지금 울리는 핵을 조각 중에서 골라야 보기가 열린다.
        // 문장만 보고 찍지 않고 문양을 실제로 읽게 하려는 단계. 연속 해독(p08, 접속 시간 제한)과
        // A·B 퍼즐, 도감 안내 퍼즐, 무한 해독에는 넣지 않는다.
        bool _coreStep;
        readonly Dictionary<CoreGlyph, Button> _coreButtons = new Dictionary<CoreGlyph, Button>();

        static bool UsesCoreStep(PuzzleDefinition def) =>
            def.kind == PuzzleKind.Decode && def.chapter >= 3 && !def.paired && !def.lexiconCoach
            && def.id != EndlessPuzzles.Id && !def.id.StartsWith("p08")
            && def.utterance != null && def.utterance.Cores != null && def.utterance.Cores.Count > 0;

        void ShowCoreStep(PuzzleDefinition def)
        {
            _coreStep = true;
            _selected.Clear();
            _coreButtons.Clear();
            if (headingRight != null) headingRight.text = "먼저, 어떤 핵이 울리나?";
            int need = def.utterance.Cores.Distinct().Count();
            feedbackText.text = "<color=#9AA3AB>" + Loc.F("핵 {0}개를 고른 뒤 확인. 맞으면 옮길 말이 열린다.", need) + "</color>";
            sendButton.gameObject.SetActive(true);
            sendButton.interactable = true;
            SendLabel("확인");
            var pool = new List<CoreGlyph>(def.utterance.Cores.Distinct());
            var others = ((CoreGlyph[])Enum.GetValues(typeof(CoreGlyph))).Where(c => !pool.Contains(c)).ToList();
            for (int i = 0; i < 4 && others.Count > 0; i++)
            {
                int k = UnityEngine.Random.Range(0, others.Count);
                pool.Add(others[k]);
                others.RemoveAt(k);
            }
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            foreach (var core in pool)
            {
                var c = core;
                Button b = null;
                b = Spawn("[" + GlyphNames.Of(c) + "]", () => ToggleCore(c, b, need));
                _coreButtons[c] = b;
            }
        }

        void SendLabel(string text)
        {
            var label = sendButton != null ? sendButton.GetComponentInChildren<TMP_Text>() : null;
            if (label != null) label.text = text;
        }

        void ToggleCore(CoreGlyph c, Button b, int max)
        {
            var label = b.GetComponentInChildren<TMP_Text>();
            if (_selected.Remove(c))
            {
                label.text = "[" + GlyphNames.Of(c) + "]";
                AudioDirector.Play("glyph_deselect", 0.7f);
                return;
            }
            if (_selected.Count >= max)
            {
                // 다 골랐으면 가장 먼저 고른 조각을 내려놓고 새 조각으로 바꾼다
                var oldest = _selected[0];
                _selected.RemoveAt(0);
                if (_coreButtons.TryGetValue(oldest, out var ob))
                    ob.GetComponentInChildren<TMP_Text>().text = "[" + GlyphNames.Of(oldest) + "]";
            }
            _selected.Add(c);
            AudioDirector.Play("glyph_select", 0.7f);
            label.text = "<color=#3FD1C4>[" + GlyphNames.Of(c) + "]</color>";
        }

        void CheckCoreStep()
        {
            var want = _def.utterance.Cores.Distinct().ToList();
            int hit = _selected.Count(want.Contains);
            if (hit == want.Count && _selected.Count == want.Count)
            {
                _coreStep = false;
                _selected.Clear();
                AudioDirector.Play("glyph_select");
                Clear();
                sendButton.gameObject.SetActive(false);
                if (headingRight != null) headingRight.text = "어떻게 옮길까?";
                feedbackText.text = "<color=#3FD1C4>핵을 짚었다.</color> <color=#9AA3AB>이제 자리와 흐름, 결까지 읽어 옮긴다.</color>";
                SpawnDecodeOptions(_def, false, false);
                if (!string.IsNullOrEmpty(_def.giveUpLabel))
                    Spawn(_def.giveUpLabel, () => Finish(_def.giveUpResult));
                ArrangeOptions();
                return;
            }
            AudioDirector.Play("puzzle_wrong");
            feedbackText.text = _selected.Count < want.Count
                ? "<color=#E0564B>" + Loc.F("핵이 {0}개 울린다.", want.Count) + "</color>"
                : hit > 0
                    ? "<color=#E0564B>" + Loc.T("울림의 일부만 맞다.") + "</color> <color=#9AA3AB>" + Loc.F("{0}개 중 {1}개. 도감(Tab)에서 모양을 견줘 본다.", want.Count, hit) + "</color>"
                    : "<color=#E0564B>울림에 없는 핵이다.</color> <color=#9AA3AB>도감(Tab)에서 가운데 문양을 찾아본다.</color>";
            feedbackText.text = Game.Platform.Keys(feedbackText.text);
        }

        static DecodeOption[] Shuffled(DecodeOption[] options)
        {
            var list = (DecodeOption[])options.Clone();
            for (int i = list.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }

        // ── 버튼 배치 ─────────────────────────────
        const float PhoneButtonHeight = 88f, PhoneButtonMinHeight = 72f, PhoneButtonGap = 10f;
        const float PcButtonHeight = 58f, PcButtonMinHeight = 50f, PcButtonGap = 12f; // PC는 장면의 버튼 높이·간격과 같다
        const int BaseColumns = 2, MaxColumns = 4;

        /// <summary>
        /// 버튼 수와 상관없이 늘 같은 2열 격자에 놓는다(예전에는 다섯 개면 세로 한 줄, 여섯 개면 격자로 바뀌었다).
        /// 2열로도 칸에 다 안 들어갈 만큼 많을 때(p12 핵 조각)만 열을 늘린다. 줄 높이는 그 줄의 글 길이에 맞춰 늘어난다.
        /// </summary>
        void ArrangeOptions()
        {
            var column = optionContainer.GetComponent<VerticalLayoutGroup>();
            bool phone = LastTranslator.UI.UiScale.Compact;
            float prefH = phone ? PhoneButtonHeight : PcButtonHeight;
            float minH = phone ? PhoneButtonMinHeight : PcButtonMinHeight;
            float gap = phone ? PhoneButtonGap : PcButtonGap;
            if (column != null) column.enabled = false;
            if (_spawned.Count == 0) return;

            var container = (RectTransform)optionContainer;
            var area = container.rect;
            // 안내문이 길어 세 줄이 되면 버튼을 그 아래에서 시작한다
            float top = 0f;
            if (!promptBesideOptions && promptText != null && !string.IsNullOrEmpty(promptText.text))
            {
                var prt = promptText.rectTransform;
                var corners = new Vector3[4];
                prt.GetWorldCorners(corners);
                float promptTop = container.InverseTransformPoint(corners[1]).y;
                float promptBottom = promptTop - promptText.GetPreferredValues(promptText.text, prt.rect.width, 0f).y;
                top = Mathf.Max(0f, area.yMax - (promptBottom - 8f));
            }
            float height = area.height - top;
            float font = optionTemplate.GetComponentInChildren<TMP_Text>().fontSize;

            int n = _spawned.Count, cols = BaseColumns;
            float cellW = 0f, cellH = prefH;
            for (int c = BaseColumns; c <= MaxColumns; c++)
            {
                int rows = (n + c - 1) / c;
                cols = c;
                cellW = (area.width - (c - 1) * gap) / c;
                cellH = Mathf.Min(prefH, (height - (rows - 1) * gap) / rows);
                if (cellH >= minH) break;
            }

            // 줄마다 그 줄에서 가장 긴 글이 원래 글자 크기로 다 들어가는 높이를 쓴다(기본 높이보다 낮아지지는 않음).
            // 다 합쳐 칸을 넘으면 늘어난 만큼만 비율로 줄이고, 그래도 넘치는 글은 글자 크기를 줄여 맞춘다.
            int rowCount = (n + cols - 1) / cols;
            var rowH = new float[rowCount];
            for (int r = 0; r < rowCount; r++) rowH[r] = cellH;
            for (int i = 0; i < n; i++)
            {
                var label = _spawned[i].GetComponentInChildren<TMP_Text>();
                label.enableAutoSizing = false;
                label.fontSize = font;
                float textW = Mathf.Max(1f, cellW + label.rectTransform.sizeDelta.x);
                label.text = LastTranslator.UI.LineBreaker.Break(label, label.text, textW);
                float need = Mathf.Ceil(label.GetPreferredValues(label.text, textW, 0f).y + OptionPadding);
                rowH[i / cols] = Mathf.Max(rowH[i / cols], need);
            }
            float total = (rowCount - 1) * gap, extra = 0f;
            foreach (float h in rowH) { total += h; extra += h - cellH; }
            if (total > height && extra > 0f)
            {
                float keep = Mathf.Clamp01(1f - (total - height) / extra);
                for (int r = 0; r < rowCount; r++) rowH[r] = cellH + (rowH[r] - cellH) * keep;
            }

            float y = -top;
            for (int r = 0; r < rowCount; r++)
            {
                for (int i = r * cols; i < Mathf.Min(n, (r + 1) * cols); i++)
                {
                    var rt = (RectTransform)_spawned[i].transform;
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
                    rt.sizeDelta = new Vector2(cellW, rowH[r]);
                    rt.anchoredPosition = new Vector2((i % cols) * (cellW + gap), y);
                    var label = _spawned[i].GetComponentInChildren<TMP_Text>();
                    label.enableAutoSizing = true; // 칸을 다 키우고도 안 들어갈 때만 글자를 줄인다
                    label.fontSizeMax = font;
                    label.fontSizeMin = 18f;
                }
                y -= rowH[r] + gap;
            }
        }

        const float OptionPadding = 20f;

        /// <summary>A·B 퍼즐이면 문양 둘을 작게 나란히, 아니면 첫 문양만 원래 크기로.</summary>
        void Pair(bool on)
        {
            var a = (RectTransform)glyphView.transform;
            if (_glyphB == null) return;
            _glyphB.gameObject.SetActive(on);
            _labelA.gameObject.SetActive(on);
            _labelB.gameObject.SetActive(on);
            if (!on)
            {
                a.anchoredPosition = _glyphPos;
                a.sizeDelta = _glyphSize;
                return;
            }
            var b = (RectTransform)_glyphB.transform;
            float left = _glyphPos.x - 20f;
            a.sizeDelta = b.sizeDelta = new Vector2(PairSize, PairSize);
            a.anchoredPosition = new Vector2(left, _glyphPos.y);
            b.anchoredPosition = new Vector2(left + PairSize + PairGap, _glyphPos.y);
        }

        TMP_Text PairLabel(Transform parent, string letter)
        {
            var t = Instantiate(titleText, parent);
            t.name = "PairLabel";
            t.text = letter;
            t.fontSize = 40;
            // 문양 아래에 단다 (위에 달면 "들어온 말" 제목과 겹친다)
            t.alignment = TextAlignmentOptions.Top;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -4);
            rt.sizeDelta = new Vector2(0, 50);
            t.gameObject.SetActive(false);
            return t;
        }

        void RhythmLabels(Button here, Button near)
        {
            if (here != null) here.GetComponentInChildren<TMP_Text>().text = Loc.F("여기(닫힌 원): {0}", Loc.T(Rhythms[_rhythmHere]));
            if (near != null) near.GetComponentInChildren<TMP_Text>().text = Loc.F("곁(열린 원): {0}", Loc.T(Rhythms[_rhythmNear]));
            feedbackText.text = "";
        }

        /// <summary>리듬 퍼즐 문양. 테두리가 둘이면 맞추기 전에는 자리 "여기" 하나, 맞추면 [어울림] (여기와 곁이 맞물림).</summary>
        void ShowRhythmGlyph(bool harmony)
        {
            bool two = _def.TwoRings;
            var u = new Utterance
            {
                Cores = new List<CoreGlyph>(_def.utterance.Cores),
                Places = harmony || !two ? new List<Place>(_def.utterance.Places) : new List<Place> { Place.Here },
                Tone = _def.utterance.Tone,
            };
            utteranceText.text = harmony ? "" : two ? "두 테두리에 리듬을 준다" : "테두리에 리듬을 준다";
            _shown = u;
            if (glyphView == null) return;
            glyphView.gameObject.SetActive(true);
            glyphView.Show(u);
        }

        public void Hide()
        {
            Clear();
            gameObject.SetActive(false);
        }

        void Toggle(CoreGlyph c, Button b)
        {
            var label = b.GetComponentInChildren<TMP_Text>();
            if (_selected.Remove(c))
            {
                label.text = "[" + GlyphNames.Of(c) + "]";
                AudioDirector.Play("glyph_deselect", 0.7f);
            }
            else
            {
                if (_selected.Count >= 2)
                {
                    // 두 개를 다 골랐으면 먼저 고른 조각을 내려놓고 새 조각으로 바꾼다
                    var oldest = _selected[0];
                    _selected.RemoveAt(0);
                    if (_coreButtons.TryGetValue(oldest, out var ob))
                        ob.GetComponentInChildren<TMP_Text>().text = "[" + GlyphNames.Of(oldest) + "]";
                }
                _selected.Add(c);
                AudioDirector.Play("glyph_select", 0.7f);
                label.text = "<color=#3FD1C4>[" + GlyphNames.Of(c) + "]</color>";
            }
            PreviewComposed();
        }

        /// <summary>조립 중인 울림을 문양으로 바로 보여 준다.</summary>
        void PreviewComposed()
        {
            if (glyphView == null) return;
            glyphView.gameObject.SetActive(_selected.Count > 0);
            _shown = null;
            if (_selected.Count == 0) return;
            var preview = new Utterance
            {
                Cores = new List<CoreGlyph>(_selected),
                Places = new List<Place>(_def.utterance.Places),
            };
            glyphView.Show(preview);
            _shown = preview;
        }

        void OnSend()
        {
            if (_coreStep)
            {
                CheckCoreStep();
                return;
            }
            if (_def.kind == PuzzleKind.Rhythm)
            {
                SendRhythm();
                return;
            }
            if (_def.freeForm)
            {
                var free = new Utterance { Cores = new List<CoreGlyph>(_selected), Places = new List<Place>(_def.utterance.Places) };
                string err = free.Validate();
                if (err.Length > 0)
                {
                    feedbackText.text = $"<color=#E0564B>{err}</color>";
                    AudioDirector.Play("puzzle_wrong");
                    return;
                }
                feedbackText.text = "";
                Learn(free, free.ToString());
                Finish(string.Join("+", _selected));
                return;
            }
            var sent = new Utterance
            {
                Cores = new List<CoreGlyph>(_selected),
                Places = new List<Place>(_def.utterance.Places),
            };
            if (sent.Matches(_def.utterance))
            {
                feedbackText.text = "";
                Learn(_def.utterance, string.IsNullOrEmpty(_def.prompt) ? _def.utterance.ToString() : _def.prompt);
                Finish("solved");
            }
            else
            {
                feedbackText.text = "<color=#E0564B>공명어로 옮길 수 없는 조합이다.</color>";
                AudioDirector.Play("puzzle_wrong");
            }
        }

        void SendRhythm()
        {
            bool hereOk = _def.rhythmHere < 0 || _rhythmHere == _def.rhythmHere;
            bool nearOk = _def.rhythmNear < 0 || _rhythmNear == _def.rhythmNear;
            if (hereOk && nearOk)
            {
                ShowRhythmGlyph(true);
                if (AudioDirector.Instance != null)
                {
                    if (_def.TwoRings) AudioDirector.Instance.PlayRhythmTogether(_rhythmHere, _rhythmNear);
                    else if (_def.rhythmNear >= 0) AudioDirector.Instance.PlayRhythm(_rhythmNear, true);
                    else AudioDirector.Instance.PlayRhythm(_rhythmHere, false);
                }
                if (!string.IsNullOrEmpty(_def.rhythmExample)) Learn(_def.utterance, _def.rhythmExample);
                feedbackText.text = "<color=#6FA8FF>" + Loc.T(_def.rhythmSolved) + "</color>";
                StartCoroutine(FinishLater("solved", 2.2f));
                return;
            }
            _rhythmFails++;
            AudioDirector.Play("puzzle_wrong");
            if (!_def.TwoRings)
                feedbackText.text = "<color=#E0564B>" + Loc.T(string.IsNullOrEmpty(_def.rhythmWrong) ? "박자가 맞지 않는다." : _def.rhythmWrong) + "</color>";
            else
                feedbackText.text = hereOk || nearOk
                    ? "<color=#E8C15A>한쪽 테두리만 울린다. 다른 쪽이 튕겨 나간다.</color>"
                    : "<color=#E0564B>두 테두리가 부딪쳐 튕겨 나간다.</color>";
            if (_rhythmFails % 3 == 0 && !string.IsNullOrEmpty(_def.hint))
                feedbackText.text += "\n<color=#8A949E>" + Loc.T(_def.hint) + "</color>";
        }

        System.Collections.IEnumerator FinishLater(string result, float seconds)
        {
            sendButton.interactable = false;
            yield return new WaitForSeconds(seconds);
            sendButton.interactable = true;
            Finish(result);
        }

        void Learn(Utterance u, string example)
        {
            int added = Glyphs.Lexicon.Learn(u, _def.chapter, example);
            if (added > 0) Learned?.Invoke(added);
        }

        static void PreviewRhythm(int pattern, bool near)
        {
            if (AudioDirector.Instance != null) AudioDirector.Instance.PlayRhythm(pattern, near);
        }

        void Finish(string result)
        {
            bool fallback = result == "missed" || (!string.IsNullOrEmpty(_def.giveUpResult) && result == _def.giveUpResult);
            AudioDirector.Play(fallback ? "puzzle_send" : "puzzle_solve", 0.8f);
            Hide();
            Completed?.Invoke(result);
        }

        Button Spawn(string text, Action onClick)
        {
            var b = Instantiate(optionTemplate, optionContainer);
            b.gameObject.SetActive(true);
            b.GetComponentInChildren<TMP_Text>().text = Loc.Rich(text);
            b.onClick.AddListener(() => onClick());
            _spawned.Add(b);
            return b;
        }

        void Clear()
        {
            foreach (var b in _spawned) Destroy(b.gameObject);
            _spawned.Clear();
        }

        static string KindLabel(PuzzleKind k) =>
            k == PuzzleKind.Decode ? "울림 해독" : k == PuzzleKind.Compose ? "울림 조립" : "불빛 리듬";
    }
}
