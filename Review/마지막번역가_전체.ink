// 검토용 임시 파일 (2026-12-08). main.ink + globals + 1~5장을 한 파일로 이은 것.
// 게임은 이 파일을 쓰지 않는다. 고칠 때는 Assets/_Project/Ink의 원본 파일을 고친다.
// Inky로 열면 그대로 플레이해 볼 수 있다.

// 진입점. Ink 패키지가 이 파일을 main.json으로 컴파일하고,
// StoryRunner의 compiledInk 칸에 그 JSON을 넣는다.

-> ch1_start


// ═════════════════════════════════════════════
// globals.ink
// ═════════════════════════════════════════════

// ─────────────────────────────────────────────
// 게이지와 엔딩 관련 플래그. 이름은 설정 바이블과 같게 유지한다.
// C#(InkVariableBridge)이 이 변수들을 지켜본다.
// ─────────────────────────────────────────────

// 게이지 (모두 0에서 시작)
VAR resonance = 0        // 공명도
VAR trust = 0            // 인류의 신뢰
VAR anchor = 0           // 닻 점수
// 게이지 범위 (시나리오 정리 1-3). 더하고 뺄 때는 add_capped를 쓴다:
//   ~ add_capped(resonance, 1, RESONANCE_MAX)   ~ add_capped(trust, -2, TRUST_MAX)
CONST RESONANCE_MAX = 15 // 공명도 0~15
CONST ANCHOR_MAX = 12    // 닻 0~12
CONST TRUST_MAX = 10     // 신뢰 0~10
CONST EGO_MAX = 20       // 자아 0~20 (계산값을 이 안으로 자른다)

// 엔딩 조건표의 보조 플래그
VAR distortion_count = 0 // 최대 3
VAR refusal_count = 0    // 최대 3, babel_spoke 포함
VAR father_bond = 0      // 최대 4
VAR jungwoo_visits = 0
VAR saw_three_flashes = false
VAR heard_three_meaning = false
VAR lonely_word = false
VAR jian_named = false

// 지금 몇 장인지 (세이브 슬롯 표시용). 각 장 첫 knot에서 바꾼다.
VAR chapter = 1

// 세이브 슬롯 이름 (엔딩 뒤). 비어 있으면 자아에 따라 "해원" / "여기".
VAR save_name = ""

// 퍼즐 결과 (C#이 써 넣음)
VAR puzzle_result = ""

// 이름 입력 결과 (C#이 써 넣음. # input: 태그 참고)
VAR input_text = ""

// 장별 플래그는 각 장 파일 위쪽에 VAR로 추가한다.

// 자아 = 10 + 닻 − 공명도
=== function ego()
    ~ return MAX(0, MIN(EGO_MAX, 10 + anchor - resonance))

// 0~max 범위를 지키며 더하기 (빼기는 amount에 음수)
=== function add_capped(ref x, amount, max)
    ~ x = x + amount
    { x > max:
        ~ x = max
    }
    { x < 0:
        ~ x = 0
    }


// C# 외부 함수 (StoryRunner에서 연결).
// Inky에서 혼자 테스트할 때는 아래 대체 구현이 쓰인다.
EXTERNAL forced_ending()
EXTERNAL ending_open(id)
EXTERNAL in_game()
EXTERNAL replay()
EXTERNAL seen_ending(id)

// 다회차 힌트용. 게임에서는 C#이 회차 기록(엔딩을 봤는지)을 돌려준다.
// Inky에서 다회차 대사를 보려면 아래 값을 true로 바꾼다 (모든 엔딩을 본 것으로 취급).
VAR inky_replay = false
=== function replay()
    ~ return inky_replay
=== function seen_ending(id)
    ~ return inky_replay

// 게임에서는 C#이 true를 돌려준다. Inky에서는 false라서
// 퍼즐 대신 결과를 직접 고르는 테스트용 선택지가 나온다.
=== function in_game()
    ~ return false

=== function forced_ending()
    { refusal_count >= 3:
        ~ return "C"
    }
    { ego() <= 5:
        { jian_named:
            ~ return "JIAN"
        - else:
            ~ return "B"
        }
    }
    ~ return ""

=== function ending_open(id)
    { id:
    - "A":
        ~ return resonance >= 5 && ego() >= 6
    - "B":
        ~ return resonance >= 12
    - "C":
        ~ return true
    - "D":
        ~ return distortion_count >= 2 || trust >= 7
    - "E":
        ~ return resonance >= 8 && ego() >= 10 && trust >= 1 && distortion_count <= 1 && father_bond >= 3 && heard_three_meaning
    - else:
        ~ return false
    }


// ═════════════════════════════════════════════
// ch1.ink
// ═════════════════════════════════════════════

// ═════════════════════════════════════════════
// 1장. 첫 울림
// 원본: 설정 바이블 「1장 시나리오」 탭. 장면 0~7, 퍼즐 p01~p04.
//
// 태그: # speaker: 이름 / # scene: 배경 / # puzzle: 퍼즐id
//       # sfx: 소리 / # fx: 연출 / # title: 제목 카드
// 화자 태그가 없는 줄은 지문(내레이션 없는 상황 묘사)이다.
//
// 게이지 변화 (1장 예산: 신뢰 -1~+3, 공명도 -1~+1, 닻 +2~+3)
//   신뢰   +1 브리핑 공감 / +1 퍼즐1 의역 / +1 보고 다듬기 / -1 보고 보류
//   공명도 +1 퍼즐1 직역 / +1 퍼즐4 정답 / -1 아버지 통화
//   닻     +2 아버지 통화 / +1 끊지 않고 기다리기
// ═════════════════════════════════════════════

// 1장 플래그
VAR coffee_choice = ""        // "black" / "latte" / "none"
VAR briefing_stance = ""      // "accurate" / "empathy" / "silent"
VAR unknown_glyph_001 = false // 정우의 미해독 울림 #001
VAR jungwoo_recording = false // 정우의 두 겹 화음 녹음
VAR note_03 = false           // 연구 노트 3
VAR report_style = ""         // "as_is" / "polished" / "withheld"
VAR father_call_1 = ""        // "hung_up" / "waited"
VAR diary_focus = ""          // "echo" / "jungwoo" / "father"


// ─────────────────────────────────────────────
// 장면 0. 오프닝: 마지막 화자
// ─────────────────────────────────────────────
=== ch1_start ===
# scene: black
# sfx: chorus_far
(검은 화면. 멀리서 낮게 겹친 화음이 들린다.) # sfx: recorder_click
"2071년 3월 14일. 녹음 번호 212. 화자 한 명. 마지막 화자입니다." # speaker: 해원 (내레이션)
(녹음 속 노인의 목소리가 알 수 없는 단어 하나를 천천히 말한다.) # sfx: last_speaker_word
"'바다가 숨을 쉰다'는 뜻입니다. 이 말을 하던 분이 어제 세상을 떠났습니다. 이제 이 단어를 아는 사람은 저 하나입니다." # speaker: 해원 (내레이션)
// 다회차 힌트 1 → 엔딩 C "녹음 번호 213"
{ seen_ending("C"):
    (정지 버튼을 누르자 카운터가 213으로 넘어간다. 다음 번호가 기다리고 있다.) # fx: recorder_counter_213
}
(녹음 테이프 상자가 쌓인 좁은 연구실. 음소거된 TV에 자막이 흐른다. "태평양 구조물 47일째".) # scene: lab
(휴대전화가 진동한다. 발신: 국제 공동 대응 위원회.) # sfx: phone_buzz
"윤해원 박사님. 강도현입니다. 내일 아침 7시, 연구실 옥상으로 헬기가 갑니다." # speaker: 도현 (전화)
"국장님, 저는 사라져 가는 말을 기록하는 사람이에요. 외계어를 다뤄 본 적은 없어요." # speaker: 해원
"다뤄 본 사람은 아무도 없습니다. 바벨도 47일째 같은 말만 하고 있고요. 그런데 박사님은 아무도 안 쓰는 말을 마지막 한 사람이 떠날 때까지 붙잡고 있던 사람이잖아요. 지금 필요한 건 그런 사람입니다." # speaker: 도현 (전화)
(해원은 천장까지 쌓인 테이프 상자를 올려다본다.)
* ["가겠습니다."]
    "가겠습니다." # speaker: 해원
* ["…생각해 볼게요."]
    "…생각해 볼게요." # speaker: 해원
    "헬기는 7시에 떠납니다. 생각은 그때까지 하시면 됩니다." # speaker: 도현 (전화)
- -> ch1_arrival


// ─────────────────────────────────────────────
// 장면 1. 도착: 부표 기지
// ─────────────────────────────────────────────
=== ch1_arrival ===
# scene: helicopter
(헬기 창밖, 수평선 위로 거대한 구조물이 보인다. 컵 속의 물이 일정한 리듬으로 떨린다.) # fx: cup_ripple
# scene: helipad
"어서 오세요! 오지안이에요, 인터페이스 담당. 짐 주세요… 아, 녹음기는 직접 드실 거죠? 그럴 줄 알았어요. 기록하시는 분들은 다 그러시더라고요." # speaker: 지안
# scene: corridor
(지안을 따라 복도를 걷는다. 창마다 구조물이 보인다.) # fx: move_tutorial
"여기 사람들은 저걸 '코러스'라고 불러요. 소리가 늘 여러 겹이라서요. 밤에 누우면 침대가 같이 울려요. 일주일이면 익숙해…지는 않고, 그냥 포기하게 돼요." # speaker: 지안
-> corridor_hub

= corridor_hub
* [게시판을 본다]
    // 다회차 힌트 2 (항상) → 엔딩 B "의료동 8호실"
    (게시판에 공지가 붙어 있다. "서정우 박사 휴직. 문의는 의료동으로." 그 아래 작은 쪽지: "의료동 8호실 침대 준비 완료.")
    -> corridor_hub
* [복도 창을 본다]
    "…노래 같아." # speaker: 해원
    -> corridor_hub
* [자판기 앞에 선다]
    (커피 버튼 세 개가 빛난다.)
    ** [블랙]
        ~ coffee_choice = "black"
        (쓴 냄새가 복도에 퍼진다.)
    ** [라떼]
        ~ coffee_choice = "latte"
        (컵이 따뜻하다.)
    ** [안 마신다]
        ~ coffee_choice = "none"
        (손을 거둔다.)
    -- -> corridor_hub
+ [지안을 따라 회의실로 간다]
    -> ch1_briefing


// ─────────────────────────────────────────────
// 장면 2. 브리핑: 바벨의 실패
// ─────────────────────────────────────────────
=== ch1_briefing ===
# scene: briefing_room
(회의실. 도현과 군 연락관이 있다. 대형 화면에 파형이 흐른다.)
"47일입니다. 저 구조물은 아무것도 공격하지 않았고, 아무것도 요구하지 않았습니다. 그냥 울리고 있어요. 바벨을 보여 드리죠." # speaker: 도현
(스피커에서 합성 음성이 나오고 화면에 번역문이 뜬다. "나는 / 너 / 끝 / 나는 나는 나는 / [해석 불가] / 우리 우리 우리 우리") # sfx: babel_voice
"번역 신뢰도 3.2%. 주어를 특정할 수 없습니다. 주어를 특정할 수 없습니다." # speaker: 바벨
"주어를 찾고 있네요. 처음부터 없는 걸." # speaker: 해원
(도현이 처음으로 고개를 돌린다.) "없다고요? 주어 없는 언어가 있습니까?" # speaker: 도현
"지구에도 누가 했는지보다 어떤 상태인지를 먼저 말하는 언어들이 있어요. 아직 모르겠지만, 이 시스템은 모든 문장에 '누가'를 억지로 붙이고 있어요. 그래서 '나'가 계속 반복되는 거예요." # speaker: 해원
"전임자도 같은 말을 했습니다. 그리고 석 달 뒤에…" # speaker: 도현
(도현이 말을 멈춘다.)
"서정우 박사는 지금 의료동에 있습니다. 만나 보시는 게 좋겠어요. 무엇을 피해야 하는지 알게 될 테니까." # speaker: 도현
"하나만 기억해 주세요. 박사님이 번역한 문장은 그대로 80억 명에게 갑니다. 단어 하나가 공황이 될 수 있어요." # speaker: 도현
* ["정확하게 옮기는 게 제 일이에요."]
    ~ briefing_stance = "accurate"
    "정확하게 옮기는 게 제 일이에요." # speaker: 해원
* ["무슨 말씀인지 알아요."]
    ~ briefing_stance = "empathy"
    ~ add_capped(trust, 1, TRUST_MAX)
    "무슨 말씀인지 알아요." # speaker: 해원
* [(대답하지 않고 파형만 본다)]
    ~ briefing_stance = "silent"
    (해원은 대답하지 않고 파형만 본다.)
    "…알겠습니다." # speaker: 도현
- -> ch1_ward


// ─────────────────────────────────────────────
// 장면 3. 의료동: 먼저 간 사람
// ─────────────────────────────────────────────
=== ch1_ward ===
# scene: ward_7
~ jungwoo_visits = jungwoo_visits + 1
(의료동 7호실. 정우는 침대 옆 의자에 앉아 바다를 보고 있다. 손가락이 쉬지 않고 허공에 무언가를 그리고, 손끝을 따라 희미한 푸른빛의 잔상이 남는다.) # fx: jungwoo_light_trail # meet: 정우
"반응은 없으세요. 식사도 겨우 하시고요. 깨어 계신 내내 저렇게 손을 움직이시는데, 저희는 뭔지 몰라요." # speaker: 간호사
-> ward_hub

= ward_hub
* [말을 건다]
    "서정우 박사님. 윤해원이라고 합니다." # speaker: 해원
    (대답은 없다. 그런데 "윤해원"이라는 이름이 나오는 순간, 손이 한 박자 멈춘다.) # fx: jungwoo_hand_pause
    -> ward_hub
