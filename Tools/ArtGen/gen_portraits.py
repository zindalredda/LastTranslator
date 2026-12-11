"""
인물 초상 생성기 (300×340, 투명 배경, 2배로 찍어 600×680).
대사 창 왼쪽 위로 가슴 위까지 올라오는 초상. 아래 40px쯤은 대사 창에 가려진다.

배경과 같은 원칙을 따른다 (gen_backgrounds.py 머리말, 그래픽 초안 탭).
  - 얼굴은 그리지 않는다. 실루엣과 그 사람을 알아보게 하는 소품 하나.
  - 인간 쪽은 채도 낮은 남색·회색, 코러스 쪽(에코, 정우의 잔상)은 스스로 빛나는 청록.
  - 등대 호박색은 아버지에게만. 경고 빨강은 한 소령(군)에게만.
  - 윤곽 한쪽에 그 사람의 색으로 가는 빛(림 라이트)을 둔다.

실행: python Tools/ArtGen/gen_portraits.py [인물id ...] [--svg 폴더]
  --svg 폴더를 주면 PNG 대신 SVG 파일만 써 둔다 (피그마 초안에 가져갈 때).
출력: Assets/_Project/Art/Characters/portrait_<id>.png
"""
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from render import svg_to_png  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Characters")
W, H = 300, 340
SCALE = 2

NAVY = "#0B1A2B"
BODY = "#1B3247"
BODY_D = "#122536"
GRAY = "#8A949E"
PAPER = "#EDE6D6"
TEAL = "#3FD1C4"
AMBER = "#FFB547"
RED = "#E0564B"
STEEL = "#7FA3C0"

DEFS = """
<defs>
  <radialGradient id="card" cx="50%" cy="62%" r="58%">
    <stop offset="0" stop-color="#0B1A2B" stop-opacity="0.8"/>
    <stop offset="0.7" stop-color="#0B1A2B" stop-opacity="0.45"/>
    <stop offset="1" stop-color="#0B1A2B" stop-opacity="0"/>
  </radialGradient>
  <radialGradient id="halo" cx="50%" cy="42%" r="55%">
    <stop offset="0" stop-color="{halo}" stop-opacity="0.32"/>
    <stop offset="1" stop-color="{halo}" stop-opacity="0"/>
  </radialGradient>
  <linearGradient id="fadeBody" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="{body}"/>
    <stop offset="1" stop-color="#0A1622"/>
  </linearGradient>
  <filter id="hand" x="-5%" y="-5%" width="110%" height="110%">
    <feTurbulence type="fractalNoise" baseFrequency="0.035" numOctaves="2" seed="7" result="n"/>
    <feDisplacementMap in="SourceGraphic" in2="n" scale="3" xChannelSelector="R" yChannelSelector="G"/>
  </filter>
  <filter id="glow" x="-30%" y="-30%" width="160%" height="160%">
    <feGaussianBlur stdDeviation="3" result="b"/>
    <feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge>
  </filter>
  <filter id="soft"><feGaussianBlur stdDeviation="6"/></filter>
</defs>
"""

# 기본 흉상: 머리(타원) + 목 + 어깨. cx 150 기준.
HEAD = (150, 128, 44, 52)


def shoulders(width=118, top=218, slope=34):
    l, r = 150 - width, 150 + width
    return (f"M{l} 340 C{l} {top + slope + 30} {l + 30} {top + 12} {150 - 40} {top} "
            f"L{150 + 40} {top} C{r - 30} {top + 12} {r} {top + slope + 30} {r} 340 Z")


def bust(rim, hair="", collar="", extra_back="", extra_front="", rim_side=1, body=BODY):
    cx, cy, rx, ry = HEAD
    neck = f'<rect x="{cx - 17}" y="{cy + 34}" width="34" height="46" fill="{body}"/>'
    head = f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" fill="{body}"/>'
    # 림 라이트: 머리와 어깨 한쪽 윤곽만 가늘게
    sx = cx + rim_side * (rx - 2)
    rim_head = (f'<path d="M{cx + rim_side * 8} {cy - ry + 2} A{rx} {ry} 0 0 {1 if rim_side > 0 else 0} '
                f'{sx} {cy + 22}" fill="none" stroke="{rim}" stroke-width="3" stroke-linecap="round" opacity="0.95"/>')
    rim_sh = (f'<path d="M{150 + rim_side * 44} 220 C{150 + rim_side * 88} 228 {150 + rim_side * 114} 262 '
              f'{150 + rim_side * 118} 330" fill="none" stroke="{rim}" stroke-width="2" stroke-linecap="round" opacity="0.6"/>')
    return (f'{extra_back}<path d="{shoulders()}" fill="url(#fadeBody)"/>{neck}{collar}{head}{hair}'
            f'<g filter="url(#glow)">{rim_head}{rim_sh}</g>{extra_front}')


