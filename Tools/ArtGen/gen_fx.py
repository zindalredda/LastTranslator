"""
화면 연출(# fx:)에 쓰는 흰색 실루엣·빛 조각을 만든다. 색은 게임에서 입힌다.
출력: Assets/_Project/Art/Fx/fx_*.png (투명 배경, 흰색)

  python gen_fx.py
"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "_Project", "Art", "Fx")
S = 4  # 크게 그린 뒤 줄여서 가장자리를 부드럽게


def canvas(w, h):
    return Image.new("L", (w * S, h * S), 0)


def save(mask, name, blur=0.0):
    w, h = mask.size[0] // S, mask.size[1] // S
    mask = mask.resize((w, h), Image.LANCZOS)
    if blur:
        mask = mask.filter(ImageFilter.GaussianBlur(blur))
    img = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    img.putalpha(mask)
    path = os.path.join(OUT, name + ".png")
    img.save(path)
    print("  " + os.path.relpath(path))


def hand():
    """펼친 손 (손바닥이 보이게). 아래쪽 손목에서 잘린다."""
    m = canvas(256, 384)
    d = ImageDraw.Draw(m)
    k = S
    d.rounded_rectangle((62 * k, 170 * k, 196 * k, 330 * k), radius=52 * k, fill=255)   # 손바닥
    d.rectangle((88 * k, 300 * k, 172 * k, 384 * k), fill=255)                        # 손목
    fingers = [(74, 60, 26), (106, 30, 27), (140, 36, 27), (172, 70, 24)]               # 검지~새끼
    for x, top, r in fingers:
        d.rounded_rectangle(((x - r // 2 - 2) * k, top * k, (x + r // 2 + 2) * k, 200 * k), radius=r // 2 * k, fill=255)
    # 엄지: 비스듬히
    th = Image.new("L", (90 * k, 170 * k), 0)
    ImageDraw.Draw(th).rounded_rectangle((20 * k, 0, 70 * k, 170 * k), radius=25 * k, fill=255)
    th = th.rotate(38, resample=Image.BICUBIC, expand=True)
    m.paste(255, (int(-6 * k), int(150 * k)), th)
    save(m, "fx_hand", blur=0.6)


def bust():
    """머리와 어깨 (거울 속 사람, 에코의 어깨선)."""
    m = canvas(384, 384)
    d = ImageDraw.Draw(m)
    k = S
    d.ellipse((132 * k, 40 * k, 252 * k, 180 * k), fill=255)                  # 머리
    d.rectangle((170 * k, 160 * k, 214 * k, 220 * k), fill=255)               # 목
    d.rounded_rectangle((40 * k, 205 * k, 344 * k, 470 * k), radius=110 * k, fill=255)  # 어깨
    save(m, "fx_bust", blur=0.8)


def dot():
    m = Image.new("L", (64, 64), 0)
    for y in range(64):
        for x in range(64):
            r = math.hypot(x - 31.5, y - 31.5) / 32
            m.putpixel((x, y), int(255 * max(0.0, 1 - r) ** 1.8))
    img = Image.new("RGBA", (64, 64), (255, 255, 255, 0))
    img.putalpha(m)
    img.save(os.path.join(OUT, "fx_dot.png"))
    print("  fx_dot.png")


def ring():
    m = canvas(256, 256)
    d = ImageDraw.Draw(m)
    k = S
    d.ellipse((8 * k, 8 * k, 248 * k, 248 * k), outline=255, width=6 * k)
    save(m, "fx_ring", blur=1.2)


def ship():
    """다가오는 배의 그림자 (옆모습)."""
    m = canvas(768, 256)
    d = ImageDraw.Draw(m)
    k = S
    d.polygon([(20 * k, 150 * k), (748 * k, 150 * k), (690 * k, 230 * k), (90 * k, 230 * k)], fill=255)  # 선체
    d.rectangle((260 * k, 92 * k, 520 * k, 152 * k), fill=255)    # 선교
    d.rectangle((330 * k, 50 * k, 450 * k, 95 * k), fill=255)
    d.rectangle((384 * k, 8 * k, 396 * k, 52 * k), fill=255)      # 돛대
    d.rectangle((560 * k, 118 * k, 640 * k, 152 * k), fill=255)   # 포탑
    d.rectangle((640 * k, 128 * k, 730 * k, 136 * k), fill=255)
    save(m, "fx_ship", blur=3.0)


def vignette():
    """가장자리만 짙은 막 (흐림·어둠)."""
    w, h = 480, 270
    m = Image.new("L", (w, h), 0)
    for y in range(h):
        for x in range(w):
            dx = abs(x - w / 2) / (w / 2)
            dy = abs(y - h / 2) / (h / 2)
            r = math.hypot(dx * 0.95, dy * 1.05)
            m.putpixel((x, y), int(255 * min(1.0, max(0.0, (r - 0.55) / 0.55)) ** 1.4))
    img = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    img.putalpha(m.filter(ImageFilter.GaussianBlur(6)))
    img.save(os.path.join(OUT, "fx_vignette.png"))
    print("  fx_vignette.png")


def beam():
    """등대 빛줄기: 왼쪽 끝(광원)에서 오른쪽으로 퍼지며 옅어진다."""
    w, h = 512, 160
    m = Image.new("L", (w, h), 0)
    for y in range(h):
        for x in range(w):
            half = 6 + x / w * (h / 2 - 6)
            off = abs(y - h / 2)
            if off < half:
                edge = 1 - off / half
                m.putpixel((x, y), int(255 * (edge ** 0.7) * (1 - x / w) ** 0.8))
    img = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    img.putalpha(m.filter(ImageFilter.GaussianBlur(3)))
    img.save(os.path.join(OUT, "fx_beam.png"))
    print("  fx_beam.png")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    hand()
    bust()
    dot()
    ring()
    ship()
    vignette()
    beam()
    print("효과 그림 완료")
