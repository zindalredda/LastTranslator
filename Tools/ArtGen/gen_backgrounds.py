"""
장면 배경 생성기 (1920×1080). ScreenFx의 # scene: id와 같은 이름으로 bg_<id>.png를 만든다.

그래픽 초안 탭의 방향을 따른다.
  - 인간 쪽(기지, 방, 사람)은 채도 낮은 남색·회색, 코러스(구조물, 빛)는 스스로 빛나는 청록.
  - 등대 호박색은 아버지와 등대에만.
  - 인물은 얼굴 없이 실루엣과 소품 하나. 장면에 늘 있는 사람만 그린다
    (7호실의 정우, 공명실 유리창 너머의 지안).
  - 화면 아래 300px는 대사 창에 가리므로 중요한 것은 위쪽 2/3에 둔다.

실행: python Tools/ArtGen/gen_backgrounds.py [장면id ...] [--raw]
그린 뒤 finish.py가 빛 번짐·빛살·바닥 반사·색보정·그레인을 입힌다 (--raw면 생략).
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(__file__))
from render import svg_to_png  # noqa: E402
from finish import finish  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Backgrounds")
W, H = 1920, 1080

NAVY = "#0B1A2B"
GRAY = "#8A949E"
PAPER = "#F2EFE8"
TEAL = "#3FD1C4"
AMBER = "#FFB547"
RED = "#E0564B"

DEFS = f"""
<defs>
  <filter id="glow" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="14"/></filter>
  <filter id="glowS" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="5"/></filter>
  <filter id="soft" x="-10%" y="-10%" width="120%" height="120%"><feGaussianBlur stdDeviation="2.2"/></filter>
  <radialGradient id="vignette" cx="50%" cy="45%" r="75%">
    <stop offset="55%" stop-color="#000" stop-opacity="0"/>
    <stop offset="100%" stop-color="#000" stop-opacity="0.62"/>
  </radialGradient>
  <linearGradient id="nightSky" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#050C16"/><stop offset="1" stop-color="#10263A"/>
  </linearGradient>
  <linearGradient id="duskSky" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#0A1626"/><stop offset="0.75" stop-color="#1E3A4E"/><stop offset="1" stop-color="#3B5566"/>
  </linearGradient>
  <linearGradient id="sea" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#0F2A3D"/><stop offset="1" stop-color="#040B14"/>
  </linearGradient>
  <linearGradient id="wall" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#1B2530"/><stop offset="1" stop-color="#111821"/>
  </linearGradient>
  <linearGradient id="wallWarm" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#211E1A"/><stop offset="1" stop-color="#141210"/>
  </linearGradient>
  <linearGradient id="floor" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#151C25"/><stop offset="1" stop-color="#0A0F15"/>
  </linearGradient>
  <linearGradient id="deep" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#0D2A3C"/><stop offset="1" stop-color="#020812"/>
  </linearGradient>
  <radialGradient id="tealPool" cx="50%" cy="50%" r="50%">
    <stop offset="0" stop-color="{TEAL}" stop-opacity="0.55"/><stop offset="1" stop-color="{TEAL}" stop-opacity="0"/>
  </radialGradient>
  <radialGradient id="amberPool" cx="50%" cy="50%" r="50%">
    <stop offset="0" stop-color="{AMBER}" stop-opacity="0.45"/><stop offset="1" stop-color="{AMBER}" stop-opacity="0"/>
  </radialGradient>
  <radialGradient id="screenPool" cx="50%" cy="50%" r="50%">
    <stop offset="0" stop-color="#9FC4E0" stop-opacity="0.35"/><stop offset="1" stop-color="#9FC4E0" stop-opacity="0"/>
  </radialGradient>
