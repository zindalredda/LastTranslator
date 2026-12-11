"""자아 위험 화면 연출용 가장자리 오버레이 (그래픽 초안 4번).

만드는 것 (Assets/_Project/Art/Fx/):
  ego_edge_glow.png   가장자리로 갈수록 짙어지는 부드러운 빛. 가운데는 완전히 투명.
  ego_edge_marks.png  가장자리에 번진 문양 조각(점, 끊긴 획, 작은 그릇, 고리 조각).
                      모서리일수록 촘촘하고, 안쪽으로 올수록 옅고 작다.

둘 다 흰색으로 굽고 Unity에서 공명 청록으로 물들인다(EgoBandPresenter).
같은 seed면 같은 그림이 나온다.

    python Tools/ArtGen/gen_ego_fx.py
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(__file__))
from render import svg_to_png  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Fx")
W, H = 1920, 1080
SEED = 213  # 녹음기 카운터


def glow_svg():
    # 타원형 방사 그라데이션: 가운데 투명 → 가장자리 흰색. 모서리를 더 짙게 하려고 네 모서리에 원을 덧댄다.
    corners = "\n".join(
        f'<circle cx="{x}" cy="{y}" r="520" fill="url(#c)"/>' for x, y in ((0, 0), (W, 0), (0, H), (W, H))
    )
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">
<defs>
  <radialGradient id="e" cx="50%" cy="50%" r="72%">
    <stop offset="0.52" stop-color="#fff" stop-opacity="0"/>
    <stop offset="0.78" stop-color="#fff" stop-opacity="0.22"/>
    <stop offset="1" stop-color="#fff" stop-opacity="0.7"/>
  </radialGradient>
  <radialGradient id="c">
    <stop offset="0" stop-color="#fff" stop-opacity="0.35"/>
    <stop offset="1" stop-color="#fff" stop-opacity="0"/>
  </radialGradient>
</defs>
<rect width="{W}" height="{H}" fill="url(#e)"/>
{corners}
</svg>'''


def edge_weight(x, y):
    """가장자리 근접도 0..1 (가장자리 1, 안쪽 200px 너머 0). 모서리는 두 축이 겹쳐 더 크다."""
    dx = min(x, W - x)
    dy = min(y, H - y)
    ex = max(0.0, 1 - dx / 260)
    ey = max(0.0, 1 - dy / 220)
    return min(1.0, ex + ey * 0.9 + ex * ey)


def fragment(rng, x, y, s):
    """문양에서 떨어져 나온 획 하나. s = 크기 배율."""
    kind = rng.choice(["dot", "dot", "dash", "arc", "bowl", "ring", "trail"])
    rot = rng.uniform(0, 360)
    sw = 3.2 * s + 1
    if kind == "dot":
        return f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{4.5 * s + 1.5:.1f}" fill="#fff"/>'
    if kind == "dash":
        L = rng.uniform(14, 34) * s
        a = math.radians(rot)
        return (f'<path d="M{x:.1f},{y:.1f} l{L * math.cos(a):.1f},{L * math.sin(a):.1f}" '
                f'stroke-width="{sw:.1f}" stroke-dasharray="{L * 0.45:.1f} {L * 0.2:.1f}"/>')
    if kind == "arc":
        r = rng.uniform(12, 26) * s
        span = rng.uniform(60, 160)
        a0, a1 = math.radians(rot), math.radians(rot + span)
        x0, y0 = x + r * math.cos(a0), y + r * math.sin(a0)
        x1, y1 = x + r * math.cos(a1), y + r * math.sin(a1)
        return f'<path d="M{x0:.1f},{y0:.1f} A{r:.1f},{r:.1f} 0 0 1 {x1:.1f},{y1:.1f}" stroke-width="{sw:.1f}"/>'
    if kind == "bowl":
        r = rng.uniform(10, 20) * s
        return (f'<g transform="rotate({rot - 90:.0f} {x:.1f} {y:.1f})">'
                f'<path d="M{x - r:.1f},{y:.1f} A{r:.1f},{r:.1f} 0 0 0 {x + r:.1f},{y:.1f}" stroke-width="{sw:.1f}"/>'
                f'<circle cx="{x:.1f}" cy="{y - r * 0.2:.1f}" r="{2.8 * s + 1:.1f}" fill="#fff" stroke="none"/></g>')
    if kind == "ring":
        r = rng.uniform(14, 30) * s
        return (f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r:.1f}" stroke-width="{sw * 0.6:.1f}" '
                f'stroke-dasharray="{r * 0.9:.1f} {r * 0.5:.1f}" transform="rotate({rot:.0f} {x:.1f} {y:.1f})"/>')
    # trail: 점 셋이 한쪽으로 흐른다 (손가락 끝 공명 자국)
    a = math.radians(rot)
    out = []
    for k in range(3):
        d = k * 13 * s
        out.append(f'<circle cx="{x + d * math.cos(a):.1f}" cy="{y + d * math.sin(a):.1f}" '
                   f'r="{(3.6 - k) * s + 1:.1f}" fill="#fff" stroke="none"/>')
    return "".join(out)


def marks_svg():
    rng = random.Random(SEED)
    frags = []
    tries = 0
    while len(frags) < 170 and tries < 20000:
        tries += 1
        x, y = rng.uniform(0, W), rng.uniform(0, H)
        if y > H - 340:  # 아래 300px는 대사 창 — 글 사이에 조각이 끼어 보이지 않게 비운다
            continue
        w = edge_weight(x, y)
        if rng.random() > w ** 1.6:
            continue
        s = 0.55 + 0.9 * w * rng.uniform(0.6, 1.0)
        op = 0.25 + 0.75 * w
        frags.append(f'<g opacity="{op:.2f}">{fragment(rng, x, y, s)}</g>')
    body = "\n".join(frags)
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">
<defs><filter id="glow" x="-10%" y="-10%" width="120%" height="120%">
  <feTurbulence type="fractalNoise" baseFrequency="0.07" numOctaves="2" seed="9" result="n"/>
  <feDisplacementMap in="SourceGraphic" in2="n" scale="7" xChannelSelector="R" yChannelSelector="G" result="d"/>
  <feGaussianBlur in="d" stdDeviation="0.8"/>
</filter></defs>
<g filter="url(#glow)" fill="none" stroke="#fff" stroke-linecap="round">
{body}
</g></svg>'''


def main():
    for name, svg in (("ego_edge_glow", glow_svg()), ("ego_edge_marks", marks_svg())):
        out = os.path.join(OUT, name + ".png")
        svg_to_png(svg, out, W, H)
        print("  " + os.path.relpath(out, ROOT))
    print("가장자리 오버레이 2개 완료")


if __name__ == "__main__":
    main()