* [손을 관찰한다]
    ~ unknown_glyph_001 = true
    (허공의 잔상이 하나의 문양으로 잡힌다. 미해독 울림 \#001.) # fx: glyph_log_add_001
    // 다회차 힌트 3 → 4장 \#001의 두 번째 뜻 "하나가 더 합쳐진다"
    { replay():
        (겹친 두 핵 중 한쪽이 한 박자 늦게 사라진다. 정우의 손끝이 해원 쪽을 향해 있다.)
    }
    -> ward_hub
* [녹음기를 켠다]
    ~ jungwoo_recording = true
    (정우가 중얼거린다. 사람의 목에서 나올 수 없는 두 겹의 화음이다.) # sfx: jungwoo_two_tone
    -> ward_hub
* ->
    (정우가 천천히 고개를 돌려 해원을 본다. 그리고 낮게 울린다.) # fx: glyph_unreadable_001
    (화면에 문양이 선명하게 떠오른다. 아래에 "아직 읽을 수 없음".)
    "…저분이 누굴 쳐다보는 거, 여기 오시고 처음 봐요." # speaker: 간호사
    (나가는 길, 책상 위에 연구 노트가 놓여 있다.)
    ~ note_03 = true
    "흥미롭다. 그들에게는 주어가 없다. 행위자 없이 사건만 있는 세계관이다. '내가 슬프다'가 아니라 '여기에 슬픔이 있다'고 말하는 존재들." # speaker: 연구 노트 3
    -> ch1_first_contact


// ─────────────────────────────────────────────
// 장면 4. 첫 접속 (퍼즐 p01~p04)
// 오답은 퍼즐 화면 안에서 다시 고른다. 튜토리얼이라 게이지 페널티 없음.
// ─────────────────────────────────────────────
=== ch1_first_contact ===
# scene: resonance_room
(공명실. 방 가운데에 의자 하나가 있고, 천장에서 케이블이 내려온다. 지안은 유리창 너머 제어실에 있다.)
"30분 넘으면 제가 끊을 거예요. 정우 박사님 때는 그런 규칙이 없었거든요. …지금은 있어요." # speaker: 지안 (통신)
(접속. 화면이 물속처럼 일렁이고, 소리가 여러 겹으로 갈라진다.) # fx: connect_start

// 퍼즐 1. 첫 울림: [소리] + 자리: 곁
(어둠 속에서 첫 문양이 떠오른다.) # puzzle: p01
{ not in_game():
    -> inky_solved ->
}
(해독했다. 소리가 곁에 닿는다. 제어실에 뭐라고 전할까.)
* [직역: "소리가 곁에 닿는다."]
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    "소리가 곁에 닿는다." # speaker: 해원
* [의역: "우리 말이 들립니까?"]
    ~ add_capped(trust, 1, TRUST_MAX)
    "우리 말이 들립니까?" # speaker: 해원
-

// 퍼즐 2. 여기에 있음: [있음] + 자리: 여기 (선택지 셋 모두 통과)
(두 번째 울림. 닫힌 원 안에 처음 보는 핵이 있다.) # puzzle: p02
{ not in_game():
    -> inky_p02 ->
}
"나인지 우리인지… 이 말에는 그 구분이 없어." # speaker: 해원

// 퍼즐 3. 이름을 보내다: "저는 윤해원입니다." → [있음] + [소리] + 자리: 여기
(입력창에 "저는 윤해원입니다."가 채워져 있다. 보내기를 누른다.) # puzzle: p03
{ not in_game():
    -> inky_solved ->
}
(실제로 보낸 뜻: "여기에 있음과 소리가 있다.")
"이름을 보낼 수가 없어." # speaker: 해원
"괜찮아요. 정우 박사님도 그랬어요. 이름은 안 돼요, 절대." # speaker: 지안 (통신)

// 퍼즐 4. 첫 질문: [다름] + 자리: 곁 + 결: 열림
(금색으로 떨리는 문양이 떠오른다. 끝이 열려 있다.) # puzzle: p04
{ not in_game():
    -> inky_p04 ->
}
{ puzzle_result == "correct":
    ~ add_capped(resonance, 1, RESONANCE_MAX)
- else:
    "…뭔가 빠진 것 같아." # speaker: 해원
}
"질문이야. 우리한테 묻고 있어. 왜 너희는 하나가 아니냐고." # speaker: 해원
(답하려는 순간 화면이 하얗게 꺼진다. 지안이 접속을 끊었다.) # fx: disconnect_white
# fx: nameplate_flicker_once
"30분이에요. …첫 접속인데 엄청 오래 버텼어요. 정우 박사님 이후로 처음이에요." # speaker: 지안
(헤드셋을 벗는다. 손끝이 미세하게 떨린다. 질문에는 아직 답하지 못했다.)
-> ch1_report


// ─────────────────────────────────────────────
// 장면 5. 첫 보고
// ─────────────────────────────────────────────
=== ch1_report ===
# scene: briefing_room
"뭐라고 했습니까?" # speaker: 도현
* [있는 그대로]
    ~ report_style = "as_is"
    "인사를 주고받았고, 그쪽에서 질문을 했어요. 왜 너희는 하나가 아니냐고." # speaker: 해원
    "그걸 위협으로 읽을 사람도 있을 겁니다." # speaker: 도현
* [다듬어서]
    ~ report_style = "polished"
    ~ add_capped(trust, 1, TRUST_MAX)
    "우호적인 첫 인사였어요. 그쪽도 우리에게 관심이 있어요." # speaker: 해원
    { briefing_stance == "accurate":
        (도현이 소리 없이 웃는다.)
        "정확하게 옮기는 게 일이라고 하지 않으셨나요?" # speaker: 도현
    }
    "좋습니다. 그렇게 발표하죠." # speaker: 도현
* [보류]
    ~ report_style = "withheld"
    ~ add_capped(trust, -1, TRUST_MAX)
    "아직 말씀드릴 수 있는 게 없어요." # speaker: 해원
    "내일 아침엔 듣고 싶군요." # speaker: 도현
- "다음 접촉은 사흘 뒤입니다. 그때는 각국 대표가 지켜봅니다." # speaker: 도현
-> evening_hub

= evening_hub
* [7호실에 들른다]
    // 재방문. 대사 없음. 1장 jungwoo_visits 최대 2
    ~ jungwoo_visits = jungwoo_visits + 1
    # scene: ward_7
    (정우가 창문에 손을 대고 서 있다. 해원이 들어와도 돌아보지 않는다.) # fx: jungwoo_hand_on_window
    -> evening_hub
+ [숙소로 간다]
    -> ch1_call


// ─────────────────────────────────────────────
// 장면 6. 아버지와의 통화 (필수)
// ─────────────────────────────────────────────
=== ch1_call ===
# scene: quarters
(숙소. 노트북 영상통화. 요양원 직원이 연결해 준다. 아버지는 낡은 털모자를 쓰고 있고, 뒤 창으로 바다가 보인다. 한참 동안 둘 다 말이 없다.)
"…밥은 먹고 다니냐." # speaker: 아버지
* ["먹고 다녀요."]
    "먹고 다녀요." # speaker: 해원
    "그래. 거르지 마라." # speaker: 아버지
    (침묵.)
* ["아빠는요?"]
    "아빠는요?" # speaker: 해원
    "여긴 반찬이 늘 싱거워." # speaker: 아버지
* ["저 지금 바다 한가운데 있어요."]
    "저 지금 바다 한가운데 있어요." # speaker: 해원
    (오래 침묵.)
    "…밤바다는 조심해야 돼. 불 잘 보고 다녀." # speaker: 아버지
- "여기서도 등대가 보여. 저 불은 아직도 세 번씩 깜빡이더라." # speaker: 아버지
"세 번이요?" # speaker: 해원
"…됐다. 바쁠 텐데." # speaker: 아버지
// 다회차 힌트 4 (항상) → 5장 퍼즐 14 "두 번 길게는 여기 있다, 세 번이면 괜찮다"
(아버지의 손가락이 탁자 위를 두드린다. 두 번 길게, 세 번 짧게. 그리고 멈춘다.) # sfx: father_table_tap
(아버지가 화면 밖으로 손을 뻗는다. 먼저 끊으려는 것이다.)
* [먼저 끊는다]
    ~ father_call_1 = "hung_up"
    (통화가 끝난다.)
* [기다린다]
    ~ father_call_1 = "waited"
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    ~ add_capped(father_bond, 1, 4)
    (아버지의 손이 멈춘다.)
    "…해원아. 거기 바람 차다. 춥지." # speaker: 아버지
    "안 추워요, 아빠. 여긴 따뜻해요." # speaker: 해원
- // 닻 내리기: 통화가 끝나면 화면 구석의 물결 아이콘이 잔잔해진다. 숫자는 보여 주지 않음
~ add_capped(anchor, 2, ANCHOR_MAX)
~ add_capped(resonance, -1, RESONANCE_MAX)
(화면 구석의 물결이 잔잔해진다.) # fx: anchor_ripple_calm
-> ch1_diary


// ─────────────────────────────────────────────
// 장면 7. 밤의 일기
// ─────────────────────────────────────────────
=== ch1_diary ===
# scene: quarters_night
(침대가 낮게 울린다. 일기장을 펼친다.) # fx: diary_open
"오늘 나는 처음으로 그들의 목소리를 들었다." # speaker: 일기
* [에코]
    ~ diary_focus = "echo"
    // 에코라는 이름은 일기에만 쓴다. 소리 내어 부르지 않았으므로 불협화음은 3장으로 미룬다
    "그들은 우리에게 왜 하나가 아니냐고 물었다. 나는 속으로 그것을 에코라고 부르기로 했다." # speaker: 일기
* [정우]
    ~ diary_focus = "jungwoo"
    "정우 박사가 나를 봤다. 무언가를 말했는데 아직 읽을 수 없다." # speaker: 일기
* [아버지]
    ~ diary_focus = "father"
    "아빠가 등대 이야기를 했다. 세 번. 뭔가 기억날 것 같은데 나지 않는다." # speaker: 일기
-
(불을 끄기 전에 손을 들어 본다.) # fx: hand_delay_2f
"…내 손이네." # speaker: 해원
(창밖, 코러스의 빛이 일렁인다. 카메라가 기지를 따라 의료동 7호실 창으로 간다. 정우가 창에 손을 대고 같은 빛을 보고 있다.) # fx: camera_to_ward_window
(낮은 화음 속에 아주 작게 한 음이 더해진다. 해원의 목소리와 같은 높이다.) # sfx: chorus_plus_haewon_tone
1장. 첫 울림 # title: 1장
-> ch2_start


// ─────────────────────────────────────────────
// Inky 테스트용 (게임에서는 in_game()이 true라서 지나감)
// ─────────────────────────────────────────────
=== inky_solved ===
~ puzzle_result = "solved"
->->

=== inky_p02 ===
[Inky 테스트] 퍼즐 2에서 고른 해독
+ [나는 여기 있다]
    ~ puzzle_result = "i"
+ [우리는 여기 있다]
    ~ puzzle_result = "we"
+ [여기에 있음이 있다]
    ~ puzzle_result = "exists"
- ->->

=== inky_p04 ===
[Inky 테스트] 퍼즐 4 결과
+ [정답: 곁은 왜 다른가?]
    ~ puzzle_result = "correct"
+ [부분 정답: 곁은 다르다]
    ~ puzzle_result = "partial"
- ->->


// ═════════════════════════════════════════════
// ch2.ink
// ═════════════════════════════════════════════

// ═════════════════════════════════════════════
// 2장. 첫 협상
// 원본: 설정 바이블 「2장 시나리오」 탭. 장면 0~7, 퍼즐 p05·p06 + 협상 메시지 해독(ch2_message).
//
// 게이지 변화 (2장 예산: 신뢰 -3~+3, 공명도 -2~+3, 닻 +2~+3)
//   신뢰   직역 -2(1장 보고를 다듬었으면 -3) / 순화 +1(1장 보고를 보류했으면 0) / 왜곡 +3 / 시간 초과 -2
//   공명도 p05·p06 정답 각 +1 / 직역 +2 / 왜곡·시간 초과 -1 / 아버지 통화 -1
//   닻     아버지 통화 +2 / 이름을 다시 말해 주기 +1
//
// "공명도 누적 +2 이상" = resonance >= 2 (1장부터 더한 값)
// 10초 제한 선택: 숨은 선택지에 # timeout: 10 태그를 붙인다.
//   게임은 그 선택지를 숨기고, 10초가 지나면 그것을 고른다. Inky에서는 그냥 보인다.
// ═════════════════════════════════════════════

// 2장 플래그
VAR first_answer = ""        // "different" / "scattered" / "negation"
VAR greeting_form = ""       // "negation" / "wish"
VAR asked_bracelet = false
VAR ch2_translation = ""     // "literal" / "softened" / "distorted" / "timeout"
VAR babel_spoke = false
VAR first_slip = false
VAR unknown_glyph_002 = false
VAR father_call_2 = ""       // "said_name" / "let_go"


// ─────────────────────────────────────────────
// 장면 0. 꿈 (1장 diary_focus에 따라)
// ─────────────────────────────────────────────
=== ch2_start ===
~ chapter = 2
# scene: dream
{ diary_focus:
- "jungwoo": -> dream_jungwoo
- "father": -> dream_father
- else: -> dream_echo
}

= dream_echo
(물속. 수많은 목소리가 해원을 부르는데, 이름이 없다. 모두 "여기"라고만 부른다.) # fx: dream_underwater
* [목소리 쪽으로 헤엄친다]
    (가까워질수록 화면 가장자리가 흐려진다.) # fx: edge_blur
- -> wake

= dream_jungwoo
(7호실. 정우가 허공에 문양을 그린다.) # fx: dream_jungwoo
* [정우의 획을 따라 그린다]
    (다 그리고 나니, 해원의 손과 정우의 손이 같은 자리에 겹쳐 있다.) # fx: hands_overlap
- -> wake

= dream_father
(어린 해원이 등대 위에 있다.) # fx: dream_lighthouse
"불이 몇 번 깜빡이냐?" # speaker: 아버지
* [깜빡임을 센다]
    (하나. 둘. 숫자가 흐려지더니 "둘"과 "셋" 사이에서 멈춘다.) # fx: count_blur
- -> wake

= wake
(수면 위로 떠오르는 느낌과 함께 깬다. 침대가 울리고 있다. 잠시 여기가 어디인지 모르겠다.) # scene: quarters
"…부표. 기지. 나는 윤해원." # speaker: 해원
-> ch2_morning


// ─────────────────────────────────────────────
// 장면 1. 사흘 뒤 아침
// ─────────────────────────────────────────────
=== ch2_morning ===
# scene: cafeteria
(기지 식당. 사흘 사이 사람이 두 배로 늘었다. 각국 대표단, 통역관, 군복. TV는 해안 도시의 시위를 비춘다.)
(한쪽 피켓에는 "그들을 돌려보내라", 다른 쪽에는 "우리도 하나가 되고 싶다"고 쓰여 있다.)
(지안이 컵을 내민다.)
{ coffee_choice:
- "latte":
    "라떼 맞죠? 우유 거품 많이. 제가 이런 건 기억해요." # speaker: 지안
- "none":
    "커피 안 마시는 거 알아요. 그래도 따뜻한 거 하나는 드세요." # speaker: 지안
- else:
    "오늘도 커피 블랙? 한결같네요, 해원 씨." # speaker: 지안
}
"오늘 저쪽에 대표단만 열두 나라예요. 박사님 한 마디가 생중계로 나간대요. …부담 주려는 건 아니고요." # speaker: 지안
"부담 주려는 거잖아요." # speaker: 해원
(지안이 웃는다.) "네, 맞아요." # speaker: 지안
(복도 창밖, 수평선에 군함 세 척이 새로 보인다.) # scene: corridor
-> ch2_second_contact


// ─────────────────────────────────────────────
// 장면 2. 두 번째 접속 (에코에게 답하기, p05, p06)
// ─────────────────────────────────────────────
=== ch2_second_contact ===
# scene: resonance_room
"이번 접속은 기록 안 남겨요. 연습이라고 생각하세요. 30분 규칙은 그대로고요." # speaker: 지안 (통신)
(접속. 에코의 문양이 사흘 전과 똑같은 자리에 멈춰 있다. [다름] + 곁 + 열림. 기다리고 있었던 것처럼.) # fx: connect_start
"아직… 기다리고 있었어?" # speaker: 해원
(왜 너희는 하나가 아닌가. 정답이 없는 질문이다. 조각을 골라 답을 만든다.)
* [다름 + 여기 + 머무름: "우리는 원래 다르게 산다"]
    ~ first_answer = "different"
    (울림이 길게 이어진다. 호기심.) # sfx: echo_curious # learn: Different Here Stay = 우리는 원래 다르게 산다
* [흩어짐 + 여기 + 돌아옴: "우리는 오래전부터 나뉘어 있었다"]
    ~ first_answer = "scattered"
    (낮고 부드러운 화음. 연민.) # sfx: echo_pity # learn: Scatter Here Return = 우리는 오래전부터 나뉘어 있었다
* [같음 + 고요 + 여기: "우리는 같지 않다"]
    ~ first_answer = "negation"
    (잠깐 울림이 멈춘다. 혼란.) # sfx: echo_confused # learn: Same Silence Here = 우리는 같지 않다
- "맞게 말한 건지 모르겠다. 사람한테도 설명 못 해 본 질문이니까." # speaker: 해원

// 퍼즐 5. 흐름: [빛] + 곁 + 흐름: 다가옴
(새 문양. 테두리 바깥에 곡선 화살이 안으로 휘어 든다.) # puzzle: p05
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    (화면 가장자리가 밝아지며 짧은 환상이 지나간다.) # fx: vision_fading_lights
    (어두운 바다. 수없이 많은 빛이 하나로 겹쳐 있다. 그중 가장자리 빛들이 하나씩 어두워진다.)
- else:
    "…아니, 방향이 반대였나." # speaker: 해원
}

