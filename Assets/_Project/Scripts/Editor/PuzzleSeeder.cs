#if UNITY_EDITOR
using System.Collections.Generic;
using LastTranslator.Core.Glyphs;
using LastTranslator.Puzzle;
using UnityEditor;
using UnityEngine;

namespace LastTranslator.EditorTools
{
    /// <summary>
    /// 메뉴 Last Translator → Create Chapter 1 Puzzles.
    /// 1장 시나리오 탭의 퍼즐 4개를 ScriptableObjects/Puzzles에 만든다. 이미 있으면 덮어쓴다.
    /// </summary>
    public static class PuzzleSeeder
    {
        const string Folder = "Assets/_Project/ScriptableObjects/Puzzles";

        /// <summary>모든 장의 퍼즐 에셋을 다시 만든다 (이미 있으면 내용만 덮어씀).</summary>
        [MenuItem("Last Translator/Create All Puzzles", priority = 0)]
        public static void CreateAll()
        {
            CreateChapter1();
            CreateChapter2();
            CreateChapter3();
            CreateChapter4();
            CreateChapter5();
        }

        [MenuItem("Last Translator/Create Chapter 1 Puzzles")]
        public static void CreateChapter1()
        {
            // 퍼즐 1. 첫 울림: [소리] + 자리: 곁. 처음 열면 도감이 저절로 열려 [소리] 칸부터 짚어 준다
            var p01 = Make("p01", PuzzleKind.Decode,
                U(new[] { CoreGlyph.Sound }, Place.Near),
                prompt: "중심 문양은 핵, 테두리는 자리. 연구소 도감(Tab)에서 같은 모양을 찾아 읽는다.",
                options: new[]
                {
                    O("소리가 여기에 있다", "wrong", "자리를 놓쳤다. 테두리가 열려 있다. 닫힌 원이 \"여기\", 열린 원은 \"곁\"."),
                    O("소리가 곁에 닿는다", "solved"),
                });
            p01.lexiconCoach = true;
            Save(p01);

            // 퍼즐 2. 여기에 있음: [있음] + 자리: 여기. 셋 다 통과
            Save(Make("p02", PuzzleKind.Decode,
                U(new[] { CoreGlyph.Exist }, Place.Here),
                options: new[]
                {
                    O("나는 여기 있다", "i"),
                    O("우리는 여기 있다", "we"),
                    O("여기에 있음이 있다", "exists"),
                }));

            // 퍼즐 3. 이름을 보내다: 보낼 수 있는 조합은 [있음] + [소리] + 자리: 여기 하나뿐
            var p03 = Make("p03", PuzzleKind.Compose,
                U(new[] { CoreGlyph.Exist, CoreGlyph.Sound }, Place.Here),
                prompt: "저는 윤해원입니다.");
            p03.availableCores = new[] { CoreGlyph.Exist, CoreGlyph.Sound, CoreGlyph.Light, CoreGlyph.Touch, CoreGlyph.Different };
            Save(p03);

            // 퍼즐 4. 첫 질문: [다름] + 자리: 곁 + 결: 열림
            var u4 = U(new[] { CoreGlyph.Different }, Place.Near);
            u4.Tone = Tone.Open;
            Save(Make("p04", PuzzleKind.Decode, u4,
                hint: "끝이 열려 있다.",
                options: new[]
                {
                    O("곁은 다르다", "partial"),
                    O("곁은 왜 다른가?", "correct"),
                    O("다름이 곁으로 온다", "wrong", "흐름이 없다. 테두리 바깥에 곡선이 없으니 움직이지 않는다."), // 흐름이 없음
                }));

            AssetDatabase.SaveAssets();
            Debug.Log("1장 퍼즐 4개를 만들었습니다: " + Folder);
        }

