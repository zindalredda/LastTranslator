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
VAR lonely_reply = ""     // 퍼즐 12 뒤 에코에게 한 대답: "here" / "beside" / "me" / "you"


// ─────────────────────────────────────────────
// 장면 0. 거울
// ─────────────────────────────────────────────
=== ch4_start ===
~ chapter = 4
# scene: black
(열흘 뒤.)
(열흘 내내 하루 30분씩 접속했다. 코러스는 같은 세기로 계속 울었고, 수평선의 군함은 하루에 한 척씩 늘었다.)
{ jian_name_asked && not jian_named:
    (제어실. 지안의 자리가 비어 있다. 모니터에 포스트잇이 한 장 붙어 있다.) # scene: control_room
    "커피 타 놨어요." # speaker: 메모
    (컵은 아직 따뜻하다. 지안은 보이지 않는다.)
    (그날 밤 이후로 지안은 접속할 때만 제어실에 나온다. 끝나면 커피만 두고 먼저 나가 버린다.)
}
(숙소 욕실. 해원이 거울 앞에서 이를 닦는다.) # scene: quarters_bath
(거울 속 해원이 반 박자 늦게 움직인다.) # fx: mirror_delay
"…" # speaker: 해원
(칫솔질을 멈춘다. 거울 속 해원은 한 번 더 움직이고 나서야 멈춘다.)
(거울이 늦는 게 아니다. 내가 내 몸에서 반 박자쯤 비껴나, 다른 어딘가에 걸쳐 있는 거다.)
* [거울을 보며 이름을 말한다]
    ~ mirror_name = true
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    ~ add_capped(resonance, -1, RESONANCE_MAX)
    "윤해원." # speaker: 해원
    (거울 속 입이 같은 박자로 움직인다. 잠깐이지만 어긋남이 사라진다.) # fx: mirror_sync
    (이름을 부르니 흩어져 있던 내가 한 점으로 모인다. 공명어로는 보낼 수도 없는 말이 나를 여기 붙잡아 둔다.)
* [그냥 나간다]
    (문을 닫는 순간에도 거울 속 해원은 아직 문 쪽을 보고 있다.) # fx: mirror_linger
- -> ch4_decision


// ─────────────────────────────────────────────
// 장면 1. 결정 (군사 옵션, 깊은 접속 승인)
// ─────────────────────────────────────────────
=== ch4_decision ===
# scene: briefing_room
(회의실. 도현과 한 소령. 화면에 구조물 주변 함대 배치도가 떠 있다.)
"정밀 타격 계획이 승인만 기다리고 있습니다. 안 쓰게 되길 바랍니다. 준비는 끝났고요." # speaker: 한 소령
{ ch3_translation:
- "literal":
    "무서워서 배를 세웠다면, 더 무서워지면 뭘 세울지 모르는 겁니다." # speaker: 한 소령
- "softened":
    "악의 없는 사고였다고 하셨죠. 그런데 그 뒤로 울림이 세 배나 잦아졌습니다." # speaker: 한 소령
- "distorted":
    "사과했다면서 왜 같은 세기로 계속 울립니까?" # speaker: 한 소령
- else:
    "공식 기록은 '우리는 공격한다'입니다. 박사님은 반박하지 않았어요." # speaker: 한 소령
}
"저들이 왜 왔는지 아직 몰라요. 알려면 더 깊이 들어가야 해요. 60분이요." # speaker: 해원
(제어실 쪽 문으로 지안이 들어온다.)
"안 돼요. 정우 박사님이 마지막에 90분이었어요." # speaker: 지안
"정우 박사님은 한 번에 60분, 90분씩 들어가고도 다섯 주 걸렸어요. 해원 씨는 30분씩 들어가서 3주 만에 그 표 절반을 넘겼고요. 해원 씨는 너무 잘 들어요. 그게 문제예요." # speaker: 지안
"정우 박사님이 제일 먼저 잊은 게 뭔지 알아요? 커피 취향이었어요. 그래서 제가 해원 씨한테 자꾸 커피를 묻는 거예요." # speaker: 지안
"…지안 씨가 판단하세요. 저는 결과가 필요합니다." # speaker: 도현
(지안이 한참 해원을 본다.)
"조건이 있어요. 제가 이름 부르면 돌아와요. 아픈 거 알아요. 그래도 그게 제일 튼튼한 줄이에요." # speaker: 지안
"정우 박사님 이름도 불렀어요. 마지막 날, 백 번쯤. 그땐 너무 늦게 불렀어요." # speaker: 지안
(접속은 내일 아침이다.)
* [의료동 7호실에 들른다]
    -> ch4_recording