// 퍼즐 6. 세기: [물] + 모두 + 세기 1 / 세기 4
(두 울림이 나란히 떠오른다. 같은 문양인데, 바깥 고리 수가 다르다.) # puzzle: p06
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ add_capped(resonance, 1, RESONANCE_MAX)
}
(세기 4의 울림이 지나가자 화면 전체가 떨린다.) # fx: intensity4_shake
"방금 기지 전체가 흔들렸어요. 세기 4는… 그쪽에서도 큰 말인가 봐요." # speaker: 지안 (통신)
-> ch2_pre_meeting


// ─────────────────────────────────────────────
// 장면 3. 사전 회의
// ─────────────────────────────────────────────
=== ch2_pre_meeting ===
# scene: dohyun_office
(도현의 사무실. 작고 정리된 방. 책상 위에 서류 더미와 식은 커피.)
"오늘 박사님이 하실 일은 두 가지입니다. 우리 인사를 전하고, 저쪽 대답을 옮기는 것. 옮긴 문장은 그 자리에서 생중계로 나갑니다. 검토할 시간은 없어요." # speaker: 도현
{ briefing_stance:
- "accurate":
    "정확하게 옮기는 게 일이라고 하셨죠. 오늘은 정확함이 사람을 죽일 수도 있어요." # speaker: 도현
- "empathy":
    "박사님은 이해하실 거라고 믿습니다." # speaker: 도현
- else:
    "지난번에 대답을 안 하셨죠. 이번에는 들어야겠습니다." # speaker: 도현
}
{ report_style:
- "polished":
    "우호적인 첫 인사였다고 발표했습니다. 세상은 지금 기대하고 있어요." # speaker: 도현
- "withheld":
    "아무 발표도 없으니 소문만 돌아요. 오늘은 무언가 말해야 합니다." # speaker: 도현
- else:
    "질문을 했다는 보고, 아직 발표 안 했습니다. 사람들은 아무것도 모릅니다." # speaker: 도현
}
(도현이 서류를 넘기는데 소매가 걷힌다. 손목에 낡은 실 팔찌가 보인다. 정장과 어울리지 않는다.)
* [팔찌에 대해 묻는다]
    ~ asked_bracelet = true
    "딸이 만들어 준 겁니다. 열 살 때." # speaker: 도현
    (잠깐 멈춘다.)
    "그 애는 지금 저 구조물에서 제일 가까운 도시에 삽니다." # speaker: 도현
* [묻지 않는다]
- "한 가지만 더. 박사님이 10초 안에 아무 말도 안 하면, 바벨이 대신 번역합니다. 위원회 규칙이에요. 침묵은 허용되지 않습니다." # speaker: 도현
-> ch2_negotiation


// ─────────────────────────────────────────────
// 장면 4. 첫 공식 협상
// ─────────────────────────────────────────────
=== ch2_negotiation ===
# scene: resonance_room_live
(공명실. 유리창 너머 제어실에 지안과 도현이 있다. 벽면 화면에 열두 나라 대표단의 얼굴이 나란히 떠 있다. 구석에 빨간 "생중계" 표시.)

// 파트 A. 인사 보내기
(위원회가 쓴 인사문: "인류는 평화를 원하며, 여러분을 환영합니다.")
("인류"에 빨간 밑줄이 그어진다. 집단의 이름도 옮길 수 없다. 자리 "여기"로 바꾼다.) # fx: underline_untranslatable
("환영합니다"는 [닿음] + [따뜻함] 조각으로 미리 주어져 있다. "평화를 원한다"를 조립한다.)
* [부숨 + 고요 + 여기: "여기에 부숨이 없다"]
    ~ greeting_form = "negation"
    (맑고 짧은 응답. 확인했다는 느낌이다.) # sfx: echo_ack # learn: Break Silence Here = 여기에 부숨이 없다
* [따뜻함 + 구함 + 여기: "여기가 따뜻함을 구한다"]
    ~ greeting_form = "wish"
    (부드러운 화음. 조금 더 길다.) # sfx: echo_soft # learn: Warmth Seek Here = 여기가 따뜻함을 구한다
-

// 파트 B. 코러스의 답
(기지 전체가 흔들린다. 세기 4. 대표단 화면 속 얼굴들이 동시에 굳는다.) # fx: intensity4_shake
(문양이 붉게, 날카롭게 떨린다.) # puzzle: ch2_message
{ not in_game():
    -> inky_solved ->
}
"…떨림이 날카로워. 아파하는 것 같아." # speaker: 해원
// 다회차 힌트 6 → 4장 "그건 구조 요청이었어", 5장 최종 울림의 두 겹 결
{ replay():
    (날카로운 붉은 떨림 아래, 아주 작게 푸른 떨림이 하나 더 겹쳐 있다. 바람의 결이다. 아무도 그쪽을 보지 않는다.) # fx: hidden_wish_tone
}
{ resonance >= 2:
    "아니야, 이건… 도와달라는 거야." # speaker: 해원
}
(화면 구석에 10초 카운트. 대표단의 웅성거림이 점점 커진다. 유리창 너머 도현이 해원을 본다. 지안은 헤드폰을 손으로 누르고 있다.) # fx: countdown_10
* [직역: "끝이 모두에게 다가온다."]
    ~ ch2_translation = "literal"
    ~ add_capped(resonance, 2, RESONANCE_MAX)
    { report_style == "polished":
        ~ add_capped(trust, -3, TRUST_MAX)
    - else:
        ~ add_capped(trust, -2, TRUST_MAX)
    }
    "끝이 모두에게 다가온다." # speaker: 해원
    (정적.)
    "경보 단계 2로 상향." # speaker: 군 연락관
    (부드러운 화음. 전해졌다는 안도가 울린다.) # sfx: echo_relief
    "…정확하군요. 이제 그 정확함을 수습하는 건 제 일입니다." # speaker: 도현
* [순화: "변화의 시기가 다가오고 있다."]
    ~ ch2_translation = "softened"
    { report_style != "withheld":
        ~ add_capped(trust, 1, TRUST_MAX)
    }
    "변화의 시기가 다가오고 있다." # speaker: 해원
    (웅성거림. 안도와 의심이 섞인다.)
    (짧은 [고요].) # sfx: echo_silence
    "…전해지지 않았어." # speaker: 해원
    "잘하셨습니다. 시간을 벌었어요." # speaker: 도현
* [왜곡: "우리는 평화를 위해 왔다."]
    ~ ch2_translation = "distorted"
    ~ add_capped(trust, 3, TRUST_MAX)
    ~ add_capped(resonance, -1, RESONANCE_MAX)
    ~ add_capped(distortion_count, 1, 3)
    "우리는 평화를 위해 왔다." # speaker: 해원
    (박수. 대표 몇이 일어선다.) # sfx: applause
    (같은 울림이 세기 4로 한 번 더 온다. 해원만 듣는다.) # fx: intensity4_shake_private
    (작게) "고맙습니다." # speaker: 도현
    (도현이 눈을 피한다.)