        /// <summary>
        /// 2장 퍼즐. p05·p06은 첫 답이 틀리면 다시 고르지 않고 "missed"로 끝난다
        /// (정답일 때만 공명도 +1이라, 놓칠 수 있어야 2장 예산의 최솟값이 맞음).
        /// ch2_message는 협상 메시지 1단계 해독이며 맞을 때까지 다시 고른다.
        /// </summary>
        [MenuItem("Last Translator/Create Chapter 2 Puzzles")]
        public static void CreateChapter2()
        {
            // 퍼즐 5. 흐름: [빛] + 자리: 곁 + 흐름: 다가옴
            var u5 = U(new[] { CoreGlyph.Light }, Place.Near);
            u5.Flow = Flow.Approach;
            Save(Make("p05", PuzzleKind.Decode, u5, chapter: 2,
                prompt: "테두리 바깥에 곡선 화살이 생겼다. 도감의 \"흐름\"에서 같은 화살을 찾는다.",
                options: new[]
                {
                    O("빛이 곁에 있다", "missed"),        // 흐름 무시
                    O("빛이 곁으로 다가온다", "correct"),
                    O("빛이 곁에서 떠난다", "missed"),    // 반대 방향
                }));

            // 퍼즐 6. 세기: [물] + 자리: 모두 + 세기 1 / 세기 4 (두 울림을 각각 맞는 번역에 연결)
            var u6 = U(new[] { CoreGlyph.Water }, Place.All);
            u6.Intensity = 1;
            var u6b = U(new[] { CoreGlyph.Water }, Place.All);
            u6b.Intensity = 4;
            Save(Pair(Make("p06", PuzzleKind.Decode, u6, chapter: 2,
                prompt: "A는 테두리 바깥에 얇은 고리가 하나, B는 넷. 나머지는 같다.\n고리 수는 도감의 \"세기\"에서 찾는다.",
                options: new[]
                {
                    O("A 물이 조금 있다 · B 물이 가득하다", "correct"),
                    O("A 물이 가득하다 · B 물이 조금 있다", "missed"),
                }), u6b));

            // 협상 메시지: [끝남] + 자리: 모두 + 흐름: 다가옴 + 세기 4 + 결: 아픔 (결은 아직 안 배움)
            var um = U(new[] { CoreGlyph.End }, Place.All);
            um.Flow = Flow.Approach;
            um.Intensity = 4;
            um.Tone = Tone.Pain;
            Save(Make("ch2_message", PuzzleKind.Decode, um, chapter: 2,
                prompt: "핵, 자리, 흐름, 세기를 맞춰 뜻을 완성한다.",
                hint: "아픈 떨림?",
                options: new[]
                {
                    O("끝이 모두에게, 가득, 다가온다", "solved"),
                    O("끝이 여기에, 조금, 머문다", "wrong", "자리와 세기를 놓쳤다. 테두리가 없으면 \"모두\", 바깥 고리는 넷이다."),
                    O("생겨남이 모두에게, 가득, 퍼진다", "wrong", "핵과 흐름이 다르다. 가운데는 [끝남], 곡선은 안으로 휜다(다가옴)."),
                }));

            AssetDatabase.SaveAssets();
            // 퍼즐 6b. 정우의 울림 #002 (7호실에 들렀을 때만): [끝남] + 여기 + 다가옴 + 결: 아픔
            // 붉은 결은 아직 못 읽는다. 맞히면 "partial"이라 핵과 자리만 도감에 남는다(결은 3장 p07b에서).
            var u06b = U(new[] { CoreGlyph.End }, Place.Here);
            u06b.Flow = Flow.Approach;
            u06b.Tone = Tone.Pain;
            Save(Make("p06b", PuzzleKind.Decode, u06b, chapter: 2,
                prompt: "정우의 울림. 붉은 떨림은 아직 읽을 수 없다. 핵, 자리, 흐름만 읽는다.",
                hint: "코러스가 보낸 말과 견줘 본다. 테두리가 다르다.",
                options: new[]
                {
                    O("끝이 여기로 다가온다", "partial"),
                    O("끝이 모두에게 다가온다", "wrong", "테두리가 닫혀 있다. 테두리 없음이 \"모두\", 닫힌 원은 \"여기\"다."),
                    O("끝이 여기에서 퍼져 간다", "wrong", "곡선이 안으로 휜다. 퍼짐이 아니라 다가옴이다."),
                }));

            // 퍼즐 6c. 기지의 자리 (조립): [있음] + [물], 여기. 게이지는 바뀌지 않는다
            var p06c = Make("p06c", PuzzleKind.Compose, U(new[] { CoreGlyph.Exist, CoreGlyph.Water }, Place.Here), chapter: 2,
                prompt: "우리는 물 위에 있다");
            p06c.availableCores = new[]
            {
                CoreGlyph.Exist, CoreGlyph.Water, CoreGlyph.Light, CoreGlyph.Sound,
                CoreGlyph.Touch, CoreGlyph.Gather, CoreGlyph.Motion,
            };
            Save(p06c);

            // 퍼즐 5r. 빛의 박자 (리듬, 처음): [빛] + 곁, 세 번 짧게. 맞힐 때까지 다시. 게이지는 바뀌지 않는다
            var p05r = Make("p05r", PuzzleKind.Rhythm, U(new[] { CoreGlyph.Light }, Place.Near), chapter: 2,
                prompt: "창밖 빛이 깜빡인 박자를 테두리에 그대로 울려 본다.\n테두리를 누를 때마다 리듬이 바뀌고, 소리로 들려준다.",
                hint: "빛은 길지 않았다. 짧게, 몇 번이었더라.");
            p05r.rhythmNear = 3;
            p05r.rhythmSolved = "빛과 같은 박자다. 짧게, 세 번.";
            p05r.rhythmWrong = "빛의 박자와 다르다. 빛은 짧게 깜빡였다.";
            Save(p05r);

            Debug.Log("2장 퍼즐 6개를 만들었습니다: " + Folder);
        }

