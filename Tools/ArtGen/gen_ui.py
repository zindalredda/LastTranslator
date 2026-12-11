"""
UI 판 모양 (9-slice 스프라이트). 리소 인쇄 기록지 컨셉: 자로 그은 사각형이 아니라 손으로 자른 종이처럼
네 변이 조금씩 울퉁불퉁하고 모서리가 고르지 않다. 색은 Unity에서 Image.color로 입힌다 (흰색 모양만).

  ui_panel_rough.png  96×96, 가장자리 24px는 늘어나지 않는다 (spriteBorder 24)

실행: python Tools/ArtGen/gen_ui.py
"""
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "UI")
S, SS = 96, 4  # 크기, 계단 없애기 배율


def wobble(rnd, n, amp):
    """부드럽게 흔들리는 값 n개 (-amp~amp)."""
    ks = [rnd.uniform(0, math.tau) for _ in range(3)]
    fs = [rnd.uniform(1.0, 2.2), rnd.uniform(2.5, 4.5), rnd.uniform(6, 9)]
    ws = [0.55, 0.3, 0.15]
    return [amp * sum(w * math.sin(f * math.tau * i / n + k) for w, f, k in zip(ws, fs, ks)) for i in range(n)]


def panel(seed=4):
    rnd = random.Random(seed)
    big = S * SS
    inset, amp = 5 * SS, 1.6 * SS
    n = 40
    pts = []
    sides = [((inset, inset), (big - inset, inset)), ((big - inset, inset), (big - inset, big - inset)),
             ((big - inset, big - inset), (inset, big - inset)), ((inset, big - inset), (inset, inset))]
    for (x0, y0), (x1, y1) in sides:
        wv = wobble(rnd, n, amp)
        nx, ny = (y1 - y0), -(x1 - x0)
        ln = math.hypot(nx, ny)
        nx, ny = nx / ln, ny / ln
        for i in range(n):
            t = i / n
            pts.append((x0 + (x1 - x0) * t + nx * wv[i], y0 + (y1 - y0) * t + ny * wv[i]))
    img = Image.new("L", (big, big), 0)
    ImageDraw.Draw(img).polygon(pts, fill=255)
    img = img.resize((S, S), Image.LANCZOS).filter(ImageFilter.GaussianBlur(0.3))
    rgba = Image.new("RGBA", (S, S), (255, 255, 255, 0))
    rgba.putalpha(img)
    return rgba


def main():
    os.makedirs(OUT, exist_ok=True)
    out = os.path.join(OUT, "ui_panel_rough.png")
    panel().save(out)
    print("  " + os.path.relpath(out, ROOT))


if __name__ == "__main__":
    main()
