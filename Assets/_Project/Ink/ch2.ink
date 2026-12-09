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