* [(시간 초과) # timeout: 10]
    ~ ch2_translation = "timeout"
    ~ add_capped(trust, -2, TRUST_MAX)
    ~ add_capped(resonance, -1, RESONANCE_MAX)
    ~ babel_spoke = true
    ~ add_capped(refusal_count, 1, 3)
    "나는 끝. 모두 끝. 나는 온다." # speaker: 바벨
    (공황.) # sfx: dissonance
    "경보 단계 3." # speaker: 군 연락관
    "그래서 침묵은 허용되지 않는다고 말씀드렸죠." # speaker: 도현
    "…아무 말도 못 했어." # speaker: 해원
- -> ch2_aftermath


// ─────────────────────────────────────────────
// 장면 5. 여파
// ─────────────────────────────────────────────
=== ch2_aftermath ===
# scene: corridor
// 다회차 힌트 5 (항상) → 3장 은서, 5장 해안, 엔딩 D-1
(복도 TV 아래쪽 자막: "해안 어민들 '구조물 근처로 물고기 떼 몰려'… 해양생물학자 '바다가 노래하는 것 같다'")
{ ch2_translation:
- "literal":
    (복도 TV. 해안 도시의 대피 행렬, 증시 폭락. 헤드라인: "종말 선언".) # fx: news_literal
- "softened":
    (복도 TV. "변화란 무엇인가" 토론 패널. 해석이 엇갈린다.) # fx: news_softened
- "distorted":
    (복도 TV. 축하 집회. 헤드라인: "인류의 첫 친구". 화면에 해원의 사진이 있다.) # fx: news_distorted
- else:
    (복도 TV. 공황. "번역가는 왜 침묵했나".) # fx: news_timeout
}
# scene: resonance_room
"괜찮아요? 아까 그 순간에 어땠어요?" # speaker: 지안
{ resonance >= 2:
    ~ first_slip = true
    "두려움이 여기 있었어요." # speaker: 해원
    (지안이 잠깐 멈춘다.)
    "…방금 '여기'라고 했어요. 알아요?" # speaker: 지안
- else:
    "무서웠어요." # speaker: 해원
    "저도요." # speaker: 지안
}
* [의료동에 들른다]
    ~ jungwoo_visits = jungwoo_visits + 1
    ~ unknown_glyph_002 = true
    # scene: ward_7
    "협상 시간에 정우 박사님이 처음으로 일어나셨어요. 창에 손을 대고… 소리를 내셨어요. 아주 크게." # speaker: 간호사
    (기록 영상을 본다. 코러스가 울린 시각과 정확히 같다. 정우의 울림이 문양으로 잡힌다. 미해독 울림 \#002.) # fx: glyph_log_add_002
    "끝이… 여기로 다가온다? 모두가 아니라, 여기." # speaker: 해원
* [숙소로 간다]
- -> ch2_call


// ─────────────────────────────────────────────
// 장면 6. 아버지와의 두 번째 통화 (필수)
// ─────────────────────────────────────────────
=== ch2_call ===
# scene: quarters
(영상통화. 아버지가 화면을 한참 본다.)
"해… 해원이. 그래, 해원이지." # speaker: 아버지
{ father_call_1 == "waited":
    (사흘 전에는 망설임 없이 불렀는데.) # speaker: 해원 (속마음)
}
* [이름을 다시 말해 준다]
    ~ father_call_2 = "said_name"
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    ~ add_capped(father_bond, 1, 4)
    "해원이에요, 아빠." # speaker: 해원
    (아버지가 천천히 따라 한다.) "…해원이." # speaker: 아버지
* [넘어간다]
    ~ father_call_2 = "let_go"
    "네, 저예요." # speaker: 해원
- "거기서도 불 보이냐?" # speaker: 아버지
~ saw_three_flashes = true
(창밖을 본다. 코러스의 빛이 일렁이다가, 세 번 깜빡인다.) # fx: chorus_three_flashes
"…세 번." # speaker: 해원
// 다회차 힌트 7 → 4장 "두 번 길게는 여기 있다는 거야", 엔딩 E 마지막 장면
{ replay():
    (빛이 한 번 더 깜빡인다. 이번에는 두 번, 길게. 해원은 그것까지 세지 못한다.) # fx: chorus_two_long
}
(대답이 없다. 아버지는 졸고 있다. 직원이 화면을 가리며 통화를 끝낸다.)
~ add_capped(anchor, 2, ANCHOR_MAX)
~ add_capped(resonance, -1, RESONANCE_MAX)
(화면 구석의 물결이 잔잔해진다.) # fx: anchor_ripple_calm
-> ch2_diary


// ─────────────────────────────────────────────
// 장면 7. 밤의 일기
// ─────────────────────────────────────────────
=== ch2_diary ===
# scene: quarters_night
(일기장을 펼친다.) # fx: diary_open
{ resonance >= 2:
    "오늘 나는 처음으로 곁에 말을 건넸다." # speaker: 일기
- else:
    "오늘 나는 처음으로 그들에게 말을 건넸다." # speaker: 일기
}
{ ch2_translation:
- "literal":
    "나는 들은 그대로 말했다. 그게 옳았는지는 모르겠다." # speaker: 일기
- "softened":
    "나는 말을 조금 둥글게 깎았다." # speaker: 일기
- "distorted":
    "나는 거짓말을 했다. 아무도 모른다. 나만 안다." # speaker: 일기
- else:
    "나는 아무 말도 하지 못했다. 기계가 대신 말했다." # speaker: 일기
}
(불을 끈다. 카메라가 의료동 7호실 창으로 간다.) # fx: camera_to_ward_window
(코러스의 빛이 세 번 깜빡이고, 정우가 유리창을 손가락으로 세 번 두드린다.) # sfx: glass_tap_3
2장. 첫 협상 # title: 2장
-> ch3_start


// ─────────────────────────────────────────────
// Inky 테스트용
// ─────────────────────────────────────────────
=== inky_hit_or_miss ===
[Inky 테스트] 퍼즐 결과
+ [정답]
    ~ puzzle_result = "correct"
+ [오답]
    ~ puzzle_result = "missed"
- ->->


// ═════════════════════════════════════════════
// ch3.ink
// ═════════════════════════════════════════════

// ═════════════════════════════════════════════
// 3장. 균열
// 원본: 설정 바이블 「3장 시나리오」 탭. 장면 0~8.
// 퍼즐: p07(부정), p08a~e(다섯 가지 결), p09a~c(거짓 탐지)
//
// 게이지 변화 (3장 예산: 신뢰 -3~+3, 공명도 -2~+4, 닻 +2~+4)
//   신뢰   사고 책임 -1(2장 직역·시간 초과) / 직역 -1(babel_exposed면 0) / 순화 +1 / 왜곡 +2 / 거부·시간 초과 -2 / 갑판 공감 +1
//   공명도 p08 다섯 개 모두 정답 +1 / 이름 질문 "인정" +1 / 접속 연장 +1 / p09 세 줄 모두 정답 +1 / 직역 +1
//          왜곡 -1 / 아버지 통화 -1
//   닻     아버지 통화 +2 / 곁에 맞춰 주기 +1 / 지안 이름 +1
//
// 장면 7의 자아 판정은 장면 6(통화)까지 반영된 값으로 한다. 순서상 자연히 그렇게 된다.
// 장면 7 갈래: 자아 13 이상 / 11~12 / 10 이하(이름 부르기). 처음엔 8 이하였으나
//   3장 시점 자아의 최솟값이 8이라 거의 닿지 않아 10 이하로 낮춤 (2026-12-08).
// 이름 입력: 줄에 # input: jian_name 태그. 게임은 입력창을 띄우고 멈추며, 입력한 글자는 input_text로 돌아온다.
// 15초 제한 선택: 숨은 선택지에 # timeout: 15
// 본문에 "#001"처럼 #을 쓸 때는 \# 로 적는다 (안 그러면 태그가 됨).
// ═════════════════════════════════════════════

// 3장 플래그
VAR note_04 = false
VAR note_05 = false
VAR note_06 = false
VAR note_07 = false
VAR called_echo = false
VAR name_answer = ""         // "admit" / "deny" / "silent"
VAR overstay_count = 0       // 4·5장에서도 쌓임
VAR babel_exposed = false
VAR ch3_translation = ""     // "literal" / "softened" / "distorted" / "refused" / "timeout"
VAR father_call_3 = ""       // "played_along" / "asked_to_know"
VAR jian_name_asked = false  // 지안의 이름 부르기는 3장과 4장 중 한 번만

// 퍼즐 8·9 정답 수. temp로 두면 Inky 테스트 터널에서 돌아올 때 오류가 나서 VAR로 둠
VAR tones_right = 0
VAR lines_right = 0


// ─────────────────────────────────────────────
// 장면 0. 사고 (2장 번역 선택에 따라 원인만 다름)
// ─────────────────────────────────────────────
=== ch3_start ===
~ chapter = 3
# scene: black
(검은 화면. 무전 잡음.) # sfx: radio_static
(해군 함정 한라함의 함교 카메라 영상. 수평선 위 코러스의 구조물이 점점 커진다.) # scene: sea_hanla
"거리 1.2킬로미터. 계속 접근한다." # speaker: 함장 (무전)
{ ch2_translation:
- "literal":
    (경보 단계 2. 경계 순찰 범위를 좁히던 중이었다.)
    "종말 선언 일주일, 해군 경계 강화" # speaker: 뉴스 자막
- "softened":
    ("변화"의 정체를 확인하려는 조사 접근이었다.)
    "변화의 시기, 직접 확인한다" # speaker: 뉴스 자막
- "distorted":
    ("인류의 첫 친구"를 향한 친선 항해였다. 갑판에 꽃다발이 놓여 있다.)
    "평화의 배, 구조물로 출항" # speaker: 뉴스 자막
- else:
    (경보 단계 3. 무장 접근이었다.)
    "침묵한 번역가, 군이 나선다" # speaker: 뉴스 자막
}
(1킬로미터 선을 넘는 순간 바다 표면이 진동한다.) # fx: intensity4_shake
(함교의 계기판이 한꺼번에 꺼지고, 승조원 몇이 갑판에 쓰러진다. 화면이 끊긴다.) # scene: black
"한라함 승조원 3명 부상. 전자 장비 전면 마비." # speaker: 뉴스 자막
{ ch2_translation == "literal" || ch2_translation == "timeout":
    ~ add_capped(trust, -1, TRUST_MAX)
    (경보 단계 상향이 사고 원인으로 지목된다.) # fx: trust_down
}
{ ch2_translation == "distorted":
    (해원만 아는 사실이 하나 더 있다. 협상 날, 코러스가 해원에게만 한 번 더 보낸 울림. 그건 이 배를 향한 것이었다.)
}
-> ch3_emergency


// ─────────────────────────────────────────────
// 장면 1. 긴급 회의
// ─────────────────────────────────────────────
=== ch3_emergency ===
# scene: briefing_room
(회의실. 도현, 군 연락관 한 소령, 각국 대표 화상 연결. 대형 화면에 바벨의 자동 번역 기록이 떠 있다.)
"사고 순간 바벨이 잡은 울림입니다. '우리는 공격한다.' '너희에게 공포가 온다.' 이걸 달리 읽을 방법이 있습니까?" # speaker: 한 소령
"번역 신뢰도 41.7%. 주어를 추정하여 삽입했습니다." # speaker: 바벨
"주어를 추정했다고요. …원문을 봐야 해요. 문양 그대로." # speaker: 해원
"하루 드리겠습니다. 내일 오후 대표단 회의에서 박사님 판단을 생중계로 발표합니다." # speaker: 도현
(나가며) "하루면 배 한 척이 더 다가갑니다." # speaker: 한 소령
(회의실을 나서는데, 복도 끝에서 간호사가 해원을 부른다.) # scene: corridor
"정우 박사님 방에서 노트가 더 나왔어요. 침대 밑에서요." # speaker: 간호사
-> ch3_notes


// ─────────────────────────────────────────────
// 장면 2. 정우의 노트 (노트 4~7, p07, 미해독 #001·#002)
// ─────────────────────────────────────────────
=== ch3_notes ===
# scene: ward_7
~ jungwoo_visits = jungwoo_visits + 1
(의료동 7호실. 정우는 오늘도 창가에 앉아 있다. 사고 이후로 손가락이 더 빨리 움직인다.)
~ note_04 = true
"그들에게는 '아니다'가 없다. 고요를 겹쳐서, 그 일이 비어 있다고 울린다. 없음으로 부정한다. 아름답다." # speaker: 연구 노트 4
~ note_05 = true
"오늘 회의에서 '제가'라고 말하려다 '여기가'라고 했다. 아무도 못 들었다. 다행이다. 다행인가?" # speaker: 연구 노트 5
~ note_06 = true
"접속을 늘렸다. 60분. 90분. 그들은 아프다. 붉은 떨림. 왜 아무도 듣지 않지. 왜 나만 듣지." # speaker: 연구 노트 6
~ note_07 = true
"___는 서정우다. ___는 서정우였다. 여기는" # speaker: 연구 노트 7
(그 뒤로는 문양만 가득하다. 빈칸을 손가락으로 쓸어 본다. "나"를 썼다 지운 자국이 남아 있다.) # fx: note_erased_i
// 다회차 힌트 8 (항상) → 5장 정우의 마지막 말 "돌아갈 수 있을 때 돌아가"
(쪽 맨 아래 구석에 한글이 두 글자 있다. "돌아". 그다음은 쓰다 만 획이다.)

// 퍼즐 7. 없음으로 말하기: A [끝남] + 여기 / B [끝남] + [고요] + 여기
(노트 4의 여백에 두 문양이 나란히 그려져 있다. 하나에만 반투명한 받침이 겹쳐 있다.) # puzzle: p07
{ not in_game():
    -> inky_solved ->
}
"고요가 겹치면… 그 일이 비어 있다는 뜻. '아니다'를 이렇게 말하는구나." # speaker: 해원

// 미해독 울림 해독
(노트 6 여백의 메모: "붉은 떨림 = 아픔, 회색 느린 떨림 = 짐작".) # fx: glyph_log_decode
{ unknown_glyph_002:
    (미해독 울림 \#002. 끝남, 여기, 다가옴, 결: 아픔.)
    "\#002는… 여기가 끝나 간다. 아프다." # speaker: 해원 # learn: End Here Approach Pain
    "자기 이야기였어. 정우 박사님은 자기가 끝나 가고 있다고 말하고 있었어." # speaker: 해원
}
{ unknown_glyph_001:
    (미해독 울림 \#001. 있음과 모임의 겹침, 여기, 다가옴, 세기 1, 결: 흐림.)
    "\#001은… 여기에 하나가 더 오는 것 같다." # speaker: 해원 # learn: Exist Gather Here Approach 1 Cloudy
    "그럼 '하나'는 누구지." # speaker: 해원
    (정우를 본다. 정우는 해원을 보고 있다.)
}
(나가려는데 정우가 유리창에 입김을 불고, 손가락으로 세 번 두드린다.) # sfx: glass_tap_3
-> ch3_third_contact


// ─────────────────────────────────────────────
// 장면 3. 세 번째 접속 (p08, 에코의 이름, 에코의 질문, 접속 연장)
// ─────────────────────────────────────────────
=== ch3_third_contact ===
# scene: resonance_room
"오늘은 기록 남겨요. 원문이 필요하다면서요. 30분이에요, 해원 씨." # speaker: 지안 (통신)
(접속. 에코의 일렁임이 지난번보다 한 줄기 더 또렷하다.) # fx: connect_start
// 다회차 힌트 9 → 4·5장 해원의 윤곽을 닮아 가는 에코
{ replay():
    (일렁임의 가장자리가 잠깐 사람의 어깨 선을 그렸다가 흩어진다.) # fx: echo_silhouette_flash
}
{ first_answer:
- "scattered":
    (흩어짐과 떨림, 곁. 사고를 걱정하는 연민이 먼저 닿는다.) # sfx: echo_pity
- "negation":
    (같음과 고요, 곁, 결: 흐림. 거리를 두는 경계다.) # sfx: echo_wary
- else:
    (다름, 곁, 결: 열림. 다시 만나 반가운 호기심.) # sfx: echo_curious
}

// 퍼즐 8. 다섯 가지 결: [닿음] + 곁, 결만 바꾸어 다섯 번
~ tones_right = 0
(같은 울림이 다섯 번 울린다. 핵도 자리도 같은데, 색과 떨림이 매번 다르다.)
(첫 번째. 흰색, 멈춰서 또렷하다.) # puzzle: p08a
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ tones_right = tones_right + 1
}
(두 번째. 회색, 옅어졌다 짙어진다.) # puzzle: p08b
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ tones_right = tones_right + 1
}
(세 번째. 푸른색, 둥실 떠오른다.) # puzzle: p08c
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ tones_right = tones_right + 1
}
(네 번째. 금색, 떨다가 뚝 멈춘다.) # puzzle: p08d
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ tones_right = tones_right + 1
}
(다섯 번째. 붉은색, 날카롭게 움찔한다.) # puzzle: p08e
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ tones_right = tones_right + 1
    "곁에 닿는 것이… 아프다." # speaker: 해원
    (에코가 사고 순간의 기억을 조각으로 보여 준다. 다가오는 배의 그림자. 그리고 여러 겹의 두려움.) # fx: vision_ship_shadow
}
{ tones_right == 5:
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    "같은 말인데 다섯 가지 말이었어." # speaker: 해원
- else:
    "…색이 다 비슷해 보여. 아직은." # speaker: 해원
}

// 에코의 이름
(일렁임이 조금 더 가까이 온다. 일기에만 쓰던 이름이 입안에 맴돈다.)
* ["에코"라고 소리 내어 부른다]
    ~ called_echo = true
    "…에코." # speaker: 해원
    (화면이 갈라지고 흩어짐과 부숨의 불협화음이 세기 4로 터진다. 에코의 빛이 움츠러든다.) # fx: intensity4_shake
    (코끝이 뜨겁다. 손등으로 훔치자 붉은 것이 묻어난다.)
    "해원 씨! 방금 뭐 했어요? 수치가 튀었어요." # speaker: 지안 (통신)
* [부르지 않는다]
    "해원 씨, 15분 남았어요." # speaker: 지안 (통신)
    (그 이름이 인터페이스를 타고 들어가, 똑같은 불협화음이 세기 4로 터진다.) # fx: intensity4_shake
    "…이름이었어. 지안 씨가 내 이름을 불러서." # speaker: 해원
-
// 다회차 힌트 10 → 5장 강제 판정 2 "이름이 불협화음으로 찢고, 그 틈으로 글자가 돌아온다"
{ replay():
    (불협화음이 지나간 자리에서, 대화창의 글자들이 한순간 유난히 또렷해진다.) # fx: text_sharpen
}
(이름이 닿을 때마다 에코는 아팠다. 정우 박사님이 "윤해원"에서 손을 멈춘 이유. "이름은 안 돼요"라던 지안의 말.)

// 에코의 질문: [소리] + [흩어짐] + 곁 + 결: 열림
(소리와 흩어짐, 곁, 결: 열림. 에코가 묻는다.)
(이름은 왜 흩어짐의 울림인가? 아프지 않은가? 정답이 없는 질문이다. 조각을 골라 답을 만든다.)
* [흩어짐 + 떨림 + 여기 + 맑음, 이어서 지킴 + 여기: "여기도 아프다. 그래도 그 아픔이 여기를 지킨다"]
    ~ name_answer = "admit"
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    (긴 침묵. 그리고 앎과 고요, 결: 흐림.) # sfx: echo_long_silence # learn: Scatter Tremble Here Clear / Guard Here = 여기도 아프다. 그래도 그 아픔이 여기를 지킨다 # learn: Know Silence Here Cloudy = 모르겠다. 그런데 듣고 싶다
    "모르겠다. 그런데 듣고 싶다… 라고." # speaker: 해원