* [숙소로 돌아간다]
    (정우의 방 쪽을 한 번 보고 그냥 지나친다.)
    -> ch4_deep_dive


// ─────────────────────────────────────────────
// 장면 2. 녹음 (p10 겹침, #001의 두 번째 뜻)
// ─────────────────────────────────────────────
=== ch4_recording ===
# scene: ward_7
~ jungwoo_visits = jungwoo_visits + 1
(의료동 7호실. 유리창에 정우가 그린 문양이 아직 흐릿하게 남아 있다. 있음과 모임, 그리고 그 옆에 새 획.)
(정우 박사님한테는 전화할 사람이 없었다. 매일 이름을 불러 줄 사람도 없었다. 붙잡아 주는 사람 없이 혼자 내려간 거다.)
{ not jungwoo_recording:
    -> p10
}
* [녹음기를 재생한다]
    ~ played_recording = true
    (첫날 녹음한 소리다. 사람 목에서는 나올 수 없는 두 겹 화음이 방 안을 채운다.) # sfx: jungwoo_chord
    (정우가 처음으로 소리 쪽으로 몸을 돌린다.)
* [그냥 문양만 본다]
    (녹음기는 주머니 안에 그대로 있다.)
- -> p10

= p10
// 퍼즐 10. 두 겹의 울림: [있음] + [모임] 겹침, 여기, 다가옴, 세기 1, 흐림 (#001)
(겹친 두 핵에는 순서가 없다. 어느 쪽을 중심에 두고 읽느냐에 따라 뜻이 갈린다.) # puzzle: p10
{ not in_game():
    -> inky_solved ->
}
~ add_capped(resonance, 1, RESONANCE_MAX)
{ played_recording:
    (두 번째 겹에서 정우의 목소리가 한 번 더 들린다. 세기 1. 해원의 목소리 높이와 같은 음이다.) # sfx: jungwoo_voice_layer
    ~ add_capped(resonance, 1, RESONANCE_MAX)
}
"하나가 더 온다는 게 아니었어. 하나가 더 합쳐진다는 거였어. …정우 박사님은 나를 보면서 말한 거야." # speaker: 해원
(정우가 유리창의 새 획을 손가락으로 덧그린다.)
{ played_recording:
    (이제 보인다. 흩어짐이다. 합쳐짐 위에 흩어짐을 얹었다. 막으려는 거다.) # fx: glyph_highlight_scatter
- else:
    (무슨 획인지는 끝내 알아보지 못한다.)
}
-> ch4_deep_dive


// ─────────────────────────────────────────────
// 장면 3. 깊은 접속: 코러스의 기억 (p11)
// ─────────────────────────────────────────────
=== ch4_deep_dive ===
# scene: resonance_room
"60분 타이머 켰어요. 들리면 대답해요, 해원 씨. …끝날 때 이름 부를게요." # speaker: 지안 (통신)
(접속. 화면이 물속처럼 일렁이다가 바닥이 꺼진다.) # fx: connect_start
~ add_capped(resonance, 2, RESONANCE_MAX)
(셀 수 없이 많은 빛 사이로 떨어진다.) # scene: chorus_memory
(에코의 목소리가 처음으로 거의 한 목소리처럼 들린다. 흐름은 돌아옴.) # sfx: echo_single_voice
"여기가 기억하는 것을 곁에 보인다." # speaker: 에코 # learn: Know Here Return / Give Near Approach
(앎에 돌아옴이 붙으면 기억이다. 그리고 줌이 곁으로 다가온다. 자기들 기억을 보여 주겠다는 말이다.)

