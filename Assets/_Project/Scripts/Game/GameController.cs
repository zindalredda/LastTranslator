using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LastTranslator.Core;
using LastTranslator.Puzzle;
using LastTranslator.Save;
using LastTranslator.Sound;
using LastTranslator.Story;
using LastTranslator.UI;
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

        bool _titlePending;
        bool _ended;
        float _autoHoldUntil;
        Coroutine _countdown;

        /// <summary>이야기가 진행 중인가 (시작 화면이 아님).</summary>
        public bool InGame { get; private set; }

        void Start()
        {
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
            puzzle.Completed += runner.CompletePuzzle;
            puzzle.LexiconRequested += u => { if (menus != null) menus.OpenLexiconOverPuzzle(u, puzzle.ShownA); };
            runner.WordsLearned += n => { if (menus != null) menus.Toast($"공명어 도감에 새 어휘 {n}개가 기록되었다."); };
            puzzle.Learned += n => { if (menus != null) menus.Toast($"공명어 도감에 새 어휘 {n}개가 기록되었다."); };
            advanceButton.onClick.AddListener(Advance);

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

        public bool LoadGame(int slot)
        {
            ResetView();
            if (sound != null) sound.BeginStory();
            InGame = SaveSystem.Load(runner, slot);
            return InGame;
        }

        public bool SaveGame(int slot) => InGame && !_ended && SaveSystem.Save(runner, slot);

        public void AutoSave()
        {
            if (InGame && !_ended) SaveSystem.Save(runner, SaveSystem.AutoSlot);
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

        void ResetView()
        {
            People.ResetRun();
            HudView.Quiet();
            StopCountdown();
            choices.Hide();
            puzzle.Hide();
            nameInput.Hide();
            dialogue.Show("", "");
            _ended = false;
            _titlePending = false;
        }

        void Update()
        {
            if (!InGame || (menus != null && menus.IsOpen)) return;
            var kb = Keyboard.current;
            TryAutoAdvance();
            if (nameInput.IsOpen || nameInput.ClosedFrame == Time.frameCount) return; // 입력 중의 Space·Enter는 글자 입력용
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                Advance();
        }

        void TryAutoAdvance()
        {
            if (!GameSettings.AutoAdvance || _ended || dialogue.IsTyping) return;
            if (choices.IsOpen || puzzle.IsOpen || nameInput.IsOpen) return;
            if (dialogue.ShownCompletelyAt < 0 || Time.unscaledTime < _autoHoldUntil) return;
            if (Time.unscaledTime - dialogue.ShownCompletelyAt >= GameSettings.AutoDelay(dialogue.Length))
                Advance();
        }

        void Advance()
        {
            if (!InGame || (menus != null && menus.IsOpen)) return;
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
                screenFx.ShowTitle(text);
                _autoHoldUntil = Time.unscaledTime + 3.2f; // 제목 카드가 사라질 때까지 자동 진행을 쉰다
                return;
            }
            dialogue.Show(People.Nameplate(ResolveSpeaker(speaker)), Erode(text));
        }

        /// <summary>
        /// 자아 잠식 (피그마 컨셉 "자아 잠식" 화면): 사람의 글에 문양의 점과 끊긴 획이 스며든다.
        /// 위험 구간이면 줄마다 한두 군데, 흔들림이면 가끔 한 군데. 같은 줄은 늘 같은 자리에 스민다.
        /// </summary>
        string Erode(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('<') >= 0) return text;
            var band = EgoBandPresenter.EffectiveBand(runner.Variables.State);
            if (band == EgoBand.Stable) return text;
            var spaces = new List<int>();
            for (int i = 1; i < text.Length - 1; i++)
                if (text[i] == ' ') spaces.Add(i);
            if (spaces.Count == 0) return text;
            var rnd = new System.Random(text.GetHashCode());
            int marks = band == EgoBand.Danger ? 1 + (spaces.Count > 6 ? 1 : 0) : (rnd.NextDouble() < 0.3 ? 1 : 0);
            var picks = new SortedSet<int>();
            while (picks.Count < Mathf.Min(marks, spaces.Count)) picks.Add(spaces[rnd.Next(spaces.Count)]);
            var sb = new System.Text.StringBuilder(text);
            foreach (int at in picks.Reverse())
                sb.Insert(at, rnd.NextDouble() < 0.5 ? " <color=#3FD1C4B0>·</color>" : " <color=#3FD1C4B0><size=80%>⌒</size></color>");
            return sb.ToString();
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
            choices.Show(visible.Select(i => list[i].text.Trim()).ToList(), k =>
            {
                StopCountdown();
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
