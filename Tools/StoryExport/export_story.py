"""Ink 대본(ch1~ch5.ink)을 사람이 읽기 쉬운 한 개의 마크다운 파일로 옮긴다.

실행:  python Tools/StoryExport/export_story.py
결과:  Review/마지막번역가_전체대본.md

표기
- **이름:** 대사          화자가 있는 줄
- *(지문)*               괄호로 된 상황 묘사, 해원의 속마음
- ▶ 선택지               플레이어가 고르는 것. 그 아래 들여쓴 줄(> )이 그 선택의 결과
- [조건: ...]            조건이 맞을 때만 나오는 부분
- ⚙ ...                  게이지·플래그 변화
- 🧩 퍼즐                퍼즐 화면이 열리는 자리
- 💡                     다회차 힌트 등 작가 메모
- → 다음 장면             이동
"""
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
INK = os.path.join(ROOT, 'Assets', '_Project', 'Ink')
OUT = os.path.join(ROOT, 'Review', '마지막번역가_전체대본.md')
CHAPTERS = ['ch1.ink', 'ch2.ink', 'ch3.ink', 'ch4.ink', 'ch5.ink']

GAUGE = {
    'trust': '신뢰', 'resonance': '공명도', 'anchor': '닻',
    'father_bond': '아버지 유대', 'distortion_count': '왜곡 횟수',
    'refusal_count': '거부 횟수', 'jungwoo_visits': '정우 방문', 'overstay_count': '접속 연장 횟수',
    'tones_right': '결 정답 수', 'lines_right': '거짓 탐지 정답 수',
}

COND_WORDS = [
    (r'\bego\(\)', '자아'), (r'\bresonance\b', '공명도'), (r'\btrust\b', '신뢰'),
    (r'\banchor\b', '닻'), (r'\bfather_bond\b', '아버지 유대'),
    (r'\bdistortion_count\b', '왜곡 횟수'), (r'\brefusal_count\b', '거부 횟수'),
    (r'\bjungwoo_visits\b', '정우 방문'), (r'\boverstay_count\b', '접속 연장 횟수'),
    (r'\breplay\(\)', '다회차(엔딩을 하나라도 봄)'),
    (r'\bseen_ending\("(\w)"\)', r'엔딩 \1을 본 적 있음'),
    (r'\bending_open\("(\w)"\)', r'엔딩 \1 조건 충족'),
    (r'\bforced_ending\(\)', '강제 판정'),
    (r'lonely_cores \? "(\w+)"', r'외로움 조합에 \1 포함'),
    (r'\bnot in_game\(\)', 'Inky 테스트'),
    (r'&&', '그리고'), (r'\|\|', '또는'), (r'\bnot\b', '아님:'),
    (r'==', '='),
]


def cond_text(c):
    c = c.strip()
    for pat, rep in COND_WORDS:
        c = re.sub(pat, rep, c)
    return c


def strip_comment(s):
    # 줄 끝 // 주석 제거 (문자열 속 //는 대사에 없다고 본다)
    i = s.find('//')
    return s if i < 0 else s[:i].rstrip()


def parse_tags(s):
    parts = re.split(r'(?<!\\)#', s)
    body = parts[0].strip()
    tags = {}
    for t in parts[1:]:
        t = t.strip()
        if not t:
            continue
        if ':' in t:
            k, v = t.split(':', 1)
            tags.setdefault(k.strip(), v.strip())
        else:
            tags.setdefault(t, '')
    return body.replace('\\#', '#'), tags


def render_text(body, tags):
    out = []
    if 'scene' in tags:
        out.append(f'`[배경: {tags["scene"]}]`')
    if 'title' in tags:
        out.append(f'**━━ {body} ━━**' + (f'  `엔딩 기록: {tags["ending"]}`' if 'ending' in tags else ''))
        return out
    if 'puzzle' in tags:
        out.append(f'🧩 **퍼즐 {tags["puzzle"]}**')
    if 'input' in tags:
        out.append('⌨ *(이름 입력창이 뜬다)*')
    if 'meet' in tags:
        out.append(f'`[인물 기록: {tags["meet"]}]`')
    if not body:
        return out
    if body.startswith('[Inky'):
        return out
    if 'speaker' in tags:
        sp = tags['speaker']
        m = re.match(r'^(\(.*?\))\s*(".*)$', body)
        if m:
            out.append(f'*{m.group(1)}*')
            body = m.group(2)
        out.append(f'**{sp}:** {body}')
    elif body.startswith('('):
        out.append(f'*{body}*')
    else:
        out.append(body)
    return out