        /// <summary>
        /// 3장 퍼즐. p07은 맞을 때까지 다시 고른다(게이지 변화 없음).
        /// p08a~e(다섯 가지 결)와 p09a~c(거짓 탐지)는 오답이 "missed"라 그대로 넘어가고,
        /// Ink가 정답 수를 세어 다 맞았을 때만 공명도 +1을 준다.
        /// </summary>
        [MenuItem("Last Translator/Create Chapter 3 Puzzles")]
        public static void CreateChapter3()
        {
            // 퍼즐 7. 없음으로 말하기: A [끝남] + 여기 / B [끝남] + [고요] + 여기
            Save(Pair(Make("p07", PuzzleKind.Decode, U(new[] { CoreGlyph.End }, Place.Here), chapter: 3,
                prompt: "B에는 반투명한 받침 문양이 핵 뒤에 겹쳐 있다. A는 받침이 없는 같은 문양.\n받침도 핵이다. 받침이 겹친 핵은 그 일이 \"비어 있다\"는 뜻이 된다.",
                options: new[]
                {
                    O("A 여기가 끝난다 · B 여기에 끝남이 없다", "solved"),
                    O("A 여기에 끝남이 없다 · B 여기가 끝난다", "wrong", "A와 B가 뒤바뀌었다. 받침 문양은 B에 있다."),
                    O("A 여기가 끝난다 · B 여기가 조용히 끝난다", "wrong", "받침을 꾸밈으로 읽었다. 받침이 겹친 핵은 그 일이 \"없다\"는 뜻이다."), // [고요]를 핵으로만 읽음
                }), U(new[] { CoreGlyph.End, CoreGlyph.Silence }, Place.Here)));

            // 퍼즐 8. 다섯 가지 결: [닿음] + 자리: 곁, 결만 다름
            var meanings = new[] { "곁에 닿는다.", "곁에 닿은 것 같다.", "곁에 닿고 싶다.", "곁에 닿아도 되는가?", "곁에 닿는 것이 아프다." };
            var tones = new[] { Tone.Clear, Tone.Cloudy, Tone.Wish, Tone.Open, Tone.Pain };
            for (int i = 0; i < 5; i++)
            {
                var u = U(new[] { CoreGlyph.Touch }, Place.Near);
                u.Tone = tones[i];
                var opts = new DecodeOption[5];
                for (int k = 0; k < 5; k++) opts[k] = O(meanings[k], k == i ? "correct" : "missed");
                Save(Make("p08" + (char)('a' + i), PuzzleKind.Decode, u, chapter: 3,
                    prompt: "핵의 색과 떨림이 결이다. 도감의 \"결\"에서 같은 색을 찾는다.",
                    hint: i == 4 ? "노트 6 여백: 붉은 떨림 = 아픔" : i == 1 ? "노트 6 여백: 회색 느린 떨림 = 짐작" : "",
                    options: opts));
            }

            // 퍼즐 9. 거짓 탐지: 바벨은 모든 울림을 "맑음"으로 읽고 [고요]를 버렸다
            var a = U(new[] { CoreGlyph.Break, CoreGlyph.Silence }, Place.Here);
            a.Tone = Tone.Clear;
            Save(Make("p09a", PuzzleKind.Decode, a, chapter: 3,
                prompt: "바벨의 번역: \"우리는 공격한다.\"",
                options: new[]
                {
                    O("참. 그대로 둔다", "missed"),
                    O("거짓. \"여기에 부숨이 없다.\"", "correct"),
                    O("거짓. \"곁에 부숨이 있다.\"", "missed"),
                }));

            var b = U(new[] { CoreGlyph.Fear }, Place.Here);
            b.Flow = Flow.Approach;
            b.Intensity = 4;
            b.Tone = Tone.Cloudy;
            Save(Make("p09b", PuzzleKind.Decode, b, chapter: 3,
                prompt: "바벨의 번역: \"너희에게 공포가 온다.\"",
                options: new[]
                {
                    O("참. 그대로 둔다", "missed"),
                    O("거짓. \"여기로 두려움이 다가온다.\"", "missed"), // 결(흐림)을 버림
                    O("거짓. \"여기로 두려움이 다가오는 것 같다.\"", "correct"),
                }));

            var c = U(new[] { CoreGlyph.Motion }, Place.There);
            c.Flow = Flow.Approach;
            c.Intensity = 2;
            c.Tone = Tone.Clear;
            Save(Make("p09c", PuzzleKind.Decode, c, chapter: 3,
                prompt: "바벨의 번역: \"배가 다가온다.\"",
                options: new[]
                {
                    O("참. 그대로 둔다", "correct"),
                    O("거짓. \"저기에 움직임이 없다.\"", "missed"),
                    O("거짓. \"여기로 움직임이 다가오는 것 같다.\"", "missed"),
                }));

            AssetDatabase.SaveAssets();
            // 퍼즐 7b. 미해독 울림 #002 (2장에 7호실에 들렀을 때만): 이번엔 붉은 결까지
            var u07b = U(new[] { CoreGlyph.End }, Place.Here);
            u07b.Flow = Flow.Approach;
            u07b.Tone = Tone.Pain;
            Save(Make("p07b", PuzzleKind.Decode, u07b, chapter: 3,
                prompt: "미해독 울림 #002. 노트 6 여백: 붉은 떨림 = 아픔.",
                options: new[]
                {
                    O("여기가 끝나 간다. 아프다.", "solved"),
                    O("모두가 끝나 간다. 아프다.", "wrong", "테두리가 닫혀 있다. 모두가 아니라 여기다."),
                    O("여기가 끝나 가기를 바란다.", "wrong", "결을 잘못 읽었다. 푸른 떨림이 바람, 붉은 떨림은 아픔이다."),
                }));

            // 퍼즐 7c. 미해독 울림 #001 (1장에 정우의 손을 지켜봤을 때만): [있음] 중심으로만 읽는다. 겹침의 다른 뜻은 4장 p10
            var u07c = U(new[] { CoreGlyph.Exist, CoreGlyph.Gather }, Place.Here);
            u07c.Flow = Flow.Approach;
            u07c.Intensity = 1;
            u07c.Tone = Tone.Cloudy;
            Save(Make("p07c", PuzzleKind.Decode, u07c, chapter: 3,
                prompt: "미해독 울림 #001. 두 핵이 한 원 안에 겹쳐 있다. 우선 [있음]을 중심에 두고 읽는다.\n노트 6 여백: 회색 느린 떨림 = 짐작.",
                options: new[]
                {
                    O("여기에 하나가 더 오는 것 같다", "solved"),
                    O("여기에 하나가 더 온다", "wrong", "결을 놓쳤다. 회색으로 옅어졌다 짙어지는 떨림은 짐작이다."),
                    O("여기에서 하나가 떠나는 것 같다", "wrong", "곡선이 안으로 휜다. 떠남이 아니라 다가옴이다."),
                }));

            // 퍼즐 7d. 일기 여백의 문양: [있음] + 여기, 돌아옴, 결: 흐림. 해원이 쓴 기억이 없다
            var u07d = U(new[] { CoreGlyph.Exist }, Place.Here);
            u07d.Flow = Flow.Return;
            u07d.Tone = Tone.Cloudy;
            Save(Make("p07d", PuzzleKind.Decode, u07d, chapter: 3,
                prompt: "일기장 여백. 내 글씨 옆에, 쓴 기억이 없는 문양이 하나 있다.",
                options: new[]
                {
                    O("여기가 있었던 것 같다", "solved"),
                    O("여기가 있었다", "wrong", "결을 놓쳤다. 회색으로 느리게 떨린다. 확실한 말이 아니라 짐작이다."),
                    O("여기가 있는 것 같다", "wrong", "흐름을 놓쳤다. 끝이 말린 곡선은 돌아옴, 이미 지나간 일이다."),
                    O("곁이 있었던 것 같다", "wrong", "테두리가 닫혀 있다. 곁이 아니라 여기다."),
                }));

            // 퍼즐 9d. 바다의 노래: [소리] + 모두, 퍼짐, 결: 열림. 갑판에서 듣는 코러스의 물음
            var u09d = U(new[] { CoreGlyph.Sound }, Place.All);
            u09d.Flow = Flow.Spread;
            u09d.Tone = Tone.Open;
            Save(Make("p09d", PuzzleKind.Decode, u09d, chapter: 3,
                prompt: "갑판. 구조물의 빛이 바다 위로 울림 하나를 낮게 흘려보낸다.",
                options: new[]
                {
                    O("모두에게 소리가 퍼져 나가도 되는가?", "solved"),
                    O("모두에게 소리가 퍼져 나간다", "wrong", "결을 놓쳤다. 금색으로 떨리다 끝이 끊긴다. 물음이다."),
                    O("곁에게 소리가 퍼져 나가도 되는가?", "wrong", "테두리가 없다. 곁이 아니라 모두다."),
                    O("모두에게 소리가 다가와도 되는가?", "wrong", "흐름을 놓쳤다. 화살이 안으로 휘지 않고 바깥으로 번진다. 퍼짐이다."),
                }));

            Debug.Log("3장 퍼즐 13개를 만들었습니다: " + Folder);
        }