def frame(inner, halo, body=BODY):
    d = DEFS.replace("{halo}", halo).replace("{body}", body)
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{W * SCALE}" height="{H * SCALE}" viewBox="0 0 {W} {H}">'
            f'{d}<ellipse cx="150" cy="220" rx="150" ry="170" fill="url(#card)"/>'
            f'<ellipse cx="150" cy="150" rx="150" ry="150" fill="url(#halo)"/>'
            f'<g filter="url(#hand)">{inner}</g>'
            f'</svg>')


# ── 인물 ─────────────────────────────

def haewon():
    # 해원: 어깨까지 오는 머리, 접속 헤드셋(귀 위 청록 링)
    hair = (f'<path d="M104 132 C98 72 202 64 196 132 C198 168 192 196 186 214 L176 214 C184 180 186 150 178 112 '
            f'C160 96 140 96 122 112 C114 150 116 180 124 214 L114 214 C108 196 102 168 104 132 Z" fill="{BODY_D}"/>')
    headset = (f'<path d="M106 112 C110 64 190 64 194 112" fill="none" stroke="{GRAY}" stroke-width="5" stroke-linecap="round"/>'
               f'<rect x="186" y="110" width="16" height="34" rx="7" fill="#1E3346" stroke="{GRAY}" stroke-width="2"/>'
               f'<g filter="url(#glow)"><circle cx="194" cy="127" r="5" fill="{TEAL}"/></g>'
               f'<path d="M194 144 C196 166 182 176 166 178" fill="none" stroke="{GRAY}" stroke-width="2.4"/>')
    return frame(bust(TEAL, hair=hair, extra_front=headset), TEAL)


def dohyun():
    # 도현: 짧은 머리, 정장 깃과 넥타이, 귀에 통역 이어피스
    hair = f'<path d="M108 116 C104 70 196 66 194 116 C184 96 120 92 108 116 Z" fill="{BODY_D}"/>'
    collar = (f'<path d="M110 220 L150 290 L190 220 L176 214 L150 256 L124 214 Z" fill="#22384D"/>'
              f'<path d="M140 222 L150 236 L160 222 L156 300 L150 312 L144 300 Z" fill="#3A5468"/>'
              f'<path d="M126 214 L150 252 L174 214" fill="none" stroke="{PAPER}" stroke-width="2.4" opacity="0.75"/>')
    piece = (f'<path d="M106 132 C98 140 100 160 112 168" fill="none" stroke="{STEEL}" stroke-width="2"/>'
             f'<circle cx="106" cy="130" r="4" fill="{STEEL}"/>')
    return frame(bust(STEEL, hair=hair, collar=collar, extra_front=piece, rim_side=-1), STEEL)


def jian():
    # 지안: 묶은 머리, 손에 든 커피잔과 김
    hair = (f'<path d="M106 120 C102 70 198 68 194 120 C186 98 116 96 106 120 Z" fill="{BODY_D}"/>'
            f'<ellipse cx="150" cy="74" rx="16" ry="12" fill="{BODY_D}"/>')
    cup = (f'<path d="M196 262 L234 262 L230 306 L200 306 Z" fill="#2A4256" stroke="{PAPER}" stroke-width="2"/>'
           f'<path d="M234 272 C246 272 246 292 232 292" fill="none" stroke="{PAPER}" stroke-width="2"/>'
           f'<path d="M186 310 C196 296 232 296 244 310" fill="{BODY}" />'
           f'<g opacity="0.7" fill="none" stroke="{PAPER}" stroke-width="2" stroke-linecap="round">'
           f'<path d="M208 252 C200 240 216 232 208 218"/><path d="M222 252 C214 238 230 230 222 212"/></g>')
    return frame(bust(TEAL, hair=hair, extra_front=cup), TEAL)


