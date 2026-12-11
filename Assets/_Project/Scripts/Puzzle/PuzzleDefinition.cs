using System;
using LastTranslator.Core.Glyphs;
using UnityEngine;

namespace LastTranslator.Puzzle
{
    /// <summary>
    /// 퍼즐 하나 = 에셋 하나. ScriptableObjects/Puzzles/p01.asset ~ p14.asset.
    /// id는 Ink 태그 "# puzzle: p07"과 같아야 한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Last Translator/Puzzle")]
    public sealed class PuzzleDefinition : ScriptableObject
    {
        public string id = "p01";
        public int chapter = 1;

        [Tooltip("코러스가 보내는 울림 (해독 퍼즐) 또는 만들어야 할 울림 (조립 퍼즐)")]
        public Utterance utterance = new Utterance();

        [Tooltip("A·B 두 울림을 견주는 퍼즐 (p06 세기, p07 받침). 켜면 utterance는 A, utteranceB는 B로 나란히 그린다")]
        public bool paired;
        public Utterance utteranceB = new Utterance();

        public PuzzleKind kind = PuzzleKind.Decode;

        [Tooltip("화면 위쪽 안내문 또는 조립 퍼즐의 입력창 초기값")]
        [TextArea] public string prompt = "";

        [Tooltip("막혔을 때 보여 줄 힌트 (비워 두면 없음)")]
        public string hint = "";

        [Tooltip("해독 퍼즐의 선택지. result는 Ink의 puzzle_result로 넘어간다.\n" +
                 "result가 \"wrong\"이면 오답: 불협화음을 내고 다시 고르게 한다.")]
        public DecodeOption[] options = Array.Empty<DecodeOption>();

        [Tooltip("조립 퍼즐에서 쓸 수 있는 핵 조각")]
        public CoreGlyph[] availableCores = Array.Empty<CoreGlyph>();

        [Tooltip("조립 퍼즐: 정답 없이 문법 안의 조합이면 무엇이든 보낼 수 있다 (4장 외로움).\n" +
                 "결과는 고른 핵 이름을 +로 이은 글자, 예: \"Touch+Silence\"")]
        public bool freeForm;

        [Tooltip("처음 이 퍼즐을 열면 도감이 저절로 열리고 울림의 층을 하나씩 짚어 준다 (한 번만, 회차를 넘어 기억)")]
        public bool lexiconCoach;

        [Tooltip("이 글자가 있으면 그만두기 버튼이 생긴다. 누르면 giveUpResult를 돌려준다.")]
        public string giveUpLabel = "";
        public string giveUpResult = "";

        [Header("리듬 퍼즐")]
        [Tooltip("닫힌 원(여기) 테두리의 정답 리듬: 0 없음, 1 한 번, 2 두 번 길게, 3 세 번 짧게. -1이면 이 테두리는 없다")]
        public int rhythmHere = -1;
        [Tooltip("열린 원(곁) 테두리의 정답 리듬. -1이면 이 테두리는 없다")]
        public int rhythmNear = -1;
        [Tooltip("맞췄을 때 나오는 한 줄")]
        public string rhythmSolved = "";
        [Tooltip("맞히면 도감에 남길 예문 (비우면 도감에 적지 않음)")]
        public string rhythmExample = "";
        [Tooltip("틀렸을 때 나오는 한 줄 (비우면 기본 문구)")]
        public string rhythmWrong = "";

        public bool TwoRings => rhythmHere >= 0 && rhythmNear >= 0;
    }

    public enum PuzzleKind
    {
        Decode,   // 울림을 보고 번역 선택지를 고름 (1~3장)
        Compose,  // 핵 조각을 끌어다 울림을 만듦 (4장 외로움, 5장 [어울림])
        Rhythm,   // 불빛 리듬 (2장 p05r, 4장 p10r, 5장 p14)
    }

    [Serializable]
    public sealed class DecodeOption
    {
        public string text;    // "빛이 곁으로 다가온다"
        public string result;  // Ink로 넘길 값
        [Tooltip("오답(wrong)일 때 어느 층을 놓쳤는지 알려 주는 한 줄. 비우면 일반 문구만 나온다")]
        public string feedback;
    }
}