* [흩어짐 + 고요 + 여기: "아프지 않다"]
    ~ name_answer = "deny"
    (보내는 순간 결이 저절로 회색으로 흐려진다. 아프다는 걸 알고 있으니까.) # fx: tone_turns_cloudy # learn: Scatter Silence Here Cloudy = 아프지 않다
    (같음과 고요. 같지 않다. 에코는 거짓을 알아챘다.) # sfx: echo_confused
* [보내지 않는다]
    ~ name_answer = "silent"
    (에코가 같은 질문을 세기 1로 한 번 더 울리고, 기다린다.) # sfx: echo_soft
-

// 접속 연장
"30분이에요. 끊을게요." # speaker: 지안 (통신)
* ["5분만 더."]
    ~ overstay_count = overstay_count + 1
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    "…정우 박사님도 그렇게 말했어요." # speaker: 지안 (통신)
    (에코가 구조물의 가장자리를 보여 준다. 빛 몇 개가 꺼져 있다. 협상 날의 환상보다 또렷하다.) # fx: vision_edge_lights_out
* [접속을 끝낸다]
-
(헤드셋을 벗는다. 손끝 떨림이 지난번보다 오래 이어진다.) # fx: hand_tremor
-> ch3_rehearing


// ─────────────────────────────────────────────
// 장면 4. 재회의 (p09 거짓 탐지, 3장 번역 선택)
// ─────────────────────────────────────────────
=== ch3_rehearing ===
# scene: resonance_room_live
(회의실. 구석에 빨간 "생중계" 표시. 한 소령, 도현, 대표단. 해원 앞에 사고 순간의 원문 문양 세 개가 놓인다.)
(바벨의 번역 세 줄. 원문과 하나씩 맞춰 본다.)

// 퍼즐 9. 거짓 탐지
~ lines_right = 0
(첫째 줄. 바벨: "우리는 공격한다.") # puzzle: p09a
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ lines_right = lines_right + 1
}
(둘째 줄. 바벨: "너희에게 공포가 온다.") # puzzle: p09b
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ lines_right = lines_right + 1
}
(셋째 줄. 바벨: "배가 다가온다.") # puzzle: p09c
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ lines_right = lines_right + 1
}
{ lines_right == 3:
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    ~ babel_exposed = true
    "공격한다는 말이 아니었어요. 반대예요. '해치지 않는다'고 했고, 무서워했어요. 배가 다가오니까." # speaker: 해원
    "무서우면 배를 멈춰 세웁니까? 승조원 셋이 다쳤어요." # speaker: 한 소령
- else:
    "바벨이 뭔가 빠뜨렸어요. 그건 확실해요. 그런데…" # speaker: 해원
    "그런데, 뭡니까? 확실한 걸 말해 주세요." # speaker: 한 소령
}

// 3장 번역 선택: 사고를 어떻게 설명할까 (15초)
(화면 구석에 15초. 지난번보다 5초 길다. 대신 대표단 전원이 해원의 입만 본다.) # fx: countdown_15
* [직역: "그들은 우리가 공격하는 줄 알았습니다. 확실하지 않았고, 두려웠습니다."]
    ~ ch3_translation = "literal"
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    { not babel_exposed:
        ~ add_capped(trust, -1, TRUST_MAX)
    }
    "그들은 우리가 공격하는 줄 알았습니다. 확실하지 않았고, 두려웠습니다." # speaker: 해원
    "그러니까 겁먹으면 반격한다는 거군요." # speaker: 한 소령
    (대표단이 술렁인다.)
    { babel_exposed:
        (그래도 원문 세 줄이 화면에 남아 있다. 몇몇 대표가 고개를 끄덕인다.)
    }
* [순화: "서로 놀란 사고였습니다. 악의는 없었습니다."]
    ~ ch3_translation = "softened"
    ~ add_capped(trust, 1, TRUST_MAX)
    "서로 놀란 사고였습니다. 악의는 없었습니다." # speaker: 해원
    (안도. 그래도 질문은 남는다.)
* [왜곡: "그들은 사과했습니다. 다시는 없을 일이라고."]
    ~ ch3_translation = "distorted"
    ~ add_capped(trust, 2, TRUST_MAX)
    ~ add_capped(resonance, -1, RESONANCE_MAX)
    ~ add_capped(distortion_count, 1, 3)
    "그들은 사과했습니다. 다시는 없을 일이라고." # speaker: 해원
    (박수.) # sfx: applause
    (유리창 너머 도현이 눈을 감는다.)
* [거부: "지금은 말할 수 없습니다."]
    ~ ch3_translation = "refused"
    -> ch3_refused
