"""SVG 문자열을 헤드리스 Chrome으로 PNG(투명 배경 가능)로 찍는 공용 도우미."""
import os
import subprocess
import tempfile

CHROME_CANDIDATES = [
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
]


def chrome_path():
    for p in CHROME_CANDIDATES:
        if os.path.exists(p):
            return p
    raise SystemExit("Chrome이나 Edge를 찾지 못했습니다. render.py의 CHROME_CANDIDATES에 경로를 넣으세요.")


def svg_to_png(svg: str, out_path: str, width: int, height: int, transparent: bool = True):
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with tempfile.NamedTemporaryFile("w", suffix=".svg", delete=False, encoding="utf-8") as f:
        f.write(svg)
        tmp = f.name
    try:
        args = [
            chrome_path(), "--headless=new", "--disable-gpu", "--hide-scrollbars",
            f"--window-size={width},{height}",
            f"--screenshot={os.path.abspath(out_path)}",
        ]
        if transparent:
            args.append("--default-background-color=00000000")
        args.append("file:///" + tmp.replace("\\", "/"))
        subprocess.run(args, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=True, timeout=60)
    finally:
        os.remove(tmp)
    if not os.path.exists(out_path):
        raise SystemExit("렌더 실패: " + out_path)