(기억 1. 많은 여기. 수많은 빛이 저마다 다른 색, 다른 박자로 노래한다.) # fx: memory_many
"…따로였어. 원래는." # speaker: 해원

(기억 2. 아픔. 빛들이 서로 부딪치고, 닿지 못한 빛이 혼자 어두워진다.) # fx: memory_pain
"서로 못 알아들어서 아팠던 거야. 외로워서." # speaker: 해원

(기억 3. 하나 됨. 모든 빛이 한 점으로 모여 커다란 빛 하나가 된다.) # fx: intensity4_shake
(빛 속으로 끌려 들어간다. 따뜻하다. 여기선 아무도 오해받지 않는다. 설명하지 않아도 마음이 그대로 닿는다.)
(여기라면 아빠가 나를 못 알아봐도 안 아플 거다. …평생 바란 게 이거였나.)
// 퍼즐 11. 하나 됨: [끝남] + [모임] 겹침, 모두, 돌아옴, 세기 4
(두 핵이 한 원 안에 겹쳐 있다. 바깥 고리가 넷이다.) # puzzle: p11
{ not in_game():
    -> inky_p11 ->
}
~ memory_reading = puzzle_result
{ memory_reading:
- "both":
    ~ add_capped(resonance, 1, RESONANCE_MAX)
    "하나가 된 게 곧 끝난 거였어. '나'를 버려서 안 아프게 됐는데, 그 대신 죽어 가고 있어." # speaker: 해원
- "death":
    "모두가 함께… 끝났어. 그런데 아직 여기 있잖아." # speaker: 해원
- else:
    "모두가 하나로 합쳐졌어. 그래서 이렇게 크고 조용한 거야." # speaker: 해원
}

(기억 4. 고요. 큰 빛이 같은 노래만 되풀이하고, 가장자리부터 꺼져 간다. 생겨남과 고요의 겹침, 모두, 머무름.) # fx: memory_fade
"아무것도 새로 생기지 않아. 그래서 꺼지는 거야." # speaker: 해원 # learn: Arise Silence All Stay
(오해가 없으니 새로 할 말도 없다. 그 따뜻함은 이걸 내주고 얻은 거였다.)
(어두운 바다 위로 빛 무리가 끝없이 펼쳐진다. 가장자리부터 하나씩 꺼진다.) # fx: vision_full
(꺼지지 않으려는 듯 빛 몇 줄기가 바깥으로 길게 뻗는다. 그 끝에 지구가 있다.)
(채움의 울림이 모두에게, 머무름으로 낮게 깔린다.)
"모두가 지금 주린다." # speaker: 에코 # learn: Fill All Stay
(채움은 먹는 것이기도 하고 배고픔이기도 하다. 모두가 지금 뭔가에 굶주려 있다.)
"다름을 구해 저기로 왔다." # speaker: 에코 # learn: Seek Different There Approach
"호기심… 아니, 구조 요청이야. 협상 날의 그 말. '끝이 모두에게 다가온다. 아프다.' 그건 위협이 아니었어." # speaker: 해원
-> ch4_lonely


// ─────────────────────────────────────────────
// 장면 4. 외로움 (p12 역번역, 접속 연장)
// ─────────────────────────────────────────────
=== ch4_lonely ===
(기억의 가장자리. 빛이 드문 곳이다. 에코의 빛이 해원의 윤곽을 닮아 있다.) # scene: memory_edge
{ called_echo:
    "곁이 여기를 '에코'라고 불렀다. 그 울림은 아팠다. 그런데 그 뒤로, 이 여기는 다른 여기와 조금 다르다." # speaker: 에코
}
{ name_answer == "deny":
    "곁은 흐린 결로 말했다. 이번에는 맑게 말해 달라." # speaker: 에코
}
(흩어짐과 고요, 여기, 결: 열림. 그 뒤에 해원이 기억 안에서 중얼거린 사람 말이 소리 그대로 섞여 울린다.) # sfx: echo_question_lonely
"외로움, 그것은 어떤 무게인가?" # speaker: 에코
"…공명어에는 외로움이 없어." # speaker: 해원
(떨어져 있는데 아무것도 닿지 않는 마음. 하나가 된 저쪽엔 그걸 부를 말이 없다. 내가 핵을 골라 새 말을 만들어 줘야 한다. 정답은 없다.)