def father():
    # 아버지: 성긴 머리, 두꺼운 카디건 깃, 호박색 등불이 한쪽에서
    hair = f'<path d="M110 108 C116 78 184 76 190 108 C176 92 124 92 110 108 Z" fill="#33414C"/>'
    collar = (f'<path d="M106 222 L138 300 L150 246 L162 300 L194 222 L178 216 L150 240 L122 216 Z" fill="#2B2A2A"/>'
              f'<circle cx="146" cy="276" r="3" fill="#5A544C"/><circle cx="146" cy="300" r="3" fill="#5A544C"/>')
    lamp = (f'<g filter="url(#glow)"><circle cx="40" cy="96" r="9" fill="{AMBER}"/></g>'
            f'<path d="M40 96 L120 70 L120 124 Z" fill="{AMBER}" opacity="0.12"/>')
    return frame(bust(AMBER, hair=hair, collar=collar, extra_back=lamp, rim_side=-1, body="#1E2328"), AMBER, body="#1E2328")


def major_han():
    # 한 소령: 정모, 어깨 견장, 빨간 경고색 림
    cap = (f'<path d="M100 104 C100 70 200 70 200 104 Z" fill="#1F2D24"/>'
           f'<path d="M92 104 L208 104 L196 118 L104 118 Z" fill="#141E18"/>'
           f'<rect x="140" y="80" width="20" height="14" rx="2" fill="{GRAY}"/>')
    boards = (f'<rect x="58" y="236" width="52" height="12" rx="3" fill="#2E3B30" transform="rotate(14 84 242)"/>'
              f'<rect x="190" y="236" width="52" height="12" rx="3" fill="#2E3B30" transform="rotate(-14 216 242)"/>'
              f'<g fill="{PAPER}" opacity="0.8"><circle cx="76" cy="240" r="2.4"/><circle cx="86" cy="243" r="2.4"/>'
              f'<circle cx="214" cy="243" r="2.4"/><circle cx="224" cy="240" r="2.4"/></g>')
    return frame(bust(RED, hair=cap, collar=boards, body="#1A2620"), RED, body="#1A2620")


def jungwoo():
    # 정우: 실루엣이 청록 잔상으로 번지고 어긋나 있다
    ghost = (f'<g opacity="0.45" transform="translate(14 -6)"><path d="{shoulders()}" fill="none" stroke="{TEAL}" stroke-width="2"/>'
             f'<ellipse cx="150" cy="128" rx="44" ry="52" fill="none" stroke="{TEAL}" stroke-width="2"/></g>'
             f'<g opacity="0.25" transform="translate(28 -12)" filter="url(#soft)"><ellipse cx="150" cy="128" rx="44" ry="52" fill="{TEAL}"/></g>')
    trails = (f'<g filter="url(#glow)" fill="none" stroke="{TEAL}" stroke-width="2" stroke-linecap="round" opacity="0.8">'
              f'<path d="M206 150 C236 140 250 170 270 160"/><path d="M200 182 C232 186 240 214 266 206"/></g>')
    return frame(bust(TEAL, extra_back=ghost, extra_front=trails), TEAL)


def echo():
    # 에코: 사람 모양 윤곽 안에 별빛. 배경의 기억 장면과 같은 그림말
    stars = "".join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{c}"/>' for x, y, r, c in [
        (150, 110, 2.4, PAPER), (134, 140, 1.6, TEAL), (166, 150, 1.8, AMBER), (128, 250, 1.6, PAPER),
        (176, 236, 2, TEAL), (150, 290, 1.8, PAPER), (110, 300, 1.4, TEAL), (196, 300, 1.6, STEEL), (142, 196, 1.4, PAPER)])
    body = (f'<g filter="url(#glow)" fill="none" stroke="{TEAL}" stroke-width="2.4">'
            f'<ellipse cx="150" cy="128" rx="40" ry="46"/><path d="{shoulders(110, 214)}"/></g>{stars}')
    return frame(body, TEAL)


