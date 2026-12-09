using System.Collections;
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
    /// 시작 화면, 일시정지 메뉴(Esc), 저장/불러오기, 설정을 오간다.
    /// 메뉴가 열려 있는 동안은 Time.timeScale = 0 이라 제한 시간과 글자 출력이 멈춘다.
    /// </summary>
    public sealed class MenuController : MonoBehaviour
    {
        [SerializeField] GameController game;

        [Header("시작 화면")]
        [SerializeField] GameObject titlePanel;
        [SerializeField] Button titleContinue;
        [SerializeField] Button titleNew;
        [SerializeField] Button titleLoad;
        [SerializeField] Button titleSettings;
        [SerializeField] Button titleQuit;
        [SerializeField] Button titleEndings;  // 엔딩 기록
        [SerializeField] Button titleLexicon;  // 공명어 도감
        [SerializeField] Button titlePeople;   // 인물 기록
        [SerializeField] TMP_Text titleNote;   // 회차 기록 한 줄

        [Header("일시정지")]
        [SerializeField] Button hudMenuButton;  // 게임 화면 왼쪽 위 "메뉴" (터치 기기에는 Esc가 없다)
        [SerializeField] GameObject pausePanel;
        [SerializeField] Button pauseResume;
        [SerializeField] Button pauseSave;
        [SerializeField] Button pauseLoad;
        [SerializeField] Button pauseSettings;
        [SerializeField] Button pauseTitle;
        [SerializeField] Button pauseLexicon;
        [SerializeField] Button pausePeople;

        [Header("공용")]
        [SerializeField] SlotListView slots;
        [SerializeField] SettingsView settings;
        [SerializeField] EndingsView endings;
        [SerializeField] LexiconView lexicon;
        [SerializeField] PeopleView people;
        [SerializeField] TMP_Text toast;

        Coroutine _toast;
        bool _lexiconOverPuzzle;
        int _lexiconClosedFrame = -1;

        /// <summary>메뉴 화면이 하나라도 열려 있으면 이야기 진행 입력을 막는다.</summary>
        public bool IsOpen => titlePanel.activeSelf || pausePanel.activeSelf || slots.IsOpen || settings.IsOpen
                              || endings.IsOpen || lexicon.IsOpen || (people != null && people.IsOpen);

        void Awake()
        {
            GameSettings.Apply();

            titleContinue.onClick.AddListener(ContinueLatest);
            titleNew.onClick.AddListener(() => { HideAll(); game.NewGame(); });
            titleLoad.onClick.AddListener(() => OpenSlots(SlotListView.Mode.Load, ShowTitle));
            titleSettings.onClick.AddListener(() => OpenSettings(ShowTitle, fromTitle: true));
            titleQuit.onClick.AddListener(Quit);
            titleEndings.onClick.AddListener(() => { HideAll(); endings.Show(ShowTitle); });
            titleLexicon.onClick.AddListener(() => { HideAll(); lexicon.Show(ShowTitle); });
            if (titlePeople != null) titlePeople.onClick.AddListener(() => { HideAll(); people.Show(ShowTitle); });

            pauseResume.onClick.AddListener(Resume);
            if (hudMenuButton != null) hudMenuButton.onClick.AddListener(() => { if (!IsOpen && game.InGame) ShowPause(); });
            StripKeyHints();
            pauseSave.onClick.AddListener(() => OpenSlots(SlotListView.Mode.Save, ShowPause));
            pauseLoad.onClick.AddListener(() => OpenSlots(SlotListView.Mode.Load, ShowPause));
            pauseSettings.onClick.AddListener(() => OpenSettings(ShowPause));
            if (pausePeople != null) pausePeople.onClick.AddListener(() => { HideAll(); Time.timeScale = 0f; people.Show(ShowPause); });
            if (pauseLexicon != null) pauseLexicon.onClick.AddListener(() => { HideAll(); Time.timeScale = 0f; lexicon.Show(ShowPause); });
            pauseTitle.onClick.AddListener(() =>
            {
                game.AutoSave();
                game.StopGame();
                ShowTitle();
            });
        }

        void Start()
        {
            if (toast != null) toast.alpha = 0;
            ShowTitle();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            // Tab: 퍼즐 위에 연 도감을 닫는다 (여는 쪽은 PuzzlePresenter)
            if (kb.tabKey.wasPressedThisFrame && lexicon.IsOpen && _lexiconOverPuzzle)
            {
                lexicon.Back();
                _lexiconClosedFrame = Time.frameCount;
                return;
            }
            if (!kb.escapeKey.wasPressedThisFrame) return;

            if (settings.IsOpen) settings.Back();
            else if (endings.IsOpen) endings.Back();
            else if (people != null && people.IsOpen) people.Back();
            else if (lexicon.IsOpen) lexicon.Back();
            else if (slots.IsOpen) slots.Back();
            else if (pausePanel.activeSelf) Resume();
            else if (!titlePanel.activeSelf && game.InGame) ShowPause();
        }

        /// <summary>터치 기기면 장면에 박힌 "(Esc)" "(Tab)" 안내를 모두 뺀다 (꺼진 패널 포함).</summary>
        void StripKeyHints()
        {
            if (!Platform.IsTouch) return;
            var root = transform.root;
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) t.text = Platform.Keys(t.text);
        }

        // ── 화면 전환 ─────────────────────────────

        public void ShowTitle()
        {
            HideAll();
            Time.timeScale = 1f;
            titlePanel.SetActive(true);
            if (AudioDirector.Instance != null) AudioDirector.Instance.OnTitleScreen();
            int latest = SaveSystem.LatestSlot();
            titleContinue.interactable = latest >= 0;
            titleLoad.interactable = latest >= 0;
            if (titleNote != null)
            {
                int seen = MetaProgress.Endings.Count;
                int words = Glyphs.Lexicon.LearnedCount;
                var parts = new System.Collections.Generic.List<string>();
                if (seen > 0) parts.Add($"본 엔딩 {seen} / 5");
                if (words > 0) parts.Add($"해독한 어휘 {words} / {Glyphs.Lexicon.All.Count}");
                titleNote.text = string.Join("   ·   ", parts);
            }
        }

        void ShowPause()
        {
            HideAll();
            Time.timeScale = 0f;
            pausePanel.SetActive(true);
        }

        void Resume()
        {
            HideAll();
            Time.timeScale = 1f;
        }

        void HideAll()
        {
            titlePanel.SetActive(false);
            pausePanel.SetActive(false);
            slots.Hide();
            settings.Hide();
            endings.Hide();
            lexicon.Hide();
            if (people != null) people.Hide();
        }

        void OpenSlots(SlotListView.Mode mode, System.Action back)
        {
            HideAll();
            slots.Show(mode, slot =>
            {
                if (mode == SlotListView.Mode.Save)
                {
                    bool saved = game.SaveGame(slot);
                    if (saved) AudioDirector.Play("save_done", 0.7f);
                    Toast(saved ? $"슬롯 {slot}에 저장했습니다." : "아직 저장할 수 없는 곳입니다.");
                    return true; // 목록에 남아 결과를 보여 준다
                }
                if (!game.LoadGame(slot))
                {
                    Toast("이 세이브를 불러오지 못했습니다.");
                    return true;
                }
                Time.timeScale = 1f;
                return false;
            }, back);
        }

        void OpenSettings(System.Action back, bool fromTitle = false)
        {
            HideAll();
            settings.Show(back, allowErase: fromTitle);
        }

        void ContinueLatest()
        {
            int slot = SaveSystem.LatestSlot();
            if (slot < 0) return;
            HideAll();
            if (!game.LoadGame(slot))
            {
                ShowTitle();
                Toast("이 세이브를 불러오지 못했습니다.");
            }
        }

        /// <summary>퍼즐 중에 도감을 연다. 퍼즐은 그대로 두고 위에 겹친다.</summary>
        public void OpenLexiconOverPuzzle(Core.Glyphs.Utterance current)
        {
            if (IsOpen || _lexiconClosedFrame == Time.frameCount) return;
            _lexiconOverPuzzle = true;
            lexicon.Show(() => _lexiconOverPuzzle = false, fromPuzzle: true, current: current);
        }

        /// <summary>첫 퍼즐: 도감을 퍼즐 위에 열고 지금 울림의 층을 하나씩 짚어 준다.</summary>
        public bool OpenLexiconCoach(Core.Glyphs.Utterance current)
        {
            if (IsOpen) return false;
            _lexiconOverPuzzle = true;
            lexicon.Show(() => _lexiconOverPuzzle = false, fromPuzzle: true, current: current);
            lexicon.StartCoach(current);
            return true;
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ── 알림 ─────────────────────────────

        public void Toast(string message)
        {
            if (toast == null) return;
            if (_toast != null) StopCoroutine(_toast);
            _toast = StartCoroutine(ShowToast(message));
        }

        IEnumerator ShowToast(string message)
        {
            toast.text = message;
            for (float t = 0; t < 2.2f; t += Time.unscaledDeltaTime)
            {
                toast.alpha = t < 0.2f ? t / 0.2f : t > 1.8f ? (2.2f - t) / 0.4f : 1f;
                yield return null;
            }
            toast.alpha = 0;
            _toast = null;
        }
    }
}
