"""
번역할 한국어 문장을 모은다 → Tools/Localization/keys.json
  · Ink 대본(Assets/_Project/Ink/*.ink): 대사 줄, 선택지 글, speaker/title 태그 값
  · C# 문자열(게임 코드, 장면 빌더, 퍼즐 생성기): 통째로 + 줄과 서식 태그 사이 조각마다
사용: python Tools/Localization/extract.py
"""
import glob
import json
import os
import re

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
HANGUL = re.compile("[가-힣]")
TAG = re.compile(r"<[^>]+>")


def ink_keys():
    keys = []
    for path in sorted(glob.glob(os.path.join(ROOT, "Assets/_Project/Ink/*.ink"))):
        name = os.path.basename(path)
        for raw in open(path, encoding="utf-8-sig"):
            s = raw.strip()
            if not s or s.startswith("//"):
                continue
            s = s.replace("\\#", "\x00")  # \# 는 글자 # (태그 아님)
            # 태그
            if "#" in s:
                body, _, tags = s.partition("#")
                for tag in ("#" + tags).split("#"):
                    tag = tag.strip()
                    for k in ("speaker:", "title:"):
                        if tag.startswith(k) and HANGUL.search(tag):
                            keys.append((tag[len(k):].strip(), name + " tag"))
                    if tag.startswith("learn:") and "=" in tag:
                        ex = tag.split("=", 1)[1].strip()
                        if HANGUL.search(ex):
                            keys.append((ex, name + " learn"))
                s = body.strip()
            s = re.sub(r"\s//.*$", "", s).strip()
            if not s or not HANGUL.search(s):
                continue
            if s.startswith(("===", "~", "VAR", "CONST", "INCLUDE", "EXTERNAL", "->")) or (s.startswith("=") and not s.startswith("==")):
                continue
            # 선택지 / 모음
            m = re.match(r"^([*+]\s*)+(\(\w+\)\s*)?(\{[^}]*\}\s*)*(.*)$", s)
            if m and s[0] in "*+":
                rest = m.group(4)
                mm = re.match(r"^(.*?)\[(.*?)\](.*)$", rest)
                if mm:
                    a, b, c = mm.group(1), mm.group(2), mm.group(3)
                    c = c.split("->")[0]
                    for t in (a + b, a + c):
                        t = t.strip()
                        if HANGUL.search(t):
                            keys.append((t, name + " choice"))
                else:
                    t = rest.split("->")[0].strip()
                    if HANGUL.search(t):
                        keys.append((t, name + " choice"))
                continue
            s = re.sub(r"^(-\s*)+(\(\w+\)\s*)?", "", s)
            s = s.replace("<>", "").split("->")[0].strip()
            # 한 줄 조건 { cond: 글 } / { cond: 글 | 글 }
            m = re.match(r"^\{[^:{}]*:\s*(.*?)\s*\}$", s)
            if m:
                for part in m.group(1).split("|"):
                    if HANGUL.search(part):
                        keys.append((part.strip(), name + " cond"))
                continue
            if s.startswith("{") and s.endswith(":"):
                continue
            if HANGUL.search(s):
                keys.append((s, name))
    return [(k.replace("\x00", "#"), src) for k, src in keys]


CS_LIT = re.compile(r'(\$?@?)"((?:[^"\\]|\\.)*)"')


def unescape(s):
    return (s.replace('\\"', '"').replace("\\n", "\n").replace("\\t", "\t").replace("\\\\", "\\"))


def cs_files():
    files = glob.glob(os.path.join(ROOT, "Assets/_Project/Scripts/**/*.cs"), recursive=True)
    out = []
    for f in sorted(files):
        rel = os.path.relpath(f, ROOT).replace("\\", "/")
        if "/Editor/" in rel and not rel.endswith(("GameSceneBuilder.cs", "PuzzleSeeder.cs")):
            continue
        if rel.endswith(("SaveMigration.cs", "Credits.cs")) and False:
            continue
        out.append((f, rel))
    return out


def cs_keys():
    keys = []
    for f, rel in cs_files():
        for line in open(f, encoding="utf-8"):
            code = line.strip()
            if code.startswith(("//", "///", "*", "[Tooltip", "[Header")):
                continue
            if "Debug.Log" in code or "Debug.LogWarning" in code or "Debug.LogError" in code or "GUI.Label" in code:
                continue
            code = re.sub(r"\s//[^\"]*$", "", code)
            for m in CS_LIT.finditer(code):
                prefix, lit = m.group(1), m.group(2)
                if not HANGUL.search(lit):
                    continue
                text = unescape(lit)
                if "$" in prefix:
                    # 보간 문자열: {식} 사이의 조각만
                    for piece in re.split(r"\{[^{}]*\}", text):
                        add_runs(keys, piece, rel)
                    continue
                keys.append((text, rel))
                add_runs(keys, text, rel)
    return keys


def add_runs(keys, text, rel):
    for line in text.split("\n"):
        for run in TAG.split(line):
            r = run.strip()
            if r and HANGUL.search(r):
                keys.append((r, rel + " run"))


def main():
    seen = {}
    for k, src in ink_keys() + cs_keys():
        if k not in seen:
            seen[k] = src
    out = [{"ko": k, "src": v} for k, v in seen.items()]
    path = os.path.join(ROOT, "Tools/Localization/keys.json")
    with open(path, "w", encoding="utf-8", newline="\n") as fp:
        json.dump(out, fp, ensure_ascii=False, indent=1)
    by = {}
    for e in out:
        g = e["src"].split(" ")[0]
        by[g] = by.get(g, 0) + 1
    print(len(out), "keys")
    for g, n in sorted(by.items()):
        print(f"  {g:45s} {n}")


if __name__ == "__main__":
    main()