        /// <summary>
        /// 4장 퍼즐. p10은 맞을 때까지 다시 고른다. p11은 세 해석 모두 결과로 넘어간다("둘 다"만 공명도 +1).
        /// p12는 정답 없는 자유 조립: 문법 안의 조합이면 무엇이든 보내고, 고른 핵 이름이 결과가 된다.
        /// </summary>
        [MenuItem("Last Translator/Create Chapter 4 Puzzles")]
        public static void CreateChapter4()
        {
            // 퍼즐 10. 두 겹의 울림: [있음] + [모임] 겹침, 여기, 다가옴, 세기 1, 흐림 (#001)
            var u10 = U(new[] { CoreGlyph.Exist, CoreGlyph.Gather }, Place.Here);
            u10.Flow = Flow.Approach;
            u10.Intensity = 1;
            u10.Tone = Tone.Cloudy;
            Save(Make("p10", PuzzleKind.Decode, u10, chapter: 4,
                prompt: "겹침 = 두 핵이 한 원 안에 겹쳐 있다. 순서가 없어서, 어느 핵을 중심으로 읽느냐에 따라 뜻이 갈린다.\n두 뜻을 모두 찾는다.",
                hint: "3장에서 읽은 뜻은 한쪽 핵 중심이었다.",
                options: new[]
                {
                    O("[있음] 중심: 여기에 있음이 하나 더 다가온다 · [모임] 중심: 여기로 하나가 더 합쳐진다", "solved"),
                    O("[있음] 중심: 여기에 있음이 하나 더 다가온다 · [모임] 중심: 여기에 모두가 모인다", "wrong", "자리를 놓쳤다. 닫힌 원은 \"모두\"가 아니라 \"여기\"다."),  // 자리를 모두로 읽음
                    O("[있음] 중심: 여기가 있다 · [모임] 중심: 여기가 모인다", "wrong", "흐름을 놓쳤다. 바깥 곡선이 안으로 휜다(다가옴)."),                         // 흐름을 버림
                }));

            // 퍼즐 11. 하나 됨: [끝남] + [모임] 겹침, 모두, 돌아옴, 세기 4
            var u11 = U(new[] { CoreGlyph.End, CoreGlyph.Gather }, Place.All);
            u11.Flow = Flow.Return;
            u11.Intensity = 4;
            Save(Make("p11", PuzzleKind.Decode, u11, chapter: 4,
                prompt: "기억 3. 모든 빛이 한 점으로 모여 하나의 큰 빛이 된다.",
                options: new[]
                {
                    O("모두가 함께 끝났다", "death"),
                    O("모두가 하나로 합쳐졌다", "merge"),
                    O("둘 다", "both"),
                }));

            // 퍼즐 12. 외로움 만들기 (역번역). 정답 없음. 자리는 여기로 고정해 미리 보여 준다.
            var p12 = Make("p12", PuzzleKind.Compose, U(new[] { CoreGlyph.Touch, CoreGlyph.Silence }, Place.Here), chapter: 4,
                prompt: "공명어에는 \"외로움\"이 없다. 핵 조각으로 울림을 만들어 에코에게 보낸다. 정답은 없다.\n" +
                        "만든 울림은 그대로 코러스의 새 단어가 된다.");
            p12.freeForm = true;
            p12.availableCores = new[]
            {
                CoreGlyph.Touch, CoreGlyph.Silence, CoreGlyph.Sound, CoreGlyph.Scatter, CoreGlyph.Cold,
                CoreGlyph.Seek, CoreGlyph.Warmth, CoreGlyph.Tremble, CoreGlyph.Gather, CoreGlyph.Same,
                CoreGlyph.Different, CoreGlyph.Echo, CoreGlyph.Exist, CoreGlyph.End,
            };
            p12.giveUpLabel = "모르겠다";
            p12.giveUpResult = "unknown";
            Save(p12);

            AssetDatabase.SaveAssets();
            // 퍼즐 11a. 기억의 입구: A [앎] + 여기 + 돌아옴 / B [줌] + 곁 + 다가옴
            var a11 = U(new[] { CoreGlyph.Know }, Place.Here);
            a11.Flow = Flow.Return;
            var b11 = U(new[] { CoreGlyph.Give }, Place.Near);
            b11.Flow = Flow.Approach;
            Save(Pair(Make("p11a", PuzzleKind.Decode, a11, chapter: 4,
                prompt: "에코가 울림 두 개를 잇달아 보낸다. 앎에 '돌아옴'이 붙으면 무엇이 되는지 생각한다.",
                options: new[]
                {
                    O("A 여기가 기억한다 · B 곁에 준다", "solved"),
                    O("A 여기가 알게 될 것이다 · B 곁에 준다", "wrong", "A의 곡선은 끝이 말려 있다. 돌아옴, 이미 일어난 일이다."),
                    O("A 여기가 기억한다 · B 곁이 준다", "wrong", "B의 테두리는 위가 열린 원, 곁이다. 곁은 주는 쪽이 아니라 받는 쪽이다."),
                }), b11));

            // 퍼즐 11b. 기억 4: [생겨남] + [고요] 겹침, 모두, 머무름 → 아무것도 새로 생기지 않는다
            var u11b = U(new[] { CoreGlyph.Arise, CoreGlyph.Silence }, Place.All);
            u11b.Flow = Flow.Stay;
            Save(Make("p11b", PuzzleKind.Decode, u11b, chapter: 4,
                prompt: "기억 4. 큰 빛이 같은 노래만 되풀이한다. 그 위로 깔리는 울림.",
                hint: "반투명한 받침은 3장 노트 4에서 봤다.",
                options: new[]
                {
                    O("모두에게 지금 새로 생기는 것이 없다", "solved"),
                    O("모두에게 지금 새것이 생긴다", "wrong", "받침을 놓쳤다. [고요]가 겹친 핵은 그 일이 비어 있다는 뜻이다."),
                    O("여기에 지금 새로 생기는 것이 없다", "wrong", "테두리가 없다. 여기가 아니라 모두다."),
                }));

            // 퍼즐 11c. 왜 왔는가: A [채움] + 모두 + 머무름 / B [구함] + [다름] 겹침, 저기, 다가옴
            var a11c = U(new[] { CoreGlyph.Fill }, Place.All);
            a11c.Flow = Flow.Stay;
            var b11c = U(new[] { CoreGlyph.Seek, CoreGlyph.Different }, Place.There);
            b11c.Flow = Flow.Approach;
            Save(Pair(Make("p11c", PuzzleKind.Decode, a11c, chapter: 4,
                prompt: "빛 무리 쪽에서 울림 두 개가 나란히 온다. 저들이 왜 왔는지에 대한 대답이다.",
                hint: "[채움]은 먹는 것이기도 하고 배고픔이기도 하다.",
                options: new[]
                {
                    O("A 모두가 지금 주린다 · B 다름을 구해 저기로 간다", "solved"),
                    O("A 모두가 지금 주린다 · B 다름을 구해 여기로 온다", "wrong", "B의 테두리는 점선 원, 저기다. 저들 쪽에서 보면 우리가 저기다."),
                    O("A 여기가 지금 주린다 · B 다름을 구해 저기로 간다", "wrong", "A에는 테두리가 없다. 여기가 아니라 모두다."),
                }), b11c));

            // 퍼즐 11d. 등대의 기억: [빛] + 저기, 돌아옴, 세기 3, 결: 맑음. 해원은 자기를 "저기"로 그렸다
            var u11d = U(new[] { CoreGlyph.Light }, Place.There);
            u11d.Flow = Flow.Return;
            u11d.Intensity = 3;
            u11d.Tone = Tone.Clear;
            Save(Make("p11d", PuzzleKind.Decode, u11d, chapter: 4,
                prompt: "등대를 떠올리며 손이 저절로 그린 문양. 무엇을 그렸는지 읽는다.",
                options: new[]
                {
                    O("저기에 큰 빛이 있었다", "solved"),
                    O("여기에 큰 빛이 있었다", "wrong", "테두리가 점선이다. 여기가 아니라 저기, 남의 일처럼 그렸다."),
                    O("저기로 큰 빛이 다가온다", "wrong", "곡선이 안으로 휘지 않고 끝이 말렸다. 다가옴이 아니라 돌아옴이다."),
                    O("저기에 작은 빛이 있었던 것 같다", "wrong", "바깥 고리가 셋이고 떨림이 없다. 큰 빛이고, 확실한 기억이다."),
                }));

            // 퍼즐 11e. 보고 전에 (조립): [끝남] + [모임], 저기. 사람 말보다 울림이 먼저 떠오른다
            var p11e = Make("p11e", PuzzleKind.Compose, U(new[] { CoreGlyph.End, CoreGlyph.Gather }, Place.There), chapter: 4,
                prompt: "저쪽은 하나로 모여서, 끝나 가고 있다");
            p11e.availableCores = new[]
            {
                CoreGlyph.End, CoreGlyph.Gather, CoreGlyph.Scatter, CoreGlyph.Exist,
                CoreGlyph.Same, CoreGlyph.Silence, CoreGlyph.Fear, CoreGlyph.Seek,
            };
            Save(p11e);

            // 퍼즐 10r. 아빠의 불 (리듬): [빛] + 여기, 두 번 길게. 어린 딸로 대답했을 때만. 게이지는 바뀌지 않는다
            var p10r = Make("p10r", PuzzleKind.Rhythm, U(new[] { CoreGlyph.Light }, Place.Here), chapter: 4,
                prompt: "아빠가 말한 \"여기 있다\"를 노트북 불빛으로 따라 해 본다.",
                hint: "아빠: \"두 번 길게는… 여기 있다는 거야.\"");
            p10r.rhythmHere = 2;
            p10r.rhythmSolved = "두 번, 길게. 화면 속 아빠가 고개를 끄덕인다.";
            p10r.rhythmExample = "여기 있다 (두 번 길게)";
            p10r.rhythmWrong = "아빠의 불과 박자가 다르다.";
            Save(p10r);

            Debug.Log("4장 퍼즐 9개를 만들었습니다: " + Folder);
        }

