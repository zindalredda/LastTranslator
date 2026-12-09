using System;
using LastTranslator.Core.Glyphs;
using UnityEngine;

namespace LastTranslator.Glyphs
{
    /// <summary>
    /// 문양 스프라이트 묶음. ScriptableObjects/GlyphLibrary.asset 하나만 둔다.
    /// Build Game Scene 메뉴가 Art/Glyphs의 PNG(Tools/ArtGen/gen_glyphs.py로 생성)로 자동으로 채운다.
    /// 배열 순서는 Core / Place / Flow enum 순서와 같아야 한다.
    /// 모든 층은 같은 크기 캔버스(±7단위)에 그려져 있어 같은 크기 Image로 겹치면 위치가 맞는다.
    /// </summary>
    [CreateAssetMenu(menuName = "Last Translator/Glyph Library")]
    public sealed class GlyphLibrary : ScriptableObject
    {
        [Tooltip("① 핵 24개 (Art/Glyphs/Cores)")]
        public Sprite[] cores = new Sprite[24];

        [Tooltip("② 자리 테두리: 여기, 곁, 저기 (모두는 테두리 없음)")]
        public Sprite[] rims = new Sprite[3];

        [Tooltip("③ 흐름 화살: 다가옴, 머무름, 퍼짐, 돌아옴")]
        public Sprite[] flows = new Sprite[4];

        [Tooltip("④ 세기 고리: 1~4번째 고리 (세기만큼 겹쳐 그림)")]
        public Sprite[] rings = new Sprite[4];

        public Sprite CoreSprite(CoreGlyph c) => cores[(int)c];
        public Sprite Rim(Place p) => p == Place.All ? null : rims[(int)p];
        public Sprite FlowArrow(Flow f) => f == Flow.None ? null : flows[(int)f - 1];
        public Sprite Ring(int index) => index >= 0 && index < rings.Length ? rings[index] : null;

        void OnValidate()
        {
            if (cores.Length != 24) Array.Resize(ref cores, 24);
            if (rims.Length != 3) Array.Resize(ref rims, 3);
            if (flows.Length != 4) Array.Resize(ref flows, 4);
            if (rings.Length != 4) Array.Resize(ref rings, 4);
        }
    }
}
