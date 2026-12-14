#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using LastTranslator.Core.Glyphs;
using LastTranslator.Game;
using LastTranslator.Glyphs;
using LastTranslator.Puzzle;
using LastTranslator.Sound;
using LastTranslator.Story;
using LastTranslator.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LastTranslator.EditorTools
{
    /// <summary>
    /// 메뉴 Last Translator → Build Game Scene.
    /// 대사 창, 선택지, 퍼즐 패널, HUD, 연출이 연결된 Game 씬을 코드로 만든다.
    /// 다시 실행하면 씬을 새로 만들어 덮어쓴다 (씬에서 손으로 고친 것은 사라짐).
    /// </summary>
    public static class GameSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        const string FontDir = "Assets/_Project/Art/Fonts";
        // 맑은 고딕은 게임에 넣어 배포할 수 없다. 출시 전 Noto Sans KR 등 OFL 폰트로 바꿀 것.
        // Noto Sans KR (SIL OFL 1.1, 같은 폴더의 OFL.txt). 게임에 넣어 배포할 수 있다
        const string FontFile = FontDir + "/NotoSansKR-Regular.otf";
        const string FontAssetPath = FontDir + "/UI Font SDF.asset";
        // Noto Serif KR (SIL OFL 1.1, 같은 폴더의 NotoSerifKR - OFL.txt). 제목·지문·화면 제목용 명조
        const string SerifFile = FontDir + "/NotoSerifKR-Regular.otf";
        const string SerifAssetPath = FontDir + "/Serif Font SDF.asset";
        const string InkJsonPath = "Assets/_Project/Ink/main.json";
        const string PuzzleFolder = "Assets/_Project/ScriptableObjects/Puzzles";
        const string GlyphArt = "Assets/_Project/Art/Glyphs";
        const string BackgroundArt = "Assets/_Project/Art/Backgrounds";
        const string CharacterArt = "Assets/_Project/Art/Characters";
        const string FxArt = "Assets/_Project/Art/Fx";
        const string GlyphLibraryPath = "Assets/_Project/ScriptableObjects/GlyphLibrary.asset";
        const string SoundLibraryPath = "Assets/_Project/ScriptableObjects/SoundLibrary.asset";
        const string AudioRoot = "Assets/_Project/Audio";

        // 그래픽 컨셉 "수심 기록" (Figma: 마지막 번역가 — UI 컨셉)
        // 사람의 말은 종이색 글자와 가는 괘선, 공명어는 공명색 빛
        static readonly Color Deep = Hex("#061019");   // 심해: 대사 창, 가장 깊은 바탕
        static readonly Color Navy = Hex("#0B1A2B");   // 바다: 화면 바탕
        static readonly Color PanelC = Hex("#12253A"); // 패널: 창·버튼
        static readonly Color Line = Hex("#24405C");   // 선: 괘선·테두리
        static readonly Color Gray = Hex("#8A949E");   // 안개: 보조 글
        static readonly Color Paper = Hex("#EDE6D6");  // 종이: 사람의 글
        static readonly Color Teal = Hex("#3FD1C4");   // 공명: 접속·강조
        static readonly Color Gold = Hex("#E8C15A");   // 열림

        static TMP_FontAsset _font;
        static TMP_FontAsset _serif; // 없으면 _font
        static Sprite _rough;        // 손으로 자른 종이 같은 판 모양 (Art/UI/ui_panel_rough.png, 9-slice)
        const string RoughPath = "Assets/_Project/Art/UI/ui_panel_rough.png";

        [MenuItem("Last Translator/Build Game Scene")]
        public static void Build()
        {
            if (!EnsureTmpResources()) return;
            AppIconSetup.Apply();

            // 새 씬을 먼저 만든다. NewScene(Single)은 쓰지 않는 에셋을 내려 버려서,
            // 그 전에 불러 둔 퍼즐·문양 묶음·소리 묶음·배경 참조가 빈 값으로 저장되는 일이 있었다.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _font = EnsureFontAsset(FontFile, FontAssetPath, "UI Font SDF");
            if (_font == null) return;
            _serif = EnsureFontAsset(SerifFile, SerifAssetPath, "Serif Font SDF") ?? _font;
            _rough = EnsureRoughSprite();
            // 명조에 없는 기호(■, ▼ 등)는 고딕에서 빌려 온다
            if (_serif != _font && (_serif.fallbackFontAssetTable == null || !_serif.fallbackFontAssetTable.Contains(_font)))
            {
                _serif.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { _font };
                EditorUtility.SetDirty(_serif);
                AssetDatabase.SaveAssets();
            }

            var ink = AssetDatabase.LoadAssetAtPath<TextAsset>(InkJsonPath);
            if (ink == null)
            {
                Debug.LogError($"[Build Game Scene] {InkJsonPath}가 없습니다. main.ink를 선택하고 Inspector에서 Compile을 누르세요.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<PuzzleDefinition>(PuzzleFolder + "/p01.asset") == null)
                PuzzleSeeder.CreateChapter1();
            if (AssetDatabase.LoadAssetAtPath<PuzzleDefinition>(PuzzleFolder + "/p05.asset") == null)
                PuzzleSeeder.CreateChapter2();
            if (AssetDatabase.LoadAssetAtPath<PuzzleDefinition>(PuzzleFolder + "/p07.asset") == null)
                PuzzleSeeder.CreateChapter3();
            if (AssetDatabase.LoadAssetAtPath<PuzzleDefinition>(PuzzleFolder + "/p10.asset") == null)
                PuzzleSeeder.CreateChapter4();
            if (AssetDatabase.LoadAssetAtPath<PuzzleDefinition>(PuzzleFolder + "/p13.asset") == null)
                PuzzleSeeder.CreateChapter5();
            var puzzles = AssetDatabase.FindAssets("t:PuzzleDefinition", new[] { PuzzleFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<PuzzleDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .OrderBy(p => p.id).ToArray();

            var glyphLibrary = EnsureGlyphLibrary();
            var backgrounds = LoadSprites(BackgroundArt);
            var fxSprites = LoadSprites(FxArt);
            var soundLibrary = EnsureSoundLibrary();


            // 카메라, 이벤트 시스템
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // 캔버스
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            // Expand: 1920×1080이 늘 다 보인다. 더 긴 폰(20:9)은 좌우, 태블릿(4:3·16:10)은 위아래가 넓어진다
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // 폰처럼 실제 화면이 작으면 퍼즐 판만 키운다 (기본 UI는 PC와 같은 크기, CompactLayout은 퍼즐 판에만)
            canvasGo.AddComponent<UiScale>();
            // 모든 UI는 Stage 아래에 둔다 (세기 4 진동 때 Stage를 흔듦)
            var stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
            stage.SetParent(canvasGo.transform, false);
            Stretch(stage);
            var canvas = stage.transform;

            // 배경과 장소 이름
            var background = Panel("Background", canvas, Navy);
            Stretch(background.rectTransform);
            background.raycastTarget = false;
            Envelope(background); // 16:9가 아닌 화면에서도 늘어나지 않고 넘치는 쪽을 잘라 낸다

            // 자아 연출: 배경 바로 위, 대사 창과 HUD 아래. 클릭은 막지 않는다.
            var egoRoot = new GameObject("EgoOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
            egoRoot.SetParent(canvas, false);
            Stretch(egoRoot);
            var egoGlow = Overlay("EdgeGlow", egoRoot, fxSprites.FirstOrDefault(s => s.name == "ego_edge_glow"));
            var egoMarks = Overlay("EdgeMarks", egoRoot, fxSprites.FirstOrDefault(s => s.name == "ego_edge_marks"));
            Envelope(egoMarks); // 문양 조각이 옆으로 퍼져 찌그러지지 않게 (부드러운 EdgeGlow는 늘어나도 티가 안 나서 그대로)
            var drift = new GameObject("Drift", typeof(RectTransform)).GetComponent<RectTransform>();
            drift.SetParent(egoRoot, false);
            Stretch(drift);
            var ego = egoRoot.gameObject.AddComponent<EgoBandPresenter>();

            // 장소: 기록 표지처럼 작고 자간 넓게 (ScreenFx가 "REC · 장소"로 적는다)
            var location = Text("LocationLabel", canvas, 20, Gray, TextAlignmentOptions.MidlineLeft);
            location.characterSpacing = 6;
            Place(location.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(170, -26), new Vector2(900, 36), new Vector2(0, 1));
            // 메뉴 버튼: 터치 기기에서 일시정지를 여는 길 (PC에서는 Esc와 같다)
            var hudMenu = MakeButton("MenuButton", canvas, "메뉴", 22, 48);
            Place((RectTransform)hudMenu.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(120, 48), new Vector2(0, 1));

            // 화면 아무 데나 클릭하면 진행
            var advanceImg = Panel("AdvanceButton", canvas, new Color(0, 0, 0, 0));
            Stretch(advanceImg.rectTransform);
            var advanceButton = advanceImg.gameObject.AddComponent<Button>();
            advanceButton.transition = Selectable.Transition.None;

            // HUD
            // 게이지 두 개를 한 줄로 (공명도 · 신뢰)
            var hudText = Text("Hud", canvas, 26, Paper, TextAlignmentOptions.TopRight);
            hudText.textWrappingMode = TextWrappingModes.NoWrap;
            Place(hudText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, -30), new Vector2(1000, 120), new Vector2(1, 1));
            var hud = hudText.gameObject.AddComponent<HudView>();
            // 숨은 판정 알림: 게이지 아래 오른쪽, 청록 괘선 + 종이색 한 줄 (피그마 "05" MemoryNote)
            var memRt = new GameObject("MemoryNote", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            memRt.SetParent(canvas, false);
            Place(memRt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, -92), new Vector2(900, 36), new Vector2(1, 1));
            memRt.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var memText = Text("Label", memRt, 21, Paper, TextAlignmentOptions.MidlineRight);
            memText.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(memText.rectTransform, Vector2.zero, new Vector2(0, 0));
            var memNote = memRt.gameObject.AddComponent<MemoryNote>();
            Set(memNote, "label", memText);
            Set(memNote, "group", memRt.GetComponent<CanvasGroup>());

            // 대사 창
            // 화면 아래를 가로로 다 덮는 기록지: 심해색 바탕에 위쪽 괘선 한 줄
            var box = Panel("DialogueBox", canvas, new Color(Deep.r, Deep.g, Deep.b, 0.86f));
            box.raycastTarget = false; // 클릭은 AdvanceButton이 받음
            var boxRt = box.rectTransform;
            boxRt.anchorMin = new Vector2(0, 0);
            boxRt.anchorMax = new Vector2(1, 0);
            boxRt.pivot = new Vector2(0.5f, 0);
            boxRt.offsetMin = new Vector2(-16, -16);
            boxRt.offsetMax = new Vector2(16, 290);
            Rough(box, shadow: false);
            var boxEdge = box.gameObject.AddComponent<Outline>(); // 울퉁불퉁한 위 변을 괘선색으로 한 번 더 긋는다
            boxEdge.effectColor = Line;
            boxEdge.effectDistance = new Vector2(1.5f, 1.5f);
            // 이름표: 바탕 없이 이름 글자와 그 앞의 짧은 공명색 괘선만
            var speakerPanel = Panel("SpeakerPanel", box.transform, new Color(0, 0, 0, 0));
            speakerPanel.raycastTarget = false;
            Place(speakerPanel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(72, -24), new Vector2(480, 48), new Vector2(0, 1));
            var speakerMark = Panel("Mark", speakerPanel.transform, Teal);
            speakerMark.raycastTarget = false;
            Place(speakerMark.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(24, 2), new Vector2(0, 0.5f));
            var speakerText = Text("Speaker", speakerPanel.transform, 26, Paper, TextAlignmentOptions.MidlineLeft);
            speakerText.fontStyle = FontStyles.Bold;
            Stretch(speakerText.rectTransform, new Vector2(40, 0), new Vector2(0, 0));
            var body = Text("Body", box.transform, 32, Paper, TextAlignmentOptions.TopLeft);
            Stretch(body.rectTransform, new Vector2(112, 36), new Vector2(-200, -84));
            Scalable(speakerText);
            Scalable(body, true);
            var indicator = Text("ContinueIndicator", box.transform, 26, Teal, TextAlignmentOptions.BottomRight);
            indicator.text = "▼";
            Place(indicator.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 20), new Vector2(60, 40), new Vector2(1, 0));
            var dialogue = box.gameObject.AddComponent<DialogueView>();
            // 인물 초상: 대사 창 위 변에 아래가 닿게, 왼쪽에 서서 가슴 위까지 올라온다 (피그마 "05 인물 초상 · 대화 배치 초안")
            var portraitImg = new GameObject("Portrait", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            portraitImg.transform.SetParent(box.transform, false);
            portraitImg.transform.SetAsFirstSibling();
            Place(portraitImg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, 0), new Vector2(300, 340), new Vector2(0, 0));
            portraitImg.preserveAspect = true;
            var portraitView = portraitImg.gameObject.AddComponent<PortraitView>();
            Set(portraitView, "image", portraitImg);
            SetArray(portraitView, "portraits", LoadSprites(CharacterArt));
            Set(dialogue, "portrait", portraitView);
            // 대사 창 도구: 오른쪽 위 회색 글자 버튼 "기록 · 건너뛰기" (피그마 "05" 초안)
            Button ToolButton(string name, string label, float x, float width, out TextMeshProUGUI text)
            {
                var hit = Panel(name, box.transform, new Color(0, 0, 0, 0));
                Place(hit.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(x, -18), new Vector2(width, 44), new Vector2(1, 1));
                var b = hit.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                hit.gameObject.AddComponent<ButtonSound>();
                text = Text("Label", hit.transform, 21, Gray, TextAlignmentOptions.MidlineRight);
                text.text = label;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                Stretch(text.rectTransform);
                return b;
            }
            var skipButton = ToolButton("SkipButton", "건너뛰기 ▶▶", -40, 190, out var skipLabel);
            var logButton = ToolButton("LogButton", "기록", -250, 80, out _);

            // 선택지
            var choiceRoot = new GameObject("Choices", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            choiceRoot.SetParent(canvas, false);
            Place(choiceRoot, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-64, 60), new Vector2(760, 480), new Vector2(1, 0.5f));
            Layout(choiceRoot.GetComponent<VerticalLayoutGroup>(), 14, TextAnchor.LowerCenter);
            var choiceTemplate = MakeButton("ChoiceTemplate", choiceRoot, "선택지", 26, 76);
            // 기록지처럼 왼쪽에 번호를 달고 글은 왼쪽 정렬
            var choiceLabel = choiceTemplate.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            choiceLabel.alignment = TextAlignmentOptions.MidlineLeft;
            Stretch(choiceLabel.rectTransform, new Vector2(78, 0), new Vector2(-24, 0));
            Scalable(choiceLabel, true);
            var choiceIndex = Text("Index", choiceTemplate.transform, 20, Gray, TextAlignmentOptions.MidlineLeft);
            choiceIndex.text = "01";
            Place(choiceIndex.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(28, 0), new Vector2(44, 0), new Vector2(0, 0.5f));
            Set(choiceTemplate.GetComponent<ButtonAccent>(), "index", choiceIndex);
            var timer = Text("Timer", choiceRoot, 56, Hex("#E0564B"), TextAlignmentOptions.Bottom);
            timer.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(timer.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 10), new Vector2(200, 80), new Vector2(0.5f, 0));
            timer.fontStyle = FontStyles.Bold;
            var choices = choiceRoot.gameObject.AddComponent<ChoiceView>();

            // 퍼즐 화면 (피그마 컨셉 "해독" 화면): 판 상자 없이 장면을 어둡게 덮고
            // 왼쪽에 "들어온 말"·문양·해원의 메모, 오른쪽에 "어떻게 옮길까?"·보기 격자·안내.
            // PC에서는 대사 창(아래 290px)은 덮지 않고, 폰에서는 다 덮는다.
            var puzzleBg = Panel("PuzzlePanel", canvas, new Color(0, 0, 0, 0));
            Place(puzzleBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(1760, 650));
            var puzzleCompact = CompactPlace(puzzleBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(1248, 580));
            puzzleCompact.zoom = true;
            puzzleCompact.fit = true;
            puzzleCompact.fitReserve = new Vector2(48, 150);
            var pt = puzzleBg.transform;
            var pDim = Panel("Backdrop", pt, new Color(Deep.r, Deep.g, Deep.b, 0.93f));
            Stretch(pDim.rectTransform, new Vector2(-3000, -190), new Vector2(3000, 2000));
            CompactStretch(pDim, Vector2.zero, Vector2.one, new Vector2(-3000, -2000), new Vector2(3000, 2000), new Vector2(0.5f, 0.5f));
            var pTitle = Text("Title", pt, 20, Teal, TextAlignmentOptions.TopLeft);
            pTitle.characterSpacing = 6;
            Place(pTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(900, 30), new Vector2(0, 1));
            // 왼쪽 단
            var pHeadL = Text("HeadingLeft", pt, 46, Paper, TextAlignmentOptions.TopLeft);
            pHeadL.font = _serif;
            pHeadL.text = "들어온 말";
            Place(pHeadL.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -50), new Vector2(640, 64), new Vector2(0, 1));
            CompactPlace(pHeadL, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -36), new Vector2(400, 50), new Vector2(0, 1)).fontSize = 34;
            var glyphView = BuildGlyphView(pt, glyphLibrary);
            Place((RectTransform)glyphView.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -126), new Vector2(330, 330), new Vector2(0, 1));
            CompactPlace(glyphView, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -92), new Vector2(280, 280), new Vector2(0, 1));
            var pUtter = Text("Utterance", pt, 19, Gray, TextAlignmentOptions.TopLeft);
            pUtter.characterSpacing = 4;
            Place(pUtter.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -466), new Vector2(640, 30), new Vector2(0, 1));
            CompactPlace(pUtter, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -380), new Vector2(400, 28), new Vector2(0, 1)).fontSize = 17;
            var memoRule = Panel("MemoRule", pt, Line);
            memoRule.raycastTarget = false;
            Place(memoRule.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -510), new Vector2(2, 140), new Vector2(0, 1));
            CompactPlace(memoRule, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -416), new Vector2(2, 160), new Vector2(0, 1));
            var memoLabel = Text("MemoLabel", pt, 18, Gray, TextAlignmentOptions.TopLeft);
            memoLabel.characterSpacing = 4;
            memoLabel.text = "해원의 메모";
            Place(memoLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -510), new Vector2(600, 28), new Vector2(0, 1));
            CompactPlace(memoLabel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -416), new Vector2(380, 26), new Vector2(0, 1)).fontSize = 16;
            var pPrompt = Text("Prompt", pt, 25, Paper, TextAlignmentOptions.TopLeft);
            pPrompt.font = _serif;
            pPrompt.enableAutoSizing = true;
            pPrompt.fontSizeMin = 17;
            pPrompt.fontSizeMax = 25;
            Place(pPrompt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -544), new Vector2(620, 106), new Vector2(0, 1));
            var promptCompact = CompactPlace(pPrompt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -446), new Vector2(380, 130), new Vector2(0, 1));
            promptCompact.fontSize = 20;
            // 오른쪽 단
            var pHeadR = Text("HeadingRight", pt, 46, Paper, TextAlignmentOptions.TopLeft);
            pHeadR.font = _serif;
            pHeadR.text = "어떻게 옮길까?";
            Place(pHeadR.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(740, -50), new Vector2(700, 64), new Vector2(0, 1));
            CompactPlace(pHeadR, new Vector2(0, 1), new Vector2(0, 1), new Vector2(440, -36), new Vector2(520, 50), new Vector2(0, 1)).fontSize = 34;
            var options = new GameObject("Options", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            options.SetParent(pt, false);
            options.pivot = new Vector2(0.5f, 1);
            Stretch(options, new Vector2(740, 140), new Vector2(0, -134));
            Layout(options.GetComponent<VerticalLayoutGroup>(), 12, TextAnchor.UpperCenter);
            // 폰: 버튼 칸을 아래(보내기 버튼 위)까지 넓히고, PuzzlePresenter가 버튼 수에 맞춰 여러 열로 크게 놓는다
            CompactStretch(options, new Vector2(0, 0), new Vector2(1, 1), new Vector2(440, 112), new Vector2(0, -100), new Vector2(0.5f, 1));
            var optionTemplate = MakeButton("OptionTemplate", options, "선택지", 24, 58);
            Compact(optionTemplate.GetComponentInChildren<TextMeshProUGUI>()).fontSize = 30;
            // 틀린 답은 붉게 가라앉고 괘선이 붉어진다 (글자는 PuzzlePresenter가 긋는다)
            var optionColors = optionTemplate.colors;
            optionColors.disabledColor = new Color(1f, 0.5f, 0.45f, 0.75f);
            optionTemplate.colors = optionColors;
            SetBool(optionTemplate.GetComponent<ButtonAccent>(), "wrongWhenDisabled", true);
            var pFeedback = Text("Feedback", pt, 22, Paper, TextAlignmentOptions.TopLeft);
            // 오른쪽 단 아래, 선택지와 보내기 버튼 사이의 띠 (예전에는 위쪽 기준이라 글이 화면 맨 위로 올라가 잘렸다)
            pFeedback.rectTransform.anchorMin = Vector2.zero;
            pFeedback.rectTransform.anchorMax = new Vector2(1, 0);
            pFeedback.rectTransform.offsetMin = new Vector2(740, 10);
            pFeedback.rectTransform.offsetMax = new Vector2(-250, 124);
            CompactStretch(pFeedback, new Vector2(0, 0), new Vector2(1, 0), new Vector2(440, 10), new Vector2(-300, 104), new Vector2(0, 0)).fontSize = 20;
            var sendButton = MakeButton("SendButton", pt, "보내기", 26, 60);
            Place((RectTransform)sendButton.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 20), new Vector2(220, 64), new Vector2(1, 0));
            CompactPlace(sendButton, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 14), new Vector2(270, 84), new Vector2(1, 0));
            Compact(sendButton.GetComponentInChildren<TextMeshProUGUI>()).fontSize = 32;
            // 문양 아래에는 뜻을 적지 않는다. 도감을 열어 모양을 찾아보며 읽는다
            var lexButton = MakeButton("LexiconButton", pt, "도감 (Tab)", 24, 52);
            Place((RectTransform)lexButton.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -56), new Vector2(220, 52), new Vector2(1, 1));
            CompactPlace(lexButton, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -30), new Vector2(260, 66), new Vector2(1, 1));
            Compact(lexButton.GetComponentInChildren<TextMeshProUGUI>()).fontSize = 30;
            var puzzle = puzzleBg.gameObject.AddComponent<PuzzlePresenter>();
            hudText.transform.SetAsLastSibling(); // 퍼즐 중에도 게이지가 보이게

            // 이름 입력창 (3장 지안)
            var nameBg = Panel("NameInputPanel", canvas, new Color(Navy.r, Navy.g, Navy.b, 0.96f));
            Place(nameBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(720, 200));
            var field = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources()).GetComponent<TMP_InputField>();
            field.name = "InputField";
            field.transform.SetParent(nameBg.transform, false);
            Place((RectTransform)field.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-110, 0), new Vector2(420, 72));
            field.GetComponent<Image>().color = PanelC;
            foreach (var t in field.GetComponentsInChildren<TMP_Text>(true))
            {
                t.font = _font;
                t.fontSize = 32;
                t.color = Paper;
                t.alignment = TextAlignmentOptions.MidlineLeft;
            }
            ((TMP_Text)field.placeholder).text = "";
            field.characterLimit = 12;
            field.caretColor = Teal;
            field.customCaretColor = true;
            var nameSubmit = MakeButton("SubmitButton", nameBg.transform, "부르기", 26, 72);
            Place((RectTransform)nameSubmit.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(220, 0), new Vector2(180, 72));
            var nameInput = nameBg.gameObject.AddComponent<NameInputView>();

            // 번쩍임, 제목 카드
            var flash = Panel("Flash", canvas, new Color(1, 1, 1, 0));
            Stretch(flash.rectTransform);
            flash.raycastTarget = false;
            var title = Text("TitleCard", canvas, 64, Paper, TextAlignmentOptions.Center);
            title.font = _serif;
            Stretch(title.rectTransform);
            title.alpha = 0;
            var screenFx = canvasGo.AddComponent<ScreenFx>();
            // 영어: 화면 글자를 표대로 바꾸는 감시자 (표 en.json은 Tools/Localization/build_table.py가 만든다)
            var localized = canvasGo.AddComponent<LastTranslator.Localization.LocalizedTexts>();
            Set(localized, "english", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/en.json"));

            // 메뉴 (Stage 밖: 화면 진동에 흔들리지 않게, 맨 위에 그린다)
            hudMenu.transform.SetAsLastSibling(); // 화면 전체를 덮는 진행 버튼보다 위에서 눌리게
            var menus = BuildMenus(canvasGo.transform, backgrounds, glyphLibrary);
            // 메뉴 화면 제목(일시정지, 설정, 엔딩 기록…)은 명조
            foreach (var h in menus.GetComponentsInChildren<TextMeshProUGUI>(true).Where(t => t.name == "Heading"))
                h.font = _serif;
            Set(menus, "hudMenuButton", hudMenu);

            // 이야기 진행
            var storyGo = new GameObject("Story");
            var runner = storyGo.AddComponent<StoryRunner>();
            var controller = storyGo.AddComponent<GameController>();

            // 소리
            var soundGo = new GameObject("Audio");
            var sound = soundGo.AddComponent<AudioDirector>();
            Set(sound, "library", soundLibrary);
            Set(controller, "sound", sound);
            Set(controller, "skipButton", skipButton);
            Set(controller, "skipLabel", skipLabel);
            Set(controller, "logButton", logButton);

            // 참조 연결
            Set(runner, "compiledInk", ink);
            Set(hud, "runner", runner);
            Set(memNote, "runner", runner);
            Set(hud, "gaugeText", hudText);
            Set(dialogue, "speakerPanel", speakerPanel.gameObject);
            Set(dialogue, "speakerText", speakerText);
            Set(dialogue, "bodyText", body);
            if (_serif != _font) Set(dialogue, "narrationFont", _serif);
            Set(dialogue, "continueIndicator", indicator.gameObject);
            Set(choices, "container", choiceRoot);
            Set(choices, "template", choiceTemplate);
            Set(choices, "timerText", timer);
            Set(puzzle, "titleText", pTitle);
            Set(puzzle, "utteranceText", pUtter);
            Set(puzzle, "promptText", pPrompt);
            Set(puzzle, "feedbackText", pFeedback);
            Set(puzzle, "optionContainer", options);
            Set(puzzle, "optionTemplate", optionTemplate);
            Set(puzzle, "sendButton", sendButton);
            Set(puzzle, "lexiconButton", lexButton);
            Set(puzzle, "glyphView", glyphView);
            Set(puzzle, "headingLeft", pHeadL);
            Set(puzzle, "headingRight", pHeadR);
            SetBool(puzzle, "promptBesideOptions", true);
            Set(nameInput, "inputField", field);
            Set(nameInput, "submitButton", nameSubmit);
            Set(screenFx, "background", background);
            Set(screenFx, "locationLabel", location);
            Set(screenFx, "flash", flash);
            Set(screenFx, "titleCard", title);
            Set(screenFx, "shakeTarget", stage);
            SetArray(screenFx, "backgrounds", backgrounds);
            SetArray(screenFx, "fxSprites", fxSprites.Where(s => s.name.StartsWith("fx_")).ToArray());
            Set(screenFx, "dialogue", dialogue);
            Set(ego, "runner", runner);
            Set(ego, "edgeGlow", egoGlow);
            Set(ego, "edgeMarks", egoMarks);
            Set(ego, "driftRoot", drift);
            Set(ego, "library", glyphLibrary);
            Set(controller, "runner", runner);
            Set(controller, "dialogue", dialogue);
            Set(controller, "choices", choices);
            Set(controller, "puzzle", puzzle);
            Set(controller, "nameInput", nameInput);
            Set(controller, "screenFx", screenFx);
            Set(controller, "advanceButton", advanceButton);
            Set(controller, "menus", menus);
            Set(menus, "game", controller);
            SetArray(controller, "puzzles", puzzles);

            // 참조가 빈 값으로 저장되면 소리·문양·퍼즐이 조용히 사라지므로 여기서 알린다
            int lostPuzzles = puzzles.Count(p => p == null);
            if (lostPuzzles > 0 || (glyphLibrary == null && LoadSprites(GlyphArt).Length > 0) || soundLibrary == null)
                Debug.LogError($"[Build Game Scene] 에셋 참조가 비었습니다 (퍼즐 {lostPuzzles}개, 문양 묶음 {(glyphLibrary == null ? "없음" : "있음")}, 소리 묶음 {(soundLibrary == null ? "없음" : "있음")}). 메뉴를 한 번 더 눌러 주세요.");
            else
                Debug.Log($"[Build Game Scene] 퍼즐 {puzzles.Length}개, 효과음 {soundLibrary.sfx.Length}개, 환경음 {soundLibrary.ambience.Length}개, 음악 {soundLibrary.music.Length}곡 연결");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log($"[Build Game Scene] {ScenePath} 생성 완료. 퍼즐 {puzzles.Length}개, 배경 {backgrounds.Length}장 연결. ▶ 버튼으로 1장부터 플레이할 수 있습니다. (F9: 자아 위험 화면 미리보기)");
        }

        // ── 준비물 ─────────────────────────────

        static bool EnsureTmpResources()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null) return true;
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            Debug.LogWarning("[Build Game Scene] TextMeshPro 기본 리소스를 가져오는 중입니다. 가져오기가 끝나면 메뉴를 한 번 더 실행하세요.");
            return false;
        }

        static TMP_FontAsset EnsureFontAsset(string fontFile, string assetPath, string assetName)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            var source = AssetDatabase.LoadAssetAtPath<Font>(fontFile);
            if (source == null)
            {
                Debug.LogError("[Build Game Scene] 한글 폰트를 찾지 못했습니다: " + fontFile);
                return null;
            }
            var fontAsset = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048,
                                                          AtlasPopulationMode.Dynamic, true);
            fontAsset.name = assetName;
            AssetDatabase.CreateAsset(fontAsset, assetPath);
            fontAsset.atlasTextures[0].name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            fontAsset.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        // ── 그래픽 ─────────────────────────────

        /// <summary>폴더의 PNG를 모두 스프라이트로 불러온다. 스프라이트가 아니면 설정을 고쳐 다시 가져온다.</summary>
        // ── 메뉴: 시작 화면, 일시정지, 저장/불러오기, 설정 ─────────────────────────────

        static MenuController BuildMenus(Transform root, Sprite[] backgrounds, GlyphLibrary library)
        {
            var menuRoot = new GameObject("Menus", typeof(RectTransform)).GetComponent<RectTransform>();
            menuRoot.SetParent(root, false);
            Stretch(menuRoot);
            var menus = menuRoot.gameObject.AddComponent<MenuController>();

            // 시작 화면 (피그마 컨셉 "수심 기록" 1번): 오른쪽 동심원 파동과 문양은 배경 그림, 왼쪽에 기록 표지·제목·글자 메뉴
            // 판 자체는 바탕색만, 그림은 16:9 비율을 지키는 "Art" 자식에 (화면 비율이 달라도 늘어나지 않게)
            var title = Panel("TitlePanel", menuRoot, Navy);
            Stretch(title.rectTransform);
            var titleArt = Panel("Art", title.transform, Color.white);
            Stretch(titleArt.rectTransform);
            titleArt.raycastTarget = false;
            titleArt.sprite = backgrounds.FirstOrDefault(b => b.name == "bg_title")
                              ?? backgrounds.FirstOrDefault(b => b.name == "bg_resonance_room");
            if (titleArt.sprite == null) titleArt.color = Navy;
            Envelope(titleArt);
            var shade = Panel("Shade", title.transform, new Color(Navy.r, Navy.g, Navy.b, 0f));
            Stretch(shade.rectTransform);
            shade.raycastTarget = false;
            var rec = Text("RecTag", title.transform, 20, Teal, TextAlignmentOptions.TopLeft);
            rec.text = "REC 001  ·  부표 기지  ·  수심 기록";
            rec.characterSpacing = 8;
            Place(rec.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -240), new Vector2(900, 34), new Vector2(0, 1));
            var gameTitle = Text("GameTitle", title.transform, 100, Paper, TextAlignmentOptions.TopLeft);
            gameTitle.font = _serif;
            gameTitle.text = "마지막 번역가";
            gameTitle.textWrappingMode = TextWrappingModes.NoWrap;
            Place(gameTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(154, -286), new Vector2(1000, 130), new Vector2(0, 1));
            var tagline = Text("Tagline", title.transform, 32, Gray, TextAlignmentOptions.TopLeft);
            tagline.font = _serif;
            tagline.text = "서로 완전히 이해하려면 나를 잃어야 하는가?";
            Place(tagline.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -444), new Vector2(900, 100), new Vector2(0, 1)); // 영어는 두 줄로 접힌다 (메뉴 일곱 줄과 겹치지 않게 50 올림)
            // 글자 메뉴: 위끝이 위에서 630
            var titleCol = VColumn("Buttons", title.transform, new Vector2(160, 150), 420, 6);
            // 일곱 줄이 부제(영어는 두 줄) 아래에 들어가도록 한 줄 48 (여섯 줄일 때는 56)
            var tContinue = MakeTextItem("Continue", titleCol, "이어하기", 32, 48);
            var tNew = MakeTextItem("NewGame", titleCol, "새로 시작", 32, 48);
            var tLoad = MakeTextItem("Load", titleCol, "불러오기", 32, 48);
            var tChapters = MakeTextItem("Chapters", titleCol, "장 선택", 32, 48); // 엔딩을 하나 보면 열린다
            tChapters.GetComponentInChildren<TextMeshProUGUI>().richText = true;
            var tEndless = MakeTextItem("Endless", titleCol, "무한 해독", 32, 48); // 엔딩을 하나 보면 열린다
            tEndless.GetComponentInChildren<TextMeshProUGUI>().richText = true;
            var tSettings = MakeTextItem("Settings", titleCol, "설정", 32, 48);
            var tQuit = MakeTextItem("Quit", titleCol, "끝내기", 32, 48);
            // 기록 묶음: 아래쪽에 가로 한 줄
            var extraRow = new GameObject("Records", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            extraRow.SetParent(title.transform, false);
            Place(extraRow, Vector2.zero, Vector2.zero, new Vector2(160, 84), new Vector2(1500, 44), Vector2.zero);
            var recRow = extraRow.GetComponent<HorizontalLayoutGroup>();
            recRow.spacing = 28;
            recRow.childAlignment = TextAnchor.MiddleLeft;
            recRow.childControlWidth = recRow.childControlHeight = true;
            recRow.childForceExpandWidth = recRow.childForceExpandHeight = false;
            var tEndings = MakeTextItem("Endings", extraRow, "엔딩 기록", 24, 44, 160);
            var tLexicon = MakeTextItem("Lexicon", extraRow, "공명어 도감", 24, 44, 180);
            var tPeople = MakeTextItem("People", extraRow, "인물 기록", 24, 44, 160);
            var tArchive = MakeTextItem("Archive", extraRow, "설정 자료집", 24, 44, 260);
            tArchive.GetComponentInChildren<TextMeshProUGUI>().richText = true;
            var tCredits = MakeTextItem("Credits", extraRow, "만든 이", 24, 44, 120);
            foreach (var item in new[] { tEndings, tLexicon, tPeople, tArchive, tCredits })
            {
                var fit = item.gameObject.AddComponent<FitLabelWidth>(); // 영어로 바뀌면 글 길이에 맞춰 넓어진다
                Set(fit, "label", item.GetComponentInChildren<TextMeshProUGUI>());
            }
            var ver = Text("Version", title.transform, 18, Gray, TextAlignmentOptions.BottomLeft);
            ver.text = "v" + BuildSetup.FullVersion.Replace(" (", " ").Replace(")", "").ToLowerInvariant();
            ver.gameObject.AddComponent<VersionLabel>(); // 실행 중에는 빌드된 버전으로 다시 적는다
            ver.characterSpacing = 6;
            Place(ver.rectTransform, Vector2.zero, Vector2.zero, new Vector2(160, 40), new Vector2(600, 30), Vector2.zero);
            var note = Text("Note", title.transform, 22, Teal, TextAlignmentOptions.BottomRight);
            Place(note.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-72, 40), new Vector2(700, 36), new Vector2(1, 0));

            // 일시정지
            var pause = Dim("PausePanel", menuRoot);
            var pHead = Text("Heading", pause.transform, 44, Paper, TextAlignmentOptions.Center);
            pHead.text = "일시정지";
            Place(pHead.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(600, 70));
            var pauseCol = new GameObject("Buttons", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            pauseCol.SetParent(pause.transform, false);
            Place(pauseCol, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(460, 608));
            Layout(pauseCol.GetComponent<VerticalLayoutGroup>(), 12, TextAnchor.MiddleCenter);
            var pResume = MakeButton("Resume", pauseCol, "계속하기", 28, 64);
            var pSave = MakeButton("Save", pauseCol, "저장하기", 28, 64);
            var pLoad = MakeButton("Load", pauseCol, "불러오기", 28, 64);
            var pBacklog = MakeButton("Backlog", pauseCol, "대사 기록", 28, 64);
            var pLexicon = MakeButton("Lexicon", pauseCol, "공명어 도감", 28, 64);
            var pPeople = MakeButton("People", pauseCol, "인물 기록", 28, 64);
            var pSettings = MakeButton("Settings", pauseCol, "설정", 28, 64);
            var pTitle = MakeButton("ToTitle", pauseCol, "시작 화면으로", 28, 64);

            // 저장/불러오기
            var slotPanel = Dim("SlotPanel", menuRoot);
            var sHead = Text("Heading", slotPanel.transform, 44, Paper, TextAlignmentOptions.TopLeft);
            Place(sHead.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-560, -70), new Vector2(1120, 70), new Vector2(0, 1));
            var slotFrame = ScrollList("Slots", slotPanel.transform, out var slotList);
            Place(slotFrame, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(1120, 780), new Vector2(0.5f, 1));
            Layout(slotList.gameObject.AddComponent<VerticalLayoutGroup>(), 10, TextAnchor.UpperCenter);
            PadForScroll(slotList);
            var slotTemplate = MakeButton("SlotTemplate", slotList, "슬롯", 26, 100);
            var slotLabel = slotTemplate.GetComponentInChildren<TextMeshProUGUI>();
            slotLabel.alignment = TextAlignmentOptions.MidlineLeft;
            slotLabel.richText = true;
            Stretch(slotLabel.rectTransform, new Vector2(30, 6), new Vector2(-30, -6));
            var sBack = MakeButton("Back", slotPanel.transform, "돌아가기 (Esc)", 26, 64);
            Place((RectTransform)sBack.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(560, 60), new Vector2(300, 64), new Vector2(1, 0));
            var slotView = slotPanel.gameObject.AddComponent<SlotListView>();
            Set(slotView, "heading", sHead);
            Set(slotView, "container", slotList);
            Set(slotView, "template", slotTemplate);
            Set(slotView, "backButton", sBack);

            // 설정
            var setPanel = Dim("SettingsPanel", menuRoot);
            var gHead = Text("Heading", setPanel.transform, 44, Paper, TextAlignmentOptions.TopLeft);
            gHead.text = "설정";
            Place(gHead.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-480, -70), new Vector2(960, 70), new Vector2(0, 1));
            var rowsFrame = ScrollList("Rows", setPanel.transform, out var rows);
            Place(rowsFrame, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(960, 590), new Vector2(0.5f, 1));
            Layout(rows.gameObject.AddComponent<VerticalLayoutGroup>(), 8, TextAnchor.UpperCenter);
            PadForScroll(rows);
            var row = SettingRow(rows);
            var help = Text("Help", setPanel.transform, 24, Gray, TextAlignmentOptions.TopLeft);
            Place(help.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-480, -775), new Vector2(960, 80), new Vector2(0, 1));
            var gReset = MakeButton("Reset", setPanel.transform, "기본값으로", 26, 64);
            Place((RectTransform)gReset.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-480, 60), new Vector2(260, 64), new Vector2(0, 0));
            var gBack = MakeButton("Back", setPanel.transform, "돌아가기 (Esc)", 26, 64);
            Place((RectTransform)gBack.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(480, 60), new Vector2(300, 64), new Vector2(1, 0));
            var settingsView = setPanel.gameObject.AddComponent<SettingsView>();
            Set(settingsView, "container", rows);
            Set(settingsView, "rowTemplate", row);
            Set(settingsView, "helpText", help);
            Set(settingsView, "resetButton", gReset);
            Set(settingsView, "backButton", gBack);
            // 시작 화면에서 연 설정에서만 보인다
            var gErase = MakeButton("Erase", setPanel.transform, "모든 기록 지우기", 26, 64);
            gErase.GetComponentInChildren<TextMeshProUGUI>().color = Hex("#E0564B");
            Place((RectTransform)gErase.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-200, 60), new Vector2(320, 64), new Vector2(0, 0));
            Set(settingsView, "eraseButton", gErase);

            // 엔딩 기록
            var endPanel = Dim("EndingsPanel", menuRoot);
            var eHead = Text("Heading", endPanel.transform, 44, Paper, TextAlignmentOptions.TopLeft);
            eHead.richText = true;
            Place(eHead.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-560, -70), new Vector2(1120, 70), new Vector2(0, 1));
            var cardsFrame = ScrollList("Cards", endPanel.transform, out var cards);
            Place(cardsFrame, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(1120, 760), new Vector2(0.5f, 1));
            Layout(cards.gameObject.AddComponent<VerticalLayoutGroup>(), 14, TextAnchor.UpperCenter);
            var card = Panel("CardTemplate", cards, new Color(PanelC.r, PanelC.g, PanelC.b, 0.85f));
            Rough(card);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 136;
            card.raycastTarget = false;
            var cardLabel = Text("Label", card.transform, 28, Paper, TextAlignmentOptions.MidlineLeft);
            cardLabel.richText = true;
            Stretch(cardLabel.rectTransform, new Vector2(36, 10), new Vector2(-36, -10));
            var eBack = MakeButton("Back", endPanel.transform, "돌아가기 (Esc)", 26, 64);
            Place((RectTransform)eBack.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(560, 60), new Vector2(300, 64), new Vector2(1, 0));
            var endingsView = endPanel.gameObject.AddComponent<EndingsView>();
            Set(endingsView, "heading", eHead);
            Set(endingsView, "container", cards);
            Set(endingsView, "cardTemplate", card.rectTransform);
            Set(endingsView, "backButton", eBack);
            var eBranches = MakeButton("Branches", endPanel.transform, "갈림길 보기", 26, 64);
            Place((RectTransform)eBranches.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-560, 60), new Vector2(300, 64), new Vector2(0, 0));
            var eBranchesFit = eBranches.gameObject.AddComponent<FitLabelWidth>();
            Set(eBranchesFit, "label", eBranches.GetComponentInChildren<TextMeshProUGUI>());

            // 장 선택 · 갈림길 흐름도 (Figma 10): 왼쪽 장 카드 / 오른쪽 그 장의 갈림길 / 아래 시작 버튼
            var chPanel = Dim("ChaptersPanel", menuRoot);
            var chHead = Text("Heading", chPanel.transform, 44, Paper, TextAlignmentOptions.TopLeft);
            chHead.richText = true;
            Place(chHead.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-790, -62), new Vector2(1580, 70), new Vector2(0, 1));
            var chSub = Text("Sub", chPanel.transform, 22, Gray, TextAlignmentOptions.TopLeft);
            chSub.text = "끝낸 장을 그 장 첫머리부터 다시 시작한다. 오른쪽은 그 장에서 지나온 갈림길과, 그 길 뒤에 본 엔딩.";
            Place(chSub.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-790, -138), new Vector2(1580, 34), new Vector2(0, 1));
            var chList = new GameObject("Chapters", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            chList.SetParent(chPanel.transform, false);
            Place(chList, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-790, -210), new Vector2(420, 656), new Vector2(0, 1));
            Layout(chList.GetComponent<VerticalLayoutGroup>(), 14, TextAnchor.UpperLeft);
            var chCard = MakeButton("ChapterTemplate", chList, "1장", 30, 120);
            var chCardLabel = chCard.GetComponentInChildren<TextMeshProUGUI>();
            chCardLabel.alignment = TextAlignmentOptions.MidlineLeft;
            chCardLabel.richText = true;
            chCardLabel.lineSpacing = -4;
            Stretch(chCardLabel.rectTransform, new Vector2(30, 6), new Vector2(-16, -6));
            var chDetail = Panel("Detail", chPanel.transform, new Color(PanelC.r, PanelC.g, PanelC.b, 0.85f));
            Rough(chDetail);
            Place(chDetail.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-320, -210), new Vector2(1110, 656), new Vector2(0, 1));
            var chTitle = Text("Title", chDetail.transform, 34, Paper, TextAlignmentOptions.TopLeft);
            Place(chTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -24), new Vector2(620, 48), new Vector2(0, 1));
            var chLegend = Text("Legend", chDetail.transform, 18, Gray, TextAlignmentOptions.TopRight);
            chLegend.richText = true;
            chLegend.text = "<color=#3FD1C4>●</color> 고른 길    <color=#6B757F>○</color> 아직 안 고른 길    <color=#E8C15A>[A]</color> 그 길 뒤에 본 엔딩";
            Place(chLegend.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -34), new Vector2(560, 30), new Vector2(1, 1));
            var chStart = Text("Start", chDetail.transform, 20, Gray, TextAlignmentOptions.TopLeft);
            chStart.richText = true;
            Place(chStart.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(36, -80), new Vector2(-72, 30), new Vector2(0, 1));
            var chLine = Panel("Line", chDetail.transform, new Color(Teal.r, Teal.g, Teal.b, 0.3f));
            chLine.raycastTarget = false;
            Place(chLine.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(45, 24), new Vector2(2, -150), new Vector2(0, 0));
            var chFlowFrame = ScrollList("Flow", chDetail.transform, out var chFlow);
            Place(chFlowFrame, new Vector2(0, 0), new Vector2(1, 1), new Vector2(36, 20), new Vector2(-66, -146), new Vector2(0, 0));
            var chFlowLayout = chFlow.gameObject.AddComponent<VerticalLayoutGroup>();
            Layout(chFlowLayout, 22, TextAnchor.UpperLeft);
            chFlowLayout.padding = new RectOffset(0, 8, 4, 8);
            var chNode = Text("NodeTemplate", chFlow, 22, Paper, TextAlignmentOptions.TopLeft);
            chNode.richText = true;
            chNode.lineSpacing = 14;
            var chGo = MakeButton("StartButton", chPanel.transform, "2장부터 다시 시작", 28, 72);
            chGo.GetComponentInChildren<TextMeshProUGUI>().color = Gold;
            Place((RectTransform)chGo.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(790, 102), new Vector2(420, 72), new Vector2(1, 0));
            var chNote = Text("Note", chPanel.transform, 18, Gray, TextAlignmentOptions.MidlineRight);
            chNote.text = "새 회차가 자동 저장 칸을 덮어쓴다. 직접 저장한 칸은 그대로 남는다.";
            Place(chNote.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(340, 102), new Vector2(700, 72), new Vector2(1, 0));
            var chBack = MakeButton("Back", chPanel.transform, "돌아가기 (Esc)", 26, 72);
            Place((RectTransform)chBack.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-790, 102), new Vector2(300, 72), new Vector2(0, 0));
            var chapterView = chPanel.gameObject.AddComponent<ChapterSelectView>();
            Set(chapterView, "heading", chHead);
            Set(chapterView, "chapterContainer", chList);
            Set(chapterView, "chapterTemplate", chCard);
            Set(chapterView, "detailTitle", chTitle);
            Set(chapterView, "detailStart", chStart);
            Set(chapterView, "flowContainer", chFlow);
            Set(chapterView, "nodeTemplate", chNode);
            Set(chapterView, "flowScroll", chFlowFrame.GetComponent<ScrollRect>());
            Set(chapterView, "startButton", chGo);
            Set(chapterView, "backButton", chBack);

            // 인물 기록: 두 줄 격자, 만난 순서대로
            var pplPanel = Dim("PeoplePanel", menuRoot);
            var ppHead = Text("Heading", pplPanel.transform, 44, Paper, TextAlignmentOptions.TopLeft);
            ppHead.richText = true;
            Place(ppHead.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-560, -70), new Vector2(1120, 70), new Vector2(0, 1));
            var ppFrame = ScrollList("Cards", pplPanel.transform, out var ppGrid);
            Place(ppFrame, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(1120, 760), new Vector2(0.5f, 1));
            var grid = ppGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(553, 132);
            grid.spacing = new Vector2(14, 14);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            var ppCard = Panel("CardTemplate", ppGrid, new Color(PanelC.r, PanelC.g, PanelC.b, 0.85f));
            Rough(ppCard);
            ppCard.raycastTarget = false;
            var ppLabel = Text("Label", ppCard.transform, 26, Paper, TextAlignmentOptions.MidlineLeft);
            ppLabel.richText = true;
            Stretch(ppLabel.rectTransform, new Vector2(28, 8), new Vector2(-28, -8));
            var ppBack = MakeButton("Back", pplPanel.transform, "돌아가기 (Esc)", 26, 64);
            Place((RectTransform)ppBack.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(560, 60), new Vector2(300, 64), new Vector2(1, 0));
            var peopleView = pplPanel.gameObject.AddComponent<PeopleView>();
            Set(peopleView, "heading", ppHead);
            Set(peopleView, "container", ppGrid);
            Set(peopleView, "cardTemplate", ppCard.rectTransform);
            Set(peopleView, "backButton", ppBack);

            // 설정 자료집: 왼쪽 항목 목록 / 오른쪽 글 (길면 스크롤)
            var arcPanel = Dim("ArchivePanel", menuRoot);
            var aHead = Text("Heading", arcPanel.transform, 44, Paper, TextAlignmentOptions.TopLeft);
            aHead.richText = true;
            Place(aHead.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-800, -60), new Vector2(1600, 70), new Vector2(0, 1));
            var aTabsFrame = ScrollList("Tabs", arcPanel.transform, out var aTabs);
            Place(aTabsFrame, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-800, -160), new Vector2(340, 740), new Vector2(0, 1));
            Layout(aTabs.gameObject.AddComponent<VerticalLayoutGroup>(), 8, TextAnchor.UpperLeft);
            PadForScroll(aTabs);
            var aTab = MakeButton("TabTemplate", aTabs, "항목", 24, 54);
            aTab.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.MidlineLeft;
            var aPage = Panel("Page", arcPanel.transform, new Color(PanelC.r, PanelC.g, PanelC.b, 0.85f));
            Rough(aPage);
            Place(aPage.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-430, -160), new Vector2(1230, 740), new Vector2(0, 1));
            var aViewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image)).GetComponent<RectTransform>();
            aViewport.SetParent(aPage.transform, false);
            Stretch(aViewport, new Vector2(40, 30), new Vector2(-40, -30));
            aViewport.GetComponent<Image>().color = new Color(0, 0, 0, 0); // 휠·드래그를 받는 판
            var aBody = Text("Body", aViewport, 27, Paper, TextAlignmentOptions.TopLeft);
            aBody.richText = true;
            aBody.lineSpacing = 12;
            Scalable(aBody);
            aBody.rectTransform.anchorMin = new Vector2(0, 1);
            aBody.rectTransform.anchorMax = new Vector2(1, 1);
            aBody.rectTransform.pivot = new Vector2(0.5f, 1);
            aBody.rectTransform.anchoredPosition = Vector2.zero;
            aBody.rectTransform.sizeDelta = Vector2.zero;
            aBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var aScroll = aPage.gameObject.AddComponent<ScrollRect>();
            aScroll.viewport = aViewport;
            aScroll.content = aBody.rectTransform;
            aScroll.horizontal = false;
            aScroll.movementType = ScrollRect.MovementType.Clamped;
            aScroll.scrollSensitivity = 40;
            var aBack = MakeButton("Back", arcPanel.transform, "돌아가기 (Esc)", 26, 64);
            Place((RectTransform)aBack.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(800, 60), new Vector2(300, 64), new Vector2(1, 0));
            var archiveView = arcPanel.gameObject.AddComponent<ArchiveView>();
            Set(archiveView, "heading", aHead);
            Set(archiveView, "tabContainer", aTabs);
            Set(archiveView, "tabTemplate", aTab);
            Set(archiveView, "scroll", aScroll);
            Set(archiveView, "body", aBody);
            Set(archiveView, "backButton", aBack);

            // 대사 기록: 가운데 한 장, 맨 아래가 가장 최근 (휠·드래그로 거슬러 올라간다)
            var blPanel = Dim("BacklogPanel", menuRoot);
            var blHead = Text("Heading", blPanel.transform, 44, Paper, TextAlignmentOptions.TopLeft);
            blHead.richText = true;
            blHead.text = "대사 기록  <size=55%><color=#8A949E>휠을 위로 굴려 거슬러 올라간다 · 맨 아래에서 더 내리면 돌아간다</color></size>";
            Place(blHead.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-640, -60), new Vector2(1280, 70), new Vector2(0, 1));
            var blPage = Panel("Page", blPanel.transform, new Color(PanelC.r, PanelC.g, PanelC.b, 0.85f));
            Rough(blPage);
            Place(blPage.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1280, 760), new Vector2(0.5f, 1));
            var blViewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image)).GetComponent<RectTransform>();
            blViewport.SetParent(blPage.transform, false);
            Stretch(blViewport, new Vector2(48, 30), new Vector2(-48, -30));
            blViewport.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var blBody = Text("Body", blViewport, 27, Paper, TextAlignmentOptions.TopLeft);
            blBody.richText = true;
            blBody.lineSpacing = 8;
            Scalable(blBody);
            blBody.rectTransform.anchorMin = new Vector2(0, 1);
            blBody.rectTransform.anchorMax = new Vector2(1, 1);
            blBody.rectTransform.pivot = new Vector2(0.5f, 1);
            blBody.rectTransform.anchoredPosition = Vector2.zero;
            blBody.rectTransform.sizeDelta = Vector2.zero;
            blBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var blScroll = blPage.gameObject.AddComponent<ScrollRect>();
            blScroll.viewport = blViewport;
            blScroll.content = blBody.rectTransform;
            blScroll.horizontal = false;
            blScroll.movementType = ScrollRect.MovementType.Clamped;
            blScroll.scrollSensitivity = 40;
            var blBack = MakeButton("Back", blPanel.transform, "돌아가기 (Esc)", 26, 64);
            Place((RectTransform)blBack.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(640, 60), new Vector2(300, 64), new Vector2(1, 0));
            var backlogView = blPanel.gameObject.AddComponent<BacklogView>();
            Set(backlogView, "scroll", blScroll);
            Set(backlogView, "body", blBody);
            Set(backlogView, "backButton", blBack);

            // 공명어 도감: 왼쪽 탭과 칸 / 오른쪽 문양과 뜻
            var lexPanel = Dim("LexiconPanel", menuRoot);
            lexPanel.color = Navy; // 퍼즐 위에 열리므로 뒤가 비치지 않게
            var lHead = Text("Heading", lexPanel.transform, 44, Paper, TextAlignmentOptions.TopLeft);
            lHead.richText = true;
            Place(lHead.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-800, -60), new Vector2(1000, 70), new Vector2(0, 1));
            var lGuide = Text("Guide", lexPanel.transform, 22, Gray, TextAlignmentOptions.TopLeft);
            Place(lGuide.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-800, -132), new Vector2(1600, 36), new Vector2(0, 1));
            var tabs = new GameObject("Tabs", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            tabs.SetParent(lexPanel.transform, false);
            Place(tabs, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-800, -186), new Vector2(794, 60), new Vector2(0, 1)); // 아래 칸 6개 폭(124×6 + 10×5)에 맞춘다
            var hl = tabs.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = 10;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = true;
            var tabTemplate = MakeButton("TabTemplate", tabs, "탭", 26, 60);
            tabTemplate.GetComponentInChildren<TextMeshProUGUI>().richText = true;
            var gridFrame = ScrollList("Entries", lexPanel.transform, out var gridRt);
            Place(gridFrame, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-800, -266), new Vector2(810, 640), new Vector2(0, 1));
            var gl = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(124, 124);
            gl.spacing = new Vector2(10, 10);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 6;
            // 칸: 위에 모양, 아래에 이름 (모양으로 찾는 사전)
            var entryTemplate = MakeButton("EntryTemplate", gridRt, "[빛]", 20, 124);
            var entryLabel = entryTemplate.GetComponentInChildren<TextMeshProUGUI>();
            Place(entryLabel.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 4), new Vector2(-8, 28), new Vector2(0.5f, 0));
            var entryIcon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            entryIcon.transform.SetParent(entryTemplate.transform, false);
            Place(entryIcon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(84, 84), new Vector2(0.5f, 1));
            entryIcon.preserveAspect = true;
            entryIcon.raycastTarget = false;
            var detail = Panel("Detail", lexPanel.transform, new Color(PanelC.r, PanelC.g, PanelC.b, 0.85f));
            Rough(detail);
            Place(detail.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(60, -186), new Vector2(740, 714), new Vector2(0, 1));
            var lexGlyph = BuildGlyphView(detail.transform, library);
            Place((RectTransform)lexGlyph.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(270, 270), new Vector2(0.5f, 1));
            var glyphGroup = lexGlyph.gameObject.AddComponent<CanvasGroup>();
            glyphGroup.blocksRaycasts = false;
            // 오른쪽 위: 해석 노트 (고를 때마다 큰 문양에 겹쳐짐)
            var noteTitle = Text("NoteTitle", detail.transform, 22, Gold, TextAlignmentOptions.TopLeft);
            noteTitle.text = "해석 노트";
            Place(noteTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -18), new Vector2(200, 32), new Vector2(0, 1));
            var noteClear = MakeButton("Clear", detail.transform, "비우기", 20, 44);
            Place((RectTransform)noteClear.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -16), new Vector2(130, 44), new Vector2(1, 1));
            var noteLayers = Text("Layers", detail.transform, 20, Paper, TextAlignmentOptions.Top);
            noteLayers.richText = true;
            Place(noteLayers.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -318), new Vector2(-40, 30), new Vector2(0.5f, 1));
            var noteReading = Text("Reading", detail.transform, 28, Paper, TextAlignmentOptions.Top);
            noteReading.richText = true;
            Place(noteReading.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -354), new Vector2(-60, 76), new Vector2(0.5f, 1));
            var noteMatch = Text("Match", detail.transform, 22, Teal, TextAlignmentOptions.Top);
            Place(noteMatch.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -432), new Vector2(-60, 30), new Vector2(0.5f, 1));
            var divider = Panel("Divider", detail.transform, new Color(Gray.r, Gray.g, Gray.b, 0.35f));
            Place(divider.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -472), new Vector2(-80, 2), new Vector2(0.5f, 1));
            // 아래: 방금 고른 칸
            var lName = Text("Name", detail.transform, 34, Paper, TextAlignmentOptions.TopLeft);
            lName.fontStyle = FontStyles.Bold;
            Place(lName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -488), new Vector2(300, 46), new Vector2(0, 1));
            var lFamily = Text("Family", detail.transform, 22, Teal, TextAlignmentOptions.TopRight);
            Place(lFamily.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -496), new Vector2(360, 34), new Vector2(1, 1));
            var lMeaning = Text("Meaning", detail.transform, 24, Paper, TextAlignmentOptions.TopLeft);
            Place(lMeaning.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -542), new Vector2(-80, 86), new Vector2(0.5f, 1));
            var lRecord = Text("Record", detail.transform, 20, Gray, TextAlignmentOptions.TopLeft);
            lRecord.richText = true;
            Place(lRecord.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -634), new Vector2(-80, 64), new Vector2(0.5f, 1));
            // 퍼즐에서 열었을 때: 노트 문양 오른쪽에 지금 울림을 같은 크기로 (나란히 비교)
            var current = new GameObject("Current", typeof(RectTransform)).GetComponent<RectTransform>();
            current.SetParent(detail.transform, false);
            Place(current, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(175, -36), new Vector2(270, 270), new Vector2(0.5f, 1));
            var curGlyph = BuildGlyphView(current, library);
            Stretch((RectTransform)curGlyph.transform);
            var curLabel = Text("Label", current, 20, Gold, TextAlignmentOptions.Bottom);
            curLabel.text = "지금 울림";
            Place(curLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -6), new Vector2(200, 28), new Vector2(0.5f, 0));
            var noteLabel = Text("NoteLabel", lexGlyph.transform, 20, Gold, TextAlignmentOptions.Bottom);
            noteLabel.text = "내가 맞춘 모양";
            Place(noteLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -6), new Vector2(200, 28), new Vector2(0.5f, 0));
            current.gameObject.SetActive(false);
            var lBack = MakeButton("Back", lexPanel.transform, "돌아가기 (Esc)", 26, 64);
            Place((RectTransform)lBack.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(800, 60), new Vector2(300, 64), new Vector2(1, 0));
            var lexiconView = lexPanel.gameObject.AddComponent<LexiconView>();
            Set(lexiconView, "heading", lHead);
            Set(lexiconView, "guide", lGuide);
            Set(lexiconView, "currentGlyph", library != null ? curGlyph : null);
            Set(lexiconView, "currentRoot", current.gameObject);
            Set(lexiconView, "noteLayers", noteLayers);
            Set(lexiconView, "noteReading", noteReading);
            Set(lexiconView, "noteMatch", noteMatch);
            Set(lexiconView, "noteClear", noteClear);
            Set(lexiconView, "library", library);
            Set(lexiconView, "tabContainer", tabs);
            Set(lexiconView, "tabTemplate", tabTemplate);
            Set(lexiconView, "grid", gridRt);
            Set(lexiconView, "entryTemplate", entryTemplate);
            Set(lexiconView, "glyph", library != null ? lexGlyph : null);
            Set(lexiconView, "glyphGroup", glyphGroup);
            Set(lexiconView, "entryName", lName);
            Set(lexiconView, "entryFamily", lFamily);
            Set(lexiconView, "entryMeaning", lMeaning);
            Set(lexiconView, "entryRecord", lRecord);
            Set(lexiconView, "backButton", lBack);

            // 알림 한 줄
            var toast = Text("Toast", menuRoot, 28, Gold, TextAlignmentOptions.Center);
            Place(toast.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(1000, 50), new Vector2(0.5f, 1));

            Set(menus, "titlePanel", title.gameObject);
            Set(menus, "titleContinue", tContinue);
            Set(menus, "titleNew", tNew);
            Set(menus, "titleLoad", tLoad);
            Set(menus, "titleSettings", tSettings);
            Set(menus, "titleQuit", tQuit);
            Set(menus, "titleNote", note);
            Set(menus, "titleEndings", tEndings);
            Set(menus, "titleLexicon", tLexicon);
            Set(menus, "endings", endingsView);
            Set(menus, "titlePeople", tPeople);
            Set(menus, "pausePeople", pPeople);
            Set(menus, "pauseBacklog", pBacklog);
            Set(menus, "backlog", backlogView);
            Set(menus, "people", peopleView);
            Set(menus, "titleArchive", tArchive);
            Set(menus, "titleCredits", tCredits);
            Set(menus, "titleEndless", tEndless);
            Set(menus, "titleChapters", tChapters);
            Set(menus, "endingsBranches", eBranches);
            Set(menus, "chapters", chapterView);
            Set(menus, "archive", archiveView);
            Set(menus, "lexicon", lexiconView);
            Set(menus, "pausePanel", pause.gameObject);
            Set(menus, "pauseResume", pResume);
            Set(menus, "pauseSave", pSave);
            Set(menus, "pauseLoad", pLoad);
            Set(menus, "pauseSettings", pSettings);
            Set(menus, "pauseTitle", pTitle);
            Set(menus, "pauseLexicon", pLexicon);
            Set(menus, "slots", slotView);
            Set(menus, "settings", settingsView);
            Set(menus, "toast", toast);

            pause.gameObject.SetActive(false);
            slotPanel.gameObject.SetActive(false);
            setPanel.gameObject.SetActive(false);
            endPanel.gameObject.SetActive(false);
            pplPanel.gameObject.SetActive(false);
            arcPanel.gameObject.SetActive(false);
            lexPanel.gameObject.SetActive(false);
            return menus;
        }

        /// <summary>화면 전체를 덮는 어두운 판 (뒤의 클릭을 막는다).</summary>
        static Image Dim(string name, Transform parent)
        {
            var img = Panel(name, parent, new Color(Navy.r, Navy.g, Navy.b, 0.94f));
            Stretch(img.rectTransform);
            return img;
        }

        /// <summary>
        /// 목록을 세로 스크롤 안에 넣는다. 돌려주는 틀로 자리를 잡고, 항목은 content에 넣는다.
        /// 큰 화면에서는 틀이 넉넉해 그대로 보이고, 작은 화면(폰)에서는 밀어서 본다.
        /// </summary>
        static RectTransform ScrollList(string name, Transform parent, out RectTransform content)
        {
            var frame = new GameObject(name + "Scroll", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect)).GetComponent<RectTransform>();
            frame.SetParent(parent, false);
            frame.GetComponent<Image>().color = new Color(0, 0, 0, 0); // 빈 곳을 밀어도 스크롤되게
            content = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(frame, false);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = frame.GetComponent<ScrollRect>();
            scroll.viewport = frame;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
            return frame;
        }

        /// <summary>스크롤 틀(RectMask2D)에 버튼 테두리의 오른쪽·아래가 잘리지 않게 조금 띄운다.</summary>
        static void PadForScroll(Component content)
        {
            var g = content.GetComponent<LayoutGroup>();
            if (g != null) g.padding = new RectOffset(0, 4, 0, 4);
        }

        // ── 작은 화면(폰) 배치: UiScale이 UI를 키울 때 CompactLayout이 이 값으로 바꾼다 ─────────

        static CompactLayout Compact(Component c)
        {
            var cl = c.GetComponent<CompactLayout>();
            return cl != null ? cl : c.gameObject.AddComponent<CompactLayout>();
        }

        static CompactLayout CompactPlace(Component c, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var cl = Compact(c);
            cl.moveRect = true;
            cl.anchorMin = anchorMin;
            cl.anchorMax = anchorMax;
            cl.pivot = pivot ?? (anchorMin == anchorMax ? anchorMin : new Vector2(0.5f, 0.5f));
            cl.anchoredPosition = pos;
            cl.sizeDelta = size;
            return cl;
        }

        /// <summary>앵커 사이를 늘이는 자리 (offsetMin/offsetMax로 준다).</summary>
        static CompactLayout CompactStretch(Component c, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Vector2 pivot)
        {
            var size = offsetMax - offsetMin;
            return CompactPlace(c, anchorMin, anchorMax, offsetMin + Vector2.Scale(size, pivot), size, pivot);
        }

        /// <summary>왼쪽 아래에 붙는 세로 버튼 줄.</summary>
        static RectTransform VColumn(string name, Transform parent, Vector2 bottomLeft, float width, float spacing)
        {
            var col = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            col.SetParent(parent, false);
            Place(col, Vector2.zero, Vector2.zero, bottomLeft, new Vector2(width, 370), Vector2.zero);
            Layout(col.GetComponent<VerticalLayoutGroup>(), spacing, TextAnchor.LowerLeft);
            return col;
        }

        /// <summary>설정 한 줄: 제목 · ◀ · 값 · ▶ (SettingsView가 복제해 쓴다).</summary>
        static RectTransform SettingRow(Transform parent)
        {
            var row = Panel("RowTemplate", parent, new Color(PanelC.r, PanelC.g, PanelC.b, 0.8f));
            Rough(row, shadow: false);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 66;
            var t = Text("Title", row.transform, 28, Paper, TextAlignmentOptions.MidlineLeft);
            Place(t.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(36, 0), new Vector2(420, 0), new Vector2(0, 0.5f));
            var prev = MakeButton("Prev", row.transform, "◀", 26, 56);
            Place((RectTransform)prev.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-370, 0), new Vector2(64, 56), new Vector2(1, 0.5f));
            var v = Text("Value", row.transform, 28, Teal, TextAlignmentOptions.Center);
            Place(v.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-100, 0), new Vector2(260, 56), new Vector2(1, 0.5f));
            var next = MakeButton("Next", row.transform, "▶", 26, 56);
            Place((RectTransform)next.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(64, 56), new Vector2(1, 0.5f));
            return row.rectTransform;
        }

        /// <summary>그림을 16:9 비율 그대로 부모를 꽉 채우게 (넘치는 쪽은 화면 밖으로). 21:9 폰·4:3 태블릿에서 늘어나지 않는다.</summary>
        static void Envelope(Image img)
        {
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
        }

        static Image Overlay(string name, Transform parent, Sprite sprite)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            Stretch(img.rectTransform);
            img.sprite = sprite;
            img.color = new Color(Teal.r, Teal.g, Teal.b, 0f);
            img.raycastTarget = false;
            img.enabled = false;
            if (sprite == null)
                Debug.LogWarning("[Build Game Scene] " + name + " 그림이 없습니다. python Tools/ArtGen/gen_ego_fx.py 로 만드세요.");
            return img;
        }

        static Sprite[] LoadSprites(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new Sprite[0];
            var list = new System.Collections.Generic.List<Sprite>();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.Sprite)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null) list.Add(sprite);
            }
            return list.OrderBy(s => s.name).ToArray();
        }

        /// <summary>Art/Glyphs의 스프라이트로 GlyphLibrary 에셋을 만들거나 다시 채운다.</summary>
        static GlyphLibrary EnsureGlyphLibrary()
        {
            var sprites = LoadSprites(GlyphArt);
            if (sprites.Length == 0)
            {
                Debug.LogWarning("[Build Game Scene] 문양 그림이 없습니다. python Tools/ArtGen/gen_glyphs.py 를 실행하세요. 퍼즐은 글자로만 표시됩니다.");
                return null;
            }
            Sprite Find(string name) => sprites.FirstOrDefault(s => s.name == name);

            var lib = AssetDatabase.LoadAssetAtPath<GlyphLibrary>(GlyphLibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<GlyphLibrary>();
                AssetDatabase.CreateAsset(lib, GlyphLibraryPath);
            }
            var names = Enum.GetNames(typeof(CoreGlyph));
            lib.cores = new Sprite[names.Length];
            for (int i = 0; i < names.Length; i++)
                lib.cores[i] = Find($"core_{i:00}_{names[i]}");
            lib.rims = new[] { Find("rim_Here"), Find("rim_Near"), Find("rim_There") };
            lib.flows = new[] { Find("flow_Approach"), Find("flow_Stay"), Find("flow_Spread"), Find("flow_Return") };
            lib.rings = new[] { Find("ring_1"), Find("ring_2"), Find("ring_3"), Find("ring_4") };
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();

            int missing = lib.cores.Count(s => s == null) + lib.rims.Count(s => s == null) + lib.flows.Count(s => s == null) + lib.rings.Count(s => s == null);
            if (missing > 0) Debug.LogWarning($"[Build Game Scene] 문양 스프라이트 {missing}개를 찾지 못했습니다. gen_glyphs.py를 다시 실행하세요.");
            return lib;
        }

        /// <summary>Audio/의 WAV로 SoundLibrary 에셋을 만들거나 다시 채운다.</summary>
        static SoundLibrary EnsureSoundLibrary()
        {
            AudioClip[] Load(string folder)
            {
                if (!AssetDatabase.IsValidFolder(folder)) return new AudioClip[0];
                return AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                    .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)))
                    .Where(c => c != null).OrderBy(c => c.name).ToArray();
            }
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(SoundLibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<SoundLibrary>();
                AssetDatabase.CreateAsset(lib, SoundLibraryPath);
            }
            lib.sfx = Load(AudioRoot + "/SFX");
            lib.ambience = Load(AudioRoot + "/Ambience");
            lib.music = Load(AudioRoot + "/BGM");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            if (lib.sfx.Length == 0)
                Debug.LogWarning("[Build Game Scene] 소리가 없습니다. python Tools/AudioGen/gen_audio.py 를 실행하세요. 소리 없이도 플레이할 수 있습니다.");
            return lib;
        }

        /// <summary>퍼즐 패널 왼쪽의 문양. 모든 층이 같은 크기라 겹치기만 하면 된다.</summary>
        static GlyphView BuildGlyphView(Transform parent, GlyphLibrary library)
        {
            var root = new GameObject("GlyphView", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            Place(root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(50, 30), new Vector2(460, 460), new Vector2(0, 0.5f));

            Image Layer(string name, Transform p)
            {
                var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(p, false);
                Stretch(img.rectTransform);
                img.raycastTarget = false;
                img.preserveAspect = true;
                img.enabled = false;
                return img;
            }

            var rings = new Image[4];
            for (int i = 0; i < 4; i++) rings[i] = Layer($"Ring{i + 1}", root);
            var rim = Layer("Rim", root);
            var rimSecond = Layer("RimSecond", root);
            var flow = Layer("Flow", root);
            var tremble = new GameObject("Tremble", typeof(RectTransform)).GetComponent<RectTransform>();
            tremble.SetParent(root, false);
            Stretch(tremble);
            var coreA = Layer("CoreA", tremble);
            var coreB = Layer("CoreB", tremble);

            var view = root.gameObject.AddComponent<GlyphView>();
            Set(view, "library", library);
            Set(view, "coreA", coreA);
            Set(view, "coreB", coreB);
            Set(view, "rim", rim);
            Set(view, "rimSecond", rimSecond);
            Set(view, "flow", flow);
            Set(view, "trembleTarget", tremble);
            SetArray(view, "rings", rings);
            if (library == null) root.gameObject.SetActive(false);
            return view;
        }

        /// <summary>퍼즐 패널 오른쪽 칸 (왼쪽 580px는 문양 자리).</summary>
        static void Column(RectTransform rt, float top, float height)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(580, top - height);
            rt.offsetMax = new Vector2(-60, top);
        }

        static void AddToBuildSettings(string path)
        {
            var list = EditorBuildSettings.scenes.ToList();
            if (list.Any(s => s.path == path)) return;
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ── UI 도우미 ─────────────────────────────

        static Image Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        /// <summary>판을 손으로 자른 종이 모양으로 (9-slice). shadow면 리소 인쇄처럼 어긋나 찍힌 먹 그림자도.</summary>
        static void Rough(Image img, bool shadow = true)
        {
            if (_rough == null) return;
            img.sprite = _rough;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.4f;
            if (shadow) AddPrintShadow(img);
        }

        static void AddPrintShadow(Image img)
        {
            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.012f, 0.031f, 0.051f, 0.95f); // 먹색
            sh.effectDistance = new Vector2(6, -6);
            sh.useGraphicAlpha = false;
        }

        /// <summary>Art/UI/ui_panel_rough.png를 9-slice 스프라이트로 들여온다 (가장자리 24px 고정).</summary>
        static Sprite EnsureRoughSprite()
        {
            var ti = AssetImporter.GetAtPath(RoughPath) as TextureImporter;
            if (ti == null) { Debug.LogWarning("[SceneBuilder] 판 모양이 없습니다: python Tools/ArtGen/gen_ui.py"); return null; }
            var border = new Vector4(24, 24, 24, 24);
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != border || ti.mipmapEnabled)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spriteBorder = border;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(RoughPath);
        }

        static TextMeshProUGUI Text(string name, Transform parent, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.font = _font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        static Button MakeButton(string name, Transform parent, string label, float size, float height)
        {
            // 손으로 자른 종이 판, 울퉁불퉁한 괘선 테두리, 왼쪽 세로 괘선, 아래 오른쪽으로 어긋나 찍힌 먹 그림자.
            // 고르면 괘선이 공명색으로 켜진다 (ButtonAccent)
            // 바탕은 불투명하게: Outline이 그리는 테두리 사본이 바탕 아래에서 비쳐 보이지 않게
            var img = Panel(name, parent, PanelC);
            Rough(img, shadow: false);
            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = Line;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            AddPrintShadow(img);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            var button = img.gameObject.AddComponent<Button>();
            img.gameObject.AddComponent<ButtonSound>();
            var colors = button.colors;
            colors.normalColor = new Color(0.82f, 0.82f, 0.82f);      // 고르면 바탕이 살짝 밝아진다
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.6f, 1f, 0.95f);
            colors.disabledColor = new Color(0.62f, 0.62f, 0.62f, 0.7f); // 막힌 버튼: 어둡게 가라앉는다
            button.colors = colors;
            var accent = Panel("Accent", img.transform, Line);
            accent.raycastTarget = false;
            Place(accent.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(9, 0), new Vector2(4, -18), new Vector2(0, 0.5f));
            var text = Text("Label", img.transform, size, Paper, TextAlignmentOptions.Center);
            text.text = label;
            Stretch(text.rectTransform, new Vector2(20, 0), new Vector2(-16, 0));
            var fx = img.gameObject.AddComponent<ButtonAccent>();
            Set(fx, "accent", accent);
            Set(fx, "outline", outline);
            return button;
        }

        /// <summary>시작 화면 글자 메뉴 한 줄: 줄표 + 글자. 바탕 없이, 고르면 줄표가 길어지고 공명색이 된다 (ButtonAccent).</summary>
        static Button MakeTextItem(string name, Transform parent, string label, float size, float height, float width = -1)
        {
            var img = Panel(name, parent, new Color(0, 0, 0, 0)); // 눌리는 자리만
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            if (width > 0) le.preferredWidth = width;
            var button = img.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            img.gameObject.AddComponent<ButtonSound>();
            var dash = Panel("Dash", img.transform, Gray);
            dash.raycastTarget = false;
            Place(dash.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(14, 2), new Vector2(0, 0.5f));
            var text = Text("Label", img.transform, size, Gray, TextAlignmentOptions.MidlineLeft);
            text.text = label;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform, new Vector2(48, 0), Vector2.zero);
            var fx = img.gameObject.AddComponent<ButtonAccent>();
            Set(fx, "dash", dash.rectTransform);
            Set(fx, "label", text);
            return button;
        }

        static void Layout(VerticalLayoutGroup g, float spacing, TextAnchor align)
        {
            g.spacing = spacing;
            g.childAlignment = align;
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = true;
            g.childForceExpandHeight = false;
        }

        static void Stretch(RectTransform rt) => Stretch(rt, Vector2.zero, Vector2.zero);

        static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot ?? (anchorMin == anchorMax ? anchorMin : new Vector2(0.5f, 0.5f));
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        /// <summary>설정의 글자 크기를 따르게 한다 (TextScale). shrink면 넘칠 때 줄인다.</summary>
        static void Scalable(TMP_Text t, bool shrink = false)
        {
            var s = t.gameObject.AddComponent<TextScale>();
            s.shrinkToFit = shrink;
            var so = new SerializedObject(s);
            so.FindProperty("baseSize").floatValue = t.fontSize;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) throw new Exception($"{target.GetType().Name}에 {field} 필드가 없음");
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) throw new Exception($"{target.GetType().Name}에 {field} 필드가 없음");
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
#endif
