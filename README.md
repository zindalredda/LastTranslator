# 마지막 번역가 — Unity 프로젝트 구조

Unity 6 LTS (2D, URP) + Ink. 설정 기준은 「마지막 번역가 — 설정 바이블」 문서.

## 처음 설정

1. Unity Hub → New project → **Universal 2D** 템플릿, 이름 `LastTranslator`.
2. 이 폴더의 `Assets/_Project`를 새 프로젝트의 `Assets/` 안에 그대로 복사하고, `.gitignore`는 프로젝트 루트에 둔다.
3. Window → Package Manager → `+` → **Add package from git URL** →
   `https://github.com/inkle/ink-unity-integration.git#upm`
4. TextMeshPro 기본 리소스 설치 (처음 TMP 컴포넌트를 만들 때 뜨는 창에서 Import).
5. 한글 폰트 에셋(`Art/Fonts/UI Font SDF.asset`)은 **Build Game Scene**이 `Art/Fonts/NotoSansKR-Regular.otf`로 자동으로 만든다 (Dynamic, 필요한 글자를 그때그때 채움).
6. `Ink/main.ink`가 자동 컴파일되어 `main.json`이 생기면, 씬의 StoryRunner `Compiled Ink` 칸에 넣는다.
7. Window → General → Test Runner → EditMode → Run All. 엔딩 판정 테스트 9개가 통과해야 한다.

## 폴더

```
Assets/_Project/
├─ Art/
│  ├─ Characters/        캐릭터 실루엣, 소품
│  ├─ Backgrounds/       부표 기지 방 9개, 바다, 코러스 구조물
│  ├─ Glyphs/
│  │  ├─ Cores/          ① 핵 24개 (흰색으로 그리고 색은 코드에서 입힘)
│  │  ├─ Rims/           ② 자리 테두리 3개 (여기·곁·저기)
│  │  ├─ Flows/          ③ 흐름 화살 4개
│  │  └─ Rings/          ④ 세기 고리
│  ├─ UI/
│  └─ Fonts/
├─ Audio/ BGM · SFX · Ambience   Tools/AudioGen/gen_audio.py로 생성 (아래 「소리」)
├─ Ink/
│  ├─ main.ink           진입점 (INCLUDE로 장 파일을 묶음)
│  ├─ globals.ink        게이지·플래그 VAR, ego(), 엔딩 판정 함수
│  └─ ch1.ink ~ ch5.ink  장별 시나리오
├─ Prefabs/ UI · Glyph
├─ Scenes/               Boot, Title, Game, Ending
├─ ScriptableObjects/
│  ├─ Puzzles/           p01 ~ p14 (퍼즐 하나 = 에셋 하나)
│  └─ GlyphLibrary/      문양 스프라이트 묶음 1개
├─ Shaders/              결 떨림, 세기 4 화면 진동, 공명 글로우
├─ Scripts/
│  ├─ Core/              ★ Unity 없이 도는 순수 C# (게임 규칙)
│  │  ├─ GameState.cs        게이지·플래그 스냅숏, 자아 = 10 + 닻 − 공명도
│  │  ├─ Bands.cs            공명도·신뢰·자아 구간
│  │  ├─ EndingResolver.cs   강제 판정, 엔딩 A~E 조건, 변형
│  │  └─ Glyphs/             공명어 다섯 층과 울림(Utterance), 문법 검사
│  ├─ Story/             Ink 진행(StoryRunner), Ink 변수 연결(InkVariableBridge)
│  ├─ Glyphs/            문양 그리기(GlyphView), 스프라이트 묶음, 팔레트
│  ├─ Puzzle/            퍼즐 정의, 접속 30분 타이머
│  ├─ UI/                자아 구간 연출(EgoBandPresenter), 슬롯 목록, 설정 화면 등
│  ├─ Game/              GameController(이야기 ↔ 화면), MenuController(시작 화면·일시정지·저장·설정)
│  ├─ Sound/             AudioDirector(음악·환경음·효과음·자아 드론), AudioCues(장면·연출 → 소리 표), SoundLibrary
│  └─ Save/              SaveSystem(세이브 = Ink 체크포인트 JSON), GameSettings(설정, PlayerPrefs)
└─ Tests/EditMode/       엔딩 조건표 예시 플레이 5개 검증
```

## 규칙