// 퍼즐 12. 외로움 만들기 (역번역). 정답 없음. 보낸 조합이 코러스의 새 단어가 된다.
(핵 조각으로 울림을 짜서 에코에게 보낸다. 문법에만 맞으면 뭐든 된다.) # puzzle: p12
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
        (기억 4 이후 처음으로 새로운 게 생겼다.)
    }
    (에코가 받은 울림을 세기 1로 다시 울린다. 그 울림이 구조물 전체로 퍼진다.) # sfx: lonely_word_echo
    (꺼져 가던 가장자리 빛 몇 개가 아주 잠깐 환해진다.) # fx: edge_lights_flicker
}
"여기… 이 여기는, 다른 여기와 다르고 싶다." # speaker: 에코
// 공명도 8 이상이면 해원의 선택지에서 주어가 빠진다
* {resonance >= 8} [여기도 그렇다.]
    ~ lonely_reply = "here"
    "여기도 그렇다." # speaker: 해원
    (나도, 라고 하려던 말이 '여기'가 되어 나왔다.)
* {resonance >= 8} [곁은 이미 다르다.]
    ~ lonely_reply = "beside"
    "곁은 이미 다르다." # speaker: 해원
    (말해 놓고 한참 뒤에야 뭐가 이상한지 깨닫는다.)
* {resonance < 8} [나도 그래.]
    ~ lonely_reply = "me"
    "나도 그래." # speaker: 해원
* {resonance < 8} [넌 이미 달라.]
    ~ lonely_reply = "you"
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
"60분 있었습니다. 뭘 봤습니까?" # speaker: 도현
* [진실 그대로]
    ~ truth_report = "truth"
    ~ dohyun_knows = true
    "저쪽은 꺼져 가고 있어요. 안 아프려고 하나가 됐는데, 그래서 죽어 가요. 첫 협상 날 그 말은 도와달라는 거였어요." # speaker: 해원
    "약해지고 있다는 뜻이군요." # speaker: 한 소령
    (화면 속 위원회 강경파 쪽이 술렁인다.)
    (회의가 끝나고 도현만 따로 남는다.)
    "저는 믿습니다." # speaker: 도현
* [희망만]
    ~ truth_report = "hope"
    ~ add_capped(trust, 2, TRUST_MAX)
    "저쪽은 우리한테 배우러 왔어요. 다르다는 게 뭔지요. 우리 도움이 필요하대요." # speaker: 해원
    (위원회가 한숨 돌린다. 저쪽이 꺼져 가고 있다는 건 해원만 안다.)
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
(영상통화. 아버지 눈이 맑다. 해원을 보자마자 웃는다.)
"해원아, 이리 와 봐. 등대 불 깜빡이는 거 보여? 세 번이면 괜찮다는 거야." # speaker: 아버지
(아버지가 이름을 불렀다. 그런데 아버지 눈에 보이는 건 일곱 살 해원이다.)
~ add_capped(anchor, 1, ANCHOR_MAX)
~ add_capped(resonance, -1, RESONANCE_MAX)
* [어린 딸로 대답한다]
    ~ father_call_4 = "as_child"
    ~ heard_three_meaning = true
    ~ add_capped(father_bond, 1, 4)
    ~ add_capped(anchor, 1, ANCHOR_MAX)
    "응, 보여 아빠. 두 번은?" # speaker: 해원
    "두 번 길게는… 여기 있다는 거야. 아빠 여기 있다고. 바다에서도 보이게." # speaker: 아버지
    "엄마가 없어도, 아빠가 말주변이 없어도. 불은 매일 밤 켜 줄게." # speaker: 아버지
    (일곱 살. 엄마가 떠난 해다. 아빠는 그해 겨울 내내 등대에서 내려오지 않았고, 나는 관사 창가에서 불빛만 셌다.)
    (아빠는 말 대신 불을 켰다. 매일 밤. 나는 그게 말인 줄 몰랐다.)
    (통화를 끊고 창밖을 본다. 코러스의 빛이 세 번 깜빡인다.) # fx: chorus_flash_3
    "…괜찮다는 거야." # speaker: 해원
    (정우가 유리창을 세 번 두드리던 모습이 잠깐 겹쳐 보인다.) # fx: flashback_glass_tap
