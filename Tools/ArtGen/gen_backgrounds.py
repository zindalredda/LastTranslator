"""
장면 배경 생성기 (1920×1080). ScreenFx의 # scene: id와 같은 이름으로 bg_<id>.png를 만든다.

그래픽 초안 탭의 방향을 따른다.
  - 인간 쪽(기지, 방, 사람)은 채도 낮은 남색·회색, 코러스(구조물, 빛)는 스스로 빛나는 청록.
  - 등대 호박색은 아버지와 등대에만.
  - 인물은 얼굴 없이 실루엣과 소품 하나. 장면에 늘 있는 사람만 그린다
    (7호실의 정우, 공명실 유리창 너머의 지안).
  - 화면 아래 300px는 대사 창에 가리므로 중요한 것은 위쪽 2/3에 둔다.

실행: python Tools/ArtGen/gen_backgrounds.py [장면id ...] [--raw]
그린 뒤 finish.py가 바닥 반사·색보정·종이 질감을 입힌다 (--raw면 생략).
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
  <!-- 빛은 네온처럼 번지지 않고, 붓으로 한 번 더 문지른 것처럼 거칠게 두꺼워진다 -->
  <filter id="glow" x="-20%" y="-20%" width="140%" height="140%">
    <feTurbulence type="fractalNoise" baseFrequency="0.06" numOctaves="2" seed="3" result="n"/>
    <feDisplacementMap in="SourceGraphic" in2="n" scale="14" xChannelSelector="R" yChannelSelector="G" result="d"/>
    <feGaussianBlur in="d" stdDeviation="2.5"/></filter>
  <filter id="glowS" x="-20%" y="-20%" width="140%" height="140%">
    <feTurbulence type="fractalNoise" baseFrequency="0.09" numOctaves="2" seed="5" result="n"/>
    <feDisplacementMap in="SourceGraphic" in2="n" scale="6" xChannelSelector="R" yChannelSelector="G" result="d"/>
    <feGaussianBlur in="d" stdDeviation="1"/></filter>
  <!-- 장면 전체: 자로 그은 선이 손으로 그은 것처럼 아주 조금 흔들린다 -->
  <filter id="hand" x="0" y="0" width="100%" height="100%" filterUnits="userSpaceOnUse">
    <feTurbulence type="fractalNoise" baseFrequency="0.011 0.014" numOctaves="2" seed="11" result="n"/>
    <feDisplacementMap in="SourceGraphic" in2="n" scale="5" xChannelSelector="R" yChannelSelector="G"/></filter>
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
            + DEFS + f'<rect width="{W}" height="{H}" fill="#0A1018"/><g filter="url(#hand)">' + "\n".join(elements) + "</g></svg>")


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
    # 매끈한 그라데이션 대신 세 겹의 평평한 빛 (셀 채색처럼 경계가 보인다)
    stops = ((0, 1.0), (0.34, 1.0), (0.34, 0.55), (0.62, 0.55), (0.62, 0.25), (1, 0))  # 바깥 겹은 스르르 사라진다
    st = "".join(f'<stop offset="{o}" stop-color="{color}" stop-opacity="{op * k * 0.8:.3f}"/>' for o, k in stops)
    return (f'<radialGradient id="{gid}">{st}</radialGradient>'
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


def briefing_room(screen="BABEL · CONFIDENCE 3.2%", screen_color=GRAY):
    """회의실. 대형 화면의 바벨 신뢰도는 장마다 대사와 맞춘다 (1장 3.2% · 3장 41.7% · 4장 재가동 대기)."""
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
    e.append(f'<text x="490" y="150" font-family="Consolas, monospace" font-size="20" fill="{screen_color}">{screen}</text>')
    e.append(f'<text x="1430" y="548" text-anchor="end" font-family="Consolas, monospace" font-size="16" fill="{TEAL}" opacity="0.5">LIVE FEED 02 · CHORUS</text>')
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


# ── 다시 그린 장면 (나머지 열다섯 곳) ─────────────

SKIES = {
    # 위, 가운데, 수평선, 수평선 빛
    "night": ("#02060C", "#0B1828", "#1C3449", "#4F7E9A"),
    "dusk": ("#070F1B", "#1A2C3F", "#4E5B66", "#D2A27C"),
}


def _blur(sd):
    fid = _uid("b")
    return fid, f'<filter id="{fid}" x="-30%" y="-30%" width="160%" height="160%"><feGaussianBlur stdDeviation="{sd}"/></filter>'


def blurred(elements, sd):
    fid, f = _blur(sd)
    return [f, f'<g filter="url(#{fid})">' + "".join(elements) + "</g>"]


def seascape(x, y, w, h, horizon, kind="night", seed=0, sun=None, stars=None, clouds=True):
    """하늘(그라데이션·수평선 빛·구름·별)과 원근 물결 바다. sun=(x, 색, 세기): 그 아래로 빛기둥이 바다에 비친다."""
    top, mid, hor, glowc = SKIES[kind]
    rnd = random.Random(seed)
    hy = y + h * horizon
    gid = _uid("s")
    out = [f'<linearGradient id="{gid}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{top}"/>'
           f'<stop offset="0.62" stop-color="{mid}"/><stop offset="1" stop-color="{hor}"/></linearGradient>',
           f'<rect x="{x}" y="{y}" width="{w}" height="{hy - y:.0f}" fill="url(#{gid})"/>']
    gx = sun[0] if sun else x + w * 0.6
    out.append(glow_ellipse(gx, hy, w * 0.65, (hy - y) * 0.5, glowc, 0.24 if kind == "dusk" else 0.14))
    if stars is None:
        stars = kind == "night"
    if stars:
        for _ in range(int(w * h / 7000)):
            sx, sy = x + rnd.uniform(0, w), y + rnd.uniform(0, (hy - y) * 0.8)
            out.append(f'<circle cx="{sx:.0f}" cy="{sy:.0f}" r="{rnd.uniform(0.6, 1.7):.1f}" fill="#E8F1F7" opacity="{rnd.uniform(0.12, 0.7):.2f}"/>')
    if clouds:
        g = []
        for _ in range(int(w / 150) + 3):
            cx = x + rnd.uniform(-0.1, 1.1) * w
            cy = y + (hy - y) * rnd.uniform(0.3, 0.92)
            rx = rnd.uniform(0.08, 0.24) * w
            ry = rx * rnd.uniform(0.05, 0.12)
            g.append(f'<ellipse cx="{cx:.0f}" cy="{cy:.0f}" rx="{rx:.0f}" ry="{ry:.0f}" fill="{top}" opacity="{rnd.uniform(0.35, 0.7):.2f}"/>')
            g.append(f'<ellipse cx="{cx:.0f}" cy="{cy + ry * 0.55:.0f}" rx="{rx * 0.8:.0f}" ry="{ry * 0.3:.0f}" fill="{glowc}" opacity="{rnd.uniform(0.05, 0.14):.2f}"/>')
        out += blurred(g, max(5, h * 0.012))
    sid = _uid("s")
    out.append(f'<linearGradient id="{sid}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{hor}"/>'
               f'<stop offset="0.07" stop-color="{mid}"/><stop offset="1" stop-color="#02070D"/></linearGradient>')
    out.append(f'<rect x="{x}" y="{hy:.0f}" width="{w}" height="{y + h - hy:.0f}" fill="url(#{sid})"/>')
    out.append(f'<rect x="{x}" y="{hy - 1:.0f}" width="{w}" height="2" fill="{glowc}" opacity="0.28"/>')
    sh = y + h - hy
    rows = max(6, int(sh / 15))
    for i in range(rows):
        t = (i + 1) / rows
        wy = hy + sh * t ** 1.8
        for _ in range(int(3 + w / 220)):
            wx = x + rnd.uniform(-0.05, 1) * w
            wl = rnd.uniform(0.02, 0.09) * w * (0.4 + t)
            out.append(f'<path d="M{wx:.0f},{wy:.0f} h{wl:.0f}" stroke="#9CC0D3" stroke-opacity="{0.04 + 0.11 * t:.2f}" stroke-width="{0.8 + t * 2.2:.1f}" stroke-linecap="round"/>')
            out.append(f'<path d="M{wx + wl * 0.1:.0f},{wy + 2 + t * 5:.0f} h{wl * 0.8:.0f}" stroke="#01050A" stroke-opacity="{0.25 * t:.2f}" stroke-width="{1 + t * 3:.1f}" stroke-linecap="round"/>')
    if sun:
        sx, col, op = sun
        n = int(sh / 6)
        for i in range(n):
            t = (i + 1) / n
            wy = hy + sh * t ** 1.5
            ww = (6 + t * 130) * rnd.uniform(0.4, 1.3)
            ox = rnd.uniform(-1, 1) * t * 30
            out.append(f'<rect x="{sx - ww / 2 + ox:.0f}" y="{wy:.0f}" width="{ww:.0f}" height="{1 + t * 3:.1f}" fill="{col}" opacity="{op * (1 - t * 0.7) * rnd.uniform(0.4, 1):.2f}"/>')
    return out


def ship(x, y, sc, fill="#05080B", light=RED):
    """수평선의 군함 실루엣과 항해등."""
    out = [f'<path d="M{x - 72 * sc:.0f},{y} L{x + 84 * sc:.0f},{y} L{x + 64 * sc:.0f},{y + 13 * sc:.0f} L{x - 62 * sc:.0f},{y + 13 * sc:.0f} Z" fill="{fill}"/>',
           rect(round(x - 30 * sc), round(y - 20 * sc), round(50 * sc), round(20 * sc), fill),
           rect(round(x - 18 * sc), round(y - 36 * sc), round(28 * sc), round(16 * sc), fill),
           rect(round(x + 36 * sc), round(y - 8 * sc), round(16 * sc), round(8 * sc), fill),
           f'<line x1="{x - 4 * sc:.0f}" y1="{y - 36 * sc:.0f}" x2="{x - 4 * sc:.0f}" y2="{y - 70 * sc:.0f}" stroke="{fill}" stroke-width="{max(1.5, 3 * sc):.1f}"/>',
           f'<line x1="{x - 16 * sc:.0f}" y1="{y - 58 * sc:.0f}" x2="{x + 8 * sc:.0f}" y2="{y - 58 * sc:.0f}" stroke="{fill}" stroke-width="{max(1, 2 * sc):.1f}"/>',
           f'<circle cx="{x - 4 * sc:.0f}" cy="{y - 72 * sc:.0f}" r="{8 * sc:.1f}" fill="{light}" opacity="0.35" filter="url(#glowS)"/>',
           f'<circle cx="{x - 4 * sc:.0f}" cy="{y - 72 * sc:.0f}" r="{2.6 * sc:.1f}" fill="{light}"/>',
           f'<rect x="{x - 2 * sc:.0f}" y="{y + 16 * sc:.0f}" width="{4 * sc:.1f}" height="{30 * sc:.0f}" fill="{light}" opacity="0.18"/>']
    return out


def lab():
    # 아버지의 녹음실: 테이프 상자 선반, 음소거된 TV(구조물 뉴스), 녹음기, 호박색 스탠드
    e = panel_wall(0, 0, W, 760, base="#1B1712", seam="#0F0C09", hi="#2A241C", every=300, seed=5, lit=(1300, AMBER, 0.10))
    e += floor_persp(760, 960, color="#0E0B09", line="#1D1813", rows=8, cols=10, op=0.45)
    rnd = random.Random(4)
    for sx in (60, 1480):
        e.append(rect(sx - 10, 110, 400, 630, "#0D0A07"))
        for row in range(5):
            y = 140 + row * 120
            x = sx + 10
            while x < sx + 360:
                bw, bh = rnd.randint(26, 50), rnd.randint(62, 96)
                e.append(rect(x, y + 96 - bh, bw, bh, rnd.choice(["#3A3026", "#332B22", "#43382C", "#2C251E", "#4A3C2E"])))
                e.append(rect(x + 5, y + 106 - bh, bw - 10, 9, "#CDBB9C", f'opacity="{rnd.uniform(0.12, 0.32):.2f}"'))
                e.append(rect(x, y + 96 - bh, 2, bh, "#000", 'opacity="0.35"'))
                x += bw + 3
            e.append(rect(sx, y + 96, 380, 10, "#3A3026"))
            e.append(rim(sx, y + 96, sx + 380, y + 96, AMBER, 0.16 if sx > 1000 else 0.05))
        e.append(rect(sx - 10, 110, 10, 630, "#1A150F"))
        e.append(rect(sx + 380, 110, 10, 630, "#1A150F"))
    # TV: 화면 빛이 벽에 번진다
    e.append(glow_ellipse(960, 310, 540, 320, "#8FB7CC", 0.10))
    e.append(rect(690, 140, 540, 340, "#050608"))
    tv = seascape(712, 162, 496, 296, 0.62, "dusk", seed=3, sun=(960, TEAL, 0.35)) + structure(960, 345, 0.55)
    for yy in range(162, 458, 4):
        tv.append(rect(712, yy, 496, 1, "#000", 'opacity="0.22"'))
    tv.append(rect(712, 418, 496, 40, "#000", 'opacity="0.65"'))
    tv.append(f'<text x="730" y="446" font-family="Malgun Gothic" font-size="22" fill="{PAPER}" opacity="0.85">태평양 구조물 46일째</text>')
    # 생중계 표시: 작은 글자는 망점에 뭉개지므로 글자 없이 빨간 불만 둔다
    tv.append(f'<circle cx="1178" cy="188" r="8" fill="{RED}"/>')
    tv.append(f'<circle cx="1178" cy="188" r="15" fill="{RED}" opacity="0.3" filter="url(#glowS)"/>')
    e += window(712, 162, 496, 296, tv, frame="#0C0F13", mullions=0)
    e += glass_streak(712, 162, 496, 296, 0.05)
    e.append(rect(930, 480, 60, 30, "#0A0B0D"))
    # 책상: 스탠드 쪽이 밝다
    top = [(500, 640), (1420, 640), (1460, 676), (460, 676)]
    e.append(f'<polygon points="{" ".join(f"{a},{b}" for a, b in top)}" fill="#2E261E"/>')
    e.append(grad_poly(top, AMBER, 0.0, 0.16, x1=0, y1=0, x2=1, y2=0))
    e.append(rect(460, 676, 1000, 14, "#17120D"))
    e.append(rim(500, 640, 1420, 640, AMBER, 0.3))
    e.append(rect(500, 690, 22, 180, "#120E0A"))
    e.append(rect(1398, 690, 22, 180, "#120E0A"))
    # 녹음기: 릴 두 개와 테이프, 바늘 계기
    e.append(rect(800, 574, 270, 68, "#40362C"))
    e.append(rect(800, 574, 270, 6, "#6A5C4C"))
    e.append(rim(800, 574, 1070, 574, AMBER, 0.35))
    for rx in (860, 1010):
        e.append(f'<circle cx="{rx}" cy="600" r="30" fill="#17120E" stroke="#8A7760" stroke-width="2.5"/>')
        for a in (0, 120, 240):
            ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
            e.append(f'<line x1="{rx + ca * 7:.1f}" y1="{600 + sa * 7:.1f}" x2="{rx + ca * 24:.1f}" y2="{600 + sa * 24:.1f}" stroke="#5A4C3C" stroke-width="3"/>')
        e.append(f'<circle cx="{rx}" cy="600" r="6" fill="#8A7760"/>')
    e.append(f'<path d="M860,630 L935,622 L1010,630" stroke="#2A1E14" stroke-width="3" fill="none"/>')
    e.append(rect(918, 590, 34, 22, AMBER, 'opacity="0.35"'))
    e.append(f'<line x1="935" y1="610" x2="943" y2="594" stroke="#1A120A" stroke-width="1.6"/>')
    for k in range(5):
        e.append(rect(820 + k * 18, 630, 12, 6, "#7A6A58"))
    # 마이크
    e.append(f'<path d="M700,640 L716,600 L716,540" stroke="#2A231C" stroke-width="5" fill="none"/>')
    e.append(f'<rect x="704" y="500" width="24" height="44" rx="12" fill="#3A3128"/>')
    e.append(rim(726, 504, 726, 540, AMBER, 0.3))
    # 스탠드와 빛
    e.append(spot_cone(1300, 520, 80, 460, 660, AMBER, 0.13))
    e.append(glow_ellipse(1290, 650, 300, 46, AMBER, 0.32))
    e.append(glow_ellipse(1300, 500, 140, 90, AMBER, 0.22))
    e.append(f'<path d="M1210,640 L1236,520 L1290,486" stroke="#2E2822" stroke-width="8" fill="none"/>')
    e.append(rect(1180, 632, 70, 10, "#2E2822"))
    e.append(f'<path d="M1262,470 L1338,488 L1320,524 L1258,506 Z" fill="#3A3128"/>')
    e.append(f'<ellipse cx="1292" cy="514" rx="26" ry="6" fill="#FFE2B0" opacity="0.9"/>')
    # 머그와 종이
    e.append(f'<path d="M1110,640 L1116,600 L1150,600 L1156,640 Z" fill="#3B332A"/>')
    e.append(rim(1150, 602, 1156, 638, AMBER, 0.4))
    e.append(f'<path d="M560,644 L700,644 L708,656 L566,656 Z" fill="#D8CCB4" opacity="0.25"/>')
    e += haze(280, 320, "#C79A6A", 0.04)
    e += dof([f'<path d="M-40,1080 L-40,860 Q100,820 240,860 L260,1080 Z" fill="#070503"/>'], 12)
    return e + vignette()


def helicopter():
    # 헬기 안: 둥근 창 두 개 너머 구조물, 선반 위 컵의 물이 일정한 리듬으로 떨린다
    e = [rect(0, 0, W, H, "#080C11")]
    e.append(grad_poly([(0, 0), (W, 0), (W, 720), (0, 720)], "#1C2632", 0.0, 1.0))
    for x in (180, 960, 1740):
        e.append(rect(x - 20, 40, 40, 660, "#111820"))
        e.append(rim(x - 20, 44, x - 20, 696, "#9FC4E0", 0.12))
        for k in range(10):
            e.append(f'<circle cx="{x}" cy="{80 + k * 64}" r="3" fill="#25313D"/>')
    for yy in (110, 650):
        for k in range(48):
            e.append(f'<circle cx="{20 + k * 40}" cy="{yy}" r="2.5" fill="#202B36"/>')
    # 천장 붉은 비상등
    e.append(rect(930, 18, 60, 14, "#3A0E0E"))
    e.append(rect(940, 22, 40, 8, RED, 'opacity="0.9"'))
    e.append(glow_ellipse(960, 40, 360, 150, RED, 0.16))
    for cx in (620, 1300):
        scx = cx + (80 if cx > 1000 else -40)
        cid = _uid("heli")
        inner = seascape(cx - 300, 140, 600, 460, 0.55, "dusk", seed=cx, sun=(scx, TEAL, 0.45)) + structure(scx, 393, 0.9)
        inner.append(f'<polygon points="{cx - 250},140 {cx - 160},140 {cx - 320},600 {cx - 410},600" fill="#DDEFF7" opacity="0.06"/>')
        e.append(glow_ellipse(cx, 370, 420, 320, "#6FA7B8", 0.10))
        e.append(f'<clipPath id="{cid}"><rect x="{cx - 300}" y="140" width="600" height="460" rx="120"/></clipPath>')
        e.append(f'<g clip-path="url(#{cid})">' + "\n".join(inner) + "</g>")
        e.append(f'<rect x="{cx - 300}" y="140" width="600" height="460" rx="120" fill="none" stroke="#1E2731" stroke-width="22"/>')
        e.append(f'<rect x="{cx - 289}" y="151" width="578" height="438" rx="110" fill="none" stroke="#7FB8C4" stroke-opacity="0.18" stroke-width="2"/>')
        e.append(grad_poly([(cx - 260, 720), (cx + 260, 720), (cx + 420, 1080), (cx - 380, 1080)], "#7FC8C4", 0.09, 0.0))
    # 헤드셋 걸이
    e.append(f'<path d="M110,300 A36,36 0 0 1 182,300" stroke="#2A3540" stroke-width="7" fill="none"/>')
    e.append(f'<rect x="100" y="296" width="18" height="34" rx="6" fill="#2A3540"/>')
    e.append(f'<rect x="174" y="296" width="18" height="34" rx="6" fill="#2A3540"/>')
    e.append(f'<path d="M146,260 L146,240" stroke="#2A3540" stroke-width="4"/>')
    # 선반과 컵
    e.append(rect(0, 690, W, 30, "#18202A"))
    e.append(rim(0, 690, W, 690, TEAL, 0.14))
    e.append(f'<path d="M930,690 L940,610 L1000,610 L1010,690 Z" fill="#26313C"/>')
    e.append(rim(1000, 612, 1010, 688, TEAL, 0.35))
    e.append(f'<ellipse cx="970" cy="612" rx="30" ry="6" fill="#0E1C26"/>')
    for i, r in enumerate((8, 15, 22, 29)):
        e.append(f'<ellipse cx="970" cy="613" rx="{r}" ry="{r * 0.2:.1f}" fill="none" stroke="{TEAL}" stroke-opacity="{0.6 - i * 0.13:.2f}" stroke-width="1.4"/>')
    e.append(rect(0, 720, W, 360, "#0A0E13"))
    # 좌석 등받이와 안전띠
    for x in (180, 520, 1400, 1740):
        e.append(f'<rect x="{x - 110}" y="760" width="220" height="360" rx="26" fill="#121920"/>')
        e.append(rim(x - 96, 764, x + 96, 764, "#9FC4E0", 0.14))
        for dx in (-50, 50):
            e.append(rect(x + dx - 9, 760, 18, 320, "#2A3138"))
        e.append(rect(x - 22, 860, 44, 24, "#59636D"))
    e += dof([f'<path d="M1780,0 L1980,0 L1980,1080 L1860,1080 Q1820,600 1780,0 Z" fill="#04070A"/>'], 12)
    return e + vignette()


def helipad():
    # 헬기장: 노을 바다의 구조물, 원근으로 누운 갑판 표시, 투광등, 젖은 갑판의 반사
    e = seascape(0, 0, W, H, 0.52, "dusk", seed=7, sun=(1240, TEAL, 0.55))
    e += structure(1240, 562, 1.6)
    e += haze(500, 140, "#A8C3CF", 0.07)

    def P(px, pz):
        s = 1 / (1 + 2 * pz)
        return 960 + px * 1060 * s, 700 + 380 * (s - 1 / 3) / (2 / 3)

    def poly(pts, fill, extra=""):
        return f'<polygon points="{" ".join(f"{a:.0f},{b:.0f}" for a, b in (P(*p) for p in pts))}" fill="{fill}" {extra}/>'

    # 갑판 끝 안전망과 난간
    e.append(rect(560, 676, 800, 26, "#0C1117"))
    for x in range(570, 1360, 14):
        e.append(f'<line x1="{x}" y1="678" x2="{x + 10}" y2="700" stroke="#2A3540" stroke-width="1"/>')
    e.append(poly([(-1, 1), (1, 1), (1, 0), (-1, 0)], "#1A222B"))
    e.append(grad_poly([(560, 700), (1360, 700), (2020, 1080), (-100, 1080)], "#000", 0.0, 0.35))
    # 젖은 갑판: 구조물 빛이 길게 비친다
    e.append(grad_poly([(1150, 702), (1330, 702), (1760, 1080), (1240, 1080)], TEAL, 0.16, 0.0))
    e.append(grad_poly([(780, 702), (1140, 702), (1180, 1080), (560, 1080)], "#D2A27C", 0.06, 0.0))
    # 가장자리 노란 선
    m = 0.06
    for a, b in (((-1 + m, 1 - m * 0.5), (1 - m, 1 - m * 0.5)), ((1 - m, 1 - m * 0.5), (1 - m, m)),
                 ((1 - m, m), (-1 + m, m)), ((-1 + m, m), (-1 + m, 1 - m * 0.5))):
        (x1, y1), (x2, y2) = P(*a), P(*b)
        e.append(f'<line x1="{x1:.0f}" y1="{y1:.0f}" x2="{x2:.0f}" y2="{y2:.0f}" stroke="#E8C15A" stroke-opacity="0.45" stroke-width="5"/>')
    # 착륙 원과 H
    ring = [P(0.46 * math.cos(t), 0.42 + 0.26 * math.sin(t)) for t in (i * math.tau / 72 for i in range(72))]
    e.append(f'<polygon points="{" ".join(f"{a:.0f},{b:.0f}" for a, b in ring)}" fill="none" stroke="#E8C15A" stroke-opacity="0.5" stroke-width="12"/>')
    for pts in (((-0.17, 0.3), (-0.11, 0.3), (-0.11, 0.56), (-0.17, 0.56)),
                ((0.11, 0.3), (0.17, 0.3), (0.17, 0.56), (0.11, 0.56)),
                ((-0.11, 0.41), (0.11, 0.41), (0.11, 0.45), (-0.11, 0.45))):
        e.append(poly(pts, PAPER, 'opacity="0.38"'))
    # 가장자리 등
    for i in range(13):
        u = -1 + i / 6
        for pz in (0.02, 0.98):
            x, y = P(u * 0.98, pz)
            s = 1 / (1 + 2 * pz)
            e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{10 * s:.1f}" fill="#9FE0A0" opacity="0.25" filter="url(#glowS)"/>')
            e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{3.5 * s:.1f}" fill="#C8F5C0"/>')
    # 투광등 두 개
    for x, d in ((520, 1), (1400, -1)):
        e.append(rect(x - 4, 480, 8, 220, "#121920"))
        e.append(f'<path d="M{x},{486} L{x + 40 * d},{470} L{x + 46 * d},{490} Z" fill="#2A3540"/>')
        e.append(glow_ellipse(x + 40 * d, 482, 60, 40, "#F2E8D0", 0.4))
        e.append(grad_poly([(x + 30 * d, 486), (x + 52 * d, 482), (x + 420 * d, 1080), (x + 40 * d, 1080)], "#F2E8D0", 0.10, 0.0))
    # 풍향 자루
    e.append(rect(640, 560, 5, 140, "#121920"))
    e.append(f'<path d="M645,566 L720,574 L716,590 L645,590 Z" fill="#C8704B" opacity="0.75"/>')
    for k in range(3):
        e.append(rect(660 + k * 18, 568 + k * 0.6, 8, 21, PAPER, 'opacity="0.35"'))
    return e + vignette()


def dream():
    # 꿈: 물속처럼 깊은 곳. 위에서 빛이 내려오고, 이름 없는 빛들("여기")이 떠 있다
    e = [rect(0, 0, W, H, "url(#deep)")]
    rnd = random.Random(31)
    e.append(glow_ellipse(960, -120, 1500, 520, "#5FA9C4", 0.26))
    for i in range(16):
        y = 20 + i * 9
        d = f"M0,{y}"
        for k in range(12):
            d += f" q80,{rnd.uniform(-10, 10):.0f} 160,0"
        e.append(f'<path d="{d}" stroke="#BFE6F2" stroke-opacity="{0.10 - i * 0.005:.3f}" stroke-width="2" fill="none"/>')
    for i in range(8):
        x = 120 + i * 240 + rnd.uniform(-60, 60)
        tw = rnd.uniform(50, 140)
        sk = rnd.uniform(120, 300)
        e.append(grad_poly([(x, 0), (x + tw, 0), (x + tw + sk + 160, 1080), (x + sk, 1080)], "#9FD2E4", rnd.uniform(0.06, 0.12), 0.0))
    far = []
    for _ in range(260):
        x, y = rnd.uniform(0, W), rnd.uniform(60, 980)
        far.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{rnd.uniform(0.8, 2):.1f}" fill="{TEAL if rnd.random() < 0.8 else PAPER}" opacity="{rnd.uniform(0.15, 0.45):.2f}"/>')
    e += blurred(far, 1.5)
    for _ in range(120):
        x, y = rnd.uniform(0, W), rnd.uniform(80, 900)
        r = rnd.uniform(1.5, 5)
        op = rnd.uniform(0.3, 0.9)
        col = TEAL if rnd.random() < 0.8 else PAPER
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r * 3.2:.1f}" fill="{col}" opacity="{op * 0.3:.2f}" filter="url(#glowS)"/>')
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.1f}" fill="{col}" opacity="{op:.2f}"/>')
    near = []
    for _ in range(12):
        x, y = rnd.uniform(0, W), rnd.uniform(0, H)
        near.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{rnd.uniform(24, 70):.0f}" fill="{TEAL}" opacity="{rnd.uniform(0.05, 0.14):.2f}"/>')
    e += blurred(near, 14)
    for _ in range(28):
        x, y, r = rnd.uniform(0, W), rnd.uniform(0, H), rnd.uniform(3, 10)
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.1f}" fill="#BFE6F2" fill-opacity="0.04" stroke="{PAPER}" stroke-opacity="0.18" stroke-width="1.4"/>')
        e.append(f'<path d="M{x - r * 0.5:.1f},{y - r * 0.3:.1f} a{r * 0.6:.1f},{r * 0.6:.1f} 0 0 1 {r * 0.5:.1f},-{r * 0.4:.1f}" stroke="{PAPER}" stroke-opacity="0.5" stroke-width="1.2" fill="none"/>')
    e.append(grad_poly([(0, 700), (W, 700), (W, H), (0, H)], "#01040A", 0.0, 0.8))
    return e + vignette()


def cafeteria():
    # 식당: 긴 창 밖 수평선의 군함들, 벽걸이 TV의 시위 뉴스, 줄지은 테이블
    e = panel_wall(0, 0, W, 740, base="#17202A", seam="#0C1219", hi="#25323F", every=300, seed=41, lit=(610, "#C9A27E", 0.06))
    e += floor_persp(740, 960, color="#0D131A", line="#1A2430", rows=8, cols=12, op=0.45)
    inner = seascape(80, 120, 1060, 400, 0.6, "dusk", seed=41, sun=(820, TEAL, 0.4)) + structure(820, 360, 0.7)
    for x, sc in ((250, 0.7), (420, 0.55), (590, 0.62), (1010, 0.5)):
        inner += ship(x, 360, sc)
    e += window(80, 120, 1060, 400, inner, mullions=3)
    e += glass_streak(80, 120, 1060, 400, 0.05)
    e.append(rect(64, 520, 1092, 16, "#1E2832"))
    e.append(rim(64, 520, 1156, 520, "#D2A27C", 0.2))
    e.append(grad_poly([(80, 740), (1140, 740), (1320, 1080), (-120, 1080)], "#C9A27E", 0.07, 0.0))
    # 벽걸이 TV: 시위
    e.append(glow_ellipse(1570, 295, 400, 260, "#9FB8CC", 0.11))
    e.append(rect(1572, 110, 6, 50, "#0E141A"))
    e.append(rect(1340, 160, 460, 270, "#06090D"))
    scr = [rect(1356, 176, 428, 238, "#3A3F46"), glow_ellipse(1570, 250, 300, 120, "#D8D2C2", 0.2)]
    rnd = random.Random(42)
    for row, (yy, s) in enumerate(((300, 0.8), (330, 1.0), (360, 1.2))):
        for i in range(12):
            x = 1360 + i * 38 + rnd.uniform(-8, 8) + row * 12
            scr.append(f'<circle cx="{x:.0f}" cy="{yy:.0f}" r="{11 * s:.1f}" fill="#15191E"/>')
            scr.append(rect(round(x - 14 * s), round(yy + 10 * s), round(28 * s), 90, "#15191E"))
    for x, y in ((1380, 226), (1520, 238), (1650, 222)):
        scr.append(f'<line x1="{x + 50}" y1="{y + 50}" x2="{x + 50}" y2="{y + 110}" stroke="#15191E" stroke-width="4"/>')
        scr.append(rect(x, y, 100, 50, PAPER, 'opacity="0.6"'))
        scr.append(rect(x + 12, y + 14, 60, 6, "#15191E", 'opacity="0.5"'))
        scr.append(rect(x + 12, y + 28, 44, 6, "#15191E", 'opacity="0.5"'))
    scr.append(rect(1356, 386, 428, 28, RED, 'opacity="0.75"'))
    scr.append(f'<text x="1368" y="406" font-family="Malgun Gothic" font-weight="700" font-size="16" fill="{PAPER}">속보 · 세계 곳곳에서 "구조물 대화 중단" 시위</text>')
    for yy in range(176, 414, 4):
        scr.append(rect(1356, yy, 428, 1, "#000", 'opacity="0.2"'))
    e += window(1356, 176, 428, 238, scr, frame="#06090D", mullions=0)
    e += glass_streak(1356, 176, 428, 238, 0.04)
    # 천장 등
    for x in (300, 960, 1620):
        e.append(rect(x - 200, 22, 400, 8, PAPER, 'opacity="0.45"'))
        e.append(spot_cone(x, 30, 400, 900, 740, "#DDE8EF", 0.04))
    # 테이블·의자·식판
    for x in (220, 760, 1300):
        e.append(f'<path d="M{x},700 L{x + 420},700 L{x + 460},760 L{x - 40},760 Z" fill="#232C36"/>')
        e.append(grad_poly([(x, 700), (x + 420, 700), (x + 460, 760), (x - 40, 760)], "#DDE8EF", 0.10, 0.0))
        e.append(rim(x, 700, x + 420, 700, "#DDE8EF", 0.3))
        e.append(rect(x - 40, 760, 500, 10, "#141A21"))
        e.append(rect(x + 190, 770, 20, 120, "#141A21"))
        for k in range(3):
            tx = x + 30 + k * 130
            e.append(f'<path d="M{tx},712 L{tx + 80},712 L{tx + 86},726 L{tx - 4},726 Z" fill="#9AA3AD" opacity="0.28"/>')
        e.append(f'<path d="M{x + 330},694 L{x + 332},676 L{x + 350},676 L{x + 352},694 Z" fill="#9AA3AD" opacity="0.4"/>')
        for k in range(4):
            cx0 = x - 10 + k * 140
            e.append(f'<path d="M{cx0},640 L{cx0 + 60},640 L{cx0 + 64},700 L{cx0 - 4},700 Z" fill="#0F151C"/>')
            e.append(rim(cx0 + 2, 641, cx0 + 58, 641, "#DDE8EF", 0.18))
    e += haze(420, 300, "#8FA9BA", 0.05)
    e += dof([f'<path d="M1700,1080 L1730,880 L1980,860 L1980,1080 Z" fill="#05080B"/>'], 12)
    return e + vignette()


def dohyun_office():
    # 도현의 사무실: 블라인드 틈 사이 빛, 정리된 책장, 서류 더미와 식은 커피
    e = panel_wall(0, 0, W, 760, base="#151C24", seam="#0B1016", hi="#232E3A", every=260, seed=51, lit=(1500, "#B9CFE0", 0.08))
    e += floor_persp(760, 1100, color="#0C1218", line="#18212B", rows=8, cols=12, op=0.42)
    inner = seascape(1260, 150, 480, 380, 0.6, "dusk", seed=51, sun=(1520, TEAL, 0.4)) + structure(1520, 378, 0.6)
    for yy in range(150, 330, 14):
        inner.append(rect(1260, yy, 480, 8, "#1C252E", 'opacity="0.92"'))
        inner.append(rect(1260, yy + 7, 480, 1, "#C9D6DE", 'opacity="0.25"'))
    e += window(1260, 150, 480, 380, inner, mullions=1)
    e += glass_streak(1260, 150, 480, 380, 0.05)
    e.append(f'<line x1="1300" y1="150" x2="1300" y2="420" stroke="#7A858F" stroke-width="1.5" opacity="0.6"/>')
    e.append(rect(1244, 530, 512, 14, "#1E2730"))
    e.append(rim(1244, 530, 1756, 530, "#D2A27C", 0.2))
    # 창빛 줄무늬가 바닥에 눕는다
    for k in range(6):
        y0 = 760 + k * 50
        e.append(grad_poly([(1100 - k * 60, y0), (1500 - k * 60, y0), (1460 - k * 70, y0 + 22), (1040 - k * 70, y0 + 22)], "#C9B39A", 0.07, 0.02))
    # 책장: 바인더 칸
    e.append(rect(110, 150, 440, 540, "#10171E"))
    rnd = random.Random(52)
    for row in range(4):
        y = 170 + row * 125
        x = 130
        while x < 520:
            bw = rnd.randint(24, 40)
            tilt = rnd.random() < 0.08
            c = rnd.choice(["#2E3944", "#26313B", "#3A4652", "#33404C", "#4A3E36"])
            if tilt:
                e.append(f'<polygon points="{x},{y + 100} {x + bw},{y + 100} {x + bw + 18},{y + 32} {x + 18},{y + 32}" fill="{c}"/>')
                x += bw + 22
                continue
            e.append(rect(x, y + 30, bw, 70, c))
            e.append(rect(x + 5, y + 44, bw - 10, 12, PAPER, 'opacity="0.22"'))
            x += bw + 3
        e.append(rect(120, y + 100, 420, 9, "#26313B"))
        e.append(rim(120, y + 100, 540, y + 100, "#B9CFE0", 0.08))
    # 벽시계와 액자
    e.append(f'<circle cx="760" cy="230" r="46" fill="#0E141A" stroke="#3A4652" stroke-width="5"/>')
    for k in range(12):
        a = math.radians(k * 30)
        e.append(f'<line x1="{760 + math.cos(a) * 36:.1f}" y1="{230 + math.sin(a) * 36:.1f}" x2="{760 + math.cos(a) * 41:.1f}" y2="{230 + math.sin(a) * 41:.1f}" stroke="{GRAY}" stroke-width="2"/>')
    e.append(f'<line x1="760" y1="230" x2="760" y2="200" stroke="{PAPER}" stroke-width="3" opacity="0.7"/>')
    e.append(f'<line x1="760" y1="230" x2="782" y2="244" stroke="{PAPER}" stroke-width="2" opacity="0.7"/>')
    for x in (900, 1060):
        e.append(rect(x, 190, 120, 90, "#1C252E"))
        e.append(f'<rect x="{x}" y="190" width="120" height="90" fill="none" stroke="#3A4652" stroke-width="4"/>')
        e.append(rect(x + 18, 214, 84, 8, PAPER, 'opacity="0.15"'))
        e.append(rect(x + 18, 232, 60, 6, PAPER, 'opacity="0.1"'))
    # 의자 등받이(책상 뒤)
    e.append(f'<rect x="900" y="480" width="200" height="190" rx="30" fill="#0E141A"/>')
    e.append(rim(912, 486, 1088, 486, "#B9CFE0", 0.18))
    # 책상, 모니터, 서류, 커피, 스탠드
    topd = [(640, 640), (1400, 640), (1440, 676), (600, 676)]
    e.append(f'<polygon points="{" ".join(f"{a},{b}" for a, b in topd)}" fill="#28323C"/>')
    e.append(grad_poly(topd, "#C9B39A", 0.0, 0.10, x1=0, y1=0, x2=1, y2=0))
    e.append(rim(640, 640, 1400, 640, "#C9D6DE", 0.3))
    e.append(rect(600, 676, 840, 14, "#141B22"))
    e.append(rect(640, 690, 18, 150, "#11171D"))
    e.append(rect(1382, 690, 18, 150, "#11171D"))
    e.append(glow_ellipse(1240, 570, 200, 110, "#9FC4E0", 0.18))
    e.append(rect(1160, 500, 170, 110, "#070B10"))
    e.append(rect(1168, 508, 154, 94, "#9FC4E0", 'opacity="0.22"'))
    for k in range(5):
        e.append(rect(1180, 522 + k * 15, 60 + (k * 31) % 70, 4, PAPER, 'opacity="0.35"'))
    e.append(rect(1236, 610, 18, 30, "#0E141A"))
    for i in range(7):
        e.append(rect(740 + i * 2, 628 - i * 8, 230, 8, PAPER, f'opacity="{0.5 - i * 0.05:.2f}"'))
    e.append(rect(1000, 630, 120, 8, PAPER, 'opacity="0.35"'))
    e.append(f'<path d="M1060,640 L1068,594 L1112,594 L1120,640 Z" fill="#3A444E"/>')
    e.append(f'<ellipse cx="1090" cy="596" rx="22" ry="5" fill="#1A140F"/>')
    e.append(rim(1112, 596, 1120, 638, "#C9D6DE", 0.35))
    e += haze(300, 300, "#8FA9BA", 0.04)
    e += dof([f'<path d="M-40,1080 L-40,840 Q120,800 300,880 L320,1080 Z" fill="#04070A"/>'], 12)
    return e + vignette()


def sea_hanla():
    # 한라함 함교 카메라: 뱃머리 너머 가까워지는 구조물, 계기 오버레이
    e = seascape(0, 0, W, H, 0.5, "dusk", seed=61, sun=(1080, TEAL, 0.65))
    e += structure(1080, 540, 2.2)
    e += haze(470, 140, "#A9C6D2", 0.08)
    # 뱃머리
    e.append(f'<path d="M520,1080 L900,716 L1020,716 L1400,1080 Z" fill="#141B22"/>')
    e.append(f'<path d="M560,1080 L912,730 L1008,730 L1360,1080 Z" fill="#1A232C"/>')
    e.append(grad_poly([(912, 730), (1008, 730), (1360, 1080), (560, 1080)], TEAL, 0.10, 0.0))
    e.append(rim(900, 716, 520, 1080, TEAL, 0.35, 3))
    e.append(rim(1020, 716, 1400, 1080, TEAL, 0.45, 3))
    for k in range(9):
        t = k / 8
        for side in (-1, 1):
            bx = 960 + side * (60 + t * 380)
            by = 716 + t * 364
            e.append(f'<line x1="{bx:.0f}" y1="{by:.0f}" x2="{bx:.0f}" y2="{by - 20 - t * 40:.0f}" stroke="#2A3540" stroke-width="{2 + t * 3:.1f}"/>')
    e.append(f'<path d="M960,690 L960,600" stroke="#2A3540" stroke-width="5"/>')
    e.append(f'<path d="M962,604 L1010,612 L962,622 Z" fill="#3A4652"/>')
    e.append(f'<circle cx="960" cy="840" r="34" fill="#10161C" stroke="#2A3540" stroke-width="4"/>')
    # 화면 잡음과 주사선
    rnd = random.Random(62)
    for y in range(0, H, 6):
        e.append(f'<line x1="0" y1="{y}" x2="{W}" y2="{y}" stroke="#000" stroke-opacity="0.16" stroke-width="2"/>')
    for _ in range(300):
        e.append(rect(round(rnd.uniform(0, W)), round(rnd.uniform(0, H)), rnd.randint(2, 18), 1, PAPER, f'opacity="{rnd.uniform(0.04, 0.12):.2f}"'))
    # 방위 눈금
    e.append(rect(660, 40, 600, 2, PAPER, 'opacity="0.4"'))
    for k in range(-15, 16):
        x = 960 + k * 20
        hh = 14 if k % 5 == 0 else 7
        e.append(rect(x, 42, 2, hh, PAPER, 'opacity="0.45"'))
        if k % 5 == 0:
            e.append(f'<text x="{x}" y="78" text-anchor="middle" font-family="Consolas, monospace" font-size="16" fill="{PAPER}" opacity="0.6">{(87 + k) % 360:03d}</text>')
    e.append(f'<path d="M952,30 L968,30 L960,40 Z" fill="{TEAL}"/>')
    e.append(f'<text x="70" y="90" font-family="Consolas, monospace" font-size="30" fill="{PAPER}" opacity="0.8">HALLA · BRIDGE CAM 02</text>')
    e.append(f'<circle cx="84" cy="123" r="9" fill="{RED}" opacity="0.9"/>')
    e.append(f'<text x="102" y="132" font-family="Consolas, monospace" font-size="26" fill="{RED}" opacity="0.85">REC  1.2 km</text>')
    e.append(f'<text x="1850" y="90" text-anchor="end" font-family="Consolas, monospace" font-size="22" fill="{PAPER}" opacity="0.6">T+47D 17:42:08</text>')
    e.append(f'<text x="1850" y="122" text-anchor="end" font-family="Consolas, monospace" font-size="18" fill="{TEAL}" opacity="0.6">HDG 087  SPD 6.0 kn</text>')
    for (x, y) in ((60, 60), (1860, 60), (60, 700), (1860, 700)):
        sx = 1 if x < 960 else -1
        sy = 1 if y < 400 else -1
        e.append(f'<path d="M{x},{y + 40 * sy} L{x},{y} L{x + 40 * sx},{y}" fill="none" stroke="{PAPER}" stroke-opacity="0.6" stroke-width="3"/>')
    e.append(f'<path d="M1040,400 h-30 M1120,400 h30 M1080,380 v-20 M1080,420 v20" stroke="{PAPER}" stroke-opacity="0.55" stroke-width="2"/>')
    e.append(f'<rect x="1000" y="320" width="160" height="160" fill="none" stroke="{TEAL}" stroke-opacity="0.35" stroke-width="1.5" stroke-dasharray="10 8"/>')
    return e + vignette()


def deck():
    # 밤 갑판: 별, 구조물, 난간, 젖은 갑판의 반사, 갑판등
    e = seascape(0, 0, W, H, 0.5, "night", seed=71, sun=(560, TEAL, 0.55))
    e += structure(560, 540, 1.1)
    e += haze(480, 120, "#7FA6BF", 0.06)
    e += floor_persp(760, 960, color="#0A1016", line="#15202A", rows=7, cols=18, op=0.5)
    e.append(grad_poly([(420, 760), (700, 760), (900, 1080), (200, 1080)], TEAL, 0.14, 0.0))
    # 난간: 구조물 쪽이 청록으로 밝다
    e.append(rect(0, 640, W, 8, "#2A3540"))
    e.append(rect(0, 700, W, 5, "#2A3540"))
    for x in range(0, W, 60):
        d = abs(x + 30 - 560) / W
        e.append(rim(x, 640, x + 60, 640, TEAL, max(0.05, 0.5 - d * 1.2), 2))
    for x in range(40, W, 120):
        e.append(rect(x, 640, 8, 130, "#2A3540"))
        e.append(rim(x + 1, 648, x + 1, 768, TEAL, max(0.03, 0.3 - abs(x - 560) / W), 1.5))
    # 구명 튜브
    e.append(f'<circle cx="1240" cy="680" r="34" fill="none" stroke="#B8574A" stroke-width="16" opacity="0.8"/>')
    for a in (45, 135, 225, 315):
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        e.append(f'<line x1="{1240 + ca * 26:.0f}" y1="{680 + sa * 26:.0f}" x2="{1240 + ca * 42:.0f}" y2="{680 + sa * 42:.0f}" stroke="{PAPER}" stroke-width="6" opacity="0.6"/>')
    # 갑판등
    e.append(rect(1580, 420, 8, 350, "#151D25"))
    e.append(rect(1560, 410, 48, 18, "#2A3540"))
    e.append(glow_ellipse(1584, 432, 120, 70, "#F2E8D0", 0.35))
    e.append(spot_cone(1584, 428, 40, 520, 1080, "#F2E8D0", 0.07))
    e.append(glow_ellipse(1584, 900, 300, 80, "#F2E8D0", 0.10))
    # 계류주와 감긴 밧줄
    e.append(f'<rect x="1380" y="820" width="60" height="80" rx="10" fill="#10161C"/>')
    e.append(rim(1380, 824, 1440, 824, "#F2E8D0", 0.3))
    for k in range(4):
        e.append(f'<ellipse cx="1520" cy="{900 - k * 8}" rx="{70 - k * 6}" ry="{20 - k}" fill="none" stroke="#3A3F44" stroke-width="7"/>')
    rnd = random.Random(72)
    for _ in range(14):
        y, x = rnd.uniform(120, 600), rnd.uniform(0, W)
        e.append(f'<path d="M{x:.0f},{y:.0f} q80,-8 180,0" stroke="{PAPER}" stroke-opacity="0.07" stroke-width="2" fill="none"/>')
    e += dof([f'<path d="M-40,1080 L-40,820 L180,800 L260,900 L280,1080 Z" fill="#03060A"/>'], 12)
    return e + vignette()


def control_room():
    # 제어실: 유리창 너머 공명실(의자와 청록 빛), 콘솔과 모니터
    e = panel_wall(0, 0, W, 720, base="#111A23", seam="#090F15", hi="#1E2B38", every=240, seed=61, lit=(960, TEAL, 0.12))
    e += floor_persp(720, 960, color="#0A1016", line="#16202A", rows=8, cols=12, op=0.42)
    gx, gy, gw, gh = 560, 110, 800, 430
    inner = [rect(gx, gy, gw, gh, "#06111B")]
    inner += [f'<line x1="{gx}" y1="{gy + 330 + k * k * 4}" x2="{gx + gw}" y2="{gy + 330 + k * k * 4}" stroke="#123040" stroke-width="1.5"/>' for k in range(1, 7)]
    inner.append(glow_ellipse(960, 470, 340, 80, TEAL, 0.45))
    inner.append(spot_cone(960, gy, 90, 360, 470, "#BDF3EE", 0.12))
    for dx in (-40, 0, 40):
        inner.append(f'<path d="M{960 + dx * 3},{gy} C{960 + dx * 2},{gy + 120} {960 + dx},{gy + 160} {960 + dx * 0.3:.0f},{gy + 220}" stroke="#1C2C3A" stroke-width="5" fill="none"/>')
    inner.append(f'<path d="M920,340 L1000,340 L1012,450 L908,450 Z" fill="#0D1924"/>')
    inner.append(rim(920, 342, 908, 448, TEAL, 0.4))
    inner.append(rim(1000, 342, 1012, 448, TEAL, 0.4))
    inner.append(rect(896, 448, 128, 12, "#122130"))
    inner.append(f'<ellipse cx="960" cy="330" rx="30" ry="10" fill="none" stroke="{TEAL}" stroke-width="10" opacity="0.35" filter="url(#glowS)"/>')
    inner.append(f'<ellipse cx="960" cy="330" rx="30" ry="10" fill="none" stroke="{TEAL}" stroke-width="3" opacity="0.9"/>')
    e += window(gx, gy, gw, gh, inner, frame="#22303C", mullions=0)
    e.append(rect(gx, gy, gw, gh, "#9FC4E0", 'opacity="0.04"'))
    e += glass_streak(gx, gy, gw, gh, 0.06)
    for x in (620, 1200):
        e.append(rect(x, 420, 110, 70, TEAL, 'opacity="0.04"'))
    e.append(glow_ellipse(960, 640, 560, 90, TEAL, 0.12))
    # 콘솔
    ctop = [(120, 640), (1800, 640), (1900, 740), (20, 740)]
    e.append(f'<polygon points="{" ".join(f"{a},{b}" for a, b in ctop)}" fill="#1A2530"/>')
    e.append(grad_poly(ctop, TEAL, 0.10, 0.0))
    e.append(rim(120, 640, 1800, 640, "#9FD6E6", 0.35))
    e.append(rect(20, 740, 1880, 30, "#0F161D"))
    rnd = random.Random(63)
    for k in range(9):
        bx = 200 + k * 180
        e += status_leds(bx, 690, 6, seed=70 + k)
        for s in range(3):
            e.append(rect(bx + s * 22, 706, 10, 22, "#0B1118"))
            e.append(rect(bx + s * 22, 706 + rnd.randint(0, 16), 10, 5, GRAY, 'opacity="0.6"'))
    for i, x in enumerate((180, 420, 1360, 1600)):
        col = TEAL if i % 2 == 0 else "#6FA8FF"
        e.append(glow_ellipse(x + 100, 540, 200, 120, col, 0.10))
        e.append(rect(x, 470, 200, 140, "#0A1118"))
        e.append(rect(x + 10, 480, 180, 120, col, 'opacity="0.16"'))
        if i % 2 == 0:
            pts = " ".join(f"{x + 14 + j * 4},{540 + math.sin(j * 0.5 + i) * 18 * math.sin(j * 0.11):.1f}" for j in range(43))
            e.append(f'<polyline points="{pts}" fill="none" stroke="{col}" stroke-width="2" opacity="0.8"/>')
        else:
            for j in range(10):
                bh = 20 + (j * 37 + i * 11) % 70
                e.append(rect(x + 20 + j * 17, 590 - bh, 10, bh, col, 'opacity="0.5"'))
        e.append(rect(x + 90, 610, 20, 30, "#0F161D"))
        e.append(rim(x, 470, x + 200, 470, "#9FD6E6", 0.15))
    for i, x in enumerate((700, 735, 770, 1140, 1180)):
        e.append(rect(x, 590 + (i % 2) * 6, 24, 50 - (i % 2) * 6, "#3A4652"))
        e.append(rect(x, 600, 24, 10, "#6FA8FF", 'opacity="0.45"'))
        e.append(rim(x + 22, 594 + (i % 2) * 6, x + 22, 638, TEAL, 0.3, 1.5))
    e.append(f'<path d="M820,640 A34,34 0 0 1 888,640" stroke="#2A3540" stroke-width="6" fill="none"/>')
    e.append(rect(812, 626, 16, 20, "#2A3540"))
    e.append(rect(880, 626, 16, 20, "#2A3540"))
    e += haze(300, 300, "#4FB8B0", 0.04)
    e += dof([f'<path d="M1640,1080 L1680,860 Q1800,820 1980,860 L1980,1080 Z" fill="#04070A"/>'], 12)
    return e + vignette()


def quarters_bath():
    # 4·5장 거울: 타일 벽, 세면대, 거울 속 해원이 반 박자 늦다(잔상이 어긋나 있음)
    e = [rect(0, 0, W, H, "#1A2129")]
    rnd = random.Random(84)
    for y in range(0, 800, 80):
        for x in range(0, W, 80):
            e.append(rect(x + 2, y + 2, 76, 76, "#9FC4E0" if rnd.random() < 0.5 else "#000", f'opacity="{rnd.uniform(0.01, 0.04):.3f}"'))
    for y in range(0, 800, 80):
        e.append(f'<line x1="0" y1="{y}" x2="{W}" y2="{y}" stroke="#10161C" stroke-width="3"/>')
        e.append(f'<line x1="0" y1="{y + 2}" x2="{W}" y2="{y + 2}" stroke="#2E3944" stroke-width="1" opacity="0.6"/>')
    for x in range(0, W, 80):
        e.append(f'<line x1="{x}" y1="0" x2="{x}" y2="800" stroke="#10161C" stroke-width="3"/>')
    e.append(glow_ellipse(960, 60, 900, 520, "#CFE4F2", 0.10))
    e += floor_persp(800, 960, color="#10161C", line="#1E2832", rows=6, cols=14, op=0.6)
    mx, my, mw, mh = 620, 120, 680, 500
    # 거울 위 조명
    e.append(rect(mx + 40, my - 40, mw - 80, 14, "#2E3944"))
    e.append(rect(mx + 60, my - 30, mw - 120, 6, PAPER, 'opacity="0.85"'))
    e.append(glow_ellipse(960, my - 20, 420, 90, "#EAF4FA", 0.30))
    mirror = [rect(mx, my, mw, mh, "#1E2730")]
    for y in range(my, my + mh, 70):
        mirror.append(f'<line x1="{mx}" y1="{y}" x2="{mx + mw}" y2="{y}" stroke="#141B22" stroke-width="2"/>')
    mirror.append(rect(mx + 480, my + 80, 160, 420, "#151C24"))
    mirror.append(f'<rect x="{mx + 480}" y="{my + 80}" width="160" height="420" fill="none" stroke="#2A3540" stroke-width="6"/>')
    mirror.append(glow_ellipse(mx + mw / 2, my, 400, 200, "#CFE4F2", 0.14))
    mirror += [f'<g opacity="0.35" transform="translate(26,0)">'] + person(mx + mw / 2, my + mh + 140, 1.1, fill=TEAL) + ['</g>']
    mirror += person(mx + mw / 2, my + mh + 140, 1.1, fill="#0A1016")
    mirror.append(rim(mx + mw / 2 - 48 * 1.1, my + mh + 140 - 190 * 1.1, mx + mw / 2 - 40 * 1.1, my + mh + 140 - 60 * 1.1, "#CFE4F2", 0.3))
    mirror.append(grad_poly([(mx, my + mh - 120), (mx + mw, my + mh - 120), (mx + mw, my + mh), (mx, my + mh)], "#DDEFF7", 0.0, 0.12))
    for _ in range(18):
        x, y = mx + rnd.uniform(20, mw - 20), my + rnd.uniform(mh * 0.6, mh - 10)
        mirror.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{rnd.uniform(1.5, 4):.1f}" fill="#DDEFF7" opacity="{rnd.uniform(0.1, 0.3):.2f}"/>')
    e += window(mx, my, mw, mh, mirror, frame="#3A4652", mullions=0)
    e.append(rim(mx - 7, my - 7, mx + mw + 7, my - 7, "#EAF4FA", 0.35))
    e += glass_streak(mx, my, mw, mh, 0.06)
    # 세면대
    e.append(f'<path d="M640,690 L1280,690 L1300,740 L620,740 Z" fill="#C9CFD2" opacity="0.28"/>')
    e.append(rim(640, 690, 1280, 690, "#EAF4FA", 0.4))
    e.append(rect(620, 740, 680, 50, "#1A2129"))
    e.append(f'<ellipse cx="960" cy="712" rx="150" ry="16" fill="#0E1318"/>')
    e.append(f'<path d="M944,690 L944,654 Q944,642 960,642 L990,642 L990,652 L960,652 L956,690 Z" fill="#7A858F"/>')
    e.append(rim(946, 652, 946, 688, "#EAF4FA", 0.5, 1.5))
    e.append(f'<path d="M1120,690 L1124,650 L1160,650 L1164,690 Z" fill="#3A4652"/>')
    for k, c in enumerate((TEAL, "#E8C15A")):
        e.append(f'<line x1="{1132 + k * 14}" y1="652" x2="{1128 + k * 22}" y2="620" stroke="{c}" stroke-width="4" opacity="0.6"/>')
    e.append(f'<rect x="760" y="676" width="50" height="16" rx="6" fill="#B8C2C8" opacity="0.4"/>')
    # 수건
    e.append(f'<circle cx="1500" cy="300" r="34" fill="none" stroke="#7A858F" stroke-width="5"/>')
    e.append(f'<path d="M1466,330 L1534,330 L1546,560 L1454,560 Z" fill="#3D4A55"/>')
    e.append(f'<path d="M1470,340 L1530,340" stroke="#2A3540" stroke-width="3"/>')
    e.append(rim(1466, 332, 1454, 558, "#EAF4FA", 0.15))
    e += haze(400, 300, "#CFE4F2", 0.05)
    return e + vignette()


def chorus_memory():
    # 4장 깊은 접속: 수많은 빛(제각기 다른 색)이 소용돌이치며 가운데로 모여 하나의 큰 빛이 된다
    e = [rect(0, 0, W, H, "url(#deep)")]
    rnd = random.Random(81)
    colors = [TEAL, PAPER, "#6FA8FF", "#E8C15A", RED, "#9AA3AD"]
    cx, cy = 960, 430
    e.append(glow_ellipse(cx, cy, 900, 560, "#1F6F78", 0.30))
    far = []
    for _ in range(110):
        far.append(f'<circle cx="{rnd.uniform(0, W):.0f}" cy="{rnd.uniform(0, H):.0f}" r="{rnd.uniform(0.8, 2):.1f}" fill="{rnd.choice(colors)}" opacity="{rnd.uniform(0.1, 0.35):.2f}"/>')
    e += blurred(far, 1.6)
    # 소용돌이 흐름
    for k in range(14):
        a0 = k * math.tau / 14 + rnd.uniform(-0.2, 0.2)
        col = colors[k % len(colors)] if k % 3 else TEAL
        pts = []
        for j in range(60):
            t = j / 59
            d = 980 * (1 - t) ** 1.2 + 40
            a = a0 + t * 2.6
            pts.append(f"{cx + math.cos(a) * d:.0f},{cy + math.sin(a) * d * 0.6:.0f}")
        p = " ".join(pts)
        e.append(f'<polyline points="{p}" fill="none" stroke="{col}" stroke-width="10" opacity="0.07" filter="url(#glowS)"/>')
        e.append(f'<polyline points="{p}" fill="none" stroke="{col}" stroke-width="1.6" opacity="0.28"/>')
    for _ in range(120):
        a = rnd.uniform(0, math.tau)
        d = rnd.uniform(0, 1) ** 0.7 * 900
        x, y = cx + math.cos(a) * d, cy + math.sin(a) * d * 0.6
        near = max(0.0, 1 - d / 900)
        col = TEAL if rnd.random() < near * 0.9 else rnd.choice(colors)
        r = rnd.uniform(1.5, 5) * (0.6 + near)
        op = rnd.uniform(0.3, 0.95)
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.1f}" fill="{col}" opacity="{op:.2f}"/>')
    e.append(f'<circle cx="{cx}" cy="{cy}" r="140" fill="{TEAL}" opacity="0.35" filter="url(#glow)"/>')
    e.append(f'<circle cx="{cx}" cy="{cy}" r="70" fill="{TEAL}" opacity="0.6" filter="url(#glow)"/>')
    e.append(f'<circle cx="{cx}" cy="{cy}" r="32" fill="{PAPER}" opacity="0.92"/>')
    for r, op in ((120, 0.5), (170, 0.3), (230, 0.15), (300, 0.08)):
        e.append(f'<ellipse cx="{cx}" cy="{cy}" rx="{r}" ry="{r * 0.92:.0f}" fill="none" stroke="{TEAL}" stroke-opacity="{op}" stroke-width="2.5"/>')
    return e + vignette()


def memory_edge():
    # 기억의 가장자리: 빛이 드문 곳. 에코의 빛이 해원의 윤곽을 닮아 있다
    e = [rect(0, 0, W, H, "#03070D")]
    rnd = random.Random(91)
    e.append(glow_ellipse(960, 560, 1100, 420, "#0F3440", 0.35))
    far = [f'<circle cx="{rnd.uniform(0, W):.0f}" cy="{rnd.uniform(0, 760):.0f}" r="{rnd.uniform(0.8, 2.2):.1f}" fill="{TEAL}" opacity="{rnd.uniform(0.08, 0.35):.2f}"/>' for _ in range(120)]
    e += blurred(far, 1.4)
    # 지평선 멀리 희미한 빛 무리
    for _ in range(40):
        x = rnd.gauss(960, 500)
        e.append(f'<circle cx="{x:.0f}" cy="{760 + rnd.uniform(-6, 4):.0f}" r="{rnd.uniform(1, 2.5):.1f}" fill="{PAPER}" opacity="{rnd.uniform(0.15, 0.5):.2f}"/>')
    # 흩어지는 빛의 바닥
    for i in range(1, 9):
        t = (i / 9) ** 1.9
        yy = 770 + 310 * t
        e.append(f'<line x1="0" y1="{yy:.0f}" x2="{W}" y2="{yy:.0f}" stroke="{TEAL}" stroke-opacity="{0.03 + 0.06 * t:.2f}" stroke-width="1.2" stroke-dasharray="{4 + t * 30:.0f} {14 + t * 40:.0f}"/>')
    for j in range(-12, 13):
        e.append(f'<line x1="{960 + j * 40}" y1="770" x2="{960 + j * 260}" y2="1080" stroke="{TEAL}" stroke-opacity="0.04" stroke-width="1.2"/>')
    e += haze(680, 180, "#2E7F86", 0.06)
    e.append(glow_ellipse(960, 780, 420, 70, TEAL, 0.30))
    outline = [o for o in person(960, 780, 1.6, fill="none") if not o.startswith('<g') and not o.startswith('</g')]
    e.append('<g fill="none" stroke="#3FD1C4" stroke-width="10" opacity="0.18" filter="url(#glow)">' + "".join(outline) + '</g>')
    e.append('<g fill="none" stroke="#3FD1C4" stroke-width="4" opacity="0.5" filter="url(#glowS)">' + "".join(outline) + '</g>')
    e.append('<g fill="none" stroke="#3FD1C4" stroke-width="2" opacity="0.85">' + "".join(outline) + '</g>')
    # 바닥에 비친 윤곽 (흐릿하게)
    e.append('<g fill="none" stroke="#3FD1C4" stroke-width="3" opacity="0.12" filter="url(#glowS)" transform="translate(0,1560) scale(1,-1)">' + "".join(outline) + '</g>')
    for _ in range(60):
        x, y = 960 + rnd.gauss(0, 50), 780 - rnd.uniform(40, 400)
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{rnd.uniform(1.5, 3.5):.1f}" fill="{PAPER}" opacity="{rnd.uniform(0.2, 0.7):.2f}"/>')
    for _ in range(30):
        x, y = 960 + rnd.gauss(0, 140), 780 - rnd.uniform(0, 420)
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{rnd.uniform(1, 2.5):.1f}" fill="{TEAL}" opacity="{rnd.uniform(0.15, 0.5):.2f}"/>')
    return e + vignette()


def nursing_home():
    # 바닷가 요양원: 창가에 앉은 아버지(뒷모습), 옆의 빈 의자, 수평선의 등대(호박색)
    e = panel_wall(0, 0, W, 780, base="#211C17", seam="#14110D", hi="#2E2720", every=360, seed=101, lit=(960, AMBER, 0.05))
    e += floor_persp(780, 960, color="#15110D", line="#241D16", rows=8, cols=20, op=0.45)
    wx, wy, ww, wh = 300, 110, 1320, 560
    hy = wy + wh * 0.58
    lx = 1420
    inner = seascape(wx, wy, ww, wh, 0.58, "dusk", seed=101, sun=(lx, AMBER, 0.35))
    inner += structure(600, hy, 0.45, bright=0.6)
    inner.append(f'<path d="M{lx - 30},{hy + 2} L{lx + 60},{hy + 2} L{lx + 40},{hy - 14} L{lx - 10},{hy - 16} Z" fill="#07090B"/>')
    inner.append(f'<path d="M{lx - 8},{hy - 14} L{lx - 5},{hy - 74} L{lx + 5},{hy - 74} L{lx + 8},{hy - 14} Z" fill="#0A0D10"/>')
    inner.append(rect(lx - 9, hy - 82, 18, 10, "#0A0D10"))
    inner.append(grad_poly([(lx, hy - 78), (lx - 620, hy - 150), (lx - 620, hy - 10)], AMBER, 0.16, 0.0, x1=1, y1=0, x2=0, y2=0))
    inner.append(glow_ellipse(lx, hy - 78, 60, 60, AMBER, 0.6))
    inner.append(f'<circle cx="{lx}" cy="{hy - 78}" r="5" fill="#FFE2B0"/>')
    e += window(wx, wy, ww, wh, inner, frame="#3A332B", mullions=2)
    e += glass_streak(wx, wy, ww, wh, 0.05)
    e.append(rect(wx - 20, wy + wh, ww + 40, 18, "#2E2720"))
    e.append(rim(wx - 20, wy + wh, wx + ww + 20, wy + wh, AMBER, 0.25))
    # 커튼
    for cx0, cw in ((180, 150), (1590, 160)):
        e.append(rect(cx0, 70, cw, 720, "#3A2F26"))
        for k in range(6):
            e.append(rect(cx0 + 6 + k * cw / 6, 70, 4, 720, "#241C16", 'opacity="0.8"'))
        e.append(grad_poly([(cx0, 70), (cx0 + cw, 70), (cx0 + cw, 790), (cx0, 790)], AMBER, 0.0, 0.08))
    e.append(rect(150, 58, 1620, 12, "#1A1510"))
    # 창턱 화분
    e.append(f'<path d="M420,{wy + wh} L430,{wy + wh - 40} L480,{wy + wh - 40} L490,{wy + wh} Z" fill="#4A3A2C"/>')
    for a, l in ((-60, 60), (-90, 80), (-120, 64), (-75, 90), (-105, 70)):
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        e.append(f'<ellipse cx="{455 + ca * l * 0.5:.0f}" cy="{wy + wh - 40 + sa * l * 0.5:.0f}" rx="{l * 0.5:.0f}" ry="9" fill="#1E2A1E" transform="rotate({a} {455 + ca * l * 0.5:.0f} {wy + wh - 40 + sa * l * 0.5:.0f})"/>')
    # 창빛이 방바닥에
    e.append(grad_poly([(wx, 790), (wx + ww, 790), (wx + ww + 200, 1080), (wx - 200, 1080)], AMBER, 0.10, 0.0))
    e.append(glow_ellipse(960, 800, 640, 80, AMBER, 0.20))
    e += haze(360, 300, "#D2A27C", 0.05)
    # 아버지와 빈 의자, 그 사이 작은 탁자
    e += seated(820, 850, 1.2, fill="#0B0A09")
    e.append(rim(820 - 53, 850 - 168, 820 - 60, 850 - 50, AMBER, 0.35))
    e.append(rim(820 + 53, 850 - 168, 820 + 60, 850 - 50, AMBER, 0.35))
    e.append(f'<path d="M790,{850 - 205} A26,26 0 0 1 846,{850 - 205}" stroke="{AMBER}" stroke-opacity="0.35" stroke-width="2" fill="none"/>')
    e.append(f'<rect x="930" y="760" width="70" height="8" fill="#2A241E"/>')
    e.append(rect(962, 768, 6, 90, "#2A241E"))
    e.append(f'<path d="M948,760 L950,740 L972,740 L974,760 Z" fill="#5A4C3E"/>')
    e.append(rim(972, 742, 974, 758, AMBER, 0.5, 1.5))
    for k in range(3):
        e.append(f'<path d="M{956 + k * 6},734 q-6,-12 0,-24" stroke="{PAPER}" stroke-opacity="0.12" stroke-width="2" fill="none"/>')
    e.append(rect(1040, 810, 130, 14, "#2A241E"))
    e.append(rim(1040, 810, 1170, 810, AMBER, 0.35))
    for k in range(3):
        e.append(rect(1054 + k * 40, 712, 10, 98, "#2A241E"))
    e.append(rect(1048, 700, 120, 14, "#2A241E"))
    e.append(rim(1048, 700, 1168, 700, AMBER, 0.4))
    e.append(rect(1044, 824, 8, 34, "#2A241E"))
    e.append(rect(1158, 824, 8, 34, "#2A241E"))
    e += dof([f'<path d="M-40,1080 L-40,880 Q140,850 320,900 L340,1080 Z" fill="#070504"/>'], 12)
    return e + vignette()


def sea_dusk():
    # 18시의 바다: 수평선에 줄지은 함대, 빛이 약해진 구조물
    e = seascape(0, 0, W, H, 0.55, "dusk", seed=111, sun=(1180, TEAL, 0.22))
    e += structure(1180, 594, 1.4, bright=0.55)
    rnd = random.Random(112)
    low = []
    for _ in range(10):
        cx, cy = rnd.uniform(-100, W + 100), rnd.uniform(380, 560)
        rx = rnd.uniform(200, 520)
        low.append(f'<ellipse cx="{cx:.0f}" cy="{cy:.0f}" rx="{rx:.0f}" ry="{rx * 0.06:.0f}" fill="#0A1220" opacity="{rnd.uniform(0.4, 0.75):.2f}"/>')
    e += blurred(low, 10)
    e += haze(540, 100, "#C9A27E", 0.08)
    for i in range(11):
        x = 120 + i * 150 + rnd.uniform(-30, 30)
        if 980 < x < 1380:
            continue
        e += ship(x, 594, rnd.uniform(0.7, 1.1))
    # 하늘의 헬기 두 대
    for x, y in ((420, 220), (1560, 300)):
        e.append(f'<ellipse cx="{x}" cy="{y}" rx="22" ry="8" fill="#05080B"/>')
        e.append(f'<line x1="{x + 16}" y1="{y}" x2="{x + 48}" y2="{y - 4}" stroke="#05080B" stroke-width="3"/>')
        e.append(f'<line x1="{x - 30}" y1="{y - 12}" x2="{x + 30}" y2="{y - 12}" stroke="#05080B" stroke-width="2"/>')
        e.append(f'<circle cx="{x}" cy="{y + 8}" r="6" fill="{RED}" opacity="0.4" filter="url(#glowS)"/>')
        e.append(f'<circle cx="{x}" cy="{y + 8}" r="2" fill="{RED}"/>')
    e.append(rect(0, 0, W, H, "#2A0F14", 'opacity="0.10"'))
    return e + vignette()


def chorus_harmony():
    # 엔딩 E: 꺼져 가던 빛들이 각자 다른 색으로 켜진다. 가운데에 [어울림]의 두 테두리(닫힌 원과 열린 원)가 맞물린다
    e = [rect(0, 0, W, H, "url(#deep)")]
    rnd = random.Random(121)
    tones = [PAPER, "#9AA3AD", "#6FA8FF", "#E8C15A", RED, TEAL]
    cx, cy = 960, 420
    blue = "#6FA8FF"
    e.append(glow_ellipse(cx, cy, 1000, 600, "#2A4F7A", 0.30))
    far = [f'<circle cx="{rnd.uniform(0, W):.0f}" cy="{rnd.uniform(0, H):.0f}" r="{rnd.uniform(0.8, 2):.1f}" fill="{rnd.choice(tones)}" opacity="{rnd.uniform(0.1, 0.35):.2f}"/>' for _ in range(110)]
    e += blurred(far, 1.6)
    # 빛의 띠: 각 색이 가운데를 감싸며 흐른다
    for k, col in enumerate(tones * 2):
        a0 = k * math.tau / 12
        pts = []
        for j in range(80):
            t = j / 79
            a = a0 + t * math.pi * 1.2
            d = 300 + 460 * t + 40 * math.sin(t * 9 + k)
            pts.append(f"{cx + math.cos(a) * d:.0f},{cy + math.sin(a) * d * 0.62:.0f}")
        p = " ".join(pts)
        e.append(f'<polyline points="{p}" fill="none" stroke="{col}" stroke-width="14" opacity="0.06" filter="url(#glowS)"/>')
        e.append(f'<polyline points="{p}" fill="none" stroke="{col}" stroke-width="1.8" opacity="0.32"/>')
    for i in range(130):
        a = rnd.uniform(0, math.tau)
        d = 260 + rnd.uniform(0, 1) ** 0.8 * 760
        x, y = cx + math.cos(a) * d, cy + math.sin(a) * d * 0.62
        col = tones[i % len(tones)]
        r = rnd.uniform(1.8, 5)
        op = rnd.uniform(0.45, 1.0)
        e.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.1f}" fill="{col}" opacity="{op:.2f}"/>')
    e.append(glow_ellipse(cx, cy, 420, 320, blue, 0.22))
    rings = (f'<circle cx="{cx - 70}" cy="{cy}" r="150" fill="none" stroke="{blue}" stroke-width="7"/>'
             f'<path d="M{cx + 70 + 150 * math.cos(math.radians(-60)):.1f},{cy + 150 * math.sin(math.radians(-60)):.1f} '
             f'A150,150 0 1 1 {cx + 70 + 150 * math.cos(math.radians(240)):.1f},{cy + 150 * math.sin(math.radians(240)):.1f}" '
             f'fill="none" stroke="{blue}" stroke-width="7" stroke-linecap="round"/>')
    e.append(f'<g filter="url(#glow)" opacity="0.9">{rings}</g>')
    e.append(rings)
    e.append(rings.replace('stroke-width="7"', 'stroke-width="2"').replace(blue, "#DCEBFF"))
    e.append(f'<circle cx="{cx}" cy="{cy}" r="30" fill="{PAPER}" opacity="0.5" filter="url(#glow)"/>')
    e.append(f'<circle cx="{cx}" cy="{cy}" r="10" fill="{PAPER}"/>')
    return e + vignette()


def title_screen():
    # 시작 화면: 깊은 남색 위로 동심원 파동(수심 기록), 가운데에 문양. 왼쪽 절반은 글과 메뉴 자리라 비워 둔다
    cx, cy = 1320, 560
    gid = _uid("t")
    e = [f'<linearGradient id="{gid}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#0B1A2B"/><stop offset="1" stop-color="#040A11"/></linearGradient>',
         f'<rect x="0" y="0" width="{W}" height="{H}" fill="url(#{gid})"/>']
    e.append(glow_ellipse(cx, cy, 760, 620, "#12484F", 0.35))
    e.append(glow_ellipse(cx, cy, 260, 260, TEAL, 0.10))
    for r, op in ((120, 0.6), (200, 0.5), (300, 0.42), (440, 0.34), (560, 0.28), (720, 0.22), (900, 0.14)):
        e.append(f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{TEAL}" stroke-opacity="{op * 0.5:.2f}" stroke-width="6" filter="url(#glowS)"/>')
        e.append(f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{TEAL}" stroke-opacity="{op}" stroke-width="1.6"/>')
    # 문양: 끊긴 고리 + 호박색 갈고리
    gold = "#E8C15A"
    e.append(f'<circle cx="{cx}" cy="{cy}" r="64" fill="none" stroke="{gold}" stroke-opacity="0.18" stroke-width="2"/>')
    arcs = []
    for a0, a1 in ((-160, -70), (-50, 20), (40, 130), (150, 190)):
        p0 = (cx + 88 * math.cos(math.radians(a0)), cy + 88 * math.sin(math.radians(a0)))
        p1 = (cx + 88 * math.cos(math.radians(a1)), cy + 88 * math.sin(math.radians(a1)))
        arcs.append(f'<path d="M{p0[0]:.1f},{p0[1]:.1f} A88,88 0 0 1 {p1[0]:.1f},{p1[1]:.1f}" fill="none" stroke="{TEAL}" stroke-width="8" stroke-linecap="round"/>')
    e.append(f'<g filter="url(#glow)" opacity="0.8">' + "".join(arcs) + '</g>')
    e += arcs
    hook = (f'<path d="M{cx},{cy - 70} L{cx},{cy + 2}" stroke="{gold}" stroke-width="11" stroke-linecap="round" fill="none"/>'
            f'<path d="M{cx - 30},{cy - 4} Q{cx - 30},{cy + 26} {cx},{cy + 26} Q{cx + 30},{cy + 26} {cx + 30},{cy - 4}" stroke="{gold}" stroke-width="11" stroke-linecap="round" fill="none"/>'
            f'<circle cx="{cx}" cy="{cy + 2}" r="9" fill="{gold}"/>')
    e.append(f'<g filter="url(#glow)" opacity="0.7">{hook}</g>')
    e.append(hook)
    rnd = random.Random(7)
    for _ in range(70):
        a, d = rnd.uniform(0, math.tau), rnd.uniform(140, 900)
        e.append(f'<circle cx="{cx + math.cos(a) * d:.0f}" cy="{cy + math.sin(a) * d:.0f}" r="{rnd.uniform(0.8, 2):.1f}" fill="{TEAL}" opacity="{rnd.uniform(0.1, 0.4):.2f}"/>')
    return e + vignette()


SCENES = {
    "title": title_screen,
    "lab": lab,
    "helicopter": helicopter,
    "helipad": helipad,
    "corridor": corridor,
    "briefing_room": briefing_room,
    "briefing_room_3": lambda: briefing_room("BABEL · CONFIDENCE 41.7%"),
    "briefing_room_4": lambda: briefing_room("BABEL · STANDBY · 52.6%"),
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
    "title": dict(rays=(1320, 560), rays_strength=0.12, bloom_strength=0.8),
    "resonance_room": dict(floor=700, rays=(960, 545), motes_region=(480, 80, 1440, 820), reflect_strength=0.16),
    "resonance_room_live": dict(floor=700, rays=(960, 545), motes_region=(480, 80, 1440, 820), reflect_strength=0.16),
    "ward_7": dict(floor=760, rays=(1150, 300), motes_region=(560, 100, 1460, 760), rays_strength=0.28),
    "quarters": dict(floor=780, rays=(1500, 290), motes_region=(1100, 140, 1760, 760), rays_strength=0.22),
    "quarters_night": dict(floor=780, rays=(1500, 290), motes_region=(900, 140, 1760, 900), rays_strength=0.3),
    "corridor": dict(rays=(1180, 470), rays_strength=0.25, motes_region=(200, 100, 1500, 800)),
    "briefing_room": dict(floor=720, rays=(960, 340), rays_strength=0.22, motes_region=(400, 80, 1520, 720)),
    "briefing_room_3": dict(floor=720, rays=(960, 340), rays_strength=0.22, motes_region=(400, 80, 1520, 720)),
    "briefing_room_4": dict(floor=720, rays=(960, 340), rays_strength=0.22, motes_region=(400, 80, 1520, 720)),
    "deck": dict(floor=760, rays=(560, 430), rays_strength=0.4, motes_region=(200, 150, 1000, 700), reflect_strength=0.12),
    "helipad": dict(floor=702, rays=(1240, 450), rays_strength=0.35, reflect_strength=0.14),
    "sea_hanla": dict(rays=(1080, 300), rays_strength=0.35),
    "sea_dusk": dict(rays=(1180, 480), rays_strength=0.25),
    "control_room": dict(floor=720, reflect_strength=0.14, rays=(960, 330), rays_strength=0.2),
    "lab": dict(floor=760, reflect_strength=0.14),
    "cafeteria": dict(floor=740, reflect_strength=0.12, motes_region=(80, 120, 1140, 740)),
    "dohyun_office": dict(floor=760, reflect_strength=0.12, rays=(1500, 340), rays_strength=0.18, motes_region=(1000, 150, 1760, 760)),
    "helicopter": dict(rays=(620, 370), rays_strength=0.2),
    "nursing_home": dict(floor=790, rays=(1420, 380), rays_strength=0.3, motes_region=(300, 110, 1620, 780), reflect_strength=0.12),
    "quarters_bath": dict(floor=800, rays=(960, 100), rays_strength=0.15, reflect_strength=0.12),
    "dream": dict(rays=(960, 0), rays_strength=0.3, motes_region=(0, 0, 1920, 900)),
    "chorus_memory": dict(rays=(960, 430), rays_strength=0.35),
    "chorus_harmony": dict(rays=(960, 420), rays_strength=0.3),
    "memory_edge": dict(floor=780, rays=(960, 600), rays_strength=0.2, reflect_strength=0.10),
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