- **값의 원본은 Ink.** 게이지와 플래그는 `globals.ink`의 VAR에만 있고, C#은 읽어서 화면과 판정에 쓴다. 세이브도 Ink 상태 하나로 끝난다.
- **게이지 범위:** 공명도 0~15, 닻 0~12, 신뢰 0~10(`globals.ink`의 `RESONANCE_MAX` `ANCHOR_MAX` `TRUST_MAX`). 바꿀 때는 늘 `~ add_capped(resonance, 1, RESONANCE_MAX)`처럼 쓰고, 빼기는 음수를 넣는다. 0 아래나 최대 위로 넘지 않는다. 자아(`ego()`, C# `GameState.Ego`)는 0~20으로 자른다.
- **변수 이름은 설정 바이블과 같게.** `resonance`, `trust`, `anchor`, `distortion_count`, `father_bond` …
- **게임 규칙은 `Scripts/Core`에.** Unity 참조 금지(asmdef에 `noEngineReferences`). 조건표가 바뀌면 `EndingResolver`와 테스트를 같이 고친다.
- **엔딩 판정은 C#이 원본.** `globals.ink`의 `forced_ending()`, `ending_open()`은 Inky에서 혼자 테스트할 때만 쓰는 대체 구현이고, 게임에서는 StoryRunner가 C# 버전으로 바꿔 끼운다. 둘을 같이 고친다.

## Ink 태그

| 태그 | 뜻 |
| --- | --- |
| `# speaker: 지안` | 화자 이름표 |
| `# scene: resonance_room` | 배경 전환 |
| `# puzzle: p07` | 그 줄을 보여 준 뒤 퍼즐을 열고 멈춤. 결과는 `puzzle_result`로 돌아옴 |
| `# sfx: lighthouse_3` | 효과음 |
| `# fx: hand_delay_2f` | 연출 (손 지연, 이름표 깜빡임, 물결 잔잔해짐 등) |
| `# title: 1장` | 장 제목 카드 |
| `# ending: C` | 이 엔딩을 봤다고 회차 기록에 남김 (5장 엔딩 장면마다 달려 있음) |
| `# meet: 정우` | 대사 없이 처음 보이는 인물을 인물 기록에 남김. 대사가 있는 인물은 첫 `# speaker:`에서 저절로 기록된다. 인물 목록은 `Scripts/Story/People.cs` |
| `# learn: Fill All Stay = 모두가 지금 주린다.` | 이 줄에서 읽어 낸 울림을 공명어 도감에 기록. 낱말은 핵·자리·흐름·결의 enum 이름, 숫자는 세기, 울림 여럿은 `/`, `=` 뒤는 도감에 남길 번역(없으면 그 줄 글자). Ink 태그에는 `|`를 쓸 수 없다 |
| `# input: jian_name` | 그 줄을 보여 준 뒤 글자 입력창을 열고 멈춤. 입력한 글자(앞뒤 공백 제거)는 `input_text`로 돌아옴 |

**선택지 태그 `timeout: N`:** 시간 제한 선택지. 이 태그가 붙은 선택지는 화면에 보이지 않고, 선택지 아래에 N초 카운트다운이 뜬다. 시간이 다 되면 그 선택지가 자동으로 골라진다. 괄호 선택지에서는 태그를 **괄호 안에** 써야 선택지 태그로 붙는다.

```ink
* [(시간 초과) # timeout: 10]
```

**장과 세이브 이름은 Ink 변수로:** 각 장 첫 knot에서 `~ chapter = N`(세이브 슬롯의 "N장" 표시). 엔딩에서 `~ save_name = "여기"`처럼 정하면 그 뒤 세이브 슬롯 이름이 그 글자가 된다(비어 있으면 자아에 따라 "해원" / "여기").

**본문에 `#`을 쓸 때는 `\#`로 적는다.** 그냥 쓰면 그 뒤가 태그가 된다. 예: `미해독 울림 \#001.`

화자 태그가 없는 줄은 지문이다. 대사 창에 화자 없이 표시한다.

퍼즐 결과 분기는 퍼즐 태그가 붙은 **줄 다음에** 둔다.

```ink
공명실 의자에 앉아 헤드셋을 쓴다. # puzzle: p05
{ puzzle_result:
- "literal":
    ~ resonance = resonance + 1
- "distorted":
    ~ add_capped(distortion_count, 1, 3)
}
```

**Inky에서 혼자 테스트할 때:** 퍼즐 줄 바로 아래에 테스트용 터널을 둔다. 게임에서는 `in_game()`이 true라 건너뛰고, Inky에서는 퍼즐 결과를 직접 고르는 선택지가 나온다.

```ink
{ not in_game():
    -> inky_p04 ->
}
```

**테스트 터널의 선택지는 `+`(다시 고를 수 있음)로 쓴다.** `*`로 쓰면 한 번 고른 선택지가 사라져서, 같은 터널을 세 번째 부를 때 고를 것이 없어 멈춘다.

**주의:** 갈무리(`-`) 바로 뒤에 `(`로 시작하는 지문을 쓰면 Ink가 라벨로 읽어 컴파일이 실패한다. `-`를 한 줄에 따로 쓴다.

## 다회차 힌트

엔딩을 하나라도 본 뒤 다시 하면 1~3장에 복선 묘사가 더해진다. 목록과 의도는 설정 바이블 「다회차 힌트」 섹션에 있고, Ink에서는 `// 다회차 힌트 N` 주석으로 찾을 수 있다.

- 본 엔딩은 `MetaProgress`가 `persistentDataPath/meta.json`에 저장한다. 세이브와 따로라 새 게임을 시작해도 남는다.
- Ink에서는 `replay()`(엔딩을 하나라도 봤는지), `seen_ending("C")`로 읽는다.
- 처음부터 끝까지 하지 않고 확인할 때는 메뉴 **Last Translator → Replay Record → Mark All Endings Seen**으로 엔딩을 본 상태를 만들고, **Reset (First Playthrough)**으로 되돌린다.
- Inky에서는 `globals.ink`의 `inky_replay`를 `true`로 바꾸면 다회차 묘사가 나온다.
- 시작 화면 오른쪽 아래에 "본 엔딩 n / 5 · 해독한 어휘 m / 39"가 나온다.
- **설정 자료집**(시작 화면, 100% 클리어 보상): 엔딩 A~E를 모두 보면 열린다(`MetaProgress.IsComplete`). 그 전에는 버튼이 회색 "잠김"으로 보이고 누르면 남은 엔딩 수를 알려 준다. 처음 100%가 된 뒤 시작 화면에 돌아오면 "설정 자료집이 열렸습니다" 알림이 한 번 뜬다. 왼쪽 항목(세계관, 공명어의 문법, 동화의 과정, 인물 7명, 그 밖의 사람들, 게이지와 엔딩, 숨은 이야기)을 고르면 오른쪽에 글이 뜬다. 휠·드래그로 내리고, 위·아래 화살표로 항목을 옮긴다. 글은 설정 바이블을 줄인 것이며 `Scripts/Story/Archive.cs`에서 고친다 (`UI/ArchiveView`). 확인할 때는 **Replay Record → Mark All Endings Seen**.
- **엔딩 기록**(시작 화면): 본 엔딩은 제목, 한 줄 요약, 처음 본 날을 보여 주고, 못 본 엔딩은 이름을 가린 채 짧은 실마리만 보여 준다 (`UI/EndingsView`).
- **공명어 도감**(시작 화면, 일시정지 메뉴, 퍼즐 중 `Tab`/오른쪽 위 "도감" 버튼): 연구소가 모아 둔 사전이다. 핵 24, 자리 4, 흐름 4, 세기 4, 결 5, 특수 2(부정, [어울림]) 모두 43칸. 퍼즐 화면은 문양 밑에 뜻을 적지 않는다. 플레이어가 도감을 열어 같은 모양을 찾아 읽고 번역을 고른다. 퍼즐에서 열면 오른쪽 위에 "지금 울림"이 작게 떠서 나란히 비교할 수 있고, `Tab`/`Esc`로 퍼즐로 돌아간다. 칸에는 처음부터 모양과 이름, 바이블의 뜻이 보인다(특수 2칸만 해독 전까지 가려짐). 해원이 직접 해독한 칸은 청록 이름으로 바뀌고, 처음 해독한 장과 그때 옮긴 말이 남는다. **해석 노트**(오른쪽 패널 위): 칸을 고를 때마다 그 층이 노트에 들어가 오른쪽 큰 문양에 바로 겹쳐 그려지고(아래에는 방금 고른 칸의 뜻), 사전 뜻을 이은 직역("곁으로 빛이 다가온다", 결에 따라 ~것 같다 / ~기를 바란다 / ~는가? / 아프게)이 나온다. 같은 칸을 다시 고르면 빠지고, 핵은 둘까지, 나머지 층은 하나씩이다. 퍼즐에서 열었으면 노트가 지금 울림과 같은 모양이 될 때 "지금 울림과 모양이 같다"고 알려 준다(`Lexicon.Reading`). 해독은 퍼즐을 풀거나 `# learn:` 줄을 지나면 기록되고 "공명어 도감에 새 어휘 n개" 알림이 뜬다 (`Glyphs/Lexicon`, `UI/LexiconView`). 기록은 엔딩 기록처럼 meta.json에 남는다.
- 퍼즐 문구를 바꾼 뒤에는 **Last Translator → Create All Puzzles**로 퍼즐 에셋을 다시 만들고 Build Game Scene을 누른다 (이미 있는 에셋은 내용만 덮어씀).
  - 오답, 결을 놓친 답(`missed`), 그만두기는 기록하지 않는다. `partial`(p13)은 핵과 자리만 기록한다. 4장 자유 조립(p12)은 해원이 고른 핵을 기록한다.
  - 퍼즐 밖에서도 `# learn:` 태그가 붙은 줄을 지나면 기록된다: 2·3장의 직접 조립하는 선택지 7개, 3장 정우 노트 #001·#002 풀이, 4장 깊은 접속의 에코 대사(기억을 보인다 [앎]·[줌], 기억 4 [생겨남]+[고요]·머무름, "모두가 지금 주린다." [채움]).
  - 39칸 모두 채울 수 있다. 3000회 무작위 플레이에서 [생겨남] [채움] [앎] [줌] 머무름은 매번, [지킴]은 3장 이름 질문에 "인정"으로 답할 때(약 34%), [차가움] [울림]은 4장 자유 조립(p12)에서 그 핵을 고를 때만 채워진다.
  - 개발용 메뉴: **Replay Record → Lexicon: Learn All Words / Lexicon: Reset**.

## 그래픽

문양과 배경은 손으로 그리지 않고 스크립트로 만든다. 모양을 고치려면 스크립트를 고쳐 다시 실행한다.

```
python Tools/ArtGen/gen_glyphs.py        # 문양 35장 → Art/Glyphs (핵 24, 자리 3, 흐름 4, 세기 고리 4)
python Tools/ArtGen/gen_backgrounds.py   # 배경 22장 → Art/Backgrounds/bg_장면id.png (장면 하나만: 뒤에 id)
python Tools/ArtGen/gen_ego_fx.py        # 자아 연출 가장자리 오버레이 2장 → Art/Fx
```

- Chrome(또는 Edge)과 Python의 Pillow가 필요하다. SVG를 헤드리스 Chrome으로 PNG로 찍는다.
- 문양은 바이블 「문양 디자인 가이드」의 격자(1단위, 반지름 3단위 안의 핵, 4단위 자리, 5단위 흐름, 테두리 밖 세기 고리)를 그대로 따른다. 모든 층이 같은 캔버스 크기라 Unity에서 겹치기만 하면 맞는다. 획은 흰색이고 색(결)은 `GlyphView`가 입힌다. 핵이 둘이면(겹침·반복) 한가운데에 그대로 포개어 그린다. 고른 순서와 상관없이 늘 같은 순서로 그려 같은 조합은 같은 모양이 된다. 부정([고요] 받침)은 한가운데에 반투명하게 깐다. 결은 색에 더해 몸짓과 후광으로 구별한다(`Glyphs/ToneMotion`): 맑음은 멈춰 또렷하고, 흐림은 옅어졌다 짙어지며 옆으로 흐르고, 바람은 둥실 떠오르며 부풀고, 열림은 떨다가 뚝 멈추고, 아픔은 잘게 떨다 이따금 움찔 커진다. 핵 뒤에 결의 색으로 후광이 깔리고, 도감 결 칸의 그림도 같은 몸짓으로 움직인다(`ToneIcon`).
- 부정([고요]가 겹친 핵)은 바이블대로 [고요]의 그릇을 투명도 0.5 받침으로 그린다.
- 배경 이름은 Ink의 `# scene:` id와 같아야 `ScreenFx`가 찾는다. 그림이 없는 장면은 임시 색으로 칠한다.
- `Art/Glyphs`, `Art/Backgrounds`, `Art/Fx`의 PNG는 `ArtImportSettings`가 스프라이트로 가져온다. **Build Game Scene**이 `ScriptableObjects/GlyphLibrary.asset`을 채우고 배경을 연결한다.
- 미리보기: `Tools/ArtGen/preview_glyphs.png`, `preview_backgrounds.png`, `preview_puzzle.png`(퍼즐 화면 합성), `preview_ego.png`(자아 세 구간 화면 합성), `preview_backgrounds_ch45.png`(4·5장·엔딩 배경 6장).
- 인물은 바이블대로 얼굴 없이 실루엣과 소품만, 장면에 늘 있는 사람만 배경에 그렸다(7호실의 정우, 공명실 유리창 너머 헤드폰 쓴 지안, 요양원 창가의 아버지). 장면마다 바뀌는 인물 그림은 아직 없다.

## 소리

외부 음원 없이 numpy로 합성한다. 다시 만들면 Unity가 새로 가져오고, **Build Game Scene**이 `ScriptableObjects/SoundLibrary.asset`을 채운다.

```
python Tools/AudioGen/gen_audio.py          # 전부 (1~2분)
python Tools/AudioGen/gen_audio.py sfx      # 효과음만 (sfx / amb / bgm 중 고름)
```

- **효과음 70개** (`Audio/SFX/<id>.wav`): Ink `# sfx:` 40개는 이름 그대로 재생된다. 나머지는 UI·퍼즐(`ui_click`, `glyph_select`, `puzzle_open/solve/wrong/send`, `word_learned`, `save_done`, `timer_tick`, `rhythm_long/short`)과 `# fx:` 연출용이다. 어떤 `# fx:`가 어떤 소리를 내는지는 `Sound/AudioCues.cs` 표에 있다.
- **환경음 6개 + 자아 드론** (`Audio/Ambience`): 바다, 기지 안, 공명실, 코러스 기억(물속), 헬기, 요양원. `ego_drone`은 자아가 흔들릴수록(화면 연출과 같은 값) 커지는 낮은 공명이다.
- **음악 7곡** (`Audio/BGM`): 시작 화면, 일상, 공명, 기억, 긴장, 엔딩, 어울림(엔딩 E). 장면마다 어느 곡을 트는지는 `AudioCues`의 장면 표에 있고, 엔딩 제목 카드가 나오면 엔딩 곡(E는 어울림)으로 바뀐다.
- 환경음과 음악은 원형으로 합성해 이음매 없이 반복된다.
- **소리의 기준**
  - 공명어(에코, 코러스)는 사람 목소리가 아니라 겹친 사인파에 넓은 잔향을 쓴다. 결에 따라 떨림이 다르다: 맑음은 떨림 없음, 흐림은 느린 떨림, 바람은 부드러운 떨림, 열림은 끝이 끊김, 아픔은 빠르고 날카로운 떨림.
  - 등대 리듬(두 번 길게, 세 번 짧게)이 시작 화면·공명·엔딩 음악에 들어 있다.
  - 5장 리듬 퍼즐에서는 버튼을 누를 때마다 그 리듬을 들려준다. 여기는 낮은 소리, 곁은 4도 위다. 맞추면 두 리듬이 함께 울린다.
- 모든 버튼에 `ButtonSound`가 붙어 딸깍 소리가 난다. 제한 시간 선택지는 마지막 5초에 똑딱인다.
- 설정 화면에 **음악**, **효과음·환경음** 음량이 추가됐다(전체 음량과 곱해진다).
- 가져오기 설정(`ArtImportSettings`): 효과음은 메모리에 풀어 두고, 음악·환경음은 스트리밍. 모두 Vorbis, 모노.
- 듣기용 묶음: `Tools/AudioGen/preview_sampler.wav` (1분 48초).

## 퍼즐 에셋

메뉴 **Last Translator → Create Chapter 1 Puzzles**를 누르면 `ScriptableObjects/Puzzles`에 p01~p04가 생긴다. 해독 선택지의 `result`가 `"wrong"`이면 오답이다(불협화음을 내고 다시 고르게 함). 선택지의 `feedback`에 한 줄을 넣으면 오답일 때 어느 층을 놓쳤는지 함께 보여 준다(예: "흐름을 놓쳤다. 바깥 곡선이 안으로 휜다"). 비우면 불협화음 문구만 나온다. 퍼즐 에셋의 `lexiconCoach`를 켜면(p01) 처음 그 퍼즐을 열 때 도감이 저절로 열리고 울림의 층을 핵 → 자리 → 흐름 → 세기 → 결 순으로 하나씩 짚어 준다. 짚은 칸과 탭에 ▶가 붙어 깜빡이고, 칸을 노트에 넣으면 다음 층으로 넘어간다. 한 번 본 안내는 `meta.json`에 남아 다시 나오지 않는다(모든 기록 지우기로 초기화). `paired`를 켜면(p06, p07) `utterance`는 A, `utteranceB`는 B로 두 문양이 작게 나란히 그려지고 위에 A·B 표시가 붙는다. 맞히면 두 울림을 모두 도감에 기록하고, 도감(Tab)에는 B를 견줘 보인다.

선택지 문구·`feedback`·`lexiconCoach`·`paired`를 바꾼 뒤에는 **Create All Puzzles**를 다시 눌러 에셋을 새로 만든다.

**Create Chapter 2 Puzzles**는 p05, p06, `ch2_message`를 만든다. p05·p06의 오답은 `"wrong"`이 아니라 `"missed"`라서 다시 고르지 않고 그대로 넘어간다(정답일 때만 공명도 +1). **Create Chapter 3 Puzzles**는 p07, p08a~e(다섯 가지 결), p09a~c(거짓 탐지)를 만든다. 바이블의 퍼즐 8·9는 한 화면에서 여러 개를 짝짓는 퍼즐이지만, 프로토타입에서는 지금 퍼즐 화면으로 풀 수 있게 한 개씩 나눴다. Ink가 정답 수를 세어 다 맞으면 공명도 +1을 준다.

**Create Chapter 4 Puzzles**는 p10(겹침, 맞을 때까지), p11(하나 됨, 세 해석 모두 결과로 넘어감), p12(외로움 만들기)를 만든다. p12는 `freeForm` 조립 퍼즐이라 정답이 없다. 문법 안의 조합(핵 1~2개)이면 무엇이든 보낼 수 있고, 결과는 고른 핵 이름을 `+`로 이은 글자(예: `Touch+Silence`)다. "모르겠다"를 누르면 `unknown`.

**Create Chapter 5 Puzzles**는 p13(에코의 마지막 질문, 정답만 공명도 +1)과 p14(어울림)를 만든다. p14는 리듬 퍼즐이다. "여기"와 "곁" 테두리에 각각 리듬(없음 / 한 번 / 두 번 길게 / 세 번 짧게)을 골라 함께 울린다. 정답은 여기 = 두 번 길게, 곁 = 세 번 짧게이고, 세 번 틀릴 때마다 아버지 힌트가 다시 나온다. "그만둔다"를 누르면 `gave_up` → 엔딩 A.

Build Game Scene은 p01, p05, p07, p10, p13이 없으면 해당 장 퍼즐을 알아서 만든다.

## Game 씬 (프로토타입)

메뉴 **Last Translator → Build Game Scene**을 누르면 `Scenes/Game.unity`를 코드로 만들고 빌드 목록 맨 앞에 넣는다. ▶를 누르면 시작 화면이 나오고, 1장부터 엔딩까지 플레이할 수 있다. 시작 화면·저장·설정과 4·5장 퍼즐이 추가됐으니 **메뉴를 다시 실행해** 씬을 새로 만든다.

- 처음 실행하면 TextMeshPro 기본 리소스를 가져온다. 가져오기가 끝나면 메뉴를 **한 번 더** 실행한다.
- 한글 폰트는 **Noto Sans KR Regular**(SIL OFL 1.1, `Art/Fonts/NotoSansKR - OFL.txt`)이다. 게임에 넣어 배포할 수 있다. 폰트를 바꾸려면 `UI Font SDF.asset`을 지우고 `GameSceneBuilder.FontFile` 경로를 바꾼 뒤 Build Game Scene을 다시 실행한다.
- 다시 실행하면 씬을 새로 만들어 덮어쓴다. 씬을 손으로 고치기 시작했다면 메뉴를 더 쓰지 않는다.
- 진행: 화면 클릭, Space, Enter. 대사가 나오는 중에 누르면 대사를 한 번에 다 보여 준다.
- **시작 화면:** 이어하기(가장 최근 세이브), 새로 시작, 불러오기, 설정, 끝내기. 그 오른쪽에 엔딩 기록, 공명어 도감, 인물 기록, 설정 자료집(100% 클리어 뒤). 시작 화면에서 연 설정에만 "모든 기록 지우기"가 있다: 3초 안에 한 번 더 눌러야 실행되고, 세이브 슬롯 전부(자동 저장 포함)와 엔딩 기록·도감·인물 기록·도감 안내(meta.json)를 지운다. 설정은 남는다. 엔딩 기록이 없어지면 Ink `replay()`도 거짓이 되어 첫 회차처럼 흘러간다. 엔딩 뒤 한 번 더 누르면 시작 화면으로 돌아온다.
- **일시정지(Esc):** 계속하기, 저장하기, 불러오기, 공명어 도감, 인물 기록, 설정, 시작 화면으로. 메뉴가 열려 있는 동안 `Time.timeScale = 0`이라 제한 시간 선택지와 글자 출력이 멈춘다.
- **저장:** 슬롯 0은 자동 저장(선택지·퍼즐·입력창이 나올 때, 시작 화면으로 나갈 때, 게임을 끌 때, 엔딩 뒤), 1~6은 수동 저장. 이미 찬 슬롯은 한 번 더 눌러야 덮어쓴다. 세이브는 지금 화면에 나온 줄을 꺼내기 **직전**의 Ink 상태라, 불러오면 그 줄부터 같은 화면(대사, 선택지, 퍼즐, 입력창)으로 돌아온다. 배경은 마지막 `# scene:` 값으로 되살린다. 위치: `persistentDataPath/save_0.json` ~ `save_6.json`.
- **세이브 슬롯 이름:** 평소에는 "해원", 자아가 위험 구간일 때 저장하면 "여기"(그래픽 초안 4번). 엔딩 뒤에는 A·C·D "윤해원", B "여기", E "윤해원 · 곁".
- **설정** (`GameSettings`, PlayerPrefs에 저장): 글자 속도(느리게/보통/빠르게/한 번에), 자동 진행(끔/느리게/보통/빠르게, 선택지·퍼즐에서는 멈춤), 제한 시간 선택지(보통/1.5배/2배), 화면 흔들림(켬/줄임: 진동·번쩍임·자아 맥동을 약하게), 화면(전체 화면/창 모드, 빌드에서만 적용), 전체 음량(0~100, 아직 소리가 없어 `AudioListener.volume`만 바꿈).
- Ink 내용을 크게 고치면 예전 세이브의 위치가 사라질 수 있다. 그때는 불러오기가 실패했다고 알리고 시작 화면에 남는다.
- 오른쪽 위 HUD는 공명도와 신뢰를 보여 준다. 값이 바뀌면 그 줄이 약 1초 동안 두 번 깜빡이며 커졌다 돌아온다(오르면 금색, 내리면 붉은색). 숨은 닻은 깜빡이지 않는다. 새로 시작하거나 불러올 때는 깜빡이지 않는다. 개발용으로 닻·자아·구간도 보이며, `HudView.showDebug`를 끄면 숨는다.
- **인물 소개:** 인물이 처음 말할 때 이름표에 역할이 붙는다(예: "강도현 (전화) · 위원회 국장"). 게임을 시작하거나 불러온 뒤 인물마다 한 번씩 붙으므로, 불러오면 다시 한 번 알려 주는 셈이다. 이름표 판은 글자 길이에 맞춰 넓어진다. 만난 인물은 만난 순서대로 **인물 기록**(시작 화면·일시정지)에 이름, 역할, 한 줄 소개로 남고 회차를 넘어 유지된다. 인물·역할·소개 글은 `Scripts/Story/People.cs`에서 고친다. "군 연락관"은 한 소령으로 기록한다.
- 자아가 흔들림이면 해원의 이름표가 가끔 "여기"로 바뀌고, 위험이면 항상 "여기"로 나온다.
- 자아 화면 연출(`EgoBandPresenter`, 배경 위 `EgoOverlay`): 자아 13 이상은 아무것도 없고, 12부터 낮아질수록 가장자리에 청록 빛과 문양 조각이 짙어진다(자아 5에서 최대). 문양 몇 개가 가장자리에서 떠올라 안쪽으로 흘러가다 사라진다. 위험 구간(5 이하)에서는 화면이 숨 쉬듯 맥동하고, 깊을수록 빠르다. 구간이 나빠지는 순간에는 한 번 확 번진다. 클릭은 막지 않는다.
- **F9**(에디터와 Development Build): 화면 연출과 이름표만 자아 12 → 8 → 5 → 2 → 원래 값으로 바꿔 본다. Ink 변수는 바뀌지 않는다. 1~3장에서는 자아가 8 아래로 잘 내려가지 않으므로 위험 구간은 이걸로 확인한다.
- 이름 입력창(`NameInputView`)은 Enter나 "부르기" 버튼으로 보낸다. 빈 칸으로 보내면 부르지 못한 것으로 처리한다.
- 퍼즐 화면 왼쪽에 문양(`GlyphView`), 그 아래에 바이블 표기가 나온다. 조립 퍼즐에서는 고른 조각이 바로 문양으로 그려진다.
- 겹친 핵(서로 다른 핵 둘, 부정 받침 제외)이 퍼즐에 나오면 0.4초 뒤 두 핵이 양옆으로 벌어져(작게) 1초쯤 머물렀다가 다시 포개진다(`GlyphView.RevealOverlap`). 끝난 모양은 늘 포갠 모양이다.
- 배경은 장면별 그림이다(`ScreenFx`, 위 「그래픽」). 연출 태그 중 `connect_start`, `disconnect_white`, `intensity4_shake`(화면 전체 진동)만 구현했고, 나머지는 콘솔에 로그만 찍는다.

## 빌드 (Windows · Android)

- **Last Translator → Build → Apply Build Settings**: 빌드 씬을 Game 하나로, 화면을 가로로 고정, 안드로이드는 IL2CPP + ARM64(구글 플레이 64비트 필수), 노치 쪽에는 그리지 않게, 윈도우는 1920×1080 전체 화면 창.
- **Build Windows** → `Builds/Windows/LastTranslator.exe`, **Build Android (APK)** → `Builds/Android/LastTranslator.apk`. 결과는 콘솔에 한 줄로 나온다.
- 안드로이드 빌드에는 Unity Hub에서 **Android Build Support**(OpenJDK, Android SDK & NDK 포함) 모듈을 먼저 설치해야 한다.
- 화면: CanvasScaler가 Expand라 1920×1080이 늘 다 보인다. 20:9 폰은 좌우, 태블릿은 위아래가 넓어진다.
- 터치 기기: 게임 화면 왼쪽 위 "메뉴" 버튼이 일시정지를 연다(PC의 Esc와 같음). 안드로이드 뒤로 가기는 Esc로 들어온다. "(Esc)" "(Tab)" 같은 키 안내는 터치 기기에서 글자에서 빠지고(`Game/Platform`), 설정의 "화면"(전체 화면/창 모드) 줄도 빠진다.
- 안드로이드는 앱을 내릴 때 자동 저장한다(`OnApplicationPause`). 종료 이벤트가 거의 오지 않기 때문.
- `Assets/_Project/link.xml`: IL2CPP 코드 제거에서 Ink 런타임을 지킨다.
- 출시 전에 Player Settings의 Company Name / Product Name / 패키지 이름을 정해 둔다. 세이브 위치(persistentDataPath)가 이 이름을 따라가서, 출시 뒤에 바꾸면 기존 세이브를 못 찾는다.

## 만들 순서

1. ~~1장을 `ch1.ink`로 옮기기~~ 완료. 6,000번 자동 플레이로 확인: 신뢰 -1~+3, 공명도 -1~+1, 닻 +2~+3, `jungwoo_visits` 1~2, `father_bond` 0~1 (1장 예산과 일치).
2. ~~Game 씬: 대사 창 + 선택지 + StoryRunner 연결~~ 완료 (Build Game Scene 메뉴).
3. ~~2장을 `ch2.ink`로 옮기기~~ 완료. 8,000번 자동 플레이로 확인: 신뢰 -3~+3, 공명도 -2~+3, 닻 +2~+3, `jungwoo_visits`·`father_bond`·`distortion_count`·`refusal_count` 각 0~1 (2장 예산과 일치). 번역 결과 4가지 모두 도달, 막히는 경로 없음.
4. ~~3장을 `ch3.ink`로 옮기기~~ 완료. 10,000번 자동 플레이로 확인: 신뢰 -3~+3, 공명도 -2~+4, 닻 +2~+3, `jungwoo_visits` +1, `father_bond`·`distortion_count`·`refusal_count`·`overstay_count` 각 0~1. 번역 결과 5가지(직역·순화·왜곡·거부·시간 초과) 모두 도달. 닻 +4는 자아 10 이하일 때만 나오는 지안 이름 부르기에서 생긴다(처음엔 8 이하였으나 이 시점 자아의 최솟값이 8이라 10 이하로 낮춤). 무작위 플레이에서는 0.1% 정도만 닿아서 그 장면만 따로도 확인했다.
5. ~~공명실 화면: GlyphView + 해독 선택지 → 퍼즐 p01~p14~~ 완료.
6. ~~HUD(공명도·신뢰), EgoBandPresenter, 세이브, 설정, 시작 화면~~ 완료. 접속 30분 타이머(`ConnectionTimer`)는 아직 화면에 연결하지 않았다.
7. ~~4장, 5장, 엔딩 A~E를 `ch4.ink`, `ch5.ink`로 옮기기~~ 완료. 1장부터 엔딩까지 20,000번 자동 플레이로 확인(막히는 경로·경고 없음):
   - 4장: 신뢰 -2~+2, 공명도 0~+6, 닻 +1~+3 (+4는 자아 7 이하일 때만 나오는 지안 이름에서. 아래 참고)
   - 5장: 신뢰 -3~+3, 공명도 -1~+3, 닻 0~+3 (모두 바이블 예산과 일치)
   - 다섯 엔딩 모두 도달. 강제 판정 C·B, 지안의 구조(자아 6으로 회복), E의 변형(외로움 울림, 정우의 이름, 불빛 대답, 에코의 이름), E 포기 → A, D-1·D-2는 장면을 직접 골라 따로 확인했다.
   - 4장 장면 2(7호실)는 들를지 고르게 했다. 안 들르면 퍼즐 10과 녹음 재생이 빠져 공명도 최솟값 0이 맞는다.
   - 무작위 플레이에서 4장 장면 7의 자아가 7 이하인 경우는 0.05%, 최종 회담에서 자아 5 이하는 0.02%뿐이다. 엔딩 비율도 C 65%, A 29%, D 6%, B·E 0.1% 정도로 치우친다. 무작위 선택은 실제 플레이와 다르지만, 균형을 볼 때 참고한다.
8. ~~소리(BGM·효과음)~~ 완료 (위 「소리」). 남은 것: 장면별 인물 그림, `# fx:` 연출 나머지(화면 쪽).

## 라이선스

- 코드(`Assets/_Project/Scripts`, `Shaders`, `Tests`, `Tools`)는 **MIT**.
- 시나리오, 그림, 문양, 소리, 퍼즐 데이터, 설정 등 게임 콘텐츠는 **모든 권리 보유**. 보는 것과 릴리즈 빌드를 내려받아 개인적으로 플레이하는 것만 허용한다.
- TextMesh Pro, Unity 템플릿, Noto Sans KR 폰트(OFL) 같은 제3자 자료는 각자의 라이선스를 따른다.

자세한 내용은 [LICENSE](LICENSE).
