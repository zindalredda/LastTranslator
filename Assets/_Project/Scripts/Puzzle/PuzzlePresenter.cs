using System;
using System.Collections.Generic;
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
        const int RhythmHere = 2, RhythmNear = 3;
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
            gameObject.SetActive(true);
            Clear();
            _selected.Clear();
            _shown = def.kind == PuzzleKind.Compose ? null : def.utterance;

            titleText.text = KindLabel(def.kind) +
                             (Debug.isDebugBuild ? $"  <size=70%><color=#6B757F>{def.id}</color></size>" : "");
            AudioDirector.Play("puzzle_open", 0.8f);
            feedbackText.text = "";
            promptText.text = Game.Platform.Keys(def.prompt);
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
                    foreach (var option in def.options)
                    {
                        var o = option;
                        Button b = null;
                        b = Spawn(o.text, () =>
                        {
                            if (o.result == "wrong")
                            {
                                feedbackText.text = "<color=#E0564B>울림에 불협화음이 섞인다.</color>" +
                                    (string.IsNullOrEmpty(o.feedback) ? "" : "\n<size=85%><color=#C9CED4>" + o.feedback + "</color></size>");
                                AudioDirector.Play("puzzle_wrong");
                                b.interactable = false;
                                return;
                            }
                            // "partial"은 흐름과 결을 버린 번역이라 핵과 자리만 기록한다
                            if (o.result == "partial")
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
                        Spawn("힌트", () => feedbackText.text = def.hint);
                    break;

                case PuzzleKind.Compose:
                    utteranceText.text = "핵 조각을 골라 울림을 만든다 (최대 2개)";
                    sendButton.interactable = true;
                    promptText.text = string.IsNullOrEmpty(def.prompt) ? "" : $"입력: \"{def.prompt}\"";
                    sendButton.gameObject.SetActive(true);
                    if (def.freeForm) promptText.text = def.prompt;
                    foreach (var core in def.availableCores)
                    {
                        var c = core;
                        Button b = null;
                        b = Spawn("[" + GlyphNames.Of(c) + "]", () => Toggle(c, b));
                    }
                    break;

                default: // Rhythm
                    _rhythmHere = _rhythmNear = _rhythmFails = 0;
                    sendButton.gameObject.SetActive(true);
                    Button here = null, near = null;
                    here = Spawn("", () => { _rhythmHere = (_rhythmHere + 1) % Rhythms.Length; RhythmLabels(here, near); PreviewRhythm(_rhythmHere, false); });
                    near = Spawn("", () => { _rhythmNear = (_rhythmNear + 1) % Rhythms.Length; RhythmLabels(here, near); PreviewRhythm(_rhythmNear, true); });
                    RhythmLabels(here, near);
                    ShowRhythmGlyph(false);
                    break;
            }

            if (!string.IsNullOrEmpty(def.giveUpLabel))
                Spawn(def.giveUpLabel, () => Finish(def.giveUpResult));
            ArrangeOptions();
        }

        // ── 버튼 배치 ─────────────────────────────
        const float PhoneButtonHeight = 88f, PhoneButtonMinHeight = 72f, PhoneButtonGap = 10f;
        const float PcButtonHeight = 58f, PcButtonMinHeight = 50f, PcButtonGap = 12f; // PC는 장면의 버튼 높이·간격과 같다
        const int MaxColumns = 4;

        /// <summary>
        /// 세로 한 줄에 다 넣으면 버튼이 납작해질 때(폰은 늘, PC는 버튼이 많을 때: p08 여섯 개, p12 열다섯 개)
        /// 버튼 수에 맞춰 열을 늘려 버튼 높이를 지킨다. 가장 긴 글이 두 줄 안에 들어가는 폭보다 좁아지는 열 수는 쓰지 않는다.
        /// PC에서 한 줄에 다 들어가면 장면의 세로 줄 그대로 둔다.
        /// </summary>
        void ArrangeOptions()
        {
            var column = optionContainer.GetComponent<VerticalLayoutGroup>();
            bool phone = LastTranslator.UI.UiScale.Compact;
            float prefH = phone ? PhoneButtonHeight : PcButtonHeight;
            float minH = phone ? PhoneButtonMinHeight : PcButtonMinHeight;
            float gap = phone ? PhoneButtonGap : PcButtonGap;
            if (column != null) column.enabled = true;
            if (_spawned.Count == 0) return;

            var container = (RectTransform)optionContainer;
            var area = container.rect;
            // 안내문이 길어 세 줄이 되면 버튼을 그 아래에서 시작한다
            float top = 0f;
            if (promptText != null && !string.IsNullOrEmpty(promptText.text))
            {
                var prt = promptText.rectTransform;
                var corners = new Vector3[4];
                prt.GetWorldCorners(corners);
                float promptTop = container.InverseTransformPoint(corners[1]).y;
                float promptBottom = promptTop - promptText.GetPreferredValues(promptText.text, prt.rect.width, 0f).y;
                top = Mathf.Max(0f, area.yMax - (promptBottom - 8f));
            }
            float height = area.height - top;
            int count = _spawned.Count;
            if (!phone && top <= 0f && count * prefH + (count - 1) * gap <= height) return; // 한 줄에 다 들어간다
            if (column != null) column.enabled = false;
            float font = optionTemplate.GetComponentInChildren<TMP_Text>().fontSize;
            int longest = 0;
            foreach (var b in _spawned) longest = Mathf.Max(longest, b.GetComponentInChildren<TMP_Text>().text.Length);
            float needWidth = Mathf.Min(area.width, longest * font * 0.5f + 40f); // 두 줄로 접으면 들어가는 폭

            int n = _spawned.Count, cols = 1;
            float cellW = area.width, cellH = prefH;
            for (int c = 1; c <= MaxColumns; c++)
            {
                float w = (area.width - (c - 1) * gap) / c;
                if (c > 1 && w < needWidth) break;
                int rows = (n + c - 1) / c;
                cols = c;
                cellW = w;
                cellH = Mathf.Min(prefH, (height - (rows - 1) * gap) / rows);
                if (cellH >= minH) break;
            }

            for (int i = 0; i < n; i++)
            {
                var rt = (RectTransform)_spawned[i].transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
                rt.sizeDelta = new Vector2(cellW, cellH);
                rt.anchoredPosition = new Vector2((i % cols) * (cellW + gap), -top - (i / cols) * (cellH + gap));
                var label = _spawned[i].GetComponentInChildren<TMP_Text>();
                label.enableAutoSizing = true; // 긴 해석문은 칸 안에 들어가게 글자를 줄인다
                label.fontSizeMax = font;
                label.fontSizeMin = 18f;
            }
        }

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
            t.alignment = TextAlignmentOptions.Bottom;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, 8);
            rt.sizeDelta = new Vector2(0, 50);
            t.gameObject.SetActive(false);
            return t;
        }

        void RhythmLabels(Button here, Button near)
        {
            here.GetComponentInChildren<TMP_Text>().text = $"여기(닫힌 원): {Rhythms[_rhythmHere]}";
            near.GetComponentInChildren<TMP_Text>().text = $"곁(열린 원): {Rhythms[_rhythmNear]}";
            feedbackText.text = "";
        }

        /// <summary>리듬 퍼즐 문양: 맞추기 전에는 자리 "여기" 하나, 맞추면 [어울림] (여기와 곁이 맞물림).</summary>
        void ShowRhythmGlyph(bool harmony)
        {
            var u = new Utterance
            {
                Cores = new List<CoreGlyph>(_def.utterance.Cores),
                Places = harmony ? new List<Place>(_def.utterance.Places) : new List<Place> { Place.Here },
                Tone = _def.utterance.Tone,
            };
            utteranceText.text = harmony ? "" : "두 테두리에 리듬을 준다";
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
                if (_selected.Count >= 2) return;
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
            if (_rhythmHere == RhythmHere && _rhythmNear == RhythmNear)
            {
                ShowRhythmGlyph(true);
                if (AudioDirector.Instance != null) AudioDirector.Instance.PlayRhythmTogether(_rhythmHere, _rhythmNear);
                Learn(_def.utterance, "다르지만, 곁에 있음.");
                feedbackText.text = "<color=#6FA8FF>두 테두리가 엇갈려 맞물린다. 다르지만, 곁에 있음.</color>";
                StartCoroutine(FinishLater("solved", 2.2f));
                return;
            }
            _rhythmFails++;
            AudioDirector.Play("puzzle_wrong");
            feedbackText.text = _rhythmHere == RhythmHere || _rhythmNear == RhythmNear
                ? "<color=#E8C15A>한쪽 테두리만 울린다. 다른 쪽이 튕겨 나간다.</color>"
                : "<color=#E0564B>두 테두리가 부딪쳐 튕겨 나간다.</color>";
            if (_rhythmFails % 3 == 0 && !string.IsNullOrEmpty(_def.hint))
                feedbackText.text += "\n<color=#8A949E>" + _def.hint + "</color>";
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
            b.GetComponentInChildren<TMP_Text>().text = text;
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
            k == PuzzleKind.Decode ? "울림 해독" : k == PuzzleKind.Compose ? "울림 조립" : "등대 리듬";
    }
}
