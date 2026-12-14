using System.Collections;
using LastTranslator.Localization;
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
        [SerializeField] Button titleArchive;  // 설정 자료집 (100% 클리어 뒤)
        [SerializeField] Button titleCredits;  // 만든 이와 라이선스 (언제나)
        [SerializeField] Button titleEndless;  // 무한 해독 (엔딩을 하나라도 본 뒤)
        [SerializeField] Button titleChapters; // 장 선택 · 갈림길 (엔딩을 하나라도 본 뒤)
        [SerializeField] Button endingsBranches; // 엔딩 기록 화면의 "갈림길 보기"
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
        [SerializeField] Button pauseBacklog;   // 대사 기록

        [Header("공용")]
        [SerializeField] SlotListView slots;
        [SerializeField] SettingsView settings;
        [SerializeField] EndingsView endings;
        [SerializeField] LexiconView lexicon;
        [SerializeField] PeopleView people;
        [SerializeField] ArchiveView archive;
        [SerializeField] BacklogView backlog;
        [SerializeField] ChapterSelectView chapters;
        [SerializeField] TMP_Text toast;

        Coroutine _toast;
        GameObject _titleBackdrop;
        bool _lexiconOverPuzzle;
        int _lexiconClosedFrame = -1;

        /// <summary>메뉴 화면이 하나라도 열려 있으면 이야기 진행 입력을 막는다.</summary>
        public bool IsOpen => titlePanel.activeSelf || pausePanel.activeSelf || slots.IsOpen || settings.IsOpen
                              || endings.IsOpen || lexicon.IsOpen || (people != null && people.IsOpen)
                              || (archive != null && archive.IsOpen) || (backlog != null && backlog.IsOpen)
                              || (chapters != null && chapters.IsOpen);

        void Awake()
        {
            GameSettings.Apply();

            titleContinue.onClick.AddListener(ContinueLatest);
            titleNew.onClick.AddListener(() => { HideAll(); game.NewGame(); });
            titleLoad.onClick.AddListener(() => OpenSlots(SlotListView.Mode.Load, ShowTitle));
            titleSettings.onClick.AddListener(() => OpenSettings(ShowTitle, fromTitle: true));
            titleQuit.onClick.AddListener(Quit);
#if UNITY_WEBGL && !UNITY_EDITOR
            titleQuit.gameObject.SetActive(false); // 브라우저에서는 게임이 스스로 닫히지 않는다
#endif
            titleEndings.onClick.AddListener(() => { HideAll(); endings.Show(ShowTitle); });
            titleLexicon.onClick.AddListener(() => { HideAll(); lexicon.Show(ShowTitle); });
            if (titlePeople != null) titlePeople.onClick.AddListener(() => { HideAll(); people.Show(ShowTitle); });
            if (titleArchive != null) titleArchive.onClick.AddListener(OpenArchive);
            if (titleCredits != null) titleCredits.onClick.AddListener(OpenCredits);
            if (titleEndless != null) titleEndless.onClick.AddListener(OpenEndless);
            if (titleChapters != null) titleChapters.onClick.AddListener(() => OpenChapters(ShowTitle));
            if (endingsBranches != null) endingsBranches.onClick.AddListener(() => OpenChapters(() => { HideAll(); endings.Show(ShowTitle); }));

            pauseResume.onClick.AddListener(Resume);
            if (hudMenuButton != null) hudMenuButton.onClick.AddListener(() => { if (!IsOpen && game.InGame) ShowPause(); });
            StripKeyHints();
            BuildTitleBackdrop();
            pauseSave.onClick.AddListener(() => OpenSlots(SlotListView.Mode.Save, ShowPause));
            pauseLoad.onClick.AddListener(() => OpenSlots(SlotListView.Mode.Load, ShowPause));
            pauseSettings.onClick.AddListener(() => OpenSettings(ShowPause));
            if (pausePeople != null) pausePeople.onClick.AddListener(() => { HideAll(); Time.timeScale = 0f; people.Show(ShowPause); });
            if (pauseLexicon != null) pauseLexicon.onClick.AddListener(() => { HideAll(); Time.timeScale = 0f; lexicon.Show(ShowPause); });
            if (pauseBacklog != null) pauseBacklog.onClick.AddListener(() => { HideAll(); Time.timeScale = 0f; backlog.Show(ShowPause); });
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
            var mouse = Mouse.current;
            if (mouse != null && mouse.scroll.ReadValue().y > 0f && OpenBacklogFromGame()) return;
            if (!kb.escapeKey.wasPressedThisFrame) return;

            if (settings.IsOpen) settings.Back();
            else if (chapters != null && chapters.IsOpen) chapters.Back();
            else if (endings.IsOpen) endings.Back();
            else if (people != null && people.IsOpen) people.Back();
            else if (archive != null && archive.IsOpen) archive.Back();
            else if (backlog != null && backlog.IsOpen) backlog.Back();
            else if (lexicon.IsOpen) lexicon.Back();
            else if (slots.IsOpen) slots.Back();
            else if (pausePanel.activeSelf) Resume();
            else if (!titlePanel.activeSelf && game.InGame) ShowPause();
        }

        /// <summary>
        /// 시작 화면에서 설정·불러오기·기록을 열면 시작 화면 판이 꺼져서, 그 뒤로 지난 게임의 HUD와 대사 창이 비쳤다.
        /// 시작 화면 배경을 본뜬 판을 메뉴 맨 아래에 깔고, 게임 밖에서 메뉴가 열려 있는 동안만 켠다.
        /// </summary>
        void BuildTitleBackdrop()
        {
            var src = titlePanel.GetComponent<Image>();
            var go = new GameObject("TitleBackdrop", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(titlePanel.transform.parent, false);
            rt.SetSiblingIndex(titlePanel.transform.GetSiblingIndex()); // 모든 메뉴 판보다 아래
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            if (src != null)
            {
                img.sprite = src.sprite;
                img.color = src.color;
                img.type = src.type;
            }
            // 시작 화면 그림은 비율을 지키는 "Art" 자식에 있다: 그대로 복사해 온다
            var art = titlePanel.transform.Find("Art");
            if (art != null) Instantiate(art.gameObject, rt, false).name = "Art";
            var shade = titlePanel.transform.Find("Shade");
            if (shade != null) Instantiate(shade.gameObject, rt, false).name = "Shade";
            _titleBackdrop = go;
            go.SetActive(false);
        }

        void LateUpdate()
        {
            if (_titleBackdrop == null) return;
            bool show = !game.InGame && !titlePanel.activeSelf && IsOpen;
            if (_titleBackdrop.activeSelf != show) _titleBackdrop.SetActive(show);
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
            titleContinue.interactable = SaveSystem.ContinueSlot() >= 0; // 엔딩을 본 뒤에는 막힘
            titleLoad.interactable = latest >= 0;
            if (titleNote != null)
            {
                int seen = MetaProgress.Endings.Count;
                int words = Glyphs.Lexicon.LearnedCount;
                var parts = new System.Collections.Generic.List<string>();
                if (seen > 0) parts.Add(Loc.F("본 엔딩 {0} / 5", seen));
                if (words > 0) parts.Add(Loc.F("해독한 어휘 {0} / {1}", words, Glyphs.Lexicon.All.Count));
                if (MetaProgress.IsComplete) parts.Add("<color=#E8C15A>100% 클리어</color>");
                titleNote.text = string.Join("   ·   ", parts);
            }
            if (titleArchive != null)
            {
                var label = titleArchive.GetComponentInChildren<TMP_Text>();
                if (label != null)
                    label.text = MetaProgress.IsComplete ? "설정 자료집" : "<color=#6B757F>설정 자료집  잠김</color>";
            }
            if (titleEndless != null)
            {
                var label = titleEndless.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.richText = true;
                    label.text = !MetaProgress.EndlessUnlocked ? "<color=#6B757F>무한 해독  잠김</color>"
                        : MetaProgress.EndlessBest > 0 ? Loc.T("무한 해독") + "  <size=70%><color=#3FD1C4>" + Loc.F("최고 {0}", MetaProgress.EndlessBest) + "</color></size>"
                        : "무한 해독";
                }
            }
            if (titleChapters != null)
            {
                var label = titleChapters.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.richText = true;
                    label.text = MetaProgress.ChapterSelectUnlocked ? "장 선택" : "<color=#6B757F>장 선택  잠김</color>";
                }
            }
            if (endingsBranches != null) endingsBranches.gameObject.SetActive(MetaProgress.ChapterSelectUnlocked);
            if (MetaProgress.TakeArchiveAnnouncement())
                Toast("모든 엔딩을 보았습니다. 설정 자료집이 열렸습니다.");
        }

        /// <summary>이야기 중에 대사 기록을 연다 (휠 위로, 대사 창의 "기록"). 닫으면 이야기로 돌아간다.</summary>
        public bool OpenBacklogFromGame()
        {
            if (backlog == null || IsOpen || !game.InGame || !game.CanOpenBacklog) return false;
            Time.timeScale = 0f;
            backlog.Show(Resume);
            return true;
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
            if (archive != null) archive.Hide();
            if (backlog != null) backlog.Hide();
            if (chapters != null) chapters.Hide();
        }

        void OpenArchive()
        {
            if (!MetaProgress.IsComplete)
            {
                Toast(Loc.F("엔딩 다섯 개를 모두 보면 열립니다. (지금 {0} / 5)", MetaProgress.Endings.Count));
                return;
            }
            HideAll();
            archive.Show(ShowTitle);
        }

        void OpenCredits()
        {
            HideAll();
            archive.Show(ShowTitle, Credits.Sections, "만든 이  <size=60%><color=#8A949E>라이선스</color></size>");
        }

        void OpenEndless()
        {
            if (!MetaProgress.EndlessUnlocked)
            {
                Toast("엔딩을 하나 보면 열립니다.");
                return;
            }
            HideAll();
            game.StartEndless();
        }

        /// <summary>장 선택 · 갈림길. 고른 장의 첫머리부터 새 회차를 시작한다.</summary>
        void OpenChapters(System.Action back)
        {
            if (chapters == null) return;
            if (!MetaProgress.ChapterSelectUnlocked)
            {
                Toast("엔딩을 하나 보면 열립니다.");
                return;
            }
            HideAll();
            chapters.Show(back, chapter =>
            {
                HideAll();
                Time.timeScale = 1f;
                if (game.StartChapter(chapter)) return;
                ShowTitle();
                Toast("이 장을 시작하지 못했습니다.");
            });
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
                    Toast(saved ? Loc.F("슬롯 {0}에 저장했습니다.", slot) : "아직 저장할 수 없는 곳입니다.");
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
            int slot = SaveSystem.ContinueSlot();
            if (slot < 0) return;
            HideAll();
            if (!game.LoadGame(slot))
            {
                ShowTitle();
                Toast("이 세이브를 불러오지 못했습니다.");
            }
        }

        /// <summary>퍼즐 중에 도감을 연다. 퍼즐은 그대로 두고 위에 겹친다.</summary>
        public void OpenLexiconOverPuzzle(Core.Glyphs.Utterance current, Core.Glyphs.Utterance currentA = null, bool blind = false)
        {
            if (IsOpen || _lexiconClosedFrame == Time.frameCount) return;
            _lexiconOverPuzzle = true;
            lexicon.Show(() => _lexiconOverPuzzle = false, fromPuzzle: true, current: current, currentA: currentA, blind: blind);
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