        /// <summary>
        /// 5장 퍼즐. p13은 오답이 다시 고르지 않고 넘어간다(정답만 공명도 +1).
        /// p14는 리듬 퍼즐: 여기 = 두 번 길게, 곁 = 세 번 짧게. 그만두면 "gave_up" → 엔딩 A.
        /// </summary>
        [MenuItem("Last Translator/Create Chapter 5 Puzzles")]
        public static void CreateChapter5()
        {
            // 퍼즐 13. 에코의 마지막 질문: [있음] + [구함] 겹침, 여기, 퍼짐, 세기 3, 열림
            var u13 = U(new[] { CoreGlyph.Exist, CoreGlyph.Seek }, Place.Here);
            u13.Flow = Flow.Spread;
            u13.Intensity = 3;
            u13.Tone = Tone.Open;
            Save(Make("p13", PuzzleKind.Decode, u13, chapter: 5,
                prompt: "다섯 층을 모두 읽는다. 문양 가장자리에 다른 테두리의 조각이 붙었다 떨어진다.",
                options: new[]
                {
                    O("여기가 곁을 구한다", "partial"),                                   // 흐름과 결을 버림
                    O("여기가 곁에 오래 있기를 구한다. 이걸 뭐라고 부르는가?", "correct"),
                    O("곁이 여기로 온다", "missed"),                                     // 흐름 반대
                }));

            // 퍼즐 14. 어울림 (진엔딩): [다름] + [모임], 자리 여기와 곁 동시, 결: 바람
            var u14 = new Utterance
            {
                Cores = new List<CoreGlyph> { CoreGlyph.Different, CoreGlyph.Gather },
                Places = new List<Place> { Place.Here, Place.Near },
                Tone = Tone.Wish,
            };
            var p14 = Make("p14", PuzzleKind.Rhythm, u14, chapter: 5,
                prompt: "하나의 울림에는 자리가 하나. 곁을 붙이면 튕겨 나간다.\n두 테두리에 각각 리듬을 주고, 함께 울린다.",
                hint: "아빠: \"세 번이면 괜찮다는 거야. 두 번 길게는 여기 있다는 거고.\"");
            p14.rhythmHere = 2;
            p14.rhythmNear = 3;
            p14.rhythmSolved = "두 테두리가 엇갈려 맞물린다. 다르지만, 곁에 있음.";
            p14.rhythmExample = "다르지만, 곁에 있음.";
            p14.giveUpLabel = "그만둔다 (내 말로 전한다)";
            p14.giveUpResult = "gave_up";
            Save(p14);

            AssetDatabase.SaveAssets();
            // 퍼즐 13b. 코러스의 공식 메시지: [끝남] + [고요] 겹침, 모두, 다가옴, 세기 3, 결: 바람
            var u13b = U(new[] { CoreGlyph.End, CoreGlyph.Silence }, Place.All);
            u13b.Flow = Flow.Approach;
            u13b.Intensity = 3;
            u13b.Tone = Tone.Wish;
            Save(Make("p13b", PuzzleKind.Decode, u13b, chapter: 5,
                prompt: "생중계 직전. 첫 협상 날과 같은 [끝남]인데, 받침과 결이 다르다. 옮기기 전에 먼저 읽는다.",
                options: new[]
                {
                    O("모두에게 끝이 오지 않기를 바란다", "solved"),
                    O("모두에게 끝이 다가오기를 바란다", "wrong", "받침을 놓쳤다. [고요]가 겹친 [끝남]은 끝이 비어 있다는 뜻이다."),
                    O("모두에게 끝이 오지 않는 것 같다", "wrong", "결을 잘못 읽었다. 푸른 떨림은 짐작이 아니라 바람이다."),
                }));

            // 퍼즐 13c. 아직 없는 말 대신: [다름] + [닿음], 곁. 정답은 하나지만 그만둘 수 있고, 게이지는 바뀌지 않는다
            var p13c = Make("p13c", PuzzleKind.Compose, U(new[] { CoreGlyph.Different, CoreGlyph.Touch }, Place.Near), chapter: 5,
                prompt: "다른 채로, 곁에 닿는다");
            p13c.availableCores = new[]
            {
                CoreGlyph.Same, CoreGlyph.Different, CoreGlyph.Touch, CoreGlyph.Gather,
                CoreGlyph.Exist, CoreGlyph.Silence, CoreGlyph.Seek, CoreGlyph.Warmth,
            };
            p13c.giveUpLabel = "아직은 보내지 않는다";
            p13c.giveUpResult = "gave_up";
            Save(p13c);

            // 퍼즐 13a. 마지막 아침의 인사: [빛] + 곁, 머무름, 결: 바람
            var u13a = U(new[] { CoreGlyph.Light }, Place.Near);
            u13a.Flow = Flow.Stay;
            u13a.Tone = Tone.Wish;
            Save(Make("p13a", PuzzleKind.Decode, u13a, chapter: 5,
                prompt: "식당 벽 화면. 바벨이 잡은 새벽 울림이 번역을 기다린다.\n바벨의 번역: \"너희 빛 정지.\"",
                options: new[]
                {
                    O("곁에 빛이 머물기를 바란다", "solved"),
                    O("곁에 빛이 머문다", "wrong", "결을 놓쳤다. 푸른 떨림은 바람이다."),
                    O("여기에 빛이 머물기를 바란다", "wrong", "테두리 위쪽이 열려 있다. 여기가 아니라 곁이다."),
                    O("곁의 빛이 멈추기를 바란다", "wrong", "바벨처럼 읽었다. 머무름은 멈춤이 아니라 지금 거기 있는 것이다."),
                }));

            // 퍼즐 13d. 두 겹의 마지막 울림 (A·B): A [끝남] 모두 다가옴 세기 4 아픔 / B [구함]+[다름] 여기 바람
            var a13d = U(new[] { CoreGlyph.End }, Place.All);
            a13d.Flow = Flow.Approach;
            a13d.Intensity = 4;
            a13d.Tone = Tone.Pain;
            var b13d = U(new[] { CoreGlyph.Seek, CoreGlyph.Different }, Place.Here);
            b13d.Tone = Tone.Wish;
            Save(Pair(Make("p13d", PuzzleKind.Decode, a13d, chapter: 5,
                prompt: "첫 협상 날의 울림(A) 위에 새 울림(B)이 겹쳐 온다. 둘을 함께 읽는다.",
                options: new[]
                {
                    O("A 모두에게 끝이 다가온다, 아프다 · B 여기가 다름을 구하기를 바란다", "solved"),
                    O("A 모두에게 끝이 다가온다, 아프다 · B 여기가 같음을 구하기를 바란다", "wrong", "B의 핵을 잘못 읽었다. 같음이 아니라 다름이다."),
                    O("A 모두에게 끝이 다가오기를 바란다 · B 여기가 다름을 구한다, 아프다", "wrong", "두 결이 뒤바뀌었다. 붉은 떨림은 A, 푸른 떨림은 B에 있다."),
                    O("A 곁에게 끝이 다가온다, 아프다 · B 여기가 다름을 구하기를 바란다", "wrong", "A의 테두리가 없다. 곁이 아니라 모두다."),
                }), b13d));

            Debug.Log("5장 퍼즐 6개를 만들었습니다: " + Folder);
        }