</defs>"""


# ── 부품 ─────────────────────────────

def rect(x, y, w, h, fill, extra=""):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{fill}" {extra}/>'


def sky_and_sea(x, y, w, h, horizon, sky="nightSky", waves=True, seed=1):
    """창이나 화면 안의 바다 풍경. horizon은 영역 안에서의 비율(0~1)."""
    hy = y + h * horizon
    out = [rect(x, y, w, hy - y, f"url(#{sky})"), rect(x, hy, w, y + h - hy, "url(#sea)")]
    if waves:
        rnd = random.Random(seed)
        for i in range(int(h * (1 - horizon) / 14)):
            wy = hy + 6 + i * 14 + rnd.uniform(-3, 3)
            wx = x + rnd.uniform(0, w * 0.7)
            wl = rnd.uniform(w * 0.05, w * 0.25)
            op = 0.06 + 0.10 * (i / max(1, h * (1 - horizon) / 14))
            out.append(f'<path d="M{wx:.0f},{wy:.0f} h{wl:.0f}" stroke="#7FA6BF" stroke-opacity="{op:.2f}" stroke-width="2" stroke-linecap="round"/>')
    return out


def structure(cx, base_y, s=1.0, bright=1.0):
    """코러스의 구조물: 수평선 위로 솟은 겹친 빛의 고리와 기둥. 늘 청록으로 스스로 빛난다."""
    g = []
    # 바다에 비친 빛
    g.append(f'<ellipse cx="{cx}" cy="{base_y + 40 * s}" rx="{260 * s}" ry="{40 * s}" fill="url(#tealPool)" opacity="{0.8 * bright:.2f}"/>')
    # 큰 후광
    g.append(f'<ellipse cx="{cx}" cy="{base_y - 90 * s}" rx="{230 * s}" ry="{150 * s}" fill="url(#tealPool)" opacity="{0.55 * bright:.2f}"/>')
    shape = []
    # 기둥들 (가운데가 가장 높음)
    for i, (dx, hgt) in enumerate([(-120, 70), (-75, 120), (-35, 175), (0, 220), (35, 165), (78, 110), (120, 60)]):
        x = cx + dx * s
        shape.append(f'<path d="M{x - 6 * s:.1f},{base_y} L{x:.1f},{base_y - hgt * s:.1f} L{x + 6 * s:.1f},{base_y} Z" fill="{TEAL}" fill-opacity="0.35"/>')
        shape.append(f'<circle cx="{x:.1f}" cy="{base_y - hgt * s:.1f}" r="{3.2 * s:.1f}" fill="{PAPER}"/>')
    # 겹친 고리 (문양 격자 [울림]을 닮음)
    for r, op in ((60, 0.9), (95, 0.6), (130, 0.35)):
        shape.append(f'<ellipse cx="{cx}" cy="{base_y - 110 * s}" rx="{r * s:.1f}" ry="{r * 0.32 * s:.1f}" fill="none" stroke="{TEAL}" stroke-opacity="{op}" stroke-width="{2.4 * s:.1f}"/>')
    inner = "\n".join(shape)
    g.append(f'<g filter="url(#glow)" opacity="{0.9 * bright:.2f}">{inner}</g>')
    g.append(f'<g opacity="{bright:.2f}">{inner}</g>')
    return g


def window(x, y, w, h, inner, frame="#2A3540", mullions=1):
    """창틀 + 안쪽 풍경(inner: 요소 리스트)."""
    cid = f"clip{x}_{y}_{w}"
    out = [f'<clipPath id="{cid}"><rect x="{x}" y="{y}" width="{w}" height="{h}"/></clipPath>',
           f'<g clip-path="url(#{cid})">' + "\n".join(inner) + "</g>",
           f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="none" stroke="{frame}" stroke-width="14"/>']
    for i in range(1, mullions + 1):
        mx = x + w * i / (mullions + 1)
        out.append(f'<line x1="{mx:.0f}" y1="{y}" x2="{mx:.0f}" y2="{y + h}" stroke="{frame}" stroke-width="8"/>')
    return out


def person(x, y, s=1.0, fill="#05090E", prop=None, facing=0):
    """서 있는 실루엣. (x, y) = 발 가운데. prop: headphones / hat / bracelet."""
    hs = 26 * s
    out = [f'<g fill="{fill}">',
           f'<circle cx="{x}" cy="{y - 228 * s}" r="{hs}"/>',
           f'<path d="M{x - 48 * s},{y - 190 * s} Q{x},{y - 212 * s} {x + 48 * s},{y - 190 * s} '
           f'L{x + 40 * s},{y - 60 * s} L{x + 30 * s},{y} L{x - 30 * s},{y} L{x - 40 * s},{y - 60 * s} Z"/>',
           '</g>']
    if prop == "headphones":
        out.append(f'<path d="M{x - hs - 4},{y - 228 * s} A{hs + 4},{hs + 4} 0 0 1 {x + hs + 4},{y - 228 * s}" fill="none" stroke="{GRAY}" stroke-width="{5 * s}"/>')
        out.append(f'<rect x="{x - hs - 10 * s}" y="{y - 238 * s}" width="{12 * s}" height="{22 * s}" rx="4" fill="{GRAY}"/>')
        out.append(f'<rect x="{x + hs - 2 * s}" y="{y - 238 * s}" width="{12 * s}" height="{22 * s}" rx="4" fill="{GRAY}"/>')
    return out


def seated(x, y, s=1.0, fill="#05090E", hand_trail=False):
    """의자에 앉아 창을 보는 실루엣 (뒷모습)."""
    out = [f'<g fill="{fill}">',
           f'<circle cx="{x}" cy="{y - 175 * s}" r="{24 * s}"/>',
           f'<path d="M{x - 44 * s},{y - 140 * s} Q{x},{y - 160 * s} {x + 44 * s},{y - 140 * s} L{x + 50 * s},{y - 40 * s} L{x - 50 * s},{y - 40 * s} Z"/>',
           f'<rect x="{x - 60 * s}" y="{y - 40 * s}" width="{120 * s}" height="{14 * s}"/>',
           f'<rect x="{x - 56 * s}" y="{y - 26 * s}" width="{8 * s}" height="{26 * s}"/>',
           f'<rect x="{x + 48 * s}" y="{y - 26 * s}" width="{8 * s}" height="{26 * s}"/>',
           '</g>']
    if hand_trail:
        # 허공에 문양을 그리는 손끝의 희미한 빛 잔상
        hx, hy = x + 62 * s, y - 150 * s
        out.append(f'<path d="M{hx},{hy} q30,-40 60,-10 t40,-30" fill="none" stroke="{TEAL}" stroke-opacity="0.55" stroke-width="3" filter="url(#glowS)"/>')
        out.append(f'<path d="M{hx},{hy} q30,-40 60,-10 t40,-30" fill="none" stroke="{TEAL}" stroke-opacity="0.8" stroke-width="1.6"/>')
        out.append(f'<circle cx="{hx}" cy="{hy}" r="4" fill="{PAPER}"/>')
    return out


def ceiling_light(x, y, w, op=0.25):
    return [rect(x, y, w, 6, PAPER, f'opacity="{op}"'),
            f'<ellipse cx="{x + w / 2}" cy="{y + 30}" rx="{w * 0.9}" ry="60" fill="url(#screenPool)" opacity="{op * 2:.2f}"/>']


def vignette():
    return [rect(0, 0, W, H, "url(#vignette)")]


def svg(elements):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">'
            + DEFS + "\n".join(elements) + "</svg>")


# ── 장면 ─────────────────────────────

def lab():
    e = [rect(0, 0, W, H, "url(#wallWarm)"), rect(0, 760, W, 320, "#0E0C0A")]
    rnd = random.Random(4)
    # 녹음 테이프 상자가 쌓인 선반
    for sx in (60, 1480):
        for row in range(5):
            y = 140 + row * 120
            e.append(rect(sx, y + 96, 380, 10, "#2A241D"))
            x = sx + 10
            while x < sx + 360:
                bw = rnd.randint(28, 52)
                bh = rnd.randint(60, 94)
                shade = rnd.choice(["#3A3026", "#332B22", "#43382C", "#2C251E"])
                e.append(rect(x, y + 96 - bh, bw, bh, shade))
                e.append(rect(x + 6, y + 96 - bh + 10, bw - 12, 8, "#5C5042", 'opacity="0.6"'))
                x += bw + 4
    # 음소거된 TV: 구조물 뉴스
    e.append(rect(700, 150, 520, 320, "#06090D"))
    tv = sky_and_sea(712, 162, 496, 296, 0.62, "duskSky", seed=3) + structure(960, 345, 0.55)
    e += window(712, 162, 496, 296, tv, frame="#0C0F13", mullions=0)
    e.append(rect(712, 418, 496, 40, "#000", 'opacity="0.65"'))
    e.append(f'<text x="730" y="446" font-family="Malgun Gothic" font-size="22" fill="{PAPER}" opacity="0.85">태평양 구조물 47일째</text>')
    # 책상, 녹음기, 램프
    e.append(rect(520, 640, 880, 26, "#2B241D"))
    e.append(rect(560, 666, 20, 200, "#1C1814"))
    e.append(rect(1340, 666, 20, 200, "#1C1814"))
    e.append(rect(860, 590, 150, 50, "#4A4036"))
    e.append(f'<circle cx="900" cy="615" r="14" fill="#1A1612" stroke="#7A6A58" stroke-width="3"/>')
    e.append(f'<circle cx="970" cy="615" r="14" fill="#1A1612" stroke="#7A6A58" stroke-width="3"/>')
    e.append(f'<ellipse cx="1250" cy="600" rx="260" ry="200" fill="url(#amberPool)" opacity="0.35"/>')
    e.append(f'<path d="M1230,640 L1250,520 L1300,500" stroke="#2E2822" stroke-width="8" fill="none"/>')
    e.append(f'<path d="M1270,490 L1340,500 L1320,530 Z" fill="#3A3128"/>')
    return e + vignette()


def helicopter():
    e = [rect(0, 0, W, H, "#0A0F15")]
    # 둥근 창 두 개
    for cx in (620, 1300):
        inner = sky_and_sea(cx - 300, 140, 600, 460, 0.55, "duskSky", seed=cx) + structure(cx + (80 if cx > 1000 else -40), 400, 0.9)
        cid = f"heli{cx}"
        e.append(f'<clipPath id="{cid}"><rect x="{cx - 300}" y="140" width="600" height="460" rx="120"/></clipPath>')
        e.append(f'<g clip-path="url(#{cid})">' + "\n".join(inner) + "</g>")
        e.append(f'<rect x="{cx - 300}" y="140" width="600" height="460" rx="120" fill="none" stroke="#1E2731" stroke-width="22"/>')
    # 선반과 컵 (물이 일정한 리듬으로 떨림)
    e.append(rect(0, 690, W, 30, "#18202A"))
    e.append(f'<path d="M930,690 L940,610 L1000,610 L1010,690 Z" fill="#26313C"/>')
    for i, r in enumerate((10, 18, 26)):
        e.append(f'<ellipse cx="970" cy="616" rx="{r}" ry="{r * 0.25}" fill="none" stroke="{TEAL}" stroke-opacity="{0.5 - i * 0.13:.2f}" stroke-width="1.6"/>')
    e.append(rect(0, 720, W, 360, "#0B1016"))
    return e + vignette()


def helipad():
    e = sky_and_sea(0, 0, W, H, 0.52, "duskSky", seed=7) + structure(1240, 560, 1.6)
    # 헬기장 갑판 (원근)
    e.append(f'<path d="M-100,1080 L520,700 L1400,700 L2020,1080 Z" fill="#1A222B"/>')
    e.append(f'<ellipse cx="960" cy="860" rx="420" ry="110" fill="none" stroke="{PAPER}" stroke-opacity="0.35" stroke-width="10"/>')
    e.append(f'<text x="960" y="900" text-anchor="middle" font-family="Arial Black, Arial" font-weight="900" font-size="150" fill="{PAPER}" fill-opacity="0.22" transform="scale(1,0.45) translate(0,1100)">H</text>')
    for x in range(560, 1400, 70):
        e.append(rect(x, 696, 30, 6, "#E8C15A", 'opacity="0.5"'))
    return e + vignette()







def dream():
    e = [rect(0, 0, W, H, "url(#deep)")]
    rnd = random.Random(31)
    # 위에서 내려오는 빛줄기
    for i in range(6):
        x = 300 + i * 260 + rnd.uniform(-60, 60)
        e.append(f'<path d="M{x},0 L{x + 90},0 L{x + 260},1080 L{x + 120},1080 Z" fill="#9FC4E0" opacity="0.04"/>')
    # 이름 없는 수많은 빛 ("여기"라고만 부르는 목소리들)
    for i in range(140):
        x, y = rnd.uniform(0, W), rnd.uniform(80, 900)
        r = rnd.uniform(1.5, 6)
        op = rnd.uniform(0.25, 0.9)
        col = TEAL if rnd.random() < 0.8 else PAPER
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r * 3:.1f}" fill="{col}" opacity="{op * 0.3:.2f}" filter="url(#glowS)"/>')
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.1f}" fill="{col}" opacity="{op:.2f}"/>')
    # 물방울
    for i in range(24):
        x, y = rnd.uniform(0, W), rnd.uniform(0, H)
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{rnd.uniform(3, 9):.1f}" fill="none" stroke="{PAPER}" stroke-opacity="0.15" stroke-width="1.5"/>')
    return e + vignette()


def cafeteria():
    e = [rect(0, 0, W, H, "url(#wall)"), rect(0, 740, W, 340, "url(#floor)")]
    # 긴 창: 수평선에 군함들
    inner = sky_and_sea(80, 120, 1060, 400, 0.6, "duskSky", seed=41) + structure(820, 360, 0.7)
    for i, x in enumerate((260, 420, 590)):
        y = 360
        inner.append(f'<path d="M{x - 50},{y} L{x + 50},{y} L{x + 40},{y + 12} L{x - 40},{y + 12} Z" fill="#0A1118"/>')
        inner.append(rect(x - 12, y - 22, 24, 22, "#0A1118"))
        inner.append(rect(x - 2, y - 40, 4, 18, "#0A1118"))
    e += window(80, 120, 1060, 400, inner, mullions=3)
    # 벽걸이 TV: 시위
    e.append(rect(1340, 160, 460, 270, "#06090D"))
    e.append(rect(1356, 176, 428, 238, "#2A2F36"))
    for i in range(9):
        x = 1380 + i * 46
        e.append(f'<circle cx="{x}" cy="320" r="14" fill="#14181D"/>')
        e.append(rect(x - 16, 334, 32, 70, "#14181D"))
    e.append(rect(1390, 230, 150, 60, PAPER, 'opacity="0.55"'))
    e.append(rect(1600, 240, 150, 60, PAPER, 'opacity="0.55"'))
    # 테이블들
    for x in (220, 760, 1300):
        e.append(f'<path d="M{x},700 L{x + 420},700 L{x + 460},760 L{x - 40},760 Z" fill="#232C36"/>')
        e.append(rect(x + 190, 760, 20, 120, "#141A21"))
    e += ceiling_light(500, 30, 900, 0.16)
    return e + vignette()


def dohyun_office():
    e = [rect(0, 0, W, H, "url(#wall)"), rect(0, 760, W, 320, "url(#floor)")]
    inner = sky_and_sea(1260, 150, 480, 380, 0.6, "duskSky", seed=51) + structure(1520, 380, 0.6)
    e += window(1260, 150, 480, 380, inner, mullions=1)
    # 정리된 책장
    e.append(rect(120, 160, 420, 520, "#18212A"))
    for row in range(4):
        y = 180 + row * 125
        e.append(rect(130, y + 100, 400, 8, "#26313B"))
        for k in range(9):
            e.append(rect(140 + k * 42, y + 30, 32, 70, "#2E3944", 'opacity="0.8"'))
    # 책상, 서류 더미, 식은 커피
    e.append(rect(640, 640, 760, 26, "#28323C"))
    e.append(rect(660, 666, 18, 160, "#151C24"))
    e.append(rect(1362, 666, 18, 160, "#151C24"))
    for i in range(6):
        e.append(rect(760 + i * 2, 620 - i * 8, 220, 8, PAPER, f'opacity="{0.55 - i * 0.05:.2f}"'))
    e.append(f'<path d="M1150,640 L1158,590 L1206,590 L1214,640 Z" fill="#3A444E"/>')
    e.append(f'<ellipse cx="1182" cy="592" rx="24" ry="5" fill="#1A140F"/>')
    return e + vignette()


def sea_hanla():
    # 함교 카메라 영상: 뱃머리, 가까워지는 구조물, 계기 오버레이
    e = sky_and_sea(0, 0, W, H, 0.5, "duskSky", seed=61) + structure(1080, 540, 2.2)
    e.append(f'<path d="M560,1080 L900,720 L1020,720 L1360,1080 Z" fill="#141B22"/>')
    e.append(f'<path d="M900,720 L1020,720 L960,690 Z" fill="#1C252E"/>')
    e.append(rect(940, 600, 6, 100, "#1C252E"))
    # 화면 잡음과 주사선
    for y in range(0, H, 6):
        e.append(f'<line x1="0" y1="{y}" x2="{W}" y2="{y}" stroke="#000" stroke-opacity="0.18" stroke-width="2"/>')
    e.append(f'<text x="70" y="90" font-family="Consolas, monospace" font-size="30" fill="{PAPER}" opacity="0.8">HALLA · BRIDGE CAM 02</text>')
    e.append(f'<text x="70" y="132" font-family="Consolas, monospace" font-size="26" fill="{RED}" opacity="0.85">● REC  1.2 km</text>')
    for (x, y) in ((60, 60), (1860, 60), (60, 700), (1860, 700)):
        sx = 1 if x < 960 else -1
        sy = 1 if y < 400 else -1
        e.append(f'<path d="M{x},{y + 40 * sy} L{x},{y} L{x + 40 * sx},{y}" fill="none" stroke="{PAPER}" stroke-opacity="0.6" stroke-width="3"/>')
    e.append(f'<path d="M940,420 h-30 M980,420 h30 M960,400 v-20 M960,440 v20" stroke="{PAPER}" stroke-opacity="0.5" stroke-width="2"/>')
    return e + vignette()


def deck():
    e = sky_and_sea(0, 0, W, H, 0.5, "nightSky", seed=71) + structure(560, 540, 1.1)
    rnd = random.Random(72)
    for i in range(60):
        e.append(f'<circle cx="{rnd.uniform(0, W):.0f}" cy="{rnd.uniform(0, 380):.0f}" r="{rnd.uniform(0.8, 1.8):.1f}" fill="{PAPER}" opacity="{rnd.uniform(0.2, 0.6):.2f}"/>')
    # 갑판과 난간
    e.append(rect(0, 760, W, 320, "#0D141B"))
    e.append(rect(0, 640, W, 8, "#2A3540"))
    e.append(rect(0, 700, W, 5, "#2A3540"))
    for x in range(40, W, 120):
        e.append(rect(x, 640, 8, 130, "#2A3540"))
    # 바람에 날리는 선
    for i in range(14):
        y = rnd.uniform(120, 600)
        x = rnd.uniform(0, W)
        e.append(f'<path d="M{x:.0f},{y:.0f} q80,-8 180,0" stroke="{PAPER}" stroke-opacity="0.08" stroke-width="2" fill="none"/>')
    return e + vignette()


def control_room():
    e = [rect(0, 0, W, H, "#121A22"), rect(0, 720, W, 360, "url(#floor)")]
    # 유리창 너머 공명실 (의자와 청록 빛)
    inner = [rect(560, 120, 800, 420, "#071420"),
             f'<ellipse cx="960" cy="470" rx="300" ry="70" fill="url(#tealPool)" opacity="0.7"/>',
             f'<path d="M920,330 L1000,330 L1012,450 L908,450 Z" fill="#0F1B26"/>',
             f'<ellipse cx="960" cy="320" rx="30" ry="10" fill="none" stroke="{TEAL}" stroke-width="3" opacity="0.8"/>']
    e += window(560, 120, 800, 420, inner, frame="#22303C", mullions=0)
    e.append(rect(560, 120, 800, 420, "#9FC4E0", 'opacity="0.05"'))
    # 콘솔과 모니터
    e.append(f'<path d="M120,640 L1800,640 L1900,760 L20,760 Z" fill="#1A2530"/>')
    for i, x in enumerate((180, 420, 1360, 1600)):
        e.append(rect(x, 470, 200, 140, "#0A1118"))
        e.append(rect(x + 10, 480, 180, 120, TEAL if i % 2 == 0 else "#6FA8FF", 'opacity="0.16"'))
        for k in range(5):
            e.append(rect(x + 20, 495 + k * 20, 100 + (k * 37 % 60), 6, PAPER, 'opacity="0.25"'))
        e.append(rect(x + 90, 610, 20, 30, "#0F161D"))
    # 에너지 음료 캔
    for i, x in enumerate((700, 735, 770, 1140, 1180)):
        e.append(rect(x, 590 + (i % 2) * 6, 24, 50 - (i % 2) * 6, "#3A4652"))
        e.append(rect(x, 600, 24, 10, "#6FA8FF", 'opacity="0.45"'))
    return e + vignette()


def quarters_bath():
    # 4·5장 거울: 타일 벽, 세면대, 거울 속 해원이 반 박자 늦다(잔상이 어긋나 있음)
    e = [rect(0, 0, W, H, "#1A2129"), rect(0, 800, W, 280, "#10161C")]
    for y in range(0, 800, 80):
        e.append(f'<line x1="0" y1="{y}" x2="{W}" y2="{y}" stroke="#232C36" stroke-width="3"/>')
    for x in range(0, W, 80):
        e.append(f'<line x1="{x}" y1="0" x2="{x}" y2="800" stroke="#232C36" stroke-width="3"/>')
    mx, my, mw, mh = 620, 110, 680, 520
    mirror = [rect(mx, my, mw, mh, "#2B3640"), rect(mx, my, mw, mh, "#9FC4E0", 'opacity="0.08"')]
    # 거울 속: 반 박자 늦은 잔상(청록, 옆으로 비켜남)과 실루엣
    mirror += [f'<g opacity="0.35" transform="translate(26,0)">'] + person(mx + mw / 2, my + mh + 140, 1.1, fill=TEAL) + ['</g>']
    mirror += person(mx + mw / 2, my + mh + 140, 1.1, fill="#0A1016")
    e += window(mx, my, mw, mh, mirror, frame="#3A4652", mullions=0)
    e.append(f'<path d="M{mx + 40},{my + 30} L{mx + 160},{my + 30} L{mx + 60},{my + 200} Z" fill="{PAPER}" opacity="0.05"/>')
    # 세면대
    e.append(f'<path d="M680,690 L1240,690 L1200,760 L720,760 Z" fill="#C9CFD2" opacity="0.22"/>')
    e.append(rect(940, 650, 40, 40, "#3A4652"))
    e += ceiling_light(760, 40, 400, 0.3)
    return e + vignette()


def chorus_memory():
    # 4장 깊은 접속: 수많은 빛(제각기 다른 색)이 가운데로 모여 하나의 큰 빛이 된다
    e = [rect(0, 0, W, H, "url(#deep)")]
    rnd = random.Random(81)
    colors = [TEAL, PAPER, "#6FA8FF", "#E8C15A", RED, "#9AA3AD"]
    cx, cy = 960, 430
    e.append(f'<ellipse cx="{cx}" cy="{cy}" rx="420" ry="300" fill="url(#tealPool)" opacity="0.6"/>')
    for i in range(260):
        a = rnd.uniform(0, math.tau)
        d = rnd.uniform(0, 1) ** 0.7 * 900
        x, y = cx + math.cos(a) * d, cy + math.sin(a) * d * 0.6
        near = max(0.0, 1 - d / 900)
        col = TEAL if rnd.random() < near * 0.9 else rnd.choice(colors)
        r = rnd.uniform(1.5, 5) * (0.6 + near)
        op = rnd.uniform(0.3, 0.95)
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r * 3:.1f}" fill="{col}" opacity="{op * 0.28:.2f}" filter="url(#glowS)"/>')
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.1f}" fill="{col}" opacity="{op:.2f}"/>')
    # 가운데 하나 된 빛
    e.append(f'<circle cx="{cx}" cy="{cy}" r="90" fill="{TEAL}" opacity="0.5" filter="url(#glow)"/>')
    e.append(f'<circle cx="{cx}" cy="{cy}" r="34" fill="{PAPER}" opacity="0.85"/>')
    for r, op in ((120, 0.5), (170, 0.3), (230, 0.15)):
        e.append(f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{TEAL}" stroke-opacity="{op}" stroke-width="2.5"/>')
    return e + vignette()


def memory_edge():
    # 기억의 가장자리: 빛이 드문 곳. 에코의 빛이 해원의 윤곽을 닮아 있다
    e = [rect(0, 0, W, H, "#03070D")]
    rnd = random.Random(91)
    for i in range(50):
        x, y = rnd.uniform(0, W), rnd.uniform(0, 900)
        r = rnd.uniform(1, 3)
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.1f}" fill="{TEAL}" opacity="{rnd.uniform(0.1, 0.45):.2f}"/>')
    e.append(f'<ellipse cx="960" cy="760" rx="380" ry="60" fill="url(#tealPool)" opacity="0.35"/>')
    outline = person(960, 780, 1.6, fill="none")
    e.append('<g fill="none" stroke="#3FD1C4" stroke-width="4" opacity="0.5" filter="url(#glowS)">' + "".join(
        o for o in outline if not o.startswith('<g') and not o.startswith('</g')) + '</g>')
    e.append('<g fill="none" stroke="#3FD1C4" stroke-width="2" opacity="0.85">' + "".join(
        o for o in outline if not o.startswith('<g') and not o.startswith('</g')) + '</g>')
    # 윤곽 안에서 흩어지는 점들 (아직 다 닮지 않음)
    for i in range(40):
        x, y = 960 + rnd.gauss(0, 50), 780 - rnd.uniform(40, 360)
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{rnd.uniform(1.5, 3.5):.1f}" fill="{PAPER}" opacity="{rnd.uniform(0.2, 0.7):.2f}"/>')
    return e + vignette()


def nursing_home():
    # 바닷가 요양원: 창가에 앉은 아버지(뒷모습), 옆의 빈 의자, 수평선의 등대(호박색)
    e = [rect(0, 0, W, H, "url(#wallWarm)"), rect(0, 780, W, 300, "#141210")]
    inner = sky_and_sea(300, 110, 1320, 560, 0.58, "duskSky", seed=101)
    lx, ly = 1420, 110 + 560 * 0.58
    inner.append(f'<path d="M{lx - 8},{ly} L{lx - 5},{ly - 60} L{lx + 5},{ly - 60} L{lx + 8},{ly} Z" fill="#0A0D10"/>')
    inner.append(f'<path d="M{lx},{ly - 62} L{lx - 520},{ly - 120} L{lx - 520},{ly - 20} Z" fill="{AMBER}" opacity="0.10"/>')
    inner.append(f'<circle cx="{lx}" cy="{ly - 62}" r="26" fill="url(#amberPool)"/>')
    inner.append(f'<circle cx="{lx}" cy="{ly - 62}" r="5" fill="{AMBER}"/>')
    inner += structure(600, ly, 0.45, bright=0.6)
    e += window(300, 110, 1320, 560, inner, frame="#3A332B", mullions=2)
    e.append(f'<ellipse cx="960" cy="800" rx="620" ry="70" fill="url(#amberPool)" opacity="0.25"/>')
    e += seated(820, 850, 1.2, fill="#0B0A09")
    # 빈 의자 (해원의 자리)
    e.append(rect(1040, 810, 130, 14, "#2A241E"))
    e.append(rect(1050, 700, 10, 110, "#2A241E"))
    e.append(rect(1044, 824, 8, 30, "#2A241E"))
    e.append(rect(1158, 824, 8, 30, "#2A241E"))
    return e + vignette()


def sea_dusk():
    # 18시의 바다: 수평선에 줄지은 함대, 빛이 약해진 구조물
    e = sky_and_sea(0, 0, W, H, 0.55, "duskSky", seed=111)
    e += structure(1180, 594, 1.4, bright=0.55)
    rnd = random.Random(112)
    for i in range(11):
        x = 120 + i * 150 + rnd.uniform(-30, 30)
        if 980 < x < 1380:
            continue
        y = 594
        sc = rnd.uniform(0.7, 1.1)
        e.append(f'<path d="M{x - 60 * sc:.0f},{y} L{x + 60 * sc:.0f},{y} L{x + 48 * sc:.0f},{y + 14 * sc:.0f} L{x - 48 * sc:.0f},{y + 14 * sc:.0f} Z" fill="#07090C"/>')
        e.append(rect(round(x - 14 * sc), round(y - 26 * sc), round(28 * sc), round(26 * sc), "#07090C"))
        e.append(rect(round(x - 2), round(y - 48 * sc), 4, round(22 * sc), "#07090C"))
        e.append(f'<circle cx="{x:.0f}" cy="{y - 50 * sc:.0f}" r="3" fill="{RED}" opacity="0.8"/>')
    e.append(rect(0, 0, W, H, "#2A0F14", 'opacity="0.12"'))
    return e + vignette()


def chorus_harmony():
    # 엔딩 E: 꺼져 가던 빛들이 각자 다른 색으로 켜진다. 가운데에 [어울림]의 두 테두리(닫힌 원과 열린 원)가 맞물린다
    e = [rect(0, 0, W, H, "url(#deep)")]
    rnd = random.Random(121)
    tones = [PAPER, "#9AA3AD", "#6FA8FF", "#E8C15A", RED, TEAL]
    cx, cy = 960, 420
    for i in range(300):
        a = rnd.uniform(0, math.tau)
        d = 260 + rnd.uniform(0, 1) ** 0.8 * 760
        x, y = cx + math.cos(a) * d, cy + math.sin(a) * d * 0.62
        col = tones[i % len(tones)]
        r = rnd.uniform(1.8, 5)
        op = rnd.uniform(0.45, 1.0)
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r * 3:.1f}" fill="{col}" opacity="{op * 0.3:.2f}" filter="url(#glowS)"/>')
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.1f}" fill="{col}" opacity="{op:.2f}"/>')
    blue = "#6FA8FF"
    e.append(f'<ellipse cx="{cx}" cy="{cy}" rx="360" ry="260" fill="{blue}" opacity="0.10" filter="url(#glow)"/>')
    rings = (f'<circle cx="{cx - 70}" cy="{cy}" r="150" fill="none" stroke="{blue}" stroke-width="7"/>'
             f'<path d="M{cx + 70 + 150 * math.cos(math.radians(-60)):.1f},{cy + 150 * math.sin(math.radians(-60)):.1f} '
             f'A150,150 0 1 1 {cx + 70 + 150 * math.cos(math.radians(240)):.1f},{cy + 150 * math.sin(math.radians(240)):.1f}" '
             f'fill="none" stroke="{blue}" stroke-width="7" stroke-linecap="round"/>')
    e.append(f'<g filter="url(#glow)" opacity="0.9">{rings}</g>')
    e.append(rings)
    e.append(f'<circle cx="{cx}" cy="{cy}" r="10" fill="{PAPER}"/>')
    return e + vignette()


# ── 2차 다듬기용 부품: 패널 벽, 원근 바닥, 빛 번짐, 안개, 가장자리 빛, 전경 흐림 ─────────────

_gid = [0]


def _uid(p):
    _gid[0] += 1
    return f"{p}{_gid[0]}"


def grad_poly(points, color, op0, op1, x1=0, y1=0, x2=0, y2=1, extra=""):
    """여러 점 다각형을 한 방향 그라데이션(진함 op0 → 옅음 op1)으로 칠한다. 빛 번짐·빛기둥용."""
    gid = _uid("g")
    pts = " ".join(f"{x:.0f},{y:.0f}" for x, y in points)
    return (f'<linearGradient id="{gid}" x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}">'
            f'<stop offset="0" stop-color="{color}" stop-opacity="{op0}"/>'
            f'<stop offset="1" stop-color="{color}" stop-opacity="{op1}"/></linearGradient>'
            f'<polygon points="{pts}" fill="url(#{gid})" {extra}/>')


def glow_ellipse(cx, cy, rx, ry, color, op):
    gid = _uid("r")
    return (f'<radialGradient id="{gid}"><stop offset="0" stop-color="{color}" stop-opacity="{op}"/>'
            f'<stop offset="1" stop-color="{color}" stop-opacity="0"/></radialGradient>'
            f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" fill="url(#{gid})"/>')


def panel_wall(x, y, w, h, base="#151F29", seam="#0B1219", hi="#22303D", every=240, seed=0, lit=None):
    """세로 패널을 이어 붙인 금속 벽. lit=(cx, color, op): 그 근처 패널 가장자리가 빛을 받는다."""
    rnd = random.Random(seed)
    out = [rect(x, y, w, h, base)]
    px = x
    while px < x + w:
        pw = every + rnd.randint(-20, 20)
        shade = rnd.uniform(-0.035, 0.035)
        out.append(rect(px, y, min(pw, x + w - px), h, "#000" if shade < 0 else "#9FC4E0", f'opacity="{abs(shade):.3f}"'))
        out.append(rect(px, y, 3, h, seam))
        out.append(rect(px + 3, y, 1, h, hi, 'opacity="0.55"'))
        # 패널마다 작은 리벳·통풍구
        if rnd.random() < 0.35:
            vy = y + rnd.uniform(0.15, 0.4) * h
            for k in range(4):
                out.append(rect(px + 30, vy + k * 10, min(80, pw - 60), 3, seam, 'opacity="0.8"'))
        if lit:
            cx, col, op = lit
            d = abs(px - cx) / max(1, w)
            out.append(rect(px + 3, y, 2, h, col, f'opacity="{max(0, op * (1 - d * 2.2)):.3f}"'))
        px += pw
    # 걸레받이와 천장 몰딩
    out.append(rect(x, y + h - 26, w, 26, seam))
    out.append(rect(x, y + h - 27, w, 1, hi, 'opacity="0.6"'))
    out.append(rect(x, y, w, 14, seam))
    return out


def floor_persp(y0, vx, color="#0C1218", line="#1C2833", rows=9, cols=13, op=0.55):
    """y0부터 화면 아래까지 원근 격자 바닥. vx = 소실점 x."""
    out = [grad_poly([(0, y0), (W, y0), (W, H), (0, H)], color, 1, 1)]
    for i in range(1, rows):
        t = (i / rows) ** 1.9
        yy = y0 + (H - y0) * t
        out.append(f'<line x1="0" y1="{yy:.0f}" x2="{W}" y2="{yy:.0f}" stroke="{line}" stroke-width="{1 + t * 2:.1f}" opacity="{op * (0.4 + t * 0.6):.2f}"/>')
    for j in range(-cols, cols + 1):
        bx = vx + j * (W / cols) * 1.6
        out.append(f'<line x1="{vx + j * 40:.0f}" y1="{y0}" x2="{bx:.0f}" y2="{H}" stroke="{line}" stroke-width="2" opacity="{op * 0.7:.2f}"/>')
    return out


def haze(y, h, color="#6F9BB8", op=0.06):
    """가로로 길게 낀 옅은 안개 띠."""
    return [grad_poly([(0, y), (W, y), (W, y + h / 2), (0, y + h / 2)], color, 0, op),
            grad_poly([(0, y + h / 2), (W, y + h / 2), (W, y + h), (0, y + h)], color, op, 0)]


def rim(x1, y1, x2, y2, color=None, op=0.5, wdt=2):
    color = color or TEAL
    return f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{color}" stroke-opacity="{op}" stroke-width="{wdt}" stroke-linecap="round"/>'


def spot_cone(x, y_top, top_w, bottom_w, y_bottom, color="#CFE8F0", op=0.10):
    """천장에서 떨어지는 빛기둥."""
    return grad_poly([(x - top_w / 2, y_top), (x + top_w / 2, y_top), (x + bottom_w / 2, y_bottom), (x - bottom_w / 2, y_bottom)],
                     color, op, 0.0)


def dof(elements, blur=9):
    """전경 흐림(초점 밖). 화면 가장자리에 걸친 가까운 물체로 깊이를 만든다."""
    fid = _uid("f")
    return [f'<filter id="{fid}" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="{blur}"/></filter>',
            f'<g filter="url(#{fid})">' + "\n".join(elements) + "</g>"]


def glass_streak(x, y, w, h, op=0.07):
    """유리에 비친 비스듬한 빛줄기 두 개."""
    cid = _uid("c")
    return [f'<clipPath id="{cid}"><rect x="{x}" y="{y}" width="{w}" height="{h}"/></clipPath>',
            f'<g clip-path="url(#{cid})">'
            + f'<polygon points="{x + w * 0.15:.0f},{y} {x + w * 0.32:.0f},{y} {x + w * 0.02:.0f},{y + h} {x - w * 0.15:.0f},{y + h}" fill="#DDEFF7" opacity="{op}"/>'
            + f'<polygon points="{x + w * 0.38:.0f},{y} {x + w * 0.43:.0f},{y} {x + w * 0.13:.0f},{y + h} {x + w * 0.08:.0f},{y + h}" fill="#DDEFF7" opacity="{op * 0.8:.3f}"/>'
            + "</g>"]


def status_leds(x, y, n, seed, colors=(TEAL, TEAL, "#E8C15A", GRAY)):
    rnd = random.Random(seed)
    out = []
    for i in range(n):
        c = rnd.choice(colors)
        out.append(f'<circle cx="{x + i * 14}" cy="{y}" r="2.6" fill="{c}" opacity="{rnd.uniform(0.5, 1):.2f}"/>')
    return out


# ── 다시 그린 장면 (자주 나오는 다섯 곳) ─────────────

def resonance_room(live=False):
    e = []
    # 뒷벽: 어두운 금속 패널. 가운데 의자 쪽 패널 가장자리가 청록을 받는다
    e += panel_wall(0, 0, W, 700, base="#0C1822", seam="#060C12", hi="#18293A", every=210, seed=31, lit=(960, TEAL, 0.22))
    # 천장 케이블 트레이
    e.append(rect(0, 0, W, 70, "#070D13"))
    for x in range(0, W, 64):
        e.append(rect(x, 58, 40, 6, "#0F1A24"))
    # 바닥: 원근 격자, 의자 아래 청록 웅덩이와 반사
    e += floor_persp(700, 960, color="#070E15", line="#12212E", rows=10, cols=12, op=0.6)
    e.append(glow_ellipse(960, 830, 640, 150, TEAL, 0.32))
    e.append(glow_ellipse(960, 820, 300, 70, "#9FF5EC", 0.18))
    # 천장에서 의자로 떨어지는 빛기둥
    e.append(spot_cone(960, 70, 160, 640, 860, "#BDF3EE", 0.09))
    e += haze(380, 300, "#4FB8B0", 0.05)
    # 케이블: 그림자 선 + 위쪽 가장자리 빛
    for dx in (-90, -40, 0, 40, 90):
        d = f'M{960 + dx * 4},60 C{960 + dx * 3},300 {960 + dx},420 {960 + dx * 0.3:.0f},556'
        e.append(f'<path d="{d}" stroke="#05090E" stroke-width="11" fill="none"/>')
        e.append(f'<path d="{d}" stroke="#1C2C3A" stroke-width="7" fill="none"/>')
        e.append(f'<path d="{d}" stroke="{TEAL}" stroke-opacity="0.18" stroke-width="1.5" fill="none" transform="translate(-2,0)"/>')
    # 의자: 등받이·좌판·다리. 아래에서 올라오는 청록 빛으로 가장자리가 밝다
    e.append(f'<path d="M886,560 L1034,560 L1054,750 L866,750 Z" fill="#0B151E"/>')
    e.append(grad_poly([(886, 560), (1034, 560), (1054, 750), (866, 750)], TEAL, 0.0, 0.10))
    e.append(rim(886, 562, 866, 748, op=0.35))
    e.append(rim(1034, 562, 1054, 748, op=0.35))
    e.append(rect(850, 740, 220, 24, "#122130"))
    e.append(rim(850, 741, 1070, 741, op=0.55, wdt=2))
    for lx in (872, 1036):
        e.append(rect(lx, 764, 12, 96, "#09121A"))
        e.append(rim(lx + 11, 766, lx + 11, 858, op=0.3, wdt=1.5))
    # 의자 발치 바닥 반사
    e.append(f'<path d="M866,868 L1054,868 L1034,930 L886,930 Z" fill="{TEAL}" opacity="0.06"/>')
    # 머리 위 접속 고리
    e.append(f'<ellipse cx="960" cy="545" rx="48" ry="16" fill="none" stroke="{TEAL}" stroke-width="14" opacity="0.35" filter="url(#glow)"/>')
    e.append(f'<ellipse cx="960" cy="545" rx="48" ry="16" fill="none" stroke="{TEAL}" stroke-width="4" opacity="0.9"/>')
    e.append(f'<ellipse cx="960" cy="545" rx="48" ry="16" fill="none" stroke="#E8FFFC" stroke-width="1.4" opacity="0.8"/>')
    # 왼쪽 벽 장비 랙 (생중계 때는 그 자리에 대표단 화면이 걸린다)
    for i, rx in enumerate(() if live else (150, 300)):
        e.append(rect(rx, 260, 110, 360, "#08111A"))
        e.append(f'<rect x="{rx}" y="260" width="110" height="360" fill="none" stroke="#17273A" stroke-width="2"/>')
        for k in range(8):
            e.append(rect(rx + 10, 276 + k * 42, 90, 30, "#0D1924"))
            e += status_leds(rx + 20, 291 + k * 42, 4, seed=40 + i * 10 + k)
    # 유리창 너머 제어실과 지안 (항상 보이게)
    gx, gy, gw, gh = 1300, 170, 560, 330
    ctrl = [rect(gx, gy, gw, gh, "#18232E"), rect(gx, gy + 220, gw, 110, "#1F2C38")]
    ctrl.append(glow_ellipse(gx + 280, gy + 190, 320, 120, "#7FD8CF", 0.16))
    for i in range(3):
        ctrl.append(rect(gx + 40 + i * 170, gy + 140, 130, 80, "#0A1118"))
        ctrl.append(rect(gx + 48 + i * 170, gy + 148, 114, 64, TEAL, 'opacity="0.22"'))
        for k in range(4):
            ctrl.append(rect(gx + 56 + i * 170, gy + 160 + k * 12, 50 + (k * 23 + i * 17) % 50, 3, "#B8F1EA", 'opacity="0.35"'))
    ctrl += person(gx + 300, gy + 330, 0.78, fill="#070C12", prop="headphones")
    ctrl.append(rim(gx + 300 - 37, gy + 330 - 150, gx + 300 - 31, gy + 330 - 40, op=0.25))
    e += window(gx, gy, gw, gh, ctrl, frame="#1E2C38", mullions=0)
    e.append(rect(gx, gy, gw, gh, "#9FC4E0", 'opacity="0.05"'))
    e += glass_streak(gx, gy, gw, gh, 0.06)
    e.append(rect(gx - 7, gy + gh + 7, gw + 14, 10, "#0A131B"))
    e.append(rim(gx - 7, gy + gh + 7, gx + gw + 7, gy + gh + 7, op=0.2))
    if live:
        # 벽면 화면: 열두 나라 대표단
        e.append(rect(54, 130, 600, 400, "#05090E"))
        e.append(glow_ellipse(354, 330, 420, 260, "#9FC4E0", 0.10))
        for r in range(3):
            for c in range(4):
                x, y = 70 + c * 142, 150 + r * 122
                e.append(rect(x, y, 128, 104, "#0F1A24"))
                e.append(rect(x, y, 128, 104, "#9FC4E0", 'opacity="0.05"'))
                e.append(f'<circle cx="{x + 64}" cy="{y + 44}" r="17" fill="#2C3A47"/>')
                e.append(f'<path d="M{x + 32},{y + 104} Q{x + 64},{y + 56} {x + 96},{y + 104} Z" fill="#2C3A47"/>')
                e.append(rect(x + 6, y + 88, 40, 8, "#000", 'opacity="0.5"'))
        e.append(f'<circle cx="96" cy="100" r="10" fill="{RED}"/>')
        e.append(f'<circle cx="96" cy="100" r="18" fill="{RED}" opacity="0.3" filter="url(#glowS)"/>')
        e.append(f'<text x="116" y="110" font-family="Arial" font-weight="700" font-size="26" fill="{RED}">LIVE</text>')
    # 전경: 화면 아래 왼쪽에 걸친 가까운 케이블 다발 (초점 밖)
    e += dof([f'<path d="M-40,1080 C120,980 220,1000 330,1080 Z" fill="#03070B"/>',
              f'<path d="M1700,1080 C1780,960 1900,940 1980,960 L1980,1080 Z" fill="#03070B"/>'], 10)
    return e + vignette()


def ward_7():
    e = []
    e += panel_wall(0, 0, W, 760, base="#18232A", seam="#0E161B", hi="#26343D", every=320, seed=71, lit=(1010, TEAL, 0.12))
    e += floor_persp(760, 1010, color="#0E161B", line="#18242B", rows=8, cols=10, op=0.45)
    # 큰 창: 바다와 구조물, 커튼
    inner = sky_and_sea(560, 100, 900, 560, 0.55, seed=11) + structure(1150, 400, 1.0)
    inner.append(glow_ellipse(1010, 380, 520, 280, "#2E6E80", 0.15))
    e += window(560, 100, 900, 560, inner, frame="#2C3A42", mullions=1)
    e += glass_streak(560, 100, 900, 560, 0.05)
    for cx0, cw in ((480, 110), (1420, 120)):
        e.append(rect(cx0, 70, cw, 640, "#2A363D"))
        for k in range(5):
            e.append(rect(cx0 + 8 + k * cw / 5, 70, 3, 640, "#1B252B", 'opacity="0.8"'))
        e.append(grad_poly([(cx0, 70), (cx0 + cw, 70), (cx0 + cw, 710), (cx0, 710)], TEAL, 0.0, 0.08))
    e.append(rect(440, 60, 1140, 12, "#11191E"))
    # 창으로 들어온 빛이 바닥에 길게 눕는다
    e.append(grad_poly([(600, 760), (1420, 760), (1700, 1080), (380, 1080)], "#7FD8CF", 0.10, 0.0))
    e += haze(320, 360, "#7FB3C2", 0.05)
    # 침대: 매트리스·이불 주름·베개·난간
    e.append(rect(70, 610, 440, 110, "#2B3940"))
    e.append(f'<path d="M70,610 L510,610 L510,660 Q380,690 250,650 T70,670 Z" fill="#3B4B53"/>')
    e.append(rect(80, 566, 150, 56, "#BFC7CB", 'opacity="0.4"'))
    e.append(rim(80, 567, 230, 567, "#DDEFF7", 0.25))
    e.append(rim(70, 611, 510, 611, TEAL, 0.18))
    for lx in (80, 490):
        e.append(rect(lx, 720, 16, 90, "#141C21"))
    e.append(f'<path d="M60,540 L60,720 M60,560 L120,560" stroke="#55656E" stroke-width="5" fill="none"/>')
    # 수액걸이
    e.append(rect(560, 360, 5, 440, "#4A5A63"))
    e.append(rect(540, 356, 46, 5, "#4A5A63"))
    e.append(f'<rect x="548" y="372" width="26" height="46" rx="6" fill="#9FC4E0" opacity="0.25"/>')
    e.append(f'<path d="M562,418 Q600,560 640,640" stroke="#9FC4E0" stroke-opacity="0.18" stroke-width="2" fill="none"/>')
    e.append(f'<path d="M530,800 L595,800" stroke="#3A4850" stroke-width="5"/>')
    # 정우: 창가 의자에 앉아 바다를 본다. 손끝에 빛 잔상. 창빛으로 윤곽이 밝다
    e += seated(900, 800, 1.15, hand_trail=True)
    e.append(rim(900 - 50, 800 - 160, 900 - 57, 800 - 48, op=0.35))
    e.append(rim(900 + 50, 800 - 160, 900 + 57, 800 - 48, op=0.35))
    # 문과 호실 번호
    e.append(rect(1640, 150, 230, 610, "#1E2A31"))
    e.append(f'<rect x="1640" y="150" width="230" height="610" fill="none" stroke="#2D3B44" stroke-width="6"/>')
    e.append(rect(1680, 200, 150, 160, "#2A3A44"))
    e.append(rect(1838, 460, 18, 60, "#5B6A72"))
    e.append(rect(1620, 90, 140, 50, "#24313A"))
    e.append(f'<text x="1690" y="126" text-anchor="middle" font-family="Malgun Gothic" font-size="30" fill="{GRAY}">7</text>')
    e += dof([f'<rect x="-40" y="880" width="260" height="260" rx="30" fill="#060A0D"/>'], 12)
    return e + vignette()


def quarters(night=False):
    e = []
    e += panel_wall(0, 0, W, 780, base="#161F28", seam="#0C1218", hi="#24313E", every=280, seed=81,
                    lit=(1460, TEAL, 0.16 if night else 0.08))
    e += floor_persp(780, 1100, color="#0D141B", line="#18222C", rows=8, cols=10, op=0.4)
    inner = sky_and_sea(1180, 140, 560, 420, 0.58, seed=21) + structure(1500, 385, 0.7, bright=1.2 if night else 0.8)
    e += window(1180, 140, 560, 420, inner, mullions=1)
    e += glass_streak(1180, 140, 560, 420, 0.05)
    e.append(rect(1160, 560, 600, 18, "#1C2630"))
    e.append(rim(1160, 560, 1760, 560, TEAL, 0.2))
    # 선반과 소품
    e.append(rect(120, 300, 420, 12, "#232D38"))
    for i, (bx, bw, bh) in enumerate(((140, 30, 80), (176, 24, 70), (206, 36, 90), (300, 90, 40), (420, 50, 60))):
        e.append(rect(bx, 300 - bh, bw, bh, ["#2E3A46", "#28333E", "#35424F", "#1E2832", "#3A4652"][i]))
    e.append(rim(120, 300, 540, 300, "#9FC4E0", 0.15))
    # 침대: 매트리스·이불 주름·베개
    e.append(rect(80, 620, 620, 130, "#242E38"))
    e.append(f'<path d="M80,630 L700,630 L700,690 Q520,720 380,680 T80,700 Z" fill="#2F3B47"/>')
    e.append(rect(90, 584, 190, 56, "#8A949E", 'opacity="0.3"'))
    e.append(rect(80, 750, 20, 70, "#141A21"))
    e.append(rect(680, 750, 20, 70, "#141A21"))
    # 책상, 의자, 노트북 (노트북 빛이 책상과 벽을 비춘다)
    e.append(rect(860, 640, 460, 22, "#2A333D"))
    e.append(rect(880, 662, 16, 140, "#161D25"))
    e.append(rect(1290, 662, 16, 140, "#161D25"))
    e.append(f'<path d="M780,600 L850,600 L860,800 L840,800 L830,700 L790,700 L780,800 L760,800 Z" fill="#11181F"/>')
    e.append(f'<path d="M980,640 L1180,640 L1170,520 L990,520 Z" fill="#11181F"/>')
    e.append(rect(1000, 530, 160, 100, "#9FC4E0", f'opacity="{0.18 if night else 0.32}"'))
    e.append(glow_ellipse(1080, 580, 300, 190, "#9FC4E0", 0.18 if night else 0.28))
    e.append(rim(860, 641, 1320, 641, "#CFE4F2", 0.35 if night else 0.45))
    e.append(rect(1210, 610, 30, 30, "#2A333D"))
    if night:
        e.append(rect(0, 0, W, H, "#020610", 'opacity="0.5"'))
        # 창으로 들어온 청록 빛이 방바닥에 떨어짐
        e.append(grad_poly([(1180, 580), (1740, 580), (1500, 1080), (700, 1080)], TEAL, 0.10, 0.02))
        e.append(glow_ellipse(400, 660, 220, 50, TEAL, 0.08))
        e += haze(300, 300, "#3FA79E", 0.05)
    else:
        e.append(grad_poly([(1180, 580), (1740, 580), (1640, 1080), (900, 1080)], "#AFCFE0", 0.07, 0.0))
        e += haze(300, 300, "#8FB2C6", 0.05)
    e += dof([f'<path d="M1820,1080 L1860,760 L1980,760 L1980,1080 Z" fill="#05080B"/>'], 10)
    return e + vignette()


def corridor():
    e = [rect(0, 0, W, H, "url(#wall)")]
    vx, vy = 1180, 470
    # 바닥: 반들거리는 금속판, 가운데 유도등 줄
    e.append(f'<path d="M0,1080 L{vx - 140},{vy + 120} L{vx + 140},{vy + 120} L1920,1080 Z" fill="url(#floor)"/>')
    for k in range(1, 9):
        t = (k / 9) ** 1.8
        yl = vy + 120 + (1080 - vy - 120) * t
        xl = (vx - 140) * (1 - t)
        xr = vx + 140 + (1920 - vx - 140) * t
        e.append(f'<line x1="{xl:.0f}" y1="{yl:.0f}" x2="{xr:.0f}" y2="{yl:.0f}" stroke="#1E2A36" stroke-width="{1 + t * 2:.1f}" opacity="0.7"/>')
    for k in range(12):
        t = (k / 12) ** 1.6
        x = vx + (960 - vx) * t
        y = vy + 120 + (1080 - vy - 120) * t
        e.append(f'<rect x="{x - 3 - t * 10:.0f}" y="{y:.0f}" width="{6 + t * 20:.0f}" height="{2 + t * 6:.0f}" fill="{TEAL}" opacity="{0.25 + 0.4 * t:.2f}"/>')
    e.append(f'<path d="M0,0 L{vx - 140},{vy - 110} L{vx + 140},{vy - 110} L1920,0 Z" fill="#0C1219"/>')
    e.append(f'<path d="M1920,0 L{vx + 140},{vy - 110} L{vx + 140},{vy + 120} L1920,1080 Z" fill="#131B24"/>')
    # 오른쪽 벽 패널 이음매 (원근)
    for k in range(1, 7):
        t = (k / 7) ** 1.5
        x = vx + 140 + (1920 - vx - 140) * t
        yt = (vy - 110) * (1 - t)
        yb = vy + 120 + (1080 - vy - 120) * t
        e.append(f'<line x1="{x:.0f}" y1="{yt:.0f}" x2="{x:.0f}" y2="{yb:.0f}" stroke="#0A1016" stroke-width="{2 + t * 4:.1f}"/>')
        e.append(f'<line x1="{x + 3 + t * 3:.0f}" y1="{yt:.0f}" x2="{x + 3 + t * 3:.0f}" y2="{yb:.0f}" stroke="#25323F" stroke-width="1.5" opacity="0.6"/>')
    # 복도 끝 문: 빛이 새는 틈
    e.append(rect(vx - 140, vy - 110, 280, 230, "#1A2430"))
    e.append(rect(vx - 50, vy - 70, 100, 190, "#0E151D"))
    e.append(rect(vx - 2, vy - 70, 4, 190, "#CFE8F0", 'opacity="0.55"'))
    e.append(glow_ellipse(vx, vy + 30, 90, 140, "#CFE8F0", 0.15))
    # 왼쪽 벽의 창들: 창마다 구조물
    for i, (x0, x1) in enumerate([(40, 330), (420, 640), (700, 860), (900, 1000)]):
        t0, t1 = x0 / (vx - 140), x1 / (vx - 140)
        y0t, y0b = 120 + t0 * (vy - 110 - 120) * 0.95, 760 - t0 * (760 - vy - 110) * 0.95
        y1t, y1b = 120 + t1 * (vy - 110 - 120) * 0.95, 760 - t1 * (760 - vy - 110) * 0.95
        cid = f"cw{i}"
        e.append(f'<clipPath id="{cid}"><path d="M{x0},{y0t} L{x1},{y1t} L{x1},{y1b} L{x0},{y0b} Z"/></clipPath>')
        inner = sky_and_sea(x0 - 200, 0, 1400, 900, 0.48, seed=i) + structure(x0 + 300 - i * 40, 430, 0.9 - i * 0.12)
        e.append(f'<g clip-path="url(#{cid})">' + "\n".join(inner) + "</g>")
        e.append(f'<path d="M{x0},{y0t} L{x1},{y1t} L{x1},{y1b} L{x0},{y0b} Z" fill="none" stroke="#2A3540" stroke-width="10"/>')
        e.append(f'<path d="M{x0},{y0t} L{x1},{y1t} L{x1},{y1b} L{x0},{y0b} Z" fill="#DDEFF7" opacity="0.03"/>')
        # 창빛이 바닥에 비스듬히 눕는다
        e.append(grad_poly([(x0, y0b + 20), (x1, y1b + 10), (x1 + 160, y1b + 200), (x0 + 120, y0b + 330)], TEAL, 0.12, 0.0))
    # 천장 조명: 원근으로 작아지는 등과 빛기둥
    for i in range(6):
        t = i / 6
        x = 300 + (vx - 300) * t ** 0.9
        y = 30 + (vy - 140) * t ** 0.9
        wl = 240 * (1 - t * 0.85)
        e.append(rect(x - wl / 2, y, wl, 6 * (1 - t * 0.7), PAPER, f'opacity="{0.35 - t * 0.2:.2f}"'))
        e.append(spot_cone(x, y + 6, wl, wl * 2.2, y + 420 * (1 - t * 0.7), "#CFE4F2", 0.05 * (1 - t * 0.5)))
    e += haze(400, 260, "#6F9BB8", 0.06)
    e += dof([f'<path d="M1720,0 L1980,0 L1980,1080 L1820,1080 Z" fill="#04070A"/>'], 12)
    return e + vignette()


def briefing_room():
    e = []
    e += panel_wall(0, 0, W, 720, base="#141D27", seam="#0A1017", hi="#22303D", every=260, seed=91, lit=(960, "#9FC4E0", 0.10))
    e += floor_persp(720, 960, color="#0B1118", line="#18222D", rows=8, cols=12, op=0.45)
    # 대형 화면: 파형. 화면 빛이 벽과 탁자에 번진다
    e.append(glow_ellipse(960, 340, 760, 420, "#7FBFD8", 0.14))
    e.append(rect(450, 100, 1020, 480, "#05090E"))
    e.append(rect(460, 110, 1000, 460, "#070D14"))
    e.append(rect(460, 110, 1000, 460, TEAL, 'opacity="0.04"'))
    for k in range(1, 8):
        e.append(f'<line x1="460" y1="{110 + k * 57.5:.0f}" x2="1460" y2="{110 + k * 57.5:.0f}" stroke="{TEAL}" stroke-opacity="0.06"/>')
    pts = []
    for i in range(0, 961, 8):
        x = 480 + i
        y = 340 + math.sin(i * 0.045) * 60 * math.sin(i * 0.007) + math.sin(i * 0.21) * 14
        pts.append(f"{x},{y:.1f}")
    e.append(f'<polyline points="{" ".join(pts)}" fill="none" stroke="{TEAL}" stroke-width="10" opacity="0.35" filter="url(#glowS)"/>')
    e.append(f'<polyline points="{" ".join(pts)}" fill="none" stroke="{TEAL}" stroke-width="3" opacity="0.95"/>')
    e.append(f'<text x="490" y="150" font-family="Consolas, monospace" font-size="20" fill="{GRAY}">BABEL · CONFIDENCE 3.2%</text>')
    e.append(f'<text x="1430" y="548" text-anchor="end" font-family="Consolas, monospace" font-size="16" fill="{TEAL}" opacity="0.5">LIVE FEED 02 · 47 DAYS</text>')
    e += glass_streak(460, 110, 1000, 460, 0.04)
    # 긴 회의 테이블: 윗면에 화면 빛이 비친다
    e.append(f'<path d="M300,760 L1620,760 L1760,860 L160,860 Z" fill="#1C2631"/>')
    e.append(grad_poly([(300, 760), (1620, 760), (1760, 860), (160, 860)], "#7FBFD8", 0.16, 0.02))
    e.append(f'<path d="M640,764 L1280,764 L1320,850 L600,850 Z" fill="{TEAL}" opacity="0.05"/>')
    e.append(rim(300, 760, 1620, 760, "#BFE3F0", 0.4))
    e.append(rect(160, 860, 1600, 20, "#121920"))
    # 의자: 등받이 윗선에 화면 빛
    for x in range(330, 1600, 190):
        e.append(f'<path d="M{x},700 L{x + 90},700 L{x + 96},770 L{x - 6},770 Z" fill="#0E141B"/>')
        e.append(rim(x + 2, 701, x + 88, 701, "#9FD6E6", 0.35))
    # 탁자 위 서류·컵
    for x, w in ((520, 90), (880, 70), (1240, 100)):
        e.append(f'<path d="M{x},790 L{x + w},790 L{x + w + 8},806 L{x + 6},806 Z" fill="#C9CED4" opacity="0.18"/>')
    e += ceiling_light(700, 30, 520, 0.15)
    e.append(spot_cone(960, 36, 520, 1200, 760, "#CFE4F2", 0.04))
    e += haze(560, 260, "#6F9BB8", 0.05)
    e += dof([f'<path d="M-40,1080 L-40,900 Q160,860 280,1080 Z" fill="#04070A"/>'], 12)
    return e + vignette()


SCENES = {
    "lab": lab,
    "helicopter": helicopter,
    "helipad": helipad,
    "corridor": corridor,
    "briefing_room": briefing_room,
    "ward_7": ward_7,
    "resonance_room": lambda: resonance_room(False),
    "resonance_room_live": lambda: resonance_room(True),
    "quarters": lambda: quarters(False),
    "quarters_night": lambda: quarters(True),
    "dream": dream,
    "cafeteria": cafeteria,
    "dohyun_office": dohyun_office,
    "sea_hanla": sea_hanla,
    "deck": deck,
    "control_room": control_room,
    "quarters_bath": quarters_bath,
    "chorus_memory": chorus_memory,
    "memory_edge": memory_edge,
    "nursing_home": nursing_home,
    "sea_dusk": sea_dusk,
    "chorus_harmony": chorus_harmony,
}


# 후처리 설정 (finish.py). floor: 바닥 반사가 시작하는 y, rays: 빛살 중심, motes: 먼지가 뜨는 영역
FINISH = {
    "resonance_room": dict(floor=700, rays=(960, 545), motes_region=(480, 80, 1440, 820), reflect_strength=0.16),
    "resonance_room_live": dict(floor=700, rays=(960, 545), motes_region=(480, 80, 1440, 820), reflect_strength=0.16),
    "ward_7": dict(floor=760, rays=(1150, 300), motes_region=(560, 100, 1460, 760), rays_strength=0.28),
    "quarters": dict(floor=780, rays=(1500, 290), motes_region=(1100, 140, 1760, 760), rays_strength=0.22),
    "quarters_night": dict(floor=780, rays=(1500, 290), motes_region=(900, 140, 1760, 900), rays_strength=0.3),
    "corridor": dict(rays=(1180, 470), rays_strength=0.25, motes_region=(200, 100, 1500, 800)),
    "briefing_room": dict(floor=720, rays=(960, 340), rays_strength=0.22, motes_region=(400, 80, 1520, 720)),
    "deck": dict(rays=(560, 430), rays_strength=0.4, motes_region=(200, 150, 1000, 700)),
    "helipad": dict(rays=(1240, 450), rays_strength=0.35),
    "sea_hanla": dict(rays=(1080, 300), rays_strength=0.35),
    "sea_dusk": dict(rays=(1180, 480), rays_strength=0.25),
    "control_room": dict(floor=760, reflect_strength=0.14),
    "lab": dict(floor=760, reflect_strength=0.14),
    "cafeteria": dict(floor=760, reflect_strength=0.12),
    "dohyun_office": dict(floor=760, reflect_strength=0.12),
}


def main(ids):
    raw = "--raw" in ids  # 후처리 없이 평면 그림만
    ids = [i for i in ids if not i.startswith("--")]
    for sid in ids or SCENES:
        out = os.path.join(OUT, f"bg_{sid}.png")
        svg_to_png(svg(SCENES[sid]()), out, W, H, transparent=False)
        if not raw:
            finish(out, sid, **FINISH.get(sid, {}))
        print("  " + os.path.relpath(out, ROOT))
    print("배경 완료")


if __name__ == "__main__":
    main(sys.argv[1:])
