"""
리소그래프(공판 인쇄) 마무리. 매끈한 디지털 그라데이션을 몇 가지 잉크의 망점 인쇄처럼 바꾼다.

  바탕 잉크 5단 (먹 남색 → 종이색) 위에 별색 잉크 세 가지(공명 청록, 등대 호박, 경고 빨강)를 얹는다.
  - 단과 단 사이는 45° 망점으로 이어진다 (부드러운 그라데이션 대신 점)
  - 별색은 판이 조금 어긋나 찍힌 것처럼 몇 픽셀 밀려 있다
  - 마지막에 종이 결

numpy와 Pillow만 쓴다.
"""
import numpy as np
from PIL import Image, ImageFilter

def _hex(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255.0

BASE = [_hex(c) for c in ("#081019", "#122233", "#203A50", "#4F6E7E", "#D9D2BF")]
WARM = [_hex(c) for c in ("#120D0A", "#2A1F17", "#4A3626", "#8C6B48", "#E3D3B0")]  # 나무·전등 밑 (따뜻한 방)
TEAL = _hex("#33C9B8")
AMBER = _hex("#F2B33D")
RED = _hex("#E0564B")


def _luma(a):
    return a[..., 0] * 0.2126 + a[..., 1] * 0.7152 + a[..., 2] * 0.0722


def _screen(h, w, cell, angle, shift=(0, 0)):
    """망점 문턱값 (0~1). cell 픽셀 간격, angle 도."""
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    xs, ys = xs + shift[0], ys + shift[1]
    t = np.radians(angle)
    u = (xs * np.cos(t) + ys * np.sin(t)) * (2 * np.pi / cell)
    v = (-xs * np.sin(t) + ys * np.cos(t)) * (2 * np.pi / cell)
    return (np.cos(u) + np.cos(v)) * 0.25 + 0.5


def _shift(arr, dx, dy):
    return np.roll(np.roll(arr, dy, axis=0), dx, axis=1)


def riso(a, cell=5.0, misreg=(3, 2)):
    h, w = a.shape[:2]
    l = _luma(a)
    lo, hi = np.percentile(l, 1.5), np.percentile(l, 99.7)
    ln = np.clip((l - lo) / max(1e-3, hi - lo), 0, 1) ** 0.85
    # 바탕: 단 사이를 망점으로
    n = len(BASE)
    pos = ln * (n - 1)
    idx = np.floor(pos).astype(np.int32)
    frac = pos - idx
    scr = _screen(h, w, cell, 45)
    idx = np.clip(idx + (frac > scr), 0, n - 1)
    out = np.stack(BASE)[idx]
    # 붉은 기가 도는 곳(나무, 전등 밑)은 갈색 잉크 판으로
    warm = (a[..., 0] - a[..., 2] - 0.025) * 14
    warm = np.asarray(Image.fromarray((np.clip(warm, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)), np.float32) / 255.0
    out = np.where((warm > 0.5)[..., None], np.stack(WARM)[idx], out)
    # 별색: 채도가 있는 곳만 골라 잉크로
    mx, mn = a.max(-1), a.min(-1)
    sat = mx - mn
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    teal = np.clip((sat - 0.06) * 5, 0, 1) * ((g > r + 0.04) & (b > r)).astype(np.float32) * np.clip(mx * 1.8, 0, 1)
    amber = np.clip((sat - 0.10) * 4, 0, 1) * ((r > b + 0.12) & (g > b + 0.04) & (r >= g - 0.02)).astype(np.float32) * np.clip(mx * 1.6, 0, 1)
    red = np.clip((sat - 0.15) * 4, 0, 1) * ((r > g + 0.18) & (r > b + 0.15)).astype(np.float32)
    for amt, ink, ang, sh in ((teal, TEAL, 15, misreg), (amber, AMBER, 75, (-misreg[1], misreg[0])), (red, RED, 0, (misreg[0], -misreg[1]))):
        amt = Image.fromarray((amt * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))
        amt = np.asarray(amt, np.float32) / 255.0
        amt = _shift(amt, *sh)
        dots = (amt > _screen(h, w, cell * 0.9, ang) * 0.92 + 0.04).astype(np.float32)
        solid = np.clip((amt - 0.75) * 4, 0, 1)  # 진한 곳은 꽉 찬 잉크
        cover = np.maximum(dots, solid)[..., None] * 0.92
        out = out * (1 - cover) + ink * cover
    return out


def paper(a, seed):
    rnd = np.random.default_rng(seed)
    h, w = a.shape[:2]
    f = rnd.normal(0, 1, (h, w)).astype(np.float32)
    f = np.asarray(Image.fromarray(((f * 40) + 128).clip(0, 255).astype(np.uint8)).filter(ImageFilter.BoxBlur(1)), np.float32)
    f = (f - 128) / 40
    small = rnd.normal(0, 1, (h // 90 + 2, w // 90 + 2)).astype(np.float32)
    blot = np.asarray(Image.fromarray(((small * 40) + 128).clip(0, 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32)
    blot = (blot - 128) / 40
    return np.clip(a * (1 + blot[..., None] * 0.05) + f[..., None] * 0.018, 0, 1)
