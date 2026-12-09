"""
장면 배경 생성기 (1920×1080). ScreenFx의 # scene: id와 같은 이름으로 bg_<id>.png를 만든다.

그래픽 초안 탭의 방향을 따른다.
  - 인간 쪽(기지, 방, 사람)은 채도 낮은 남색·회색, 코러스(구조물, 빛)는 스스로 빛나는 청록.
  - 등대 호박색은 아버지와 등대에만.
  - 인물은 얼굴 없이 실루엣과 소품 하나. 장면에 늘 있는 사람만 그린다
    (7호실의 정우, 공명실 유리창 너머의 지안).
  - 화면 아래 300px는 대사 창에 가리므로 중요한 것은 위쪽 2/3에 둔다.

실행: python Tools/ArtGen/gen_backgrounds.py [장면id ...]
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(__file__))
from render import svg_to_png  # noqa: E402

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


def corridor():
    e = [rect(0, 0, W, H, "url(#wall)")]
    # 소실점을 향한 복도
    vx, vy = 1180, 470
    e.append(f'<path d="M0,1080 L{vx - 140},{vy + 120} L{vx + 140},{vy + 120} L1920,1080 Z" fill="url(#floor)"/>')
    e.append(f'<path d="M0,0 L{vx - 140},{vy - 110} L{vx + 140},{vy - 110} L1920,0 Z" fill="#0E141B"/>')
    e.append(f'<path d="M1920,0 L{vx + 140},{vy - 110} L{vx + 140},{vy + 120} L1920,1080 Z" fill="#141C25"/>')
    e.append(rect(vx - 140, vy - 110, 280, 230, "#1F2934"))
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
        # 바닥에 비친 청록 빛
        e.append(f'<path d="M{x0},{y0b + 20} L{x1},{y1b + 10} L{x1 + 80},{y1b + 120} L{x0 + 60},{y0b + 260} Z" fill="{TEAL}" opacity="0.05"/>')
    for i in range(5):
        t = i / 5
        x = vx - 140 + 0 * t
        e += ceiling_light(260 + i * 180, 40 + i * 70, 220 - i * 30, 0.18)
    return e + vignette()


def briefing_room():
    e = [rect(0, 0, W, H, "url(#wall)"), rect(0, 720, W, 360, "url(#floor)")]
    # 대형 화면: 파형
    e.append(rect(460, 110, 1000, 460, "#070C12"))
    e.append(f'<rect x="460" y="110" width="1000" height="460" fill="none" stroke="#2A3540" stroke-width="10"/>')
    e.append(f'<ellipse cx="960" cy="340" rx="600" ry="320" fill="url(#screenPool)" opacity="0.5"/>')
    pts = []
    for i in range(0, 961, 8):
        x = 480 + i
        y = 340 + math.sin(i * 0.045) * 60 * math.sin(i * 0.007) + math.sin(i * 0.21) * 14
        pts.append(f"{x},{y:.1f}")
    e.append(f'<polyline points="{" ".join(pts)}" fill="none" stroke="{TEAL}" stroke-width="3" opacity="0.9"/>')
    e.append(f'<polyline points="{" ".join(pts)}" fill="none" stroke="{TEAL}" stroke-width="8" opacity="0.4" filter="url(#glowS)"/>')
    e.append(f'<text x="490" y="150" font-family="Consolas, monospace" font-size="20" fill="{GRAY}">BABEL · CONFIDENCE 3.2%</text>')
    # 긴 회의 테이블과 의자
    e.append(f'<path d="M300,760 L1620,760 L1760,860 L160,860 Z" fill="#1F2833"/>')
    e.append(rect(160, 860, 1600, 20, "#141B23"))
    for x in range(330, 1600, 190):
        e.append(f'<path d="M{x},700 L{x + 90},700 L{x + 96},770 L{x - 6},770 Z" fill="#0F151C"/>')
    e += ceiling_light(700, 30, 520, 0.15)
    return e + vignette()


def ward_7():
    e = [rect(0, 0, W, H, "#1A252B"), rect(0, 760, W, 320, "#10181D")]
    # 큰 창: 바다와 구조물
    inner = sky_and_sea(560, 100, 900, 560, 0.55, seed=11) + structure(1150, 400, 1.0)
    e += window(560, 100, 900, 560, inner, frame="#2C3A42", mullions=1)
    e.append(f'<ellipse cx="1010" cy="760" rx="520" ry="80" fill="url(#tealPool)" opacity="0.25"/>')
    # 침대 (왼쪽)
    e.append(rect(80, 600, 420, 120, "#2E3B42"))
    e.append(rect(80, 560, 140, 60, "#C9CFD2", 'opacity="0.35"'))
    e.append(rect(80, 720, 20, 80, "#1A2328"))
    e.append(rect(480, 720, 20, 80, "#1A2328"))
    # 정우: 창가 의자에 앉아 바다를 본다. 손끝에 빛 잔상
    e += seated(900, 800, 1.15, hand_trail=True)
    # 문 옆 호실 번호
    e.append(rect(1620, 220, 140, 70, "#24313A"))
    e.append(f'<text x="1690" y="268" text-anchor="middle" font-family="Malgun Gothic" font-size="34" fill="{GRAY}">7</text>')
    return e + vignette()


def resonance_room(live=False):
    e = [rect(0, 0, W, H, "#081521")]
    # 바닥의 청록 빛 웅덩이
    e.append(f'<ellipse cx="960" cy="830" rx="560" ry="120" fill="url(#tealPool)" opacity="0.55"/>')
    # 천장에서 내려오는 케이블
    for dx in (-90, -40, 0, 40, 90):
        e.append(f'<path d="M{960 + dx * 4},0 C{960 + dx * 3},300 {960 + dx},420 {960 + dx * 0.3:.0f},560" stroke="#1C2A36" stroke-width="7" fill="none"/>')
    # 의자 하나
    e.append(f'<path d="M890,560 L1030,560 L1050,760 L870,760 Z" fill="#101C27"/>')
    e.append(rect(860, 740, 200, 22, "#152330"))
    e.append(rect(880, 760, 12, 90, "#0C151E"))
    e.append(rect(1028, 760, 12, 90, "#0C151E"))
    e.append(f'<ellipse cx="960" cy="545" rx="48" ry="16" fill="none" stroke="{TEAL}" stroke-width="4" opacity="0.8"/>')
    e.append(f'<ellipse cx="960" cy="545" rx="48" ry="16" fill="none" stroke="{TEAL}" stroke-width="12" opacity="0.4" filter="url(#glowS)"/>')
    # 유리창 너머 제어실과 지안 (항상 보이게)
    gx, gy, gw, gh = 1300, 170, 560, 330
    ctrl = [rect(gx, gy, gw, gh, "#16202A"), rect(gx, gy + 220, gw, 110, "#1E2A35")]
    for i in range(3):
        ctrl.append(rect(gx + 40 + i * 170, gy + 140, 130, 80, "#0A1118"))
        ctrl.append(rect(gx + 48 + i * 170, gy + 148, 114, 64, TEAL, 'opacity="0.18"'))
    ctrl += person(gx + 300, gy + 330, 0.78, fill="#070C12", prop="headphones")
    e += window(gx, gy, gw, gh, ctrl, frame="#22303C", mullions=0)
    e.append(rect(gx, gy, gw, gh, "#9FC4E0", 'opacity="0.06"'))
    if live:
        # 벽면 화면: 열두 나라 대표단
        for r in range(3):
            for c in range(4):
                x, y = 70 + c * 140, 150 + r * 110
                e.append(rect(x, y, 124, 92, "#0E1720"))
                e.append(f'<circle cx="{x + 62}" cy="{y + 40}" r="16" fill="#2A3742"/>')
                e.append(f'<path d="M{x + 32},{y + 92} Q{x + 62},{y + 50} {x + 92},{y + 92} Z" fill="#2A3742"/>')
        e.append(f'<circle cx="96" cy="100" r="10" fill="{RED}"/>')
        e.append(f'<text x="116" y="110" font-family="Arial" font-weight="700" font-size="26" fill="{RED}">LIVE</text>')
    return e + vignette()


def quarters(night=False):
    e = [rect(0, 0, W, H, "url(#wall)"), rect(0, 780, W, 300, "url(#floor)")]
    inner = sky_and_sea(1180, 140, 560, 420, 0.58, seed=21) + structure(1500, 385, 0.7, bright=1.2 if night else 0.8)
    e += window(1180, 140, 560, 420, inner, mullions=1)
    # 침대
    e.append(rect(80, 620, 620, 130, "#262F39"))
    e.append(rect(80, 580, 180, 60, "#8A949E", 'opacity="0.25"'))
    e.append(rect(80, 750, 20, 70, "#141A21"))
    e.append(rect(680, 750, 20, 70, "#141A21"))
    # 책상과 노트북
    e.append(rect(860, 640, 460, 22, "#2A333D"))
    e.append(rect(880, 662, 16, 140, "#161D25"))
    e.append(rect(1290, 662, 16, 140, "#161D25"))
    e.append(f'<path d="M980,640 L1180,640 L1170,520 L990,520 Z" fill="#11181F"/>')
    e.append(rect(1000, 530, 160, 100, "#9FC4E0", f'opacity="{0.12 if night else 0.3}"'))
    e.append(f'<ellipse cx="1080" cy="580" rx="260" ry="160" fill="url(#screenPool)" opacity="{0.4 if night else 0.7}"/>')
    if night:
        e.append(rect(0, 0, W, H, "#020610", 'opacity="0.55"'))
        # 창으로 들어온 청록 빛이 방바닥에 떨어짐
        e.append(f'<path d="M1180,560 L1740,560 L1500,1080 L700,1080 Z" fill="{TEAL}" opacity="0.07"/>')
        e.append(f'<ellipse cx="400" cy="660" rx="200" ry="40" fill="{TEAL}" opacity="0.05"/>')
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


def main(ids):
    for sid in ids or SCENES:
        out = os.path.join(OUT, f"bg_{sid}.png")
        svg_to_png(svg(SCENES[sid]()), out, W, H, transparent=False)
        print("  " + os.path.relpath(out, ROOT))
    print("배경 완료")


if __name__ == "__main__":
    main(sys.argv[1:])