def render_logic(line):
    s = line[1:].strip()
    m = re.match(r'add_capped\((\w+),\s*(-?\d+)', s)
    if m:
        name, amt = m.group(1), int(m.group(2))
        return f'⚙ {GAUGE.get(m.group(1), name)} {"+" if amt >= 0 else ""}{amt}'
    m = re.match(r'(\w+)\s*=\s*\1\s*\+\s*(\d+)', s)
    if m:
        return f'⚙ {GAUGE.get(m.group(1), m.group(1))} +{m.group(2)}'
    m = re.match(r'(\w+)\s*=\s*(.+)$', s)
    if m:
        name, val = m.group(1), m.group(2).strip()
        if name in ('chapter', 'puzzle_result', 'input_text'):
            return None
        if name == 'save_name':
            return f'⚙ 세이브 슬롯 이름 = {val}'
        if name == 'anchor':
            return f'⚙ 닻 = {val.replace("resonance", "공명도")} (자아가 6으로 돌아옴)'
        if name == 'ending_reached':
            return None
        return f'⚙ {name} = {val}'
    return None


def convert(fn, out):
    lines = open(os.path.join(INK, fn), encoding='utf-8').read().splitlines()
    i = 0
    prev_rule = False
    stack = []  # 열린 { } 블록 깊이 기록
    while i < len(lines):
        raw = lines[i]
        i += 1
        s = raw.strip()
        if 'Inky 테스트용' in s:
            break
        indent = (len(raw) - len(raw.lstrip(' '))) // 4
        # 선택지·조건 안쪽 깊이를 인용 블록으로 표시
        depth = indent

        def emit(text, d=None):
            d = depth if d is None else d
            out.append(('> ' * d) + text if text else '')

        if not s:
            prev_rule = False
            continue
        if s.startswith('// ───') or s.startswith('// ═══'):
            prev_rule = s.startswith('// ───')
            continue
        if s.startswith('//'):
            after_rule, prev_rule = prev_rule, False
            c = s[2:].strip().replace('\#', '#')
            if after_rule and re.match(r'^장면', c):
                out.append('')
                out.append(f'### {c}')
                out.append('')
            elif re.match(r'^(다회차 힌트|닻 내리기|강제 판정|D-\d|퍼즐 \d)', c):
                emit(f'💡 *{c}*')
            continue
        prev_rule = False
        if s.startswith('VAR ') or s.startswith('CONST ') or s.startswith('INCLUDE'):
            continue
        m = re.match(r'^===\s*(\w+)\s*===', s)
        if m:
            out.append('')
            out.append(f'#### 〔{m.group(1)}〕')
            continue
        m = re.match(r'^=\s*(\w+)', s)
        if m:
            out.append('')
            out.append(f'**〔{m.group(1)}〕**')
            continue
        s = strip_comment(s)
        if not s:
            continue
        if s == '->->' or re.match(r'^->\s*inky_\w+\s*->$', s):
            continue
        # 조건 블록 열기
        m = re.match(r'^\{\s*(.*?):\s*$', s)
        if m:
            stack.append(m.group(1))
            nxt = next((l.strip() for l in lines[i:] if l.strip()), '')
            is_switch = re.match(r'^\w+$', m.group(1)) and nxt.startswith('- "')
            if is_switch:
                pass
            elif m.group(1) != 'not in_game()':
                emit(f'**[조건: {cond_text(m.group(1))}]**', depth)
            else:
                stack[-1] = '__inky__'
            continue
        if s == '{':
            stack.append('')
            continue
        if s == '}':
            if stack:
                stack.pop()
            continue
        if stack and stack[-1] == '__inky__':
            continue
        # 조건 갈래
        m = re.match(r'^-\s*(.+?):\s*(.*)$', s)
        if stack and m and not s.startswith('- ->'):
            head, rest = m.group(1), m.group(2)
            var = stack[-1]
            if head == 'else':
                label = '그 밖의 경우'
            elif var and re.match(r'^".*"$', head):
                label = f'{var} = {head}'
            else:
                label = cond_text(head)
            emit(f'**[{label}]**', depth)
            if rest:
                for t in render_text(*parse_tags(rest)):
                    emit(t)
            continue
        # 한 줄 조건 { cond: text }
        m = re.match(r'^\{\s*([^{}:]+):\s*(.*)\}$', s)
        if m:
            emit(f'**[조건: {cond_text(m.group(1))}]** ' + ' '.join(render_text(*parse_tags(m.group(2)))))
            continue
        # 선택지
        m = re.match(r'^([*+]+)\s*(\{([^}]*)\})?\s*(\[([^\]]*)\])?\s*(.*)$', s)
        if m and (m.group(5) is not None or m.group(6).startswith('->')):
            level = len(m.group(1)) - 1
            cond = m.group(3)
            label = m.group(5)
            rest = m.group(6)
            body, tags = parse_tags(rest)
            if label is None:
                text = '▶ *(남은 선택지가 없으면 자동으로 이어짐)*'
            else:
                label, ltags = parse_tags(label)
                tags.update(ltags)
                text = f'▶ **선택:** {label}'
                if 'timeout' in tags:
                    text = f'▶ **{tags["timeout"]}초 동안 아무것도 고르지 않으면**'
            if cond:
                text += f'  *(조건: {cond_text(cond)})*'
            if m.group(1).startswith('+'):
                text += '  *(반복 가능)*'
            emit(text, depth)
            if body and not body.startswith('->'):
                for t in render_text(body, tags):
                    emit(t, depth + 1)
            elif body.startswith('->') and body[2:].strip():
                emit(f'→ *{body[2:].strip()}*', depth + 1)
            continue
        # 모음점
        m = re.match(r'^(-+)\s*(.*)$', s)
        if m and not s.startswith('->'):
            rest = m.group(2)
            if not rest:
                continue
            s = rest
        if s.startswith('->'):
            target = s[2:].strip()
            if target == 'END':
                emit('**— 끝 —**')
            elif target.endswith('->'):
                emit(f'↪ *{target[:-2].strip()} 장면을 거쳐 돌아옴*')
            else:
                emit(f'→ *{target}*')
            continue
        if s.startswith('~'):
            r = render_logic(s)
            if r:
                emit(r)
            continue
        for t in render_text(*parse_tags(s)):
            emit(t)


