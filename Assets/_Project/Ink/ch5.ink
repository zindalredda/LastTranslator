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
(숙소 욕실. 그 거울이다. 어긋남은 그대로다.) # scene: quarters_bath
# fx: mirror_delay
{ mirror_name:
    (해원이 말없이 거울을 보고 고개를 끄덕인다. 거울 속 해원도 같은 박자로 끄덕인다.) # fx: mirror_sync
- else:
    (거울 속 해원이 먼저 고개를 돌린다.) # fx: mirror_turn_first
}
(식당. 사람이 거의 없다. 대표단은 다 회의실에 가 있다.) # scene: cafeteria
(창밖 수평선에 함대가 줄지어 있다.)
{
- ego() >= 13:
    { coffee_choice:
    - "latte":
        "마지막 날에도 라떼. 끝까지 한결같네요, 해원 씨." # speaker: 지안
    - "none":
        "마지막 날에도 맹물. 끝까지 한결같네요, 해원 씨." # speaker: 지안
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
    "오늘은 시간 넘기지 마요. 정우 박사님한테도 똑같이 말했었어요. 그때도 안 들으셨죠." # speaker: 지안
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
    (버튼 위에서 한참 망설이다 노트북을 덮는다.)
    -> ch5_script

= talk
(영상통화. 아버지는 창가에 앉아 바다를 보고 있다. 해원을 보더니 손님한테 하듯 고개를 숙인다.)
"당신이 누군지는 모르겠는데… 와 줘서 좋네요." # speaker: 아버지
~ add_capped(anchor, 2, ANCHOR_MAX)
~ add_capped(resonance, -1, RESONANCE_MAX)
(해원은 이름을 말하지 않는다.)
"우리 딸 얘기 좀 해도 될까요. …그 애한테 할 말이 있는데 자꾸 잊어버려서요." # speaker: 아버지
"그 애가 그랬어요. 아빠는 한 번도 자기를 이해하려고 한 적 없다고. …맞는 말이에요. 어떻게 하는 건지 몰랐어요. 그래서 불만 켰어요." # speaker: 아버지
"그 애 엄마 말도 물려줬어야 했는데. 이젠 나도 생각이 안 나요." # speaker: 아버지
(5년 전에 듣고 싶던 말을 아빠는 지금 모르는 사람한테 하고 있다. 엄마 말을 기억하던 마지막 사람이 그 말을 잊었다.)
* ["…또 올게요."]
    "…또 올게요." # speaker: 해원
* {heard_three_meaning} [화면 불빛을 세 번 깜빡인다]
    ~ answered_light = true
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    (노트북 화면을 세 번 껐다 켠다.) # fx: screen_blink_3
    (아버지의 눈이 커진다.)
    "…괜찮다는 거네." # speaker: 아버지
    (그리고 처음으로 웃는다.)
    "누가 가르쳐 줬어요, 그거?" # speaker: 아버지
    (아빠가요. 일곱 살 때. 말 대신.)
-
(통화가 끝나고도 해원은 한참 꺼진 화면을 본다.)
-> ch5_script


// ─────────────────────────────────────────────
// 장면 2. 도현의 원고
// ─────────────────────────────────────────────
=== ch5_script ===
# scene: dohyun_office
(도현의 사무실. 첫 협상 날 아침에 왔던 그 방이다. 책상 위에 원고 한 장과 식은 커피.)
"회담이 깨지면 18시에 타격합니다. 위원회 결정이에요. 못 막았습니다." # speaker: 도현
{
- dohyun_knows:
    ~ dohyun_stance = "knows"
    "저쪽이 꺼져 간다는 거, 이제 박사님만 아는 게 아닙니다. 이 원고는 위원회가 쓴 거예요. 읽을지 말지는 박사님이 정하세요." # speaker: 도현
- trust >= 4:
    ~ dohyun_stance = "trusts"
    "박사님 말 믿겠습니다. 회담하는 동안은 아무도 못 쏘게 하겠습니다." # speaker: 도현
- else:
    ~ dohyun_stance = "armed"
    "함대는 대기 중입니다. 박사님 말 한마디가 방아쇠가 될 수 있어요." # speaker: 도현
}
{ asked_bracelet:
    (도현이 손목의 팔찌를 만지작거린다.)
    "은서가 오늘 해안에 나가 있습니다. 대피 안 한대요. 바다가 노래하는 거 끝까지 듣겠다고." # speaker: 도현
}
(위원회가 쓴 원고다.)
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
(의료동 7호실. 정우가 창이 아니라 문 쪽을 보고 앉아 있다. 누굴 기다리기라도 한 것처럼.)
{ jungwoo_visits >= 4:
    ~ jungwoo_spoke = true
    (정우의 입술이 한참 달싹이다가 소리가 새어 나온다.)
    "돌아갈 수 있을 때 돌아가. 나는… 이름을 놓쳤어." # speaker: 정우
    (그리고 아주 천천히.)
    "윤… 해원." # speaker: 정우
    (처음 만난 날, 해원이 이름을 말하자 정우의 손이 멈췄던 순간이 잠깐 겹쳐 보인다.) # fx: flashback_ch1_name
    (그때는 상처였던 이름이, 이제는 정우가 해원에게 건넬 수 있는 단 하나다.)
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
(접속. 에코의 빛이 해원과 거의 같은 윤곽이 되어 있다. 목소리는 이제 하나다.) # fx: connect_start
(에코가 나를 닮아 가는 만큼 나도 저쪽을 닮아 간다. 공명은 한쪽만 떨리는 게 아니니까.)
// 퍼즐 13. 에코의 마지막 질문: [있음] + [구함] 겹침, 여기, 퍼짐, 세기 3, 열림. 곁 조각이 붙었다 떨어진다.
(문양 가장자리에 열린 원 조각이 떨리며 붙었다 떨어진다.) # puzzle: p13
{ not in_game():
    -> inky_hit_or_miss ->
}
{ puzzle_result == "correct":
    ~ add_capped(resonance, 1, RESONANCE_MAX)
}
(있음과 구함이 여기에서 퍼져 나간다. 끝이 열린 결은 물음. 곁 조각이 붙었다 떨어지는 건, 곁에 있고 싶은데 붙어 버리면 하나가 되기 때문이다.)
"다르면서 곁에 있는 것. …그런 말은 아직 없어. 너희 말에도, 우리 말에도." # speaker: 해원
"그럼 만들 수 있는가?" # speaker: 에코
"생중계 들어가요. 지금." # speaker: 지안 (통신)

(생중계. 코러스가 처음으로 인류 전체에 공식 메시지를 보낸다.) # scene: resonance_room_live
(끝남과 고요의 겹침, 모두, 다가옴, 세기 3, 결: 바람. 모두에게 끝이 오지 않기를 바란다.) # sfx: chorus_message_wish
(첫 협상 날의 그 [끝남]에 이번엔 [고요]가 겹쳐 있다. 끝이 비어 있기를. 아픔이던 결이 바람으로 바뀌었다.)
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
    (같지 않다. 그리고 아프다. 거짓말을 알아챈 거다.)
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
(생중계가 잠깐 끊긴다. 화면 구석에 회담까지 남은 시간이 뜬다.)
* [회담 전에 조금 더 머문다]
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    ~ overstay_count = overstay_count + 1
    (에코가 해원의 손 윤곽 위에 자기 빛을 겹친다.) # fx: echo_hand_overlay
* [나간다]
    (헤드셋을 벗고 숨을 고른다.)
- -> ch5_summit


// ─────────────────────────────────────────────
// 장면 5. 최종 회담 (강제 판정 → 최종 선택 → p14)
// ─────────────────────────────────────────────
=== ch5_summit ===
# scene: resonance_room_live
(공명실. 벽면 화면에 열두 나라 대표단과 전 세계 시청자 수가 떠 있다. 유리창 너머에 도현과 지안, 무전기를 쥔 한 소령. 수평선엔 함대.)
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
"번역가가 거듭 침묵했으므로 오늘 회담은 바벨 시스템이 진행합니다." # speaker: 위원회 의장
(해원은 의자에서 일어나 유리창 밖으로 나간다. 헤드셋을 벗는 손이 떨리지 않는다.)
-> ending_c

// 강제 판정 2: 자아 붕괴
= ego_collapse
(화면의 글자가 하나씩 문양으로 바뀌어 간다. 대표단이 하는 말도 소리 문양으로 보인다.) # fx: text_to_glyphs
{ jian_named:
    (지안이 통신 차단 규정을 어기고 마이크를 잡는다.)
    "해원 씨! 윤해원!" # speaker: 지안
    (이름이 흩어짐의 불협화음으로 공명실을 찢는다. 그 틈으로 글자가 돌아온다.) # fx: name_dissonance
    ~ anchor = resonance - 4
    "…지안 씨. 들려요." # speaker: 해원
    -> final_choice
- else:
    ~ forced_arrival = true
    (지안의 목소리가 멀리서 들린다. 말이 아니라 그냥 소리로.) # sfx: voice_as_sound
    (마지막 선택지가 문양으로만 잠깐 비쳤다가 사라진다.) # fx: choices_as_glyphs
    -> ending_b
}

= final_choice
(코러스가 마지막 울림을 보낸다. 첫 협상 날 그 울림과 같은데, 이번엔 결이 두 겹이다.) # fx: intensity4_shake
(끝남, 모두, 다가옴, 세기 4, 결: 아픔. 그리고 그 위에 구함과 다름, 결: 바람.)
(그날의 구조 요청 위에 새 말이 겹쳐 있다. 다름을 구한다. 바란다. 이제 이 말을 세상에 뭐라고 옮길지 정해야 한다.)
{ resonance >= 12:
    (하나가 되면 다시는 오해받을 일이 없다. 그 따뜻함이 아직 손끝에 남아 있다. 그 대신 '나'를 내줘야 한다는 것도 이제는 안다.)
}
"박사님. 뭐라고 하는 겁니까." # speaker: 도현 (통신)
{ memory_reading:
- "both":
    "끝나는 것과 합쳐지는 것, 둘 다 사실이야." # speaker: 해원
- "death":
    "저들은 죽어 가고 있어." # speaker: 해원
- "merge":
    "저들은 하나라서 외로운 거야." # speaker: 해원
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
(다름과 모임을 겹친다. 자리 "여기"를 붙인다. "곁"까지 붙이려 하자 문양이 튕겨 나간다.) # fx: rim_bounce
(울림 하나에 자리는 하나뿐이다. 에코도 여기서 막혔다.)
"세 번이면 괜찮다는 거야. 두 번 길게는 여기 있다는 거고." # speaker: 아버지 (기억)
(한 울림에 자리 둘을 같이 못 싣는다면 리듬으로 나눠 실으면 된다. 두 번 길게는 여기, 세 번 짧게는 곁.)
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
(완벽하게 옮길 수는 없다. 처음으로 그걸 인정하고 입을 연다. 다 못 옮긴다는 것까지 정확하게 말하려고.)
"저들은 끝나 가고 있어요. 아파해요. 그리고 우리한테서 다르게 사는 법을 배우고 싶대요. 저는 그 말을 다 옮기지 못해요. 그래도 들은 만큼은 전할게요." # speaker: 해원
(웅성거림. 제어실에서 한 소령이 무전기를 든다.)
"전 함정, 사격 보류. 대기 유지." # speaker: 한 소령 (무전)
(18시가 지난다. 아무도 쏘지 않는다.) # fx: strike_clock_passes
{ dohyun_stance == "knows":
    "제가 책임지겠습니다." # speaker: 도현 (위원회 회선)
}
엔딩 A. 경계에 선 사람 # title: 엔딩 A # ending: A
(반년 뒤. 부표 기지는 연구소가 됐고, 해원은 하루 30분씩 접속한다.) # scene: deck
(코러스는 여전히 꺼져 가고 있지만, 속도가 아주 느려졌다.)
(접속이 끝날 때마다 지안이 이름을 부른다. 해원은 한 번도 빼먹지 않고 대답한다.)
-> epilogue_jungwoo ->
(요양원. 아버지는 해원을 알아보지 못한다. 해원은 그 옆에 앉아 함께 바다를 본다.) # scene: nursing_home
{ answered_light:
    (아버지가 먼저 창밖 불빛을 센다.)
    "…세 번." # speaker: 아버지
}
(목에 건 녹음기는 꺼 둔다. 지금은 받아 적을 때가 아니라 옆에 앉아 있을 때다.)
"다 알지 못해도, 곁에 있을 수는 있어." # speaker: 해원 (내레이션)
-> credits


// 엔딩 B. 공명
=== ending_b ===
~ ending_reached = "B"
~ save_name = "여기"
{ not forced_arrival:
    (해원이 헤드셋에 손을 댄 채 눈을 감는다.)
}
(화면이 하얗게 번진다.) # scene: white # fx: disconnect_white
엔딩 B. 공명 # title: 엔딩 B # ending: B
"닿음이 모두에게 퍼진다. 고요가 따뜻하다. 끝남이 멀어진다. 여기는 넓다." # speaker: 여기
(코러스의 빛이 한순간 환해진다. 다른 것이 하나 들어가서, 잠깐 새로운 게 생겼다.) # scene: resonance_room_live
(공명실 의자에 몸만 앉아 있다. 7호실의 정우처럼 창밖을 보며 손가락으로 문양을 그린다.)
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
    (유리창 밖에서 해원이 회담을 지켜본다. 바벨의 번역이 화면에 흐른다.) # fx: babel_subtitles
    "모두 끝. 우리는 공격하지 않는다. 원한다. 끝." # speaker: 바벨
- else:
    (해원이 헤드셋을 벗는다.)
}
(코러스는 사흘 동안 같은 울림을 되풀이하다가 조용해진다.) # scene: sea_dusk
(구조물이 천천히 바다 밑으로 가라앉고, 세상은 한숨 돌린다. 뭘 놓쳤는지는 아무도 모른다.)
엔딩 C. 침묵 # title: 엔딩 C # ending: C
(해원의 연구실. 처음 그 자리다.) # scene: lab
(녹음기 버튼이 딸깍 눌린다.) # sfx: recorder_click
"녹음 번호 213. 화자 한 명. 마지막 화자입니다." # speaker: 해원 (내레이션)
(녹음기에서 공명어 한 소절이 흘러나온다. 이 말을 아는 사람은 이제 해원 하나다.) # sfx: chorus_phrase
-> credits


// 엔딩 D. 왜곡된 평화
=== ending_d ===
~ ending_reached = "D"
~ save_name = "윤해원"
{ took_script == "returned":
    (해원이 유리창 너머 도현에게 손을 내민다. 도현이 잠깐 멈칫하다가 원고를 건넨다.)
}
"인류는 여러분의 평화 의지를 환영하며, 여러분은 인류의 조건을 모두 받아들였음을 확인합니다." # speaker: 해원
(박수. 해원의 결은 흐림이다. 그걸 듣는 건 코러스뿐이다.) # sfx: applause
{ resonance <= 4:
    // D-1 충돌
    { dohyun_stance == "armed":
        (박수가 끝나기도 전에 회담장 스피커로 함대 무전이 새어 나온다.) # sfx: radio_static
    }
    (코러스가 세기 4로 다시 운다. 그게 아파서라는 걸 아무도 모른다.) # fx: intensity4_shake
    (함대가 "재공격"으로 판단하고 18시보다 먼저 쏜다.) # scene: sea_dusk # sfx: strike
    (구조물의 빛이 꺼지고, 해안 도시에 해일 경보가 울린다.)
    (도현이 전화를 건다. 신호음만 길게 간다.) # sfx: phone_ringing_long
- else:
    // D-2 소멸
    (코러스가 조용히 같음과 고요를 보낸다. 그러고는 가장자리부터 빠르게 꺼져 간다.) # scene: sea_dusk # fx: chorus_fade_fast
    (세상은 "평화 협정"을 축하한다. 왜 꺼지는지 아는 사람은 해원 하나다.)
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
(해원이 어울림을 보낸다. 한동안 아무 일도 없다.) # fx: harmony_sent
(그러다 코러스가 처음으로 화음을 낸다. 한 소리가 아니라 서로 다른 소리들이 같이 울리는 화음이다.) # scene: chorus_harmony # sfx: chorus_harmony
(꺼져 가던 가장자리 빛들이 저마다 다른 색으로 켜진다. 수평선의 함대가 포신을 멈춘다.)
(제어실에서 한 소령이 무전기를 내려놓고 오래 바다를 본다.)
"제 이름은 윤해원이에요. 당신들과는 다르고요. 그래도 여기 있을게요." # speaker: 해원
(어울림, 그리고 곁.) # speaker: 에코
{ called_echo:
    (불협화음 없이, 에코가 처음으로 "에코"라는 소리를 제 입으로 울린다.) # sfx: echo_says_echo
}
{ dohyun_stance == "knows":
    (유리창 너머, 도현이 위원회 회선을 끊고 마이크를 내려놓는다.)
}
(지안이 헤드폰을 벗는다. 오늘은 이름을 부르지 않아도 된다.)
(도현의 휴대전화가 울린다. 화면에 '은서'. 도현이 돌아서서 전화를 받는다. 수화기 너머에서도 바다가 노래하고 있다.)
엔딩 E. 새로운 말 # title: 엔딩 E # ending: E
-> epilogue_jungwoo ->
(반년 뒤. 요양원 마당. 해원이 아버지 옆에 앉아 있다.) # scene: nursing_home
"당신이 누군지는 모르겠는데… 와 줘서 좋네요." # speaker: 아버지
{ answered_light:
    (아버지가 먼저 창밖 불빛을 센다.)
    "…세 번." # speaker: 아버지
}
(해원이 손전등을 세 번 깜빡인다. 아버지가 웃는다.) # fx: flashlight_3
(엄마의 섬 말은 끝내 돌아오지 않았다. 그래도 아빠가 남긴 말은 아직 여기 있다. 세 번이면 괜찮다. 두 번 길게는 여기 있다.)
(창밖 수평선에서 코러스의 빛이 두 번 길게 깜빡인다. 여기 있어.) # fx: chorus_flash_2long
{ lonely_word:
    (코러스가 해원이 만들어 준 외로움의 울림을 보낸다. 그리고 이어서 어울림을.) # sfx: lonely_then_harmony
    외로웠다. 이제 곁이 있다.
}
-> credits


// 엔딩 A·E: jungwoo_spoke면 7호실 장면 추가
=== epilogue_jungwoo ===
{ jungwoo_spoke:
    (의료동 7호실. 정우가 유리창에 입김을 분다.) # scene: ward_7
    (공명어가 아니라 한글로, 천천히 자기 이름을 쓴다. 서정우.)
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