def babel():
    # 바벨: 사람이 아니다. 화면 안의 파형과 끊긴 주어 자리
    bars = "".join(f'<rect x="{70 + i * 16}" y="{170 - h / 2}" width="8" height="{h}" rx="3" fill="{STEEL}" opacity="0.85"/>'
                   for i, h in enumerate([18, 40, 70, 46, 96, 58, 30, 84, 40, 22]))
    body = (f'<rect x="46" y="86" width="208" height="170" rx="10" fill="#122131" stroke="{GRAY}" stroke-width="2"/>{bars}'
            f'<rect x="70" y="222" width="46" height="12" rx="3" fill="none" stroke="{RED}" stroke-width="2" stroke-dasharray="4 3"/>'
            f'<rect x="124" y="222" width="104" height="12" rx="3" fill="{GRAY}" opacity="0.5"/>'
            f'<rect x="132" y="256" width="36" height="40" fill="#0F1C2A"/><rect x="96" y="294" width="108" height="10" rx="4" fill="#0F1C2A"/>')
    return frame(body, STEEL)


def nurse():
    # 간호사: 단정히 묶은 머리, 가슴의 명찰과 손전등 펜
    hair = (f'<path d="M106 120 C102 70 198 68 194 120 C186 98 116 96 106 120 Z" fill="{BODY_D}"/>'
            f'<ellipse cx="150" cy="168" rx="0" ry="0"/>')
    badge = (f'<rect x="168" y="250" width="40" height="26" rx="3" fill="{PAPER}" opacity="0.85"/>'
             f'<rect x="174" y="258" width="28" height="3" fill="{NAVY}"/><rect x="174" y="265" width="18" height="3" fill="{NAVY}"/>'
             f'<rect x="114" y="246" width="5" height="34" rx="2" fill="{GRAY}"/>')
    return frame(bust(STEEL, hair=hair, extra_front=badge, body="#1B2E3E"), STEEL, body="#1B2E3E")


def captain():
    # 함장: 챙 모자와 무전기
    cap = (f'<path d="M100 106 C100 74 200 74 200 106 Z" fill="#E7E3D8" opacity="0.9"/>'
           f'<path d="M94 106 L206 106 L196 118 L104 118 Z" fill="#141E28"/>')
    radio = (f'<rect x="196" y="250" width="26" height="54" rx="4" fill="#24384A" stroke="{GRAY}" stroke-width="2"/>'
             f'<line x1="214" y1="250" x2="214" y2="226" stroke="{GRAY}" stroke-width="3"/>'
             f'<circle cx="209" cy="268" r="3" fill="{RED}"/>')
    return frame(bust(STEEL, hair=cap, extra_front=radio), STEEL)


def chair():
    # 위원회 의장: 정장 실루엣과 회담 마이크
    hair = f'<path d="M108 114 C104 72 196 70 194 114 C184 96 120 94 108 114 Z" fill="{BODY_D}"/>'
    collar = (f'<path d="M116 218 L150 280 L184 218 L172 214 L150 250 L128 214 Z" fill="#22384D"/>')
    mic = (f'<path d="M60 340 L60 280 C60 262 84 248 102 244" fill="none" stroke="{GRAY}" stroke-width="4"/>'
           f'<rect x="96" y="236" width="20" height="12" rx="5" fill="{GRAY}" transform="rotate(-24 106 242)"/>'
           f'<g filter="url(#glow)"><circle cx="66" cy="300" r="3" fill="{RED}"/></g>')
    return frame(bust(STEEL, hair=hair, collar=collar, extra_front=mic, rim_side=-1), STEEL)


PORTRAITS = {
    "haewon": haewon, "dohyun": dohyun, "jian": jian, "father": father, "major_han": major_han,
    "jungwoo": jungwoo, "echo": echo, "babel": babel, "nurse": nurse, "captain": captain, "chair": chair,
}


def main(argv):
    svg_dir = None
    if "--svg" in argv:
        i = argv.index("--svg")
        svg_dir = argv[i + 1]
        argv = argv[:i] + argv[i + 2:]
    ids = argv or list(PORTRAITS)
    for pid in ids:
        svg = PORTRAITS[pid]()
        if svg_dir:
            os.makedirs(svg_dir, exist_ok=True)
            with open(os.path.join(svg_dir, f"portrait_{pid}.svg"), "w", encoding="utf-8") as f:
                f.write(svg)
        else:
            svg_to_png(svg, os.path.join(OUT, f"portrait_{pid}.png"), W * SCALE, H * SCALE)
        print("ok", pid)


if __name__ == "__main__":
    main(sys.argv[1:])
