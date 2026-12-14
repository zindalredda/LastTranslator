using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LastTranslator.Core;
using LastTranslator.Localization;
using LastTranslator.Puzzle;
using LastTranslator.Save;
using LastTranslator.Sound;
using LastTranslator.Story;
using LastTranslator.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastTranslator.Game
{
    /// <summary>
    /// Game 씬의 지휘자. StoryRunner 이벤트를 화면(대사, 선택지, 퍼즐, 연출)에 연결하고 입력을 받는다.
    /// 진행 입력: 화면 클릭, Space, Enter.
    /// 선택지에 "timeout: 10" 태그가 붙어 있으면 그 선택지는 숨기고 10초 뒤에 자동으로 고른다 (2장 협상).
    /// 이야기는 시작 화면(MenuController)에서 새로 시작하거나 불러올 때 시작된다.
    /// 자동 저장(슬롯 0): 선택지, 퍼즐, 입력창이 나올 때와 타이틀로 나갈 때, 게임을 끌 때.
    /// 무한 해독(StartEndless): 이야기 없이 EndlessPuzzles가 지은 해독 퍼즐을 이어서 낸다. 저장하지 않는다.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] StoryRunner runner;
        [SerializeField] DialogueView dialogue;
        [SerializeField] ChoiceView choices;
        [SerializeField] PuzzlePresenter puzzle;
        [SerializeField] NameInputView nameInput;
        [SerializeField] ScreenFx screenFx;
        [SerializeField] Button advanceButton;
        [SerializeField] PuzzleDefinition[] puzzles;
        [SerializeField] MenuController menus;
        [SerializeField] AudioDirector sound;  // 선택
        [Header("대사 창 도구 (선택)")]
        [SerializeField] Button skipButton;    // 건너뛰기: 읽은 문장만, 처음 보는 문장·선택지·퍼즐에서 멈춘다
        [SerializeField] TMP_Text skipLabel;
        [SerializeField] Button logButton;     // 대사 기록 (휠이 없는 터치 기기용)

        bool _skip;
        bool _lineWasRead;
        float _skipNext;

        bool _titlePending;
        bool _ended;
        float _autoHoldUntil;
        Coroutine _countdown;

        // 무한 해독
        bool _endless;
        int _streak;
        string _endlessAnswer;
        System.Random _rng;
        HudView _hud;
        EgoBandPresenter _ego;

        /// <summary>이야기가 진행 중인가 (시작 화면이 아님).</summary>
        public bool InGame { get; private set; }

        /// <summary>무한 해독 중인가. 도감은 이때 노트와 지금 울림이 같은지 알려 주지 않는다.</summary>
        public bool InEndless => InGame && _endless;

        /// <summary>휠로 대사 기록을 열어도 되는가. 퍼즐·이름 입력·무한 해독 중에는 휠을 그쪽이 쓴다.</summary>
        public bool CanOpenBacklog => !_endless && !puzzle.IsOpen && !nameInput.IsOpen;

        void Start()
        {
            if (skipButton != null) skipButton.onClick.AddListener(() =>
            {
                if (!_skip && !_lineWasRead) { menus.Toast("처음 보는 문장은 건너뛰지 않는다"); return; }
                SetSkip(!_skip);
            });
            if (logButton != null) logButton.onClick.AddListener(() => menus.OpenBacklogFromGame());
            SetSkip(false);
            runner.LineShown += OnLine;
            runner.ChoicesShown += OnChoices;
            runner.PuzzleRequested += OnPuzzle;
            runner.InputRequested += OnInput;
            runner.SceneRequested += screenFx.SetScene;
            if (sound != null)
            {
                runner.SceneRequested += sound.OnScene;
                runner.SfxRequested += id => sound.PlaySfx(id);
                runner.FxRequested += sound.OnFx;
                runner.TitleRequested += sound.OnTitleCard;
                runner.WordsLearned += _ => sound.PlaySfx("word_learned", 0.7f);
                puzzle.Learned += _ => sound.PlaySfx("word_learned", 0.7f);
            }
            else runner.SfxRequested += id => Debug.Log($"[SFX] {id}");
            runner.FxRequested += screenFx.HandleFx;
            runner.TitleRequested += _ => _titlePending = true;
            runner.StoryEnded += OnEnded;
            puzzle.Completed += r => { if (_endless) OnEndlessResult(r); else runner.CompletePuzzle(r); };
            puzzle.LexiconRequested += u => { if (menus != null) menus.OpenLexiconOverPuzzle(u, puzzle.ShownA, blind: _endless); };
            runner.WordsLearned += n => { if (menus != null) menus.Toast(Loc.F("공명어 도감에 새 어휘 {0}개가 기록되었다.", n)); };
            puzzle.Learned += n => { if (menus != null) menus.Toast(Loc.F("공명어 도감에 새 어휘 {0}개가 기록되었다.", n)); };
            advanceButton.onClick.AddListener(Advance);
            _hud = FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            _ego = FindAnyObjectByType<EgoBandPresenter>(FindObjectsInactive.Include);

            ResetView();
        }

        // ── 시작, 저장, 불러오기 ─────────────────────────────

        public void NewGame()
        {
            ResetView();
            InGame = true;
            if (sound != null) sound.BeginStory();
            runner.BeginNew();
        }

        /// <summary>장 선택: 가장 최근 회차가 그 장에 들어선 순간부터 새 회차로 시작한다. 1장은 새 게임과 같다.</summary>
        public bool StartChapter(int chapter)
        {
            if (chapter <= 1)
            {
                NewGame();
                return true;
            }
            var start = MetaProgress.ChapterStartOf(chapter);
            if (start == null) return false;
            ResetView();
            if (sound != null) sound.BeginStory();
            try
            {
                runner.BeginAtKnot(start.state, start.knot, start.state, "black");
                InGame = true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[GameController] {chapter}장 첫머리에서 시작하지 못했습니다: {e.Message}");
                InGame = false;
            }
            return InGame;
        }

        public bool LoadGame(int slot)
        {
            ResetView();
            if (sound != null) sound.BeginStory();
            InGame = SaveSystem.Load(runner, slot);
            if (InGame && SaveSystem.LastLoadRestartedScene && menus != null)
                menus.Toast("게임이 업데이트되어, 저장한 장면의 처음부터 이어 갑니다.");
            return InGame;
        }

        public bool SaveGame(int slot) => InGame && !_ended && !_endless && SaveSystem.Save(runner, slot);

        public void AutoSave()
        {
            if (InGame && !_ended && !_endless) SaveSystem.Save(runner, SaveSystem.AutoSlot);
            MetaProgress.Flush();
        }

        /// <summary>타이틀로 나갈 때. 화면을 비우고 진행을 멈춘다.</summary>
        public void StopGame()
        {
            ResetView();
            InGame = false;
        }

        void OnApplicationQuit() => AutoSave();

        // 안드로이드는 앱을 내리거나 끌 때 OnApplicationQuit이 거의 오지 않는다. 내려갈 때 자동 저장.
        void OnApplicationPause(bool paused)
        {
            if (paused) AutoSave();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // 브라우저는 탭을 닫을 때 OnApplicationQuit이 오지 않는다. 탭을 떠나거나 창이 포커스를 잃을 때 저장.
        void OnApplicationFocus(bool focused)
        {
            if (!focused) AutoSave();
        }
#endif

        void ResetView()
        {
            People.ResetRun();
            Backlog.Clear();
            HudView.Quiet();
            SetSkip(false);
            _lineWasRead = false;
            StopCountdown();
            choices.Hide();
            puzzle.Hide();
            nameInput.Hide();
            dialogue.Show("", "");
            screenFx.ClearFx();
            _ended = false;
            _titlePending = false;
            SetEndless(false);
        }

        void Update()
        {
            if (!InGame || (menus != null && menus.IsOpen)) return;
            var kb = Keyboard.current;
            TrySkip(kb);
            TryAutoAdvance();
            if (nameInput.IsOpen || nameInput.ClosedFrame == Time.frameCount) return; // 입력 중의 Space·Enter는 글자 입력용
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                Advance();
        }

        void SetSkip(bool on)
        {
            _skip = on;
            if (skipLabel != null)
            {
                skipLabel.text = on ? "건너뛰는 중 ▶▶" : "건너뛰기 ▶▶";
                skipLabel.color = on ? new Color(0.247f, 0.82f, 0.769f) : new Color(0.541f, 0.58f, 0.62f);
            }
        }

        /// <summary>건너뛰기 버튼이 켜졌거나 Ctrl을 누르고 있으면, 읽은 문장을 빠르게 넘긴다.</summary>
        void TrySkip(Keyboard kb)
        {
            bool ctrl = kb != null && (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed);
            if (!_skip && !ctrl) return;
            if (_ended || _endless || choices.IsOpen || puzzle.IsOpen || nameInput.IsOpen || !_lineWasRead)
            {
                if (_skip) SetSkip(false); // 멈출 자리에 오면 버튼도 꺼진다
                return;
            }
            if (Time.unscaledTime < _skipNext) return;
            _skipNext = Time.unscaledTime + 0.05f;
            if (dialogue.IsTyping) dialogue.CompleteTyping();
            runner.Advance();
        }

        void TryAutoAdvance()
        {
            if (!GameSettings.AutoAdvance || _ended || _endless || dialogue.IsTyping) return;
            if (choices.IsOpen || puzzle.IsOpen || nameInput.IsOpen) return;
            if (dialogue.ShownCompletelyAt < 0 || Time.unscaledTime < _autoHoldUntil) return;
            if (Time.unscaledTime - dialogue.ShownCompletelyAt >= GameSettings.AutoDelay(dialogue.Length))
                Advance();
        }

        void Advance()
        {
            if (!InGame || (menus != null && menus.IsOpen) || _endless) return;
            if (_ended)
            {
                // 엔딩 뒤 한 번 더 누르면 시작 화면으로
                StopGame();
                menus.ShowTitle();
                return;
            }
            if (choices.IsOpen || puzzle.IsOpen || nameInput.IsOpen) return;
            if (dialogue.IsTyping)
            {
                dialogue.CompleteTyping();
                return;
            }
            runner.Advance();
        }

        void OnLine(string speaker, string text)
        {
            if (_titlePending)
            {
                _titlePending = false;
                screenFx.ShowTitle(Loc.T(text));
                _autoHoldUntil = Time.unscaledTime + 3.2f; // 제목 카드가 사라질 때까지 자동 진행을 쉰다
                return;
            }
            int line = MetaProgress.LineHash(speaker, text);
            _lineWasRead = MetaProgress.IsRead(line);
            MetaProgress.MarkRead(line);
            string shown = ResolveSpeaker(speaker); // "여기"로 흔들리는 건 무작위라 한 번만 정한다
            // 읽음 기록과 세이브는 한국어 원문으로, 화면에는 고른 언어로 (Loc)
            string lineText = Loc.T(text);
            dialogue.Show(Loc.Rich(People.Nameplate(shown)), lineText);
            dialogue.ShowPortrait(People.PortraitOf(speaker));
            Backlog.AddLine(Loc.T(shown), lineText);
        }

        void OnChoices(List<Ink.Runtime.Choice> list)
        {
            int timeoutIndex = -1;
            float seconds = 10f;
            var visible = new List<int>();
            for (int i = 0; i < list.Count; i++)
            {
                string tag = list[i].tags?.FirstOrDefault(t => t.Trim().StartsWith("timeout"));
                if (tag == null)
                {
                    visible.Add(i);
                    continue;
                }
                timeoutIndex = i;
                int colon = tag.IndexOf(':');
                if (colon >= 0) float.TryParse(tag.Substring(colon + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out seconds);
            }

            AutoSave();
            choices.Show(visible.Select(i => Loc.T(list[i].text.Trim())).ToList(), k =>
            {
                StopCountdown();
                Backlog.AddChoice(Loc.T(list[visible[k]].text.Trim()));
                runner.Choose(visible[k]);
            });
            if (timeoutIndex >= 0) _countdown = StartCoroutine(Countdown(seconds * GameSettings.TimerScale, timeoutIndex));
        }

        IEnumerator Countdown(float seconds, int timeoutIndex)
        {
            for (float left = seconds; left > 0; left -= Time.deltaTime)
            {
                choices.SetTimer(Mathf.CeilToInt(left));
                yield return null;
            }
            _countdown = null;
            choices.Hide();
            runner.Choose(timeoutIndex);
        }

        void StopCountdown()
        {
            if (_countdown == null) return;
            StopCoroutine(_countdown);
            _countdown = null;
        }

        void OnPuzzle(string id)
        {
            var def = puzzles.FirstOrDefault(p => p != null && p.id == id);
            if (def == null)
            {
                Debug.LogWarning($"[Game] 퍼즐 에셋이 없음: {id}. 통과로 처리");
                runner.CompletePuzzle("solved");
                return;
            }
            dialogue.CompleteTyping();
            AutoSave();
            puzzle.Show(def);
            if (def.lexiconCoach && !MetaProgress.WasCoached(def.id)) StartCoroutine(Coach(def));
        }

        /// <summary>첫 퍼즐 도감 안내: 문양을 잠깐 보여 준 뒤 도감을 연다.</summary>
        IEnumerator Coach(PuzzleDefinition def)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            if (!puzzle.IsOpen) yield break;
            if (menus.OpenLexiconCoach(def.utterance)) MetaProgress.MarkCoached(def.id);
        }

        void OnInput(string id)
        {
            dialogue.CompleteTyping();
            AutoSave();
            nameInput.Show(runner.CompleteInput);
        }

        void OnEnded()
        {
            // 엔딩 뒤 자동 저장: 슬롯 이름이 엔딩에 따라 남는다 (A·C·D 윤해원, B 여기, E 윤해원 · 곁)
            SaveSystem.Save(runner, SaveSystem.AutoSlot, ended: true);
            dialogue.Show("", "— 끝 —");
            _ended = true;
        }

        // ── 무한 해독 ─────────────────────────────

        public void StartEndless()
        {
            ResetView();
            InGame = true;
            SetEndless(true);
            _streak = 0;
            _rng = new System.Random();
            if (sound != null)
            {
                sound.BeginStory();
                sound.OnScene("resonance_room");
            }
            screenFx.SetScene("resonance_room");
            NextEndless();
        }

        void SetEndless(bool on)
        {
            _endless = on;
            // 게이지와 자아 띠는 이야기의 것이라 무한 해독에서는 숨긴다
            if (_hud != null) _hud.gameObject.SetActive(!on);
            if (_ego != null) _ego.gameObject.SetActive(!on);
        }

        void NextEndless()
        {
            int best = Mathf.Max(MetaProgress.EndlessBest, _streak);
            string status = Loc.F("연속 해독 <color=#E8C15A>{0}</color>   ·   최고 {1}", _streak, best) + "\n" +
                            "<size=85%><color=#C9CED4>도감은 노트가 지금 울림과 같은지 알려 주지 않는다. 한 번 틀리면 끝난다.</color></size>";
            var def = EndlessPuzzles.Make(_streak, _rng, status, out _endlessAnswer);
            dialogue.Show("", "");
            puzzle.Show(def);
        }

        void OnEndlessResult(string result)
        {
            if (result == "solved")
            {
                _streak++;
                NextEndless();
                return;
            }
            bool record = MetaProgress.RecordEndless(_streak);
            string head = result == EndlessPuzzles.Quit ? "해독을 멈췄다." : "울림이 끊겼다.";
            dialogue.Show("", Loc.T(head) + " " + Loc.F("들어온 말은 \"{0}\"였다.", Loc.T(_endlessAnswer)) + "\n" +
                              Loc.F("연속 해독 {0}", _streak) + (record ? "  <color=#E8C15A>" + Loc.T("새 최고 기록") + "</color>" : Loc.F("   ·   최고 {0}", MetaProgress.EndlessBest)));
            dialogue.CompleteTyping();
            choices.Show(new List<string> { Loc.T("다시 해독한다"), Loc.T("시작 화면으로") }, k =>
            {
                if (k == 0) StartEndless();
                else
                {
                    StopGame();
                    menus.ShowTitle();
                }
            });
        }

        /// <summary>자아 구간에 따라 해원의 이름표에서 "나"가 지워진다 (그래픽 초안 4번).</summary>
        string ResolveSpeaker(string speaker)
        {
            if (!speaker.StartsWith("해원")) return speaker;
            switch (EgoBandPresenter.EffectiveBand(runner.Variables.State))
            {
                case EgoBand.Danger: return "여기" + speaker.Substring(2);
                case EgoBand.Shaky: return Random.value < 0.12f ? "여기" + speaker.Substring(2) : speaker;
                default: return speaker;
            }
        }
    }
}
