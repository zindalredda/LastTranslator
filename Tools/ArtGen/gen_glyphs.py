"""
공명어 문양 스프라이트 생성기.
설정 바이블 「공명어 문양 디자인 가이드」의 원형 격자를 그대로 따른다.

  - 모든 층(핵, 자리, 흐름, 세기 고리)을 같은 크기 캔버스(±7단위)에 그려서,
    Unity에서 같은 크기 Image로 겹치기만 하면 위치가 맞는다.
  - 획은 흰색. 색(결)은 Unity에서 Image.color로 입힌다.
  - 빛 번짐 대신 획 가장자리를 붓처럼 조금 거칠게 구워 넣는다 (매끈한 네온은 생성 그림처럼 보여서).

실행: python Tools/ArtGen/gen_glyphs.py  →  Assets/_Project/Art/Glyphs/...
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from render import svg_to_png  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Glyphs")

U = 36            # 1단위 = 36px (바이블 기준 12px의 3배로 크게 그려 축소해 씀)
HALF = 7          # 캔버스 반폭 7단위
SIZE = U * HALF * 2  # 504px

# 굵기 (바이블: 핵 2.5px, 자리 1.5px, 흐름 1.25px, 세기 1px @12px/단위). 화면에서 작게 쓰므로 조금 굵게
W_CORE = 0.26
W_RIM = 0.16
W_FLOW = 0.13
W_RING = 0.09
DOT_R = 0.3       # 점 지름 0.6단위


def P(x, y):
    """수학 좌표(단위, 위가 +) → SVG 픽셀."""
    return (SIZE / 2 + x * U, SIZE / 2 - y * U)


def fmt(x, y):
    px, py = P(x, y)
    return f"{px:.2f},{py:.2f}"


def polar(r, deg, cx=0.0, cy=0.0):
    a = math.radians(deg)
    return (cx + r * math.cos(a), cy + r * math.sin(a))


# ── 획 요소 ─────────────────────────────

def dot(x, y, r=DOT_R):
    px, py = P(x, y)
    return f'<circle cx="{px:.2f}" cy="{py:.2f}" r="{r * U:.2f}" fill="#fff" stroke="none"/>'


def circle(r, cx=0.0, cy=0.0, dash=None):
    px, py = P(cx, cy)
    d = f' stroke-dasharray="{dash}"' if dash else ""
    return f'<circle cx="{px:.2f}" cy="{py:.2f}" r="{r * U:.2f}" fill="none"{d}/>'


def line(x1, y1, x2, y2, cap=None):
    c = f' stroke-linecap="{cap}"' if cap else ""
    return f'<path d="M{fmt(x1, y1)} L{fmt(x2, y2)}"{c}/>'


def arc(cx, cy, r, a0, a1, extra=""):
    """a0 → a1 (도, 반시계 = 수학 방향)."""
    x0, y0 = polar(r, a0, cx, cy)
    x1, y1 = polar(r, a1, cx, cy)
    span = (a1 - a0) % 360
    large = 1 if span > 180 else 0
    # SVG는 y가 아래라 수학의 반시계 = SVG sweep 0
    return f'<path d="M{fmt(x0, y0)} A{r * U:.2f},{r * U:.2f} 0 {large} 0 {fmt(x1, y1)}"{extra}/>'


def path(d_units, extra=""):
    """간단한 경로: [('M',x,y),('Q',cx,cy,x,y),('L',x,y),('C',...),('Z',)]"""
    parts = []
    for cmd in d_units:
        op, nums = cmd[0], cmd[1:]
        pts = [fmt(nums[i], nums[i + 1]) for i in range(0, len(nums), 2)]
        parts.append(op + " ".join(pts))
    return f'<path d="{" ".join(parts)}"{extra}/>'


def bowl(cx=0.0, cy=-0.3, r=1.5, rot=0.0):
    """감각 계열의 그릇: 위가 열린 깊은 반원 (반지름 1.5, 중심 아래 0.3)."""
    return arc(cx, cy, r, 180 + rot, 360 + rot)


def small_bowl(cx, cy, r):
    return arc(cx, cy, r, 180, 360)


# ── 24개 핵 (CoreGlyph enum 순서) ─────────────────────────────

def g_exist():
    return [dot(0, 0), circle(1.2)]


def g_end():
    # 아래쪽이 끊긴 원 + 아래로 내려앉은 점 (빠져나감)
    return [arc(0, 0, 1.2, -60, 240), dot(0, -2.0)]


def g_arise():
    return [dot(0, -2.0), line(0, -1.55, 0, 1.0), small_bowl(0, 1.55, 0.6)]


def g_scatter():
    out = []
    for a in (90, 210, 330):
        x, y = polar(2.3, a)
        tx, ty = polar(1.0, a)
        hx, hy = polar(1.85, a)
        out += [dot(x, y), line(tx, ty, hx, hy)]
    return out


def g_gather():
    out = [dot(0, 0)]
    for a in (90, 210, 330):
        x, y = polar(2.4, a)
        tx, ty = polar(0.65, a)
        hx, hy = polar(1.95, a)
        out += [dot(x, y), line(hx, hy, tx, ty)]
    return out


def g_light():
    out = [bowl()]
    for a in (60, 90, 120):
        x0, y0 = polar(0.7, a, 0, 0.1)
        x1, y1 = polar(2.2, a, 0, 0.1)
        out.append(line(x0, y0, x1, y1))
    return out


def g_sound():
    return [bowl(), arc(0, -0.2, 1.6, 55, 125), arc(0, -0.2, 2.4, 60, 120)]


def g_echo():
    # 근원 [울림]: 동심원 3개 = 격자 그 자체
    return [circle(1), circle(2), circle(3)]


def g_silence():
    return [bowl()]


def g_touch():
    return [bowl(), line(0, 2.6, 0, -0.75), dot(0, -1.3)]


def g_water():
    return [bowl(), path([("M", -1.05, -0.95), ("C", -0.55, -0.45, -0.25, -1.45, 0.0, -0.95),
                          ("C", 0.25, -0.45, 0.55, -1.45, 1.05, -0.95)])]


def g_motion():
    return [line(-2.0, -2.0, 1.2, 1.2), dot(1.75, 1.75)]


def g_fill():
    # 45° 기울어진 그릇 + 안의 점
    return [bowl(-0.2, -0.2, 1.5, 45), dot(0.35, 0.35)]


def g_guard():
    return [arc(-0.9, -0.9, 1.5, -20, 110), arc(-0.9, -0.9, 2.4, -15, 105)]


def g_break():
    return [line(-2.1, -2.1, -0.45, -0.45), line(0.45, 0.45, 2.1, 2.1),
            line(-1.05, 1.05, 1.05, -1.05, cap="square")]


def g_tremble():
    # 바깥으로 휜 호 2개 ( )
    return [arc(1.4, 0, 2.5, 145, 215), arc(-1.4, 0, 2.5, -35, 35)]


def g_warmth():
    # 아래로 얕게 휜 호 2겹 (감싸 안음)
    return [arc(0, 3.0, 3.6, 235, 305), arc(0, 4.1, 3.6, 238, 302)]


def g_cold():
    return [arc(0, -3.2, 3.8, 62, 118), line(-1.8, -0.9, 1.8, -0.9)]


def g_fear():
    # 안으로 휜 호 2개 )(
    return [arc(-3.6, 0, 2.8, -38, 38), arc(3.6, 0, 2.8, 142, 218)]


def g_know():
    return [path([("M", -2.1, 0), ("Q", 0, 1.7, 2.1, 0), ("Q", 0, -1.7, -2.1, 0), ("Z",)])]


def g_same():
    return [circle(0.9, -1.15, 0), circle(0.9, 1.15, 0)]


def g_different():
    # 원 하나 + 기울어진 삼각형: 어떤 대칭도 없음
    cx, cy, s, rot = 1.0, -0.75, 1.05, 17
    tri = [polar(s, 90 + rot + k * 120, cx, cy) for k in range(3)]
    return [circle(0.85, -1.05, 0.6),
            path([("M",) + tri[0], ("L",) + tri[1], ("L",) + tri[2], ("Z",)])]


def g_give():
    return [circle(0.45, -1.7, -0.9), circle(0.45, 1.7, -0.9),
            path([("M", -1.55, -0.48), ("Q", 0, 2.6, 1.55, -0.48)])]


def g_seek():
    return [circle(0.7, -1.6, 0.5), small_bowl(1.6, 0.75, 0.8),
            path([("M", -0.9, 0.35), ("Q", 0.0, -1.0, 0.8, 0.45)], ' stroke-dasharray="0.1 15"')]


CORES = [
    ("Exist", g_exist), ("End", g_end), ("Arise", g_arise), ("Scatter", g_scatter), ("Gather", g_gather),
    ("Light", g_light), ("Sound", g_sound), ("Echo", g_echo), ("Silence", g_silence), ("Touch", g_touch),
    ("Water", g_water), ("Motion", g_motion), ("Fill", g_fill), ("Guard", g_guard), ("Break", g_break),
    ("Tremble", g_tremble), ("Warmth", g_warmth), ("Cold", g_cold), ("Fear", g_fear), ("Know", g_know),
    ("Same", g_same), ("Different", g_different), ("Give", g_give), ("Seek", g_seek),
]


# ── 자리, 흐름, 세기 ─────────────────────────────

def rim_here():
    return [circle(4)]


def rim_near():
    # 위쪽 60°가 열린 원
    return [arc(0, 0, 4, 120, 420)]


def rim_there():
    return [circle(4, dash=f"{0.55 * U:.1f} {0.45 * U:.1f}")]


def arrowhead(x, y, deg, size=0.45):
    """(x, y)에서 deg 방향을 가리키는 열린 화살촉."""
    l = polar(size, deg + 150, x, y)
    r = polar(size, deg - 150, x, y)
    return path([("M",) + l, ("L", x, y), ("L",) + r])


def flow_approach():
    # 바깥에서 안으로 휘어 듦
    p0, c, p1 = polar(6.4, 28), polar(5.9, 62), polar(4.7, 78)
    return [path([("M",) + p0, ("Q",) + c + p1]), arrowhead(*p1, 78 + 180 + 25)]


def flow_stay():
    # 테두리를 따라 도는 270° 호
    end = polar(5, 45 + 270)
    return [arc(0, 0, 5, 45, 45 + 270), arrowhead(*end, 45 + 270 + 90)]


def flow_spread():
    # 안에서 밖으로 휘어 나감
    p0, c, p1 = polar(4.7, 28), polar(5.4, 62), polar(6.5, 80)
    return [path([("M",) + p0, ("Q",) + c + p1]), arrowhead(*p1, 80 - 10)]


def flow_return():
    # 호를 따라 가다가 끝이 안으로 말림
    a = arc(0, 0, 5, 10, 95)
    end = polar(5, 95)
    curl_c = polar(4.95, 125)
    curl_end = polar(4.1, 112)
    return [a, path([("M",) + end, ("Q",) + curl_c + curl_end]), arrowhead(*curl_end, -30)]


def ring(k):
    # 테두리 바로 바깥, 0.4단위 간격
    return [circle(4 + 0.4 * k)]


# ── 출력 ─────────────────────────────

def svg(elements, width):
    body = "\n".join(elements)
    blur = 0.22 * U
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="{SIZE}" height="{SIZE}" viewBox="0 0 {SIZE} {SIZE}">
<defs><filter id="glow" x="-20%" y="-20%" width="140%" height="140%">
  <!-- 번지는 빛 대신 붓으로 그은 획: 가장자리가 조금 울퉁불퉁하고 번짐은 아주 좁다 -->
  <feTurbulence type="fractalNoise" baseFrequency="{0.9 / U:.4f}" numOctaves="2" seed="7" result="n"/>
  <feDisplacementMap in="SourceGraphic" in2="n" scale="{blur * 0.5:.1f}" xChannelSelector="R" yChannelSelector="G" result="d"/>
  <feGaussianBlur in="d" stdDeviation="{blur * 0.12:.1f}"/>
</filter></defs>
<g filter="url(#glow)" fill="none" stroke="#fff" stroke-width="{width * U:.2f}" stroke-linecap="round" stroke-linejoin="round">
{body}
</g></svg>'''


def main():
    jobs = []
    for i, (name, fn) in enumerate(CORES):
        jobs.append((os.path.join(OUT, "Cores", f"core_{i:02d}_{name}.png"), fn(), W_CORE))
    for name, fn in (("Here", rim_here), ("Near", rim_near), ("There", rim_there)):
        jobs.append((os.path.join(OUT, "Layers", f"rim_{name}.png"), fn(), W_RIM))
    for name, fn in (("Approach", flow_approach), ("Stay", flow_stay), ("Spread", flow_spread), ("Return", flow_return)):
        jobs.append((os.path.join(OUT, "Layers", f"flow_{name}.png"), fn(), W_FLOW))
    for k in range(1, 5):
        jobs.append((os.path.join(OUT, "Layers", f"ring_{k}.png"), ring(k), W_RING))

    for out, elements, width in jobs:
        svg_to_png(svg(elements, width), out, SIZE, SIZE)
        print("  " + os.path.relpath(out, ROOT))
    print(f"문양 {len(jobs)}개 완료")


if __name__ == "__main__":
    main()
