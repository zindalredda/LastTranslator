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