        static Utterance U(CoreGlyph[] cores, Place place) =>
            new Utterance { Cores = new List<CoreGlyph>(cores), Places = new List<Place> { place } };

        static DecodeOption O(string text, string result, string feedback = "") => new DecodeOption { text = text, result = result, feedback = feedback };

        static PuzzleDefinition Make(string id, PuzzleKind kind, Utterance u, int chapter = 1,
                                     string prompt = "", string hint = "", DecodeOption[] options = null)
        {
            var p = ScriptableObject.CreateInstance<PuzzleDefinition>();
            p.name = id;
            p.id = id;
            p.chapter = chapter;
            p.kind = kind;
            p.utterance = u;
            p.prompt = prompt;
            p.hint = hint;
            if (options != null) p.options = options;
            return p;
        }

        /// <summary>A·B 퍼즐: Make의 울림이 A, 여기 준 울림이 B. 둘 다 문양으로 나란히 보인다.</summary>
        static PuzzleDefinition Pair(PuzzleDefinition p, Utterance b)
        {
            p.paired = true;
            p.utteranceB = b;
            return p;
        }

        static void Save(PuzzleDefinition p)
        {
            string path = $"{Folder}/{p.id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<PuzzleDefinition>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(p, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(p);
            }
            else
            {
                AssetDatabase.CreateAsset(p, path);
            }
        }
    }
}
#endif