* [지금의 해원으로 대답한다]
    ~ father_call_4 = "as_adult"
    "아빠, 저 다 컸어요. 서른넷이에요." # speaker: 해원
    "…우리 해원이는 일곱 살인데." # speaker: 아버지
    (서른넷의 나는 아직 아빠한테 화가 나 있다. 그런데 그 화를 받아 줄 사람이 이제 없다.)
    (아버지 얼굴에서 웃음이 사라진다. 아버지가 화면 밖을 본다. 통화가 끊긴다.) # sfx: call_end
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
    { lonely_reply:
    - "here":
        "기억 안에서 '여기도 그렇다'고 했어요. '나도'가 아니라. 저는 그게 무서웠어요." # speaker: 지안
    - "beside":
        "기억 안에서 에코한테 '곁은 이미 다르다'고 했어요. '너'가 아니라 '곁'이라고. 저는 그게 무서웠어요." # speaker: 지안
    - else:
        "기억 안에서 에코한테 대답하는 거 들었어요. 말은 해원 씨 말인데, 목소리 높이가 에코랑 똑같았어요. 저는 그게 무서웠어요." # speaker: 지안
    }
- jian_named:
    "전에 제 이름 불러 줬던 거 기억해요? 그 약속 아직 살아 있어요. 제가 부르면 돌아와요." # speaker: 지안
- else:
    -> ch4_jian_name
}
-> ch4_diary

= ch4_jian_name
{ jian_name_asked:
    "…한 번만 더 물어볼게요. 해원 씨, 제 이름 기억나요?" # speaker: 지안
- else:
    "…해원 씨. 제 이름 기억나요? 한번 불러 줄래요?" # speaker: 지안
}
~ jian_name_asked = true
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
    "곁의 기억 속에 머물렀다. 끝남과 모임은 한 울림이었다." # speaker: 일기
- else:
    "오늘 나는 그들이 왜 왔는지 알았다." # speaker: 일기
}
{ lonely_word:
    "외로움에 울림을 붙여 주었다. 이름은 아프다던데, 이건 안 아팠으면 좋겠다." # speaker: 일기
- else:
    "외로움이 뭐냐는 물음에 대답을 못 했다. 나도 모르니까." # speaker: 일기
}
(등대를 떠올려 본다. 밤이고, 등대 위에 아이가 있었다. 불이 세 번 깜빡였다.)
{ resonance >= 8:
    (…그 아이가 나였다는 게, 한 박자 늦게 떠오른다. 정우 박사님의 표, 다섯째 칸.)
- else:
    (그 아이는 나였다. 아직은 바로 떠오른다.)
}
(손을 들어 본다. 손이 따라오기도 전에 빛의 잔상이 먼저 움직인다.) # fx: hand_delay_10f
(정우가 허공에 남기던 잔상과 같은 색이다.)
(불을 끈다.)
{ lonely_word:
    (바다 건너에서 아주 낮게 울림이 들려온다. 해원이 만든 외로움의 울림이 세기 1로 구조물 여기저기서 되풀이된다.) # sfx: lonely_word_repeat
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