HEADER = """# 마지막 번역가 — 전체 대본

게임에 들어간 Ink 대본(ch1~ch5.ink)을 그대로 옮긴 문서입니다. `Tools/StoryExport/export_story.py`로 다시 만들 수 있습니다.

## 읽는 법

| 표기 | 뜻 |
|---|---|
| **이름:** 대사 | 인물의 대사 |
| *(괄호)* | 상황 묘사, 해원의 속마음 |
| ▶ **선택:** | 플레이어가 고르는 선택지. 그 아래 `>`로 들여쓴 줄이 그 선택의 결과 |
| **[조건: ...]** | 조건이 맞을 때만 나오는 부분 |
| ⚙ | 게이지·플래그 변화 |
| 🧩 | 퍼즐 화면 |
| 💡 | 다회차 힌트 등 작가 메모 |
| → | 다음 장면으로 이동 |
| 〔이름〕 | 장면(knot) 이름. → 뒤의 이름과 같음 |

## 게이지와 엔딩 조건

- 모든 게이지는 0에서 시작합니다. 신뢰 0~10, 공명도 0~15, 닻 0~12.
- **자아 = 10 + 닻 − 공명도** (0~20). 화면에는 드러나지 않습니다.
- 5장 최종 회담 직전 판정:
  1. 거부 횟수 3 이상 → 엔딩 C (회담에서 빠짐)
  2. 자아 5 이하 → 지안의 이름을 불렀다면(jian_named) 돌아와 최종 선택으로, 아니면 엔딩 B
  3. 최종 선택: 조건이 맞는 엔딩만 선택지로 보입니다.

| 엔딩 | 최종 선택지가 열리는 조건 |
|---|---|
| A. 경계에 선 사람 | 공명도 5 이상, 자아 6 이상 |
| B. 공명 | 공명도 12 이상 |
| C. 침묵 | 항상 |
| D. 왜곡된 평화 | 왜곡 2회 이상 또는 신뢰 7 이상 |
| E. 새로운 말 | 공명도 8 이상, 자아 10 이상, 신뢰 1 이상, 왜곡 1회 이하, 아버지 유대 3 이상, 4장에서 등대 신호의 뜻을 들음(heard_three_meaning), 그리고 퍼즐 14 성공 |
"""

TITLES = {'ch1.ink': '1장. 첫 울림', 'ch2.ink': '2장. 첫 협상', 'ch3.ink': '3장. 균열',
          'ch4.ink': '4장. 공명', 'ch5.ink': '5장. 마지막 번역 · 엔딩'}


def main():
    out = [HEADER]
    for fn in CHAPTERS:
        out.append('')
        out.append('---')
        out.append('')
        out.append(f'## {TITLES[fn]}')
        convert(fn, out)
    text = '\n'.join(out)
    text = re.sub(r'\n{3,}', '\n\n', text)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    open(OUT, 'w', encoding='utf-8').write(text + '\n')
    print(OUT, len(text), 'chars')


if __name__ == '__main__':
    main()