* [(시간 초과) # timeout: 15]
    ~ ch3_translation = "timeout"
    (아무 말도 나오지 않는다.)
    -> ch3_refused
- -> ch3_after_rehearing

= ch3_refused
~ add_capped(trust, -2, TRUST_MAX)
~ add_capped(refusal_count, 1, 3)
{ ch3_translation == "refused":
    "지금은 말할 수 없습니다." # speaker: 해원
}
(바벨의 "우리는 공격한다"가 공식 기록으로 남는다.)
"경보 단계 3." # speaker: 한 소령
-> ch3_after_rehearing

=== ch3_after_rehearing ===
{ ch3_translation == "distorted":
    (회의가 끝난 뒤, 빈 공명실. 코러스의 울림이 한 번 들린다. 같음과 고요, 결: 흐림.) # scene: resonance_room
    "…같지 않다." # speaker: 해원
    (해원만 알아듣는다.)
}
-> ch3_deck


// ─────────────────────────────────────────────
// 장면 5. 갑판 위의 고백
// ─────────────────────────────────────────────
=== ch3_deck ===
# scene: deck
(밤. 기지 갑판. 바람이 세다. 도현이 난간에 기대 구조물의 빛을 보고 있다.) # sfx: wind_strong
"한라함 승조원 중 한 명이 스물두 살이랍니다. 제 딸보다 어려요." # speaker: 도현
{ asked_bracelet:
    (도현이 손목을 내려다본다.)
    "팔찌, 물어보셨죠. 그 애 이름은 은서예요." # speaker: 도현
- else:
    (도현의 손목에 낡은 실 팔찌가 있다. 정장과 어울리지 않는다.)
    "딸이 만들어 준 겁니다. 이름은 은서예요." # speaker: 도현
}
"은서는 해양생물학자예요. 구조물 주변으로 물고기들이 모여든다고, 대피하라는데도 안 떠나요. 바다가 노래를 한다나." # speaker: 도현
"제가 지키고 싶은 건 인류 같은 큰 말이 아니에요. 그냥 한 사람이에요." # speaker: 도현
{ ch3_translation == "distorted":
    "오늘 고맙습니다. …그리고 미안합니다. 제가 박사님을 거짓말하는 사람으로 만들었네요." # speaker: 도현
}
* [공감: "저도 지키고 싶은 사람이 있어요. 바닷가 요양원에."]
    ~ add_capped(trust, 1, TRUST_MAX)
    "저도 지키고 싶은 사람이 있어요. 바닷가 요양원에." # speaker: 해원
    (도현이 처음으로 웃는다.)
* [질문: "그 한 사람을 위해서라면 거짓말도 하실 건가요?"]
    "그 한 사람을 위해서라면 거짓말도 하실 건가요?" # speaker: 해원
    "이미 했습니다. 박사님 입으로." # speaker: 도현
* [침묵: 함께 빛을 본다]
    (둘이 말없이 빛을 본다.)
    "…춥네요. 들어가세요." # speaker: 도현
- -> ch3_call


// ─────────────────────────────────────────────
// 장면 6. 아버지와의 세 번째 통화 (필수)
// ─────────────────────────────────────────────
=== ch3_call ===
# scene: quarters
(영상통화. 아버지가 화면을 들여다보며 고개를 갸웃한다.)
"누구시더라. 간호사 선생님인가?" # speaker: 아버지
{ father_call_2 == "said_name":
    (지난번에는 따라 했는데. 해원이, 하고.) # speaker: 해원 (속마음)
}
* [곁에 맞춰 준다: "네, 오늘 담당이에요."]
    ~ father_call_3 = "played_along"
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    ~ add_capped(father_bond, 1, 4)
    "네, 오늘 담당이에요." # speaker: 해원
    (아버지가 편해진다.)
    "고생이 많으십니다. 그런데 선생님… 우리 딸이 하나 있는데요." # speaker: 아버지
    (아버지가 창밖을 보며 자랑하듯 말을 잇는다.)
    "남의 말을 참 잘 받아 적어요. 세상 사람들이 다 잊어버리는 말을 혼자 끝까지 적고 다녀요. 나한테는 살갑게 말을 안 하지만… 참 귀한 애예요." # speaker: 아버지
    (해원은 대답하지 않는다. 대답할 수가 없다.)
* [알아봐 달라고 한다: "아빠, 저 해원이에요. 딸이요."]
    ~ father_call_3 = "asked_to_know"
    "아빠, 저 해원이에요. 딸이요." # speaker: 해원
    (아버지가 당황해 모자를 벗었다 쓴다.)
    "우리 딸은… 아닌데." # speaker: 아버지
    (직원이 화면을 가리고 통화를 끝내려 한다.)
-
(통화가 끝나기 전, 아버지가 창밖을 본다.)
"저 불… 오늘도 세 번이네." # speaker: 아버지
// 다회차 힌트 11 → 4장 "세 번이면 괜찮다는 거야"
{ replay():
    "세 번이면…" # speaker: 아버지
    (아버지가 말끝을 흐리고 창밖을 오래 본다.)
}
~ saw_three_flashes = true
~ add_capped(anchor, 2, ANCHOR_MAX)
~ add_capped(resonance, -1, RESONANCE_MAX)
(화면 구석의 물결이 잔잔해진다.) # fx: anchor_ripple_calm
-> ch3_jian


// ─────────────────────────────────────────────
// 장면 7. 지안 (자아 = 10 + 닻 − 공명도, 통화까지 반영. 13↑ / 11~12 / 10↓)
// ─────────────────────────────────────────────
=== ch3_jian ===
# scene: control_room
(제어실. 지안이 오늘 접속 기록을 보고 있다. 에너지 음료 캔이 평소보다 많다.)
{
- ego() >= 13:
    { coffee_choice:
    - "latte":
        "내일도 라떼죠? 거품 많이. 다행이다, 한결같아서." # speaker: 지안
    - "none":
        "내일도 커피는 안 마시죠? 다행이다, 한결같아서." # speaker: 지안
    - else:
        "내일도 커피 블랙이죠? 다행이다, 한결같아서." # speaker: 지안
    }
- ego() >= 11:
    "오늘 기록 다시 들었는데요. 해원 씨가 저한테 '곁'이라고 했어요. 알아요?" # speaker: 지안
    "…몰랐어요." # speaker: 해원
- else:
    -> ch3_jian_name
}
-> ch3_diary

= ch3_jian_name
~ jian_name_asked = true
"…해원 씨. 제 이름 기억나요? 한번 불러 줄래요?" # speaker: 지안
(입력창에 커서만 깜빡인다.) # input: jian_name
{ not in_game():
    -> inky_name_input ->
}
{ input_text == "지안" || input_text == "오지안":
    ~ jian_named = true
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    "{input_text}." # speaker: 해원
    (지안이 웃는다.)
    "…네. 지안이에요. 잊지 마요. 무슨 일이 있어도 제가 해원 씨 이름 부를 테니까, 꼭 돌아와요." # speaker: 지안
- else:
    "괜찮아요." # speaker: 지안
    (지안은 더 묻지 않는다.)
}
-> ch3_diary


// ─────────────────────────────────────────────
// 장면 8. 밤의 일기 ("나"가 빠짐)
// ─────────────────────────────────────────────
=== ch3_diary ===
# scene: quarters_night
(일기장을 펼친다.) # fx: diary_open
{ resonance >= 5:
    "오늘 처음으로 이름이 아프다는 걸 알았다." # speaker: 일기
- else:
    "오늘 나는 나는 처음으로 이름이 아프다는 걸 알았다." # speaker: 일기
    (썼다 지우고, 다시 쓴다.) # fx: diary_rewrite
}
{ father_call_3 == "played_along":
    "아빠는 딸 이야기를 했다. 그 딸이 화면 앞에 있다는 건 말하지 않았다." # speaker: 일기
- else:
    "아빠는 나를 몰랐다. 나는 그걸 견디지 못했다." # speaker: 일기
}
(펜을 쥔 손이 한 박자 늦게 따라온다.) # fx: hand_delay_4f
"…아까부터 손이 늦어." # speaker: 해원
(불을 끈다. 카메라가 의료동 7호실 창으로 간다.) # fx: camera_to_ward_window
(정우가 유리창에 입김을 불고 문양을 그린다. 있음과 모임. \#001이다.)
(그리고 그 옆에, 처음 보는 획 하나를 더한다.) # fx: jungwoo_new_stroke
3장. 균열 # title: 3장
-> ch4_start


// ─────────────────────────────────────────────
// Inky 테스트용
// ─────────────────────────────────────────────
=== inky_name_input ===
[Inky 테스트] 이름 입력
+ [지안]
    ~ input_text = "지안"
+ [오지안]
    ~ input_text = "오지안"
+ [입력하지 못함]
    ~ input_text = ""
- ->->


// ═════════════════════════════════════════════
// ch4.ink
// ═════════════════════════════════════════════

// ═════════════════════════════════════════════
// 4장. 공명
// 원본: 설정 바이블 「4장 시나리오」 탭. 장면 0~7.
// 퍼즐: p10(겹침), p11(하나 됨), p12(외로움 만들기 · 자유 조립)
//
// 게이지 변화 (4장 예산: 신뢰 -2~+2, 공명도 0~+6, 닻 +1~+4)
//   신뢰   보고 "희망만" +2 / "보류" -2
//   공명도 깊은 접속 +2(필수) / p10 +1 / 녹음 재생 +1 / p11 "둘 다" +1 / 외로움 만들기 +1 / 접속 연장 +1
//          거울 이름 -1 / 아버지 통화 -1(필수)
//   닻     아버지 통화 +1(필수) / 거울 이름 +1 / 어린 딸로 대답 +1 / 지안 이름 +1
//
// 7호실 방문(장면 2)은 고를 수 있다. 들르지 않으면 p10과 녹음 재생이 없어 공명도 최솟값 0이 맞는다.
// 장면 7 지안 갈래: 자아 13 이상 / 8~12 / 7 이하(이름 부르기, 이미 jian_named면 약속 확인).
//   3장(10 이하)과 기준이 다르다. 4장은 공명도가 크게 올라 7 이하가 실제로 나온다.
// 이름 부르기는 jian_named를 아직 못 얻었으면 3장에서 물었어도 다시 나온다.
// ═════════════════════════════════════════════

// 4장 플래그
VAR mirror_name = false
VAR memory_reading = ""   // "death" / "merge" / "both"
VAR lonely_cores = ""     // 퍼즐 12에서 보낸 핵 조합, 예: "Touch+Silence". 못 만들면 ""
VAR truth_report = ""     // "truth" / "hope" / "withhold"
VAR dohyun_knows = false
VAR father_call_4 = ""    // "as_child" / "as_adult"
VAR played_recording = false


// ─────────────────────────────────────────────
// 장면 0. 거울
// ─────────────────────────────────────────────
=== ch4_start ===
~ chapter = 4
# scene: black
(열흘 뒤.)
{ jian_name_asked && not jian_named:
    (제어실. 지안의 책상이 비어 있다. 모니터에 포스트잇 한 장.) # scene: control_room
    "커피 타 놨어요." # speaker: 메모
    (컵은 아직 따뜻하다. 지안은 보이지 않는다.)
}
(숙소 욕실. 해원이 거울 앞에서 이를 닦는다.) # scene: quarters_bath
(거울 속 해원이 반 박자 늦게 움직인다.) # fx: mirror_delay
"…" # speaker: 해원
(칫솔을 멈춘다. 거울 속 해원은 한 번 더 움직이고 나서 멈춘다.)
* [거울을 보며 이름을 말한다]
    ~ mirror_name = true
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    ~ add_capped(resonance, -1, RESONANCE_MAX)
    "윤해원." # speaker: 해원
    (거울 속 입이 같은 박자로 움직인다. 지연이 잠시 사라진다.) # fx: mirror_sync
* [그냥 나간다]
    (문을 닫는 순간, 거울 속 해원이 아직 문 쪽을 보고 있다.) # fx: mirror_linger
- -> ch4_decision


// ─────────────────────────────────────────────
// 장면 1. 결정 (군사 옵션, 깊은 접속 승인)
// ─────────────────────────────────────────────
=== ch4_decision ===
# scene: briefing_room
(회의실. 도현과 한 소령. 화면에 구조물 주변 함대 배치도.)
"정밀 타격 계획이 승인 대기 중입니다. 쓰지 않기를 바랍니다. 다만 준비는 끝났습니다." # speaker: 한 소령
{ ch3_translation:
- "literal":
    "두려워서 배를 멈췄다면, 두려움이 커지면 무엇을 멈출지 모릅니다." # speaker: 한 소령
- "softened":
    "악의 없는 사고였다고 하셨죠. 그런데 그 뒤로 울림이 세 배로 잦아졌습니다." # speaker: 한 소령
- "distorted":
    "사과했다면서 왜 같은 세기로 계속 울립니까?" # speaker: 한 소령
- else:
    "공식 기록은 '우리는 공격한다'입니다. 박사님은 반박하지 않았어요." # speaker: 한 소령
}
"그들이 왜 왔는지 아직 몰라요. 알려면 더 깊이 들어가야 해요. 60분." # speaker: 해원
(제어실 문간에서 지안이 들어선다.)
"안 돼요. 정우 박사님이 마지막에 90분이었어요." # speaker: 지안
"…지안 씨가 판단하세요. 저는 결과가 필요합니다." # speaker: 도현
(지안이 한참 해원을 본다.)
"조건이 있어요. 제가 이름을 부르면 돌아와요. 아프다는 거 알아요. 그래도 그게 제일 확실한 줄이에요." # speaker: 지안
(접속은 내일 아침이다.)
* [의료동 7호실에 들른다]
    -> ch4_recording
* [숙소로 돌아간다]
    (정우의 방 쪽을 한 번 보고, 지나친다.)
    -> ch4_deep_dive


// ─────────────────────────────────────────────
// 장면 2. 녹음 (p10 겹침, #001의 두 번째 뜻)
// ─────────────────────────────────────────────
=== ch4_recording ===
# scene: ward_7
~ jungwoo_visits = jungwoo_visits + 1
(의료동 7호실. 유리창에 정우가 남긴 문양이 아직 흐릿하게 남아 있다. 있음과 모임, 그리고 그 옆의 새 획.)
{ not jungwoo_recording:
    -> p10
}
* [녹음기를 재생한다]
    ~ played_recording = true
    (1장의 녹음. 사람 목에서 나올 수 없는 두 겹의 화음이 방 안을 채운다.) # sfx: jungwoo_chord
    (정우가 처음으로 소리 쪽으로 몸을 돌린다.)
* [그냥 문양만 본다]
    (녹음기는 주머니 안에 그대로 있다.)
- -> p10

= p10
// 퍼즐 10. 두 겹의 울림: [있음] + [모임] 겹침, 여기, 다가옴, 세기 1, 흐림 (#001)
(겹친 두 핵은 순서가 없다. 어느 쪽을 중심으로 읽느냐에 따라 뜻이 갈린다.) # puzzle: p10
{ not in_game():
    -> inky_solved ->
}
~ add_capped(resonance, 1, RESONANCE_MAX)
{ played_recording:
    (두 번째 겹에서 정우의 목소리가 한 번 더 들린다. 세기 1. 해원의 목소리 높이와 같은 음이다.) # sfx: jungwoo_voice_layer
    ~ add_capped(resonance, 1, RESONANCE_MAX)
}
"하나가 더 온다는 게 아니었어. 하나가 더 합쳐진다는 거였어. …정우 박사님은 나를 보고 있었던 거야." # speaker: 해원
(정우가 유리창의 새 획을 손가락으로 덧그린다.)
{ played_recording:
    (이제 보인다. 흩어짐. 합쳐짐 위에 흩어짐. 막으려는 획이다.) # fx: glyph_highlight_scatter
- else:
    (무슨 획인지는 끝내 알아보지 못한다.)
}
-> ch4_deep_dive


// ─────────────────────────────────────────────
// 장면 3. 깊은 접속: 코러스의 기억 (p11)
// ─────────────────────────────────────────────
=== ch4_deep_dive ===
# scene: resonance_room
"60분 타이머 시작했어요. 들리면 대답해요, 해원 씨. …이름 부를게요, 마지막에." # speaker: 지안 (통신)
(접속. 화면이 물속처럼 일렁이다가, 바닥이 사라진다.) # fx: connect_start
~ add_capped(resonance, 2, RESONANCE_MAX)
(수없이 많은 빛 사이로 떨어진다.) # scene: chorus_memory
(에코의 목소리가 처음으로 거의 하나의 목소리로 들린다. 돌아옴의 흐름.) # sfx: echo_single_voice
"여기가 기억하는 것을 곁에 보인다." # speaker: 에코 # learn: Know Here Return / Give Near Approach

(기억 1. 많은 여기. 수많은 빛이 제각기 다른 색과 리듬으로 노래한다.) # fx: memory_many
"…따로였어. 원래는." # speaker: 해원

(기억 2. 아픔. 빛들이 서로 부딪치고, 닿지 못한 빛이 혼자 어두워진다.) # fx: memory_pain
"서로를 이해하지 못해서 아팠던 거야. 외로워서." # speaker: 해원

(기억 3. 하나 됨. 모든 빛이 한 점으로 모여 하나의 큰 빛이 된다.) # fx: intensity4_shake
// 퍼즐 11. 하나 됨: [끝남] + [모임] 겹침, 모두, 돌아옴, 세기 4
(두 핵이 한 원 안에 겹쳐 있다. 바깥 고리가 넷이다.) # puzzle: p11
{ not in_game():
    -> inky_p11 ->
}
~ memory_reading = puzzle_result
{ memory_reading:
- "both":
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    "하나가 된 게 곧 끝난 거였어. 그들은 '나'를 버려서 아프지 않게 됐고, 그 대가로 죽어 가고 있어." # speaker: 해원
- "death":
    "모두가 함께… 끝났어. 그런데 아직 여기 있잖아." # speaker: 해원
- else:
    "모두가 하나로 합쳐졌어. 그래서 이렇게 크고, 이렇게 조용한 거야." # speaker: 해원
}

(기억 4. 고요. 큰 빛이 같은 노래만 반복하고, 가장자리부터 꺼져 간다. 생겨남과 고요의 겹침, 모두, 머무름.) # fx: memory_fade
"아무것도 새로 생기지 않아. 그래서 꺼지는 거야." # speaker: 해원 # learn: Arise Silence All Stay
(2장에서 본 환상이 완전한 모습으로 펼쳐진다. 가장자리의 빛이 하나씩 꺼진다.) # fx: vision_full
(꺼지지 않으려는 듯, 몇몇 빛이 바깥을 향해 길게 뻗는다. 그 끝에 지구가 있다.)
(채움의 울림이 모두에게, 머무름으로, 낮게 깔린다.)
"모두가 지금 주린다." # speaker: 에코 # learn: Fill All Stay
"다름을 구해 저기로 왔다." # speaker: 에코 # learn: Seek Different There Approach
"호기심… 아니, 구조 요청이야. 2장의 그 말. '끝이 모두에게 다가온다. 아프다.' 그건 위협이 아니었어." # speaker: 해원
-> ch4_lonely


// ─────────────────────────────────────────────
// 장면 4. 외로움 (p12 역번역, 접속 연장)
// ─────────────────────────────────────────────
=== ch4_lonely ===
(기억의 가장자리. 빛이 드문 곳. 에코의 빛이 해원의 윤곽을 닮아 있다.) # scene: memory_edge
{ called_echo:
    "곁이 여기를 '에코'라고 불렀다. 그 울림은 아팠다. 그런데 그 뒤로, 이 여기는 다른 여기와 조금 다르다." # speaker: 에코
}
{ name_answer == "deny":
    "곁은 흐린 결로 말했다. 이번에는 맑게 말해 달라." # speaker: 에코
}
(흩어짐과 고요, 여기, 결: 열림. 이어서 해원이 기억 안에서 중얼거린 인간의 단어가 소리 그대로 섞여 울린다.) # sfx: echo_question_lonely
"외로움, 그것은 어떤 무게인가?" # speaker: 에코
"…공명어에는 외로움이 없어." # speaker: 해원

// 퍼즐 12. 외로움 만들기 (역번역). 정답 없음. 보낸 조합이 코러스의 새 단어가 된다.
(핵 조각으로 울림을 조립해 에코에게 보낸다. 무엇이든 문법 안이면 된다.) # puzzle: p12
{ not in_game():
    -> inky_p12 ->
}
{ puzzle_result == "unknown":
    ~ lonely_cores = ""
    "…모르겠어." # speaker: 해원
    "곁도 모르는가." # speaker: 에코
- else:
    ~ lonely_cores = puzzle_result
    ~ lonely_word = true
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    {
    - lonely_cores ? "Scatter" || lonely_cores ? "Cold":
        "아는 울림이다. 아주 오래전, 하나가 되기 전의." # speaker: 에코
    - lonely_cores ? "Silence" && (lonely_cores ? "Sound" || lonely_cores ? "Touch"):
        "부르는데 닿지 않는 무게. 여기가 지금 그렇다." # speaker: 에코
    - lonely_cores ? "Seek":
        "찾는 무게. 저기로 온 이유와 같은 무게." # speaker: 에코
    - else:
        "처음 듣는 울림. 새롭다." # speaker: 에코
        (기억 4 이후 처음으로, 새로운 것이 생겼다.)
    }
    (에코가 받은 울림을 세기 1로 다시 울린다. 그 울림이 구조물 전체로 퍼진다.) # sfx: lonely_word_echo
    (꺼져 가던 가장자리 빛 몇 개가 아주 잠깐 밝아진다.) # fx: edge_lights_flicker
}
"여기… 이 여기는, 다른 여기와 다르고 싶다." # speaker: 에코
// 공명도 8 이상이면 해원의 선택지에서 주어가 빠진다
* {resonance >= 8} [여기도 그렇다.]
    "여기도 그렇다." # speaker: 해원
* {resonance >= 8} [곁은 이미 다르다.]
    "곁은 이미 다르다." # speaker: 해원
    (말해 놓고, 무엇이 이상한지 한참 뒤에야 안다.)
* {resonance < 8} [나도 그래.]
    "나도 그래." # speaker: 해원
* {resonance < 8} [넌 이미 달라.]
    "넌 이미 달라." # speaker: 해원
- -> overstay

= overstay
"60분이에요. 부를게요. 해원 씨—" # speaker: 지안 (통신)
* ["조금만 더." (지안의 부름을 막는다)]
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    ~ overstay_count = overstay_count + 1
    "조금만 더." # speaker: 해원
    (에코가 해원 곁에 머문다.) # fx: nameplate_flicker_twice
    "…약속했잖아요." # speaker: 지안 (통신)
    (몇 분 뒤.)
    "해원 씨. 윤해원." # speaker: 지안 (통신)
* [돌아간다]
    "해원 씨." # speaker: 지안 (통신)
-
(기억이 흩어짐의 불협화음과 함께 깨진다.) # fx: disconnect_white
(공명실. 해원이 의자 위에서 숨을 몰아쉰다.) # scene: resonance_room
-> ch4_report


// ─────────────────────────────────────────────
// 장면 5. 보고 (번역 선택이 아니라 distortion_count는 오르지 않음)
// ─────────────────────────────────────────────
=== ch4_report ===
# scene: briefing_room
(회의실. 도현, 한 소령, 화상으로 연결된 위원회.)
"60분이었습니다. 무엇을 봤습니까?" # speaker: 도현
* [진실 그대로]
    ~ truth_report = "truth"
    ~ dohyun_knows = true
    "그들은 꺼져 가고 있어요. 고통을 피하려고 하나가 됐고, 그래서 죽어 가요. 2장의 그 말은 도와달라는 거였어요." # speaker: 해원
    "약해지고 있다는 뜻이군요." # speaker: 한 소령
    (화면 속 위원회 강경파가 술렁인다.)
    (회의가 끝나고, 도현이 따로 남는다.)
    "저는 믿습니다." # speaker: 도현
* [희망만]
    ~ truth_report = "hope"
    ~ add_capped(trust, 2, TRUST_MAX)
    "그들은 우리에게 배우러 왔어요. 다름을요. 우리 도움을 원해요." # speaker: 해원
    (위원회가 안도한다. 꺼져 간다는 사실은 해원만 안다.)
* [보류]
    ~ truth_report = "withhold"
    ~ add_capped(trust, -2, TRUST_MAX)
    "아직 정리가 안 됐어요." # speaker: 해원
    "60분을 드렸는데요." # speaker: 위원회
    (바벨 재가동 논의가 시작된다.)
- -> ch4_call


// ─────────────────────────────────────────────
// 장면 6. 아버지와의 네 번째 통화 (필수. 기본 닻 +1, 공명도 -1)
// ─────────────────────────────────────────────
=== ch4_call ===
# scene: quarters
(영상통화. 아버지의 눈이 밝다. 해원을 보자마자 웃는다.)
"해원아, 이리 와 봐. 등대 불 깜빡이는 거 보여? 세 번이면 괜찮다는 거야." # speaker: 아버지
(아버지가 이름을 불렀다. 그런데 아버지가 보는 건 일곱 살의 해원이다.)
~ add_capped(anchor, 1, ANCHOR_MAX)
~ add_capped(resonance, -1, RESONANCE_MAX)
* [어린 딸로 대답한다]
    ~ father_call_4 = "as_child"
    ~ heard_three_meaning = true
    ~ add_capped(father_bond, 1, 4)
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    "응, 보여 아빠. 두 번은?" # speaker: 해원
    "두 번 길게는… 여기 있다는 거야. 아빠 여기 있다고. 바다에서도 보이게." # speaker: 아버지
    (통화가 끝난 뒤, 해원이 창밖을 본다. 코러스의 빛이 세 번 깜빡인다.) # fx: chorus_flash_3
    "…괜찮다는 거야." # speaker: 해원
    (정우가 유리창을 세 번 두드리던 장면이 짧게 겹쳐진다.) # fx: flashback_glass_tap
* [지금의 해원으로 대답한다]
    ~ father_call_4 = "as_adult"
    "아빠, 저 다 컸어요. 서른넷이에요." # speaker: 해원
    "…우리 해원이는 일곱 살인데." # speaker: 아버지
    (웃음이 사라진다. 아버지가 화면 밖을 본다. 통화가 끊긴다.) # sfx: call_end
-
(화면 구석의 물결이 조금 잔잔해진다.) # fx: anchor_ripple_calm
-> ch4_jian


// ─────────────────────────────────────────────
// 장면 7. 지안과 일기 (자아 13↑ / 8~12 / 7↓)
// ─────────────────────────────────────────────
=== ch4_jian ===
# scene: control_room
(제어실. 지안이 접속 기록을 정리하고 있다.)
{
- ego() >= 13:
    "60분 버티고 커피 생각나는 사람은 해원 씨밖에 없을 거예요." # speaker: 지안
- ego() >= 8:
    "기억 안에서 '여기도 그렇다'고 했어요. 저는 그 말이 무서웠어요." # speaker: 지안
- jian_named:
    "전에 이름 불러 줬던 거 기억해요? 그거 아직 유효해요. 제가 부르면 돌아와요." # speaker: 지안
- else:
    -> ch4_jian_name
}
-> ch4_diary

= ch4_jian_name
~ jian_name_asked = true
"…해원 씨. 제 이름 기억나요? 한번 불러 줄래요?" # speaker: 지안
(입력창에 커서만 깜빡인다.) # input: jian_name
{ not in_game():
    -> inky_name_input ->
}
{ input_text == "지안" || input_text == "오지안":
    ~ jian_named = true
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    "{input_text}." # speaker: 해원
    (지안이 숨을 내쉰다.)
    "…네. 그거면 돼요. 내일도 그렇게 불러요." # speaker: 지안
- else:
    "괜찮아요. 제가 부를게요. 계속." # speaker: 지안
}
-> ch4_diary


=== ch4_diary ===
# scene: quarters_night
(일기장을 펼친다.) # fx: diary_open
{ resonance >= 10:
    "곁의 기억 안에 머물렀다. 끝남과 모임은 같은 울림이었다." # speaker: 일기
- else:
    "오늘 나는 그들이 왜 왔는지 알았다." # speaker: 일기
}
{ lonely_word:
    "외로움에게 울림을 주었다. 이름은 아프다고 했는데, 이건 아프지 않았으면 좋겠다." # speaker: 일기
- else:
    "외로움이 무엇이냐는 질문에 대답하지 못했다. 나도 모르니까." # speaker: 일기
}
(해원이 손을 들어 본다. 화면 속 손이 따라오기 전에, 빛의 잔상이 먼저 움직인다.) # fx: hand_delay_10f
(정우가 허공에 남기던 잔상과 같은 색이다.)
(불을 끈다.)
{ lonely_word:
    (바다 건너에서 아주 낮게 울림이 들린다. 해원이 만든 외로움의 울림이, 세기 1로, 구조물 곳곳에서 되풀이된다.) # sfx: lonely_word_repeat
- else:
    (바다는 고요하다.)
}
4장. 공명 # title: 4장
-> ch5_start


// ─────────────────────────────────────────────
// Inky 테스트용
// ─────────────────────────────────────────────
=== inky_p11 ===
[Inky 테스트] 퍼즐 11 해석
+ [모두가 함께 끝났다]
    ~ puzzle_result = "death"
+ [모두가 하나로 합쳐졌다]
    ~ puzzle_result = "merge"
+ [둘 다]
    ~ puzzle_result = "both"
- ->->

=== inky_p12 ===
[Inky 테스트] 퍼즐 12에서 보낸 조합
+ [닿음 + 고요]
    ~ puzzle_result = "Touch+Silence"
+ [흩어짐]
    ~ puzzle_result = "Scatter"
+ [구함 + 소리]
    ~ puzzle_result = "Seek+Sound"
+ [따뜻함 + 물]
    ~ puzzle_result = "Warmth+Water"
+ [모르겠다]
    ~ puzzle_result = "unknown"
- ->->


// ═════════════════════════════════════════════
// ch5.ink
// ═════════════════════════════════════════════

// ═════════════════════════════════════════════
// 5장. 마지막 번역 + 엔딩 A~E + 크레딧 뒤
// 원본: 설정 바이블 「5장 시나리오」 탭. 장면 0~7. 판정 순서는 「엔딩 조건표」.
// 퍼즐: p13(에코의 마지막 질문), p14(어울림 · 리듬, 진엔딩)
//
// 게이지 변화 (5장 예산: 신뢰 -3~+3, 공명도 -1~+3, 닻 0~+3). 최종 회담에서는 더 바뀌지 않는다.
//   신뢰   원고 받기 +1 / 순화 +1 / 왜곡 +2 · 원고 돌려주기 -1 / 직역 -1 / 거부·시간 초과 -2
//   공명도 p13 정답 +1 / 직역 +1 / 접속 연장 +1 · 아버지 통화 -1
//   닻     아버지 통화 +2(선택) / 불빛으로 대답 +1
//   예외: 강제 판정 2에서 지안이 이름을 부르면 자아를 6으로 되돌린다(닻을 맞춤).
//
// 판정 (엔딩 조건표 순서)
//   1. forced_ending() == "C" (refusal_count 3 이상) → 엔딩 C (회담 배제)
//   2. 자아 5 이하 → jian_named면 회복 후 최종 선택, 아니면 엔딩 B
//   3. 최종 선택: ending_open(id)로 열린 것만 보인다. C(번역하지 않는다)는 항상.
// 엔딩마다 # ending: 태그(회차 기록)와 save_name(세이브 슬롯 이름: A·C·D 윤해원, B 여기, E 윤해원 · 곁).
// ═════════════════════════════════════════════

// 5장 플래그
VAR answered_light = false
VAR took_script = ""       // "took" / "returned" / "pocketed"
VAR jungwoo_spoke = false
VAR ch5_translation = ""   // "literal" / "softened" / "distorted" / "refused" / "timeout"
VAR harmony_made = false
VAR dohyun_stance = ""     // "knows" / "trusts" / "armed"
VAR forced_arrival = false // 강제 판정으로 엔딩에 도착 (B·C 변형)
VAR ending_reached = ""


// ─────────────────────────────────────────────
// 장면 0. 마지막 아침
// ─────────────────────────────────────────────
=== ch5_start ===
~ chapter = 5
# scene: black
(사흘 뒤. 최종 회담 날.)
(숙소. 4장의 그 거울. 지연은 그대로다.) # scene: quarters_bath
# fx: mirror_delay
{ mirror_name:
    (해원이 말없이 거울을 보고 고개를 끄덕인다. 거울 속 해원도 같은 박자로 끄덕인다.) # fx: mirror_sync
- else:
    (거울 속 해원이 먼저 고개를 돌린다.) # fx: mirror_turn_first
}
(식당. 사람이 거의 없다. 대표단은 모두 회의실에 있다.) # scene: cafeteria
(창밖 수평선에 함대가 줄지어 있다.)
{
- ego() >= 13:
    { coffee_choice:
    - "latte":
        "마지막 날에도 라떼. 끝까지 한결같네요, 해원 씨." # speaker: 지안
    - "none":
        "마지막 날에도 물이네요. 끝까지 한결같네요, 해원 씨." # speaker: 지안
    - else:
        "마지막 날에도 블랙. 끝까지 한결같네요, 해원 씨." # speaker: 지안
    }
- ego() >= 6:
    "오늘 하루만 '나'라고 말해 줘요. 제 부탁이에요." # speaker: 지안
- else:
    (지안이 컵을 내밀다 멈춘다.)
    "…해원 씨, 커피 뭐 마셨는지 기억나요?" # speaker: 지안
    (해원은 대답하지 못한다.)
}
{ overstay_count >= 2:
    "오늘은 시간 넘기지 마요. 정우 박사님한테도 똑같이 말했었어요." # speaker: 지안
}
-> ch5_call


// ─────────────────────────────────────────────
// 장면 1. 아버지와의 마지막 통화 (선택)
// ─────────────────────────────────────────────
=== ch5_call ===
# scene: quarters
(회담까지 세 시간. 노트북에 요양원 영상통화 버튼이 떠 있다.)
* [아버지에게 전화한다]
    -> talk
* [회담 준비를 한다]
    (버튼 위에서 손가락이 한참 머물다가, 화면을 닫는다.)
    -> ch5_script

= talk
(영상통화. 아버지는 창가에 앉아 바다를 보고 있다. 해원을 보고 정중하게 고개를 숙인다.)
"당신이 누군지는 모르겠는데… 와 줘서 좋네요." # speaker: 아버지
~ add_capped(anchor, 2, ANCHOR_MAX)
~ add_capped(resonance, -1, RESONANCE_MAX)
(해원은 이름을 말하지 않는다.)
* ["…또 올게요."]
    "…또 올게요." # speaker: 해원
* {heard_three_meaning} [화면 불빛을 세 번 깜빡인다]
    ~ answered_light = true
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    (해원이 노트북 화면 밝기를 세 번 끄고 켠다.) # fx: screen_blink_3
    (아버지의 눈이 커진다.)
    "…괜찮다는 거네." # speaker: 아버지
    (그리고 처음으로 웃는다.)
    "누가 가르쳐 줬어요, 그거?" # speaker: 아버지
-
(통화가 끝나고, 해원은 한참 꺼진 화면을 본다.)
-> ch5_script


// ─────────────────────────────────────────────
// 장면 2. 도현의 원고
// ─────────────────────────────────────────────
=== ch5_script ===
# scene: dohyun_office
(도현의 사무실. 2장의 그 방. 책상 위에 원고 한 장과 실 팔찌.)
"회담이 결렬되면 18시에 타격합니다. 위원회 결정이에요. 저는 막지 못했습니다." # speaker: 도현
{
- dohyun_knows:
    ~ dohyun_stance = "knows"
    "꺼져 간다는 거, 박사님만 아는 게 아닙니다. 이 원고는 위원회용이에요. 읽을지 말지는 박사님이 정하세요." # speaker: 도현
- trust >= 4:
    ~ dohyun_stance = "trusts"
    "박사님 말을 믿겠습니다. 회담 중엔 아무도 쏘지 않게 하겠습니다." # speaker: 도현
- else:
    ~ dohyun_stance = "armed"
    "함대는 대기 중입니다. 박사님 말 한 마디가 방아쇠가 될 수 있어요." # speaker: 도현
}
{ asked_bracelet:
    (도현이 팔찌를 풀어 책상에 놓는다.)
    "은서가 오늘 해안에 있습니다. 대피 안 한대요. 바다가 노래하는 걸 끝까지 듣겠다고." # speaker: 도현
}
(원고. 위원회 작성.)
"인류는 여러분의 평화 의지를 환영하며, 여러분은 인류의 조건을 모두 받아들였음을 확인합니다." # speaker: 원고
* [원고를 받는다]
    ~ took_script = "took"
    ~ add_capped(trust, 1, TRUST_MAX)
    "받아 둘게요." # speaker: 해원
* [돌려준다]
    ~ took_script = "returned"
    ~ add_capped(trust, -1, TRUST_MAX)
    "들은 대로 옮기겠습니다." # speaker: 해원
    "…그러실 줄 알았습니다." # speaker: 도현
* [말없이 주머니에 넣는다]
    ~ took_script = "pocketed"
    (도현이 해원을 오래 본다.)
- -> ch5_ward


// ─────────────────────────────────────────────
// 장면 3. 7호실 (게이지 변화 없음, 방문 횟수에도 더하지 않음)
// ─────────────────────────────────────────────
=== ch5_ward ===
# scene: ward_7
(의료동 7호실. 정우가 창이 아니라 문 쪽을 보고 앉아 있다. 기다리고 있었던 것처럼.)
{ jungwoo_visits >= 4:
    ~ jungwoo_spoke = true
    (정우의 입술이 오래 움직이다가, 소리가 난다.)
    "돌아갈 수 있을 때 돌아가. 나는… 이름을 놓쳤어." # speaker: 정우
    (그리고 아주 천천히.)
    "윤… 해원." # speaker: 정우
    (1장에서 해원이 이름을 말했을 때 정우의 손이 멈췄던 장면이 짧게 겹친다.) # fx: flashback_ch1_name
    (그때는 상처였던 이름이, 지금은 정우가 해원에게 줄 수 있는 유일한 것이다.)
- else:
    (정우가 유리창을 세 번 두드리고, 다시 바다를 본다.) # sfx: glass_tap_3
}
-> ch5_prelude


// ─────────────────────────────────────────────
// 장면 4. 예비 교환 (p13, 5장 번역 선택 15초, 접속 연장)
// ─────────────────────────────────────────────
=== ch5_prelude ===
# scene: resonance_room
"30분. 오늘은 진짜 30분이에요." # speaker: 지안 (통신)
(접속. 에코의 빛이 해원과 거의 같은 윤곽을 하고 있다. 목소리는 이제 하나다.) # fx: connect_start
// 퍼즐 13. 에코의 마지막 질문: [있음] + [구함] 겹침, 여기, 퍼짐, 세기 3, 열림. 곁 조각이 붙었다 떨어진다.
(문양 가장자리에 열린 원 조각이 떨리며 붙었다 떨어진다.) # puzzle: p13
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ add_capped(resonance, 1, RESONANCE_MAX)
}
"다르면서 곁에 있는 것. …그런 말은 아직 없어. 너희 말에도, 우리 말에도." # speaker: 해원
"그럼 만들 수 있는가?" # speaker: 에코
"해원 씨, 생중계 들어가요. 지금." # speaker: 지안 (통신)

(생중계. 코러스가 인류 전체를 향해 첫 공식 메시지를 보낸다.) # scene: resonance_room_live
(끝남과 고요의 겹침, 모두, 다가옴, 세기 3, 결: 바람. 모두에게 끝이 오지 않기를 바란다.) # sfx: chorus_message_wish
(화면 구석에 15초.) # fx: countdown_15
* [직역: "모두에게 끝이 오지 않기를 바랍니다."]
    ~ ch5_translation = "literal"
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    ~ add_capped(trust, -1, TRUST_MAX)
    "모두에게 끝이 오지 않기를 바랍니다." # speaker: 해원
    ("끝"이라는 단어에 회의실이 얼어붙는다.)
* [순화: "그들은 우리 모두의 안녕을 바랍니다."]
    ~ ch5_translation = "softened"
    ~ add_capped(trust, 1, TRUST_MAX)
    "그들은 우리 모두의 안녕을 바랍니다." # speaker: 해원
* [왜곡: "그들은 인류의 조건을 모두 받아들였습니다."]
    ~ ch5_translation = "distorted"
    ~ add_capped(trust, 2, TRUST_MAX)
    ~ add_capped(distortion_count, 1, 3)
    "그들은 인류의 조건을 모두 받아들였습니다." # speaker: 해원
    (박수.) # sfx: applause
    (코러스가 해원에게만 울림을 보낸다. 같음과 고요, 결: 아픔.) # sfx: echo_same_silence_pain
* [거부: 아무것도 옮기지 않는다]
    ~ ch5_translation = "refused"
    -> refused
* [(시간 초과) # timeout: 15]
    ~ ch5_translation = "timeout"
    -> refused
- -> overstay

= refused
~ add_capped(trust, -2, TRUST_MAX)
~ add_capped(refusal_count, 1, 3)
(해원의 침묵 위로 바벨이 끼어든다.)
"모두 끝. 끝 없음. 원한다." # speaker: 바벨
-> overstay

= overstay
(생중계가 잠시 멈춘다. 회담까지 남은 시간이 화면 구석에 뜬다.)
* [회담 전에 조금 더 머문다]
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    ~ overstay_count = overstay_count + 1
    (에코가 해원의 손 윤곽 위에 자기 빛을 겹친다.) # fx: echo_hand_overlay
* [나간다]
    (헤드셋을 벗고, 숨을 고른다.)
- -> ch5_summit


// ─────────────────────────────────────────────
// 장면 5. 최종 회담 (강제 판정 → 최종 선택 → p14)
// ─────────────────────────────────────────────
=== ch5_summit ===
# scene: resonance_room_live
(공명실. 벽면 화면에 열두 나라 대표단과 전 세계 생중계 시청자 수. 유리창 너머에 도현과 지안. 수평선의 함대.)
(화면 구석의 시계. 17시 55분. 18시 타격까지 5분.) # fx: strike_clock
{ forced_ending() == "C":
    -> forced_exclusion
}
{ ego() <= 5:
    -> ego_collapse
}
-> final_choice

// 강제 판정 1: 회담 배제
= forced_exclusion
~ forced_arrival = true
"번역가의 거듭된 침묵으로, 오늘 회담은 바벨 시스템이 진행합니다." # speaker: 위원회 의장
(해원은 의자에서 일어나 유리창 밖으로 나간다. 헤드셋을 벗는 손이 떨리지 않는다.)
-> ending_c

// 강제 판정 2: 자아 붕괴
= ego_collapse
(화면의 글자가 하나씩 문양으로 바뀌기 시작한다. 대표단의 말이 소리의 문양으로.) # fx: text_to_glyphs
{ jian_named:
    (지안이 통신 차단 규정을 무시하고 마이크를 잡는다.)
    "해원 씨! 윤해원!" # speaker: 지안
    (이름이 흩어짐의 불협화음으로 공명실을 찢는다. 그 틈으로 글자가 돌아온다.) # fx: name_dissonance
    ~ anchor = resonance - 4
    "…지안 씨. 들려요." # speaker: 해원
    -> final_choice
- else:
    ~ forced_arrival = true
    (지안의 목소리가 멀리서 들린다. 말이 아니라 소리로만.) # sfx: voice_as_sound
    (최종 선택 화면이 문양으로만 잠깐 비쳤다가 사라진다.) # fx: choices_as_glyphs
    -> ending_b
}

= final_choice
(코러스가 마지막 울림을 보낸다. 2장의 그 울림과 같지만, 이번에는 결이 두 겹이다.) # fx: intensity4_shake
(끝남, 모두, 다가옴, 세기 4, 결: 아픔. 그리고 그 위에 구함과 다름, 결: 바람.)
"박사님. 뭐라고 합니까." # speaker: 도현 (통신)
{ memory_reading:
- "both":
    "끝나는 것과 합쳐지는 것, 둘 다 사실이야." # speaker: 해원
- "death":
    "그들은 죽어 가고 있어." # speaker: 해원
- "merge":
    "그들은 하나라서 외로운 거야." # speaker: 해원
}
* {ending_open("E")} [새로운 말을 만든다]
    -> harmony
* {ending_open("A")} [내 말로 전한다]
    -> ending_a
* {ending_open("B")} [하나가 된다]
    -> ending_b
* [번역하지 않는다]
    -> ending_c
* {ending_open("D")} [준비된 원고를 읽는다]
    -> ending_d

// 퍼즐 14. 어울림: [다름] + [모임], 자리 여기와 곁을 동시에, 결: 바람. 여기 = 두 번 길게, 곁 = 세 번 짧게.
= harmony
(다름과 모임을 겹친다. 자리 "여기"를 붙인다. 이어서 "곁"을 붙이려 하자, 문양이 튕겨 나간다.) # fx: rim_bounce
(하나의 울림에는 자리가 하나. 에코가 실패한 그 모습이다.)
"세 번이면 괜찮다는 거야. 두 번 길게는 여기 있다는 거고." # speaker: 아버지 (기억)
(두 테두리에 각각 리듬을 준다.) # puzzle: p14
{ not in_game():
    -> inky_p14 ->
}
{ puzzle_result == "solved":
    ~ harmony_made = true
    -> ending_e
- else:
    (해원이 손을 내린다.)
    "…내 말로 할게." # speaker: 해원
    -> ending_a
}


// ─────────────────────────────────────────────
// 장면 6. 엔딩
// ─────────────────────────────────────────────

// 엔딩 A. 경계에 선 사람
=== ending_a ===
~ ending_reached = "A"
~ save_name = "윤해원"
"그들은 끝나 가고 있어요. 아파요. 그리고 우리에게 다름을 배우고 싶대요. 저는 그 말을 다 옮기지 못해요. 그래도 들은 만큼은 전할게요." # speaker: 해원
(웅성거림. 18시가 지난다. 아무도 쏘지 않는다.) # fx: strike_clock_passes
{ dohyun_stance == "knows":
    "제가 책임지겠습니다." # speaker: 도현 (위원회 회선)
}
엔딩 A. 경계에 선 사람 # title: 엔딩 A # ending: A
(반년 뒤. 부표 기지는 연구소가 되었고, 해원은 하루 30분씩 접속한다.) # scene: deck
(코러스는 여전히 꺼져 가지만, 아주 느려졌다.)
-> epilogue_jungwoo ->
(요양원. 아버지는 해원을 알아보지 못한다. 해원은 그 옆에 앉아 함께 바다를 본다.) # scene: nursing_home
{ answered_light:
    (아버지가 먼저 창밖 불빛을 센다.)
    "…세 번." # speaker: 아버지
}
"다 알지 못해도, 곁에 있을 수는 있어." # speaker: 해원 (내레이션)
-> credits


// 엔딩 B. 공명
=== ending_b ===
~ ending_reached = "B"
~ save_name = "여기"
{ not forced_arrival:
    (해원이 헤드셋에 손을 댄 채, 눈을 감는다.)
}
(화면이 하얗게 번진다.) # scene: white # fx: disconnect_white
엔딩 B. 공명 # title: 엔딩 B # ending: B
"닿음이 모두에게 퍼진다. 고요가 따뜻하다. 끝남이 멀어진다. 여기는 넓다." # speaker: 여기
(코러스의 빛이 한순간 밝아진다. 다름이 들어가, 잠시 새로운 것이 생겼다.) # scene: resonance_room_live
(공명실 의자에 몸이 앉아 있다. 7호실의 정우처럼 창밖을 보며 손가락으로 문양을 그린다.)
(의료동 8호실 앞. 지안이 이름을 부른다.) # scene: corridor
"해원 씨. …윤해원." # speaker: 지안
(대답이 없다.)
(요양원 창밖으로 등대 불이 세 번 깜빡인다. 아무도 대답하지 않는다.) # scene: nursing_home # sfx: lighthouse_3
-> credits


// 엔딩 C. 침묵
=== ending_c ===
~ ending_reached = "C"
~ save_name = "윤해원"
{ forced_arrival:
    (유리창 밖. 해원이 회담을 지켜본다. 바벨의 번역이 화면에 흐른다.) # fx: babel_subtitles
    "모두 끝. 우리는 공격하지 않는다. 원한다. 끝." # speaker: 바벨
- else:
    (해원이 헤드셋을 벗는다.)
}
(코러스는 사흘 동안 같은 울림을 반복하다가 조용해진다.) # scene: sea_dusk
(구조물이 천천히 바다 아래로 가라앉고, 세상은 안도한다. 무엇을 놓쳤는지는 아무도 모른다.)
엔딩 C. 침묵 # title: 엔딩 C # ending: C
(해원의 연구실. 처음과 같은 자리.) # scene: lab
(녹음기 버튼이 딸깍 눌린다.) # sfx: recorder_click
"녹음 번호 213. 화자 한 명. 마지막 화자입니다." # speaker: 해원 (내레이션)
(녹음기에서 공명어 한 소절이 흘러나온다. 이 말을 아는 사람은 이제 해원 하나다.) # sfx: chorus_phrase
-> credits


// 엔딩 D. 왜곡된 평화
=== ending_d ===
~ ending_reached = "D"
~ save_name = "윤해원"
{ took_script == "returned":
    (해원이 유리창 너머 도현에게 손을 내민다. 도현이 잠시 멈췄다가, 원고를 건넨다.)
}
"인류는 여러분의 평화 의지를 환영하며, 여러분은 인류의 조건을 모두 받아들였음을 확인합니다." # speaker: 해원
(박수. 해원의 결은 흐림이다. 코러스만 그것을 듣는다.) # sfx: applause
{ resonance <= 4:
    // D-1 충돌
    { dohyun_stance == "armed":
        (박수가 끝나기도 전에, 회담장 스피커에서 함대 무전이 새어 나온다.) # sfx: radio_static
    }
    (코러스가 세기 4로 다시 운다. 아무도 그것이 아픔인지 모른다.) # fx: intensity4_shake
    (함대가 "재공격"으로 판단하고 18시보다 먼저 쏜다.) # scene: sea_dusk # sfx: strike
    (구조물의 빛이 꺼지고, 해일 경보가 해안 도시로 간다.)
    (도현이 전화를 건다. 신호음이 길게 이어진다.) # sfx: phone_ringing_long
- else:
    // D-2 소멸
    (코러스가 조용히 같음과 고요를 보낸다. 그리고 가장자리부터 빠르게 꺼진다.) # scene: sea_dusk # fx: chorus_fade_fast
    (세상은 "평화 협정"을 축하한다. 꺼지는 이유를 아는 사람은 해원 하나다.)
}
엔딩 D. 왜곡된 평화 # title: 엔딩 D # ending: D
(해원이 TV에 나온다. "인류의 첫 번역가.") # scene: quarters
(그날 밤 일기.) # scene: quarters_night
"나는 영웅이다. 아무도 모른다. 나만 안다." # speaker: 일기
-> credits


// 엔딩 E. 새로운 말 (진엔딩)
=== ending_e ===
~ ending_reached = "E"
~ save_name = "윤해원 · 곁"
(해원이 어울림을 보낸다. 잠시 아무 일도 일어나지 않는다.) # fx: harmony_sent
(그리고 코러스가 처음으로 화음을 낸다. 하나의 소리가 아니라, 서로 다른 소리가 함께 울리는 화음이다.) # scene: chorus_harmony # sfx: chorus_harmony
(꺼져 가던 가장자리의 빛들이 각자 다른 색으로 켜진다. 수평선의 함대가 포신을 멈춘다.)
"제 이름은 윤해원이에요. 당신들과는 다르고요. 그래도 여기 있을게요." # speaker: 해원
(어울림, 그리고 곁.) # speaker: 에코
{ called_echo:
    (불협화음 없이, 에코가 "에코"라는 소리를 처음으로 스스로 울린다.) # sfx: echo_says_echo
}
{ dohyun_stance == "knows":
    (유리창 너머, 도현이 위원회 회선을 끊고 마이크를 내려놓는다.)
}
엔딩 E. 새로운 말 # title: 엔딩 E # ending: E
-> epilogue_jungwoo ->
(반년 뒤. 요양원 정원. 해원이 아버지 옆에 앉아 있다.) # scene: nursing_home
"당신이 누군지는 모르겠는데… 와 줘서 좋네요." # speaker: 아버지
{ answered_light:
    (아버지가 먼저 창밖 불빛을 센다.)
    "…세 번." # speaker: 아버지
}
(해원이 손전등을 세 번 깜빡인다. 아버지가 웃는다.) # fx: flashlight_3
(창밖 수평선에서 코러스의 빛이 두 번 길게 깜빡인다. 여기 있어.) # fx: chorus_flash_2long
{ lonely_word:
    (코러스가 해원이 만든 외로움의 울림을 보낸다. 이어서, 어울림을.) # sfx: lonely_then_harmony
    외로웠다. 이제 곁이 있다.
}
-> credits


// 엔딩 A·E: jungwoo_spoke면 7호실 장면 추가
=== epilogue_jungwoo ===
{ jungwoo_spoke:
    (의료동 7호실. 정우가 유리창에 입김을 분다.) # scene: ward_7
    (공명어가 아니라 한글로, 천천히, 자기 이름을 쓴다. 서정우.)
}
->->


// ─────────────────────────────────────────────
// 장면 7. 크레딧 뒤
// ─────────────────────────────────────────────
=== credits ===
# scene: black
(크레딧.) # fx: credits_roll
당신이 '나'라고 부르는 것은 어디까지입니까?
-> END


// ─────────────────────────────────────────────
// Inky 테스트용
// ─────────────────────────────────────────────
=== inky_p14 ===
[Inky 테스트] 퍼즐 14 어울림
+ [두 리듬을 맞춘다]
    ~ puzzle_result = "solved"
+ [포기한다]
    ~ puzzle_result = "gave_up"
- ->->
