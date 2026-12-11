"""en/*.json (한국어 → 영어) 을 합쳐 Assets/_Project/Localization/en.json 을 만든다.

사용:  python Tools/Localization/extract.py      # keys.json 갱신
       python Tools/Localization/build_table.py  # en.json 생성 + 빠진 키 보고

en/_ignore.json 의 키는 번역하지 않아도 되는 조각이다.
"""
import glob
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(ROOT, "Assets", "_Project", "Localization", "en.json")


def main():
    table = {}
    folder = os.path.join(HERE, "en")
    for name in sorted(os.listdir(folder)):
        if not name.endswith(".json") or name.startswith("_"):
            continue
        with open(os.path.join(folder, name), encoding="utf-8") as f:
            for ko, en in json.load(f).items():
                if ko in table and table[ko] != en:
                    print(f"[겹침] {name}: {ko!r} → {en!r} (앞: {table[ko]!r})")
                table[ko] = en

    with open(os.path.join(folder, "_ignore.json"), encoding="utf-8") as f:
        ignore = set(json.load(f)["keys"])
    with open(os.path.join(HERE, "keys.json"), encoding="utf-8") as f:
        keys = json.load(f)
    missing = [k for k in keys if k["ko"] not in table and k["ko"] not in ignore]
    # $"…{Loc.T("…")}…" 처럼 보간 문자열 안의 Loc 호출은 extract.py가 못 뽑으므로 따로 본다
    seen = {k["ko"] for k in missing}
    call = re.compile(r'Loc\.(?:T|F|Rich|Compose)\(\s*"((?:[^"\\]|\\.)*)"')
    for path in glob.glob(os.path.join(ROOT, "Assets", "_Project", "Scripts", "**", "*.cs"), recursive=True):
        with open(path, encoding="utf-8") as f:
            for m in call.finditer(f.read()):
                ko = m.group(1).replace('\\"', '"').replace("\\n", "\n")
                if re.search("[가-힣]", ko) and ko not in table and ko not in ignore and ko not in seen:
                    seen.add(ko)
                    missing.append({"src": os.path.relpath(path, ROOT), "ko": ko})
    for k in missing:
        print(f"[빠짐] {k['src']}: {k['ko']!r}")

    entries = [{"ko": ko, "en": en} for ko, en in table.items()]
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump({"entries": entries}, f, ensure_ascii=False, indent=0)
    print(f"en.json: {len(entries)}개, 빠진 키 {len(missing)}개")
    return 1 if missing and "--strict" in sys.argv else 0


if __name__ == "__main__":
    sys.exit(main())
