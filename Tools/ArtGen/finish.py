"""
배경 마무리 (후처리). gen_backgrounds.py가 SVG로 그린 평면 그림에 빛과 질감을 입힌다.

  1. 반사   : 바닥이 있는 장면은 밝은 것이 바닥에 옅게 비친다
  2. 인쇄   : 리소그래프처럼 잉크 몇 가지와 망점으로 다시 찍는다 (riso.py)
  3. 질감   : 종이 결과 잉크 얼룩

빛 번짐(bloom)·빛살·렌즈 색 갈라짐·떠다니는 먼지 같은 '영화 같은' 효과는 일부러 뺐다.
매끈하게 번지는 빛이 장면마다 똑같이 들어가면 생성 그림처럼 보이기 때문이다.

numpy와 Pillow만 쓴다. 같은 장면은 늘 같은 결과가 나오게 난수 씨앗을 장면 이름으로 고정한다.
"""
import zlib

import numpy as np
from PIL import Image, ImageFilter

from riso import riso, paper

DEEP = np.array([6, 16, 25], dtype=np.float32) / 255.0  # 심해 #061019


def _blur(arr, radius):
    """float 배열(H, W, C, 0~1)을 가우시안으로 흐린다. 큰 반경은 줄였다 키워 빠르게."""
    h, w = arr.shape[:2]
    scale = 1
    while radius / scale > 24 and min(h, w) / (scale * 2) > 32:
        scale *= 2
    img = Image.fromarray(np.clip(arr * 255, 0, 255).astype(np.uint8))
    if scale > 1:
        img = img.resize((w // scale, h // scale), Image.BILINEAR)
    img = img.filter(ImageFilter.GaussianBlur(radius / scale))
    if scale > 1:
        img = img.resize((w, h), Image.BILINEAR)
    return np.asarray(img, dtype=np.float32) / 255.0


def _luma(a):
    return a[..., 0] * 0.2126 + a[..., 1] * 0.7152 + a[..., 2] * 0.0722


def _bright(a, threshold, knee=0.12):
    """threshold 위의 밝은 부분만 부드럽게 남긴다."""
    l = _luma(a)
    t = np.clip((l - threshold + knee) / (2 * knee), 0, 1)
    w = np.where(l > threshold + knee, 1.0, t * t)
    return a * w[..., None]


def _screen(a, b):
    return 1 - (1 - a) * (1 - b)


def reflect(a, floor_y, strength=0.22, blur=10):
    """floor_y 위쪽의 밝은 것을 아래로 뒤집어 비춘다. 멀어질수록 흐리고 옅다."""
    h = a.shape[0]
    depth = h - floor_y
    if depth <= 0:
        return a
    src = _bright(a, 0.18)[max(0, floor_y - depth):floor_y][::-1]
    if src.shape[0] < depth:
        src = np.concatenate([src, np.zeros((depth - src.shape[0],) + src.shape[1:], np.float32)])
    src = _blur(src, blur)
    # 아래로 갈수록 옅어진다 + 가로로 잔물결처럼 흔들린다
    fade = np.linspace(1.0, 0.0, depth, dtype=np.float32) ** 1.6
    out = a.copy()
    out[floor_y:] = _screen(out[floor_y:], src * fade[:, None, None] * strength)
    return out


def light_rays(a, center, strength=0.35, length=0.55, steps=28):
    """center에서 밖으로 퍼지는 빛살 (줌 블러). 밝은 곳만 쓴다."""
    h, w = a.shape[:2]
    small = 4
    src = _bright(a, 0.30)
    img = Image.fromarray(np.clip(src * 255, 0, 255).astype(np.uint8)).resize((w // small, h // small), Image.BILINEAR)
    s = np.asarray(img, dtype=np.float32) / 255.0
    sh, sw = s.shape[:2]
    cx, cy = center[0] / small, center[1] / small
    acc = np.zeros_like(s)
    ys, xs = np.mgrid[0:sh, 0:sw].astype(np.float32)
    for i in range(steps):
        k = 1.0 - length * i / steps  # 1 → 1-length: 광원 쪽에서 표본을 가져온다
        sx = np.clip(cx + (xs - cx) * k, 0, sw - 1).astype(np.int32)
        sy = np.clip(cy + (ys - cy) * k, 0, sh - 1).astype(np.int32)
        acc += s[sy, sx] * (1.0 - i / steps)
    acc /= steps * 0.5
    rays = Image.fromarray(np.clip(acc * 255, 0, 255).astype(np.uint8)).resize((w, h), Image.BILINEAR)
    rays = np.asarray(rays.filter(ImageFilter.GaussianBlur(3)), dtype=np.float32) / 255.0
    return _screen(a, rays * strength)


def bloom(a, strength=1.0):
    b = _bright(a, 0.28)
    glow = _blur(b, 6) * 0.45 + _blur(b, 28) * 0.35 + _blur(b, 110) * 0.30
    return _screen(a, glow * strength)


def grade(a, lift=0.55, contrast=1.04):
    """어둠을 심해 남색 쪽으로 들고, 중간 대비를 살짝 올린다."""
    l = _luma(a)[..., None]
    shadow = np.clip(1 - l * 3.2, 0, 1)  # 어두운 곳일수록 1
    a = a + (DEEP - a) * shadow * lift * 0.6
    mid = 0.32
    a = mid + (a - mid) * contrast
    # 밝은 곳은 아주 조금 따뜻하게(종이색 쪽) — 차가운 화면이 칙칙해 보이지 않게
    warm = np.clip((l - 0.55) * 2, 0, 1) * 0.04
    a = a + np.array([1.0, 0.6, -0.4], np.float32) * warm
    return np.clip(a, 0, 1)


def lens(a, vignette=0.22, aberration=1.4):
    h, w = a.shape[:2]
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    nx, ny = (xs - w / 2) / (w / 2), (ys - h * 0.46) / (h / 2)
    r2 = nx * nx * 0.8 + ny * ny
    v = 1 - vignette * np.clip(r2 - 0.25, 0, None) ** 1.2
    out = a * np.clip(v, 0, 1)[..., None]
    if aberration > 0:
        # 가장자리로 갈수록 빨강은 밖으로, 파랑은 안으로 조금 밀린다
        amt = aberration * np.sqrt(r2)
        rx = np.clip(xs + nx * amt, 0, w - 1).astype(np.int32)
        ry = np.clip(ys + ny * amt, 0, h - 1).astype(np.int32)
        bx = np.clip(xs - nx * amt, 0, w - 1).astype(np.int32)
        by = np.clip(ys - ny * amt, 0, h - 1).astype(np.int32)
        out = np.stack([out[ry, rx, 0], out[..., 1], out[by, bx, 2]], axis=-1)
    return out


def grain(a, seed, amount=0.022):
    rnd = np.random.default_rng(seed)
    h, w = a.shape[:2]
    fine = rnd.normal(0, 1, (h, w)).astype(np.float32)
    coarse = rnd.normal(0, 1, (h // 2, w // 2)).astype(np.float32)
    coarse = np.asarray(Image.fromarray(((coarse * 40) + 128).clip(0, 255).astype(np.uint8)).resize((w, h), Image.BILINEAR), np.float32)
    coarse = (coarse - 128) / 40
    n = fine * 0.6 + coarse * 0.4
    # 어두운 곳에서 더 보이게 (필름처럼)
    l = _luma(a)
    k = amount * (1.2 - l * 0.8)
    return np.clip(a + (n * k)[..., None], 0, 1)


def motes(a, seed, region, count=70, color=(0.62, 0.88, 0.86)):
    """빛 속을 떠다니는 먼지. region = (x0, y0, x1, y1)."""
    rnd = np.random.default_rng(seed + 7)
    h, w = a.shape[:2]
    layer = np.zeros((h, w), np.float32)
    x0, y0, x1, y1 = region
    for _ in range(count):
        x, y = int(rnd.uniform(x0, x1)), int(rnd.uniform(y0, y1))
        r = rnd.choice([1, 1, 1, 2, 2, 3])
        layer[max(0, y - r):y + r + 1, max(0, x - r):x + r + 1] += rnd.uniform(0.25, 0.9)
    layer = np.asarray(Image.fromarray((layer.clip(0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.4)), np.float32) / 255.0
    # 밝은 곳 근처에서만 보인다
    lit = _blur(_bright(a, 0.12), 60)
    vis = np.clip(_luma(lit) * 6, 0.15, 1)
    return _screen(a, layer[..., None] * vis[..., None] * np.array(color, np.float32) * 0.8)


def _noise(rnd, h, w, cell):
    """cell 픽셀 크기로 부드럽게 이어지는 잡음 (-1~1 근처)."""
    small = rnd.normal(0, 1, (max(2, h // cell + 2), max(2, w // cell + 2))).astype(np.float32)
    img = Image.fromarray(((small * 40) + 128).clip(0, 255).astype(np.uint8)).resize((w + cell * 2, h + cell * 2), Image.BICUBIC)
    return (np.asarray(img, np.float32)[cell:cell + h, cell:cell + w] - 128) / 40


def ink(a, seed):
    """평평한 칠이 디지털처럼 매끈하지 않게: 물감이 고르지 않게 먹고, 종이 결이 비친다."""
    rnd = np.random.default_rng(seed)
    h, w = a.shape[:2]
    blotch = _noise(rnd, h, w, 180) * 0.55 + _noise(rnd, h, w, 45) * 0.45   # 물감 얼룩
    fibre = rnd.normal(0, 1, (h, w)).astype(np.float32)
    fibre = np.asarray(Image.fromarray(((fibre * 40) + 128).clip(0, 255).astype(np.uint8))
                       .filter(ImageFilter.BoxBlur(1)), np.float32)
    fibre = (fibre - 128) / 40                                                  # 종이 결
    l = _luma(a)[..., None]
    a = a * (1 + blotch[..., None] * 0.07)
    a = a + fibre[..., None] * (0.012 + l * 0.02)
    return np.clip(a, 0, 1)


def mute(a, sat=0.86, lift=0.018):
    """채도를 덜어 내고 검정을 인쇄 먹색처럼 살짝 띄운다 — 쨍한 청록 네온이 물감 색이 되게."""
    l = _luma(a)[..., None]
    a = l + (a - l) * sat
    ink_black = np.array([0.055, 0.065, 0.075], np.float32)
    a = ink_black * lift / 0.035 + a * (1 - lift)
    return np.clip(a, 0, 1)


def finish(path, name, floor=None, reflect_strength=0.22, **_old):
    """반사 → 색 덜어 내기 → 색보정 → 종이 질감. 빛 번짐·빛살·렌즈 갈라짐·떠다니는 먼지는 쓰지 않는다
    (예전 FINISH 설정의 rays·bloom·motes 값은 받아서 버린다)."""
    seed = zlib.crc32(name.encode())
    a = np.asarray(Image.open(path).convert("RGB"), dtype=np.float32) / 255.0
    if floor:
        a = reflect(a, floor, reflect_strength * 0.6, blur=4)
    # 리소 인쇄 (riso.py): 바탕 잉크 5단 + 별색 셋, 망점, 판 어긋남, 종이 결
    a = riso(a)
    a = paper(a, seed)
    Image.fromarray(np.clip(a * 255 + 0.5, 0, 255).astype(np.uint8)).save(path, optimize=True)
