"""
마지막 번역가 — 사운드 생성기 (numpy만 사용, 외부 음원 없음)

    python Tools/AudioGen/gen_audio.py            # 전부
    python Tools/AudioGen/gen_audio.py sfx        # 효과음만 (sfx / amb / bgm)

출력 (44.1kHz 16bit mono WAV):
    Assets/_Project/Audio/SFX/<id>.wav        Ink "# sfx: <id>" 와 같은 이름 + UI·퍼즐·연출용
    Assets/_Project/Audio/Ambience/amb_*.wav  장소별 환경음 (끊김 없이 반복)
    Assets/_Project/Audio/BGM/bgm_*.wav       음악 (끊김 없이 반복)

소리의 기준
  - 공명어(코러스, 에코)는 사람 목소리가 아닌 "겹친 사인파 + 느린 떨림 + 넓은 잔향".
    결(tone)에 맞춰 떨림을 바꾼다: 맑음=떨림 없음, 흐림=느린 떨림, 바람=부드러운 떨림,
    열림=끝이 끊김, 아픔=빠르고 날카로운 떨림. (바이블 「결」 표)
  - 등대 리듬 "두 번 길게 = 여기 있어, 세 번 짧게 = 괜찮아" 가 음악 곳곳에 숨어 있다.
  - 반복 소리(환경음, 음악)는 원형(circular) 합성이라 이음매가 없다.
"""
import os
import sys
import wave

import numpy as np

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Audio")
TAU = 2 * np.pi


# ─────────────────────────────────────────────
# 기본 도구
# ─────────────────────────────────────────────

def n_of(d):
    return max(1, int(round(d * SR)))


def T(d):
    return np.arange(n_of(d)) / SR


def midi(m):
    return 440.0 * 2 ** ((m - 69) / 12.0)


def fade(x, a=0.005, r=0.02):
    x = x.copy()
    na, nr = min(len(x), n_of(a)), min(len(x), n_of(r))
    if na > 1:
        x[:na] *= 0.5 - 0.5 * np.cos(np.linspace(0, np.pi, na))
    if nr > 1:
        x[-nr:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, nr))
    return x


def env_ar(n, a, r, hold_curve=1.0):
    """attack(초) 뒤 r(초) 동안 내려가는 모양을 길이 n에 맞춘다."""
    e = np.ones(n)
    na, nr = min(n, n_of(a)), min(n, n_of(r))
    if na > 1:
        e[:na] = np.sin(np.linspace(0, np.pi / 2, na)) ** 2
    if nr > 1:
        e[-nr:] *= np.cos(np.linspace(0, np.pi / 2, nr)) ** 2
    return e


def env_exp(n, decay):
    return np.exp(-np.arange(n) / SR / max(decay, 1e-4))


def osc(freq, d, vib_rate=0.0, vib_depth=0.0, vib_phase=0.0, glide_to=None):
    """사인. freq가 배열이면 그대로 쓰고, glide_to가 있으면 직선으로 미끄러진다."""
    n = n_of(d)
    if np.isscalar(freq):
        f = np.full(n, float(freq))
        if glide_to is not None:
            f = np.linspace(freq, glide_to, n)
    else:
        f = np.asarray(freq, float)[:n]
    if vib_depth:
        f = f * (1 + vib_depth * np.sin(TAU * vib_rate * np.arange(n) / SR + vib_phase))
    return np.sin(TAU * np.cumsum(f) / SR)


def noise(d, rng):
    return rng.standard_normal(n_of(d))


def spectrum_filter(x, lo=None, hi=None, order=2, circular=True, peak=None):
    """FFT 영역 필터. circular=True면 원형이라 반복 소리의 이음매가 생기지 않는다."""
    n = len(x)
    m = n if circular else 1 << int(np.ceil(np.log2(n * 2)))
    X = np.fft.rfft(x, m)
    f = np.fft.rfftfreq(m, 1 / SR)
    H = np.ones_like(f)
    if hi is not None:
        H *= 1 / np.sqrt(1 + (f / hi) ** (2 * order))
    if lo is not None:
        with np.errstate(divide="ignore"):
            H *= 1 / np.sqrt(1 + (lo / np.maximum(f, 1e-3)) ** (2 * order))
    if peak is not None:  # (중심, 폭, 이득) 들
        for fc, bw, g in peak:
            H *= 1 + g * np.exp(-0.5 * ((f - fc) / bw) ** 2)
    y = np.fft.irfft(X * H, m)
    return y[:n]


def reverb(x, secs=2.5, mix=0.35, bright=5000, rng=None, circular=False, predelay=0.012):
    """잔향. circular=False면 꼬리 길이만큼 늘어난다."""
    rng = rng or np.random.default_rng(1)
    ni = n_of(secs)
    t = np.arange(ni) / SR
    ir = rng.standard_normal(ni) * np.exp(-t * 6.9 / secs)
    ir = spectrum_filter(ir, hi=bright, circular=False)
    ir[: n_of(predelay)] = 0
    ir /= np.sqrt(np.sum(ir ** 2)) + 1e-9
    if circular:
        n = len(x)
        irp = np.zeros(n)
        irp[: min(n, ni)] = ir[: min(n, ni)]
        wet = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(irp), n)
        return x * (1 - mix) + wet * mix * 2.2
    n = len(x) + ni
    m = 1 << int(np.ceil(np.log2(n)))
    wet = np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(ir, m), m)[:n]
    dry = np.zeros(n)
    dry[: len(x)] = x
    return dry * (1 - mix) + wet * mix * 2.2


def place(buf, sig, start, wrap=False, gain=1.0):
    i = int(round(start * SR))
    if wrap:
        idx = (np.arange(len(sig)) + i) % len(buf)
        np.add.at(buf, idx, sig * gain)
    else:
        if i >= len(buf):
            return
        end = min(len(buf), i + len(sig))
        buf[i:end] += sig[: end - i] * gain


def mix_len(*xs):
    n = max(len(x) for x in xs)
    out = np.zeros(n)
    for x in xs:
        out[: len(x)] += x
    return out


def trim_tail(x, thresh=1e-4):
    a = np.abs(x)
    idx = np.where(a > thresh * a.max())[0]
    return x[: idx[-1] + 1] if len(idx) else x


# 반복 소리의 목표 음량 (RMS dBFS). 곡마다 들쭉날쭉하던 크기를 맞춘다 (v11).
LOOP_LEVEL = {"BGM": -17.0, "Ambience": -20.0}


def level(x, target_db, ceiling=0.94):
    """RMS를 target_db에 맞추고, 넘치는 봉우리는 부드럽게 눌러 ceiling 아래로 둔다 (샘플마다라 반복 이음매가 그대로)."""
    x = np.asarray(x, float)
    r = np.sqrt(np.mean(x ** 2)) + 1e-12
    x = x * (10 ** (target_db / 20) / r)
    knee = ceiling * 0.8
    over = np.abs(x) > knee
    if np.any(over):
        a = np.abs(x[over])
        x[over] = np.sign(x[over]) * (knee + (ceiling - knee) * np.tanh((a - knee) / (ceiling - knee)))
    return x


def write(path, x, peak=0.89, rms_cap=None, loop=False, target_db=None):
    x = np.asarray(x, float)
    x = x - np.mean(x) if loop else x
    m = np.max(np.abs(x)) + 1e-12
    x = x / m * peak
    if rms_cap is not None:
        r = np.sqrt(np.mean(x ** 2))
        if r > rms_cap:
            x *= rms_cap / r
    if target_db is not None:
        x = level(x, target_db)
    if not loop:
        x = fade(x, 0.002, 0.03)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    print(f"  {os.path.relpath(path, ROOT)}  {len(x) / SR:5.1f}s")


# ─────────────────────────────────────────────
# 음색
# ─────────────────────────────────────────────

TONES = {
    #        떨림 속도, 떨림 깊이
    "clear": (0.0, 0.0),
    "cloudy": (1.6, 0.010),
    "wish": (4.5, 0.006),
    "open": (5.5, 0.008),
    "pain": (11.0, 0.022),
}


def resonance(f, d, tone="wish", a=0.25, r=0.6, bright=0.5, voices=3, rng=None, glide_to=None, cut=False):
    """공명어 한 소리: 겹친 사인 몇 개 + 결의 떨림. cut=True면 끝이 끊긴다(열림)."""
    rng = rng or np.random.default_rng(int(f * 10) % 9973)
    rate, depth = TONES[tone]
    n = n_of(d)
    out = np.zeros(n)
    partials = [(1, 1.0), (2, 0.45 * bright), (3, 0.22 * bright), (4, 0.10 * bright), (5, 0.05 * bright)]
    for v in range(voices):
        det = 1 + (v - (voices - 1) / 2) * 0.0035
        ph = rng.uniform(0, TAU)
        for k, amp in partials:
            out += amp * osc(f * k * det, d, rate * (1 + 0.1 * v), depth, ph,
                             None if glide_to is None else glide_to * k * det)
    out /= voices
    e = env_ar(n, a, 0.02 if cut else r)
    if cut:  # 열림: 끝 15%에서 뚝 끊어 짧게 떨리며 사라진다
        k = int(n * 0.85)
        e[k:] *= np.exp(-np.arange(n - k) / SR / 0.035)
    return out * e


def choir(freqs, d, a=1.0, r=1.5, voices=8, spread=0.006, tone="wish", bright=0.35, rng=None, lp=3500):
    """코러스: 같은 높이를 여러 목소리가 조금씩 다르게. freqs는 화음."""
    rng = rng or np.random.default_rng(7)
    n = n_of(d)
    out = np.zeros(n)
    rate, depth = TONES[tone]
    for f in freqs:
        for v in range(voices):
            det = 1 + rng.uniform(-spread, spread)
            vr = (rate or 0.3) * rng.uniform(0.7, 1.3)
            vd = (depth or 0.002) * rng.uniform(0.6, 1.4)
            ph = rng.uniform(0, TAU)
            for k, amp in ((1, 1.0), (2, 0.5 * bright), (3, 0.3 * bright), (4, 0.15 * bright)):
                out += amp * osc(f * k * det, d, vr, vd, ph + k)
    out /= max(1, len(freqs) * voices)
    out = spectrum_filter(out, hi=lp, circular=False)
    return out * env_ar(n, a, r)


def bell(f, d=3.0, decay=1.2, rng=None):
    n = n_of(d)
    out = np.zeros(n)
    for ratio, amp, dec in ((1, 1.0, 1.0), (2.756, 0.5, 0.55), (5.404, 0.25, 0.3), (8.933, 0.12, 0.18), (0.5, 0.25, 1.4)):
        out += amp * osc(f * ratio, d) * env_exp(n, decay * dec)
    return out * env_ar(n, 0.002, 0.1)


def keys(f, d=2.5, decay=1.1):
    """부드러운 건반 (전자 피아노 비슷하게)."""
    n = n_of(d)
    t = np.arange(n) / SR
    body = osc(f, d) + 0.25 * osc(2 * f, d) * np.exp(-t / (decay * 0.5)) + 0.06 * osc(3 * f, d) * np.exp(-t / 0.25)
    tine = 0.08 * osc(f * 7.01, d) * np.exp(-t / 0.05)
    return (body + tine) * env_exp(n, decay) * env_ar(n, 0.004, 0.15)


def pad(freqs, d, a=1.5, r=2.0, detune=0.003, lp=2400, rng=None):
    rng = rng or np.random.default_rng(3)
    n = n_of(d)
    out = np.zeros(n)
    for f in freqs:
        for s in (-1, 0, 1):
            ph = rng.uniform(0, TAU)
            fr = f * (1 + s * detune)
            out += osc(fr, d, 0.2, 0.0015, ph) + 0.35 * osc(2 * fr, d, 0.2, 0.0015, ph) + 0.12 * osc(3 * fr, d)
    out = spectrum_filter(out, hi=lp, circular=False)
    return out / (len(freqs) * 3) * env_ar(n, a, r)


def saw(f, d, partials=12):
    out = np.zeros(n_of(d))
    for k in range(1, partials + 1):
        if f * k > SR / 2.2:
            break
        out += osc(f * k, d) / k
    return out


def click(d=0.01, rng=None, lo=1500, hi=9000):
    rng = rng or np.random.default_rng(5)
    x = noise(d, rng) * env_exp(n_of(d), d / 4)
    return spectrum_filter(x, lo=lo, hi=hi, circular=False)


def thump(f=90, d=0.25, decay=0.07):
    n = n_of(d)
    t = np.arange(n) / SR
    fr = f * (1 + 1.5 * np.exp(-t / 0.015))
    return np.sin(TAU * np.cumsum(fr) / SR) * np.exp(-t / decay)


def formant_voice(pitches, durs, vowels, rng, buzz=False, breath=0.15):
    """사람 목소리 비슷한 것 (말소리 대신 쓰는 웅얼거림). 사인 합 + 모음 포먼트 강조."""
    V = {"a": (750, 1200, 2500), "o": (500, 850, 2400), "u": (350, 800, 2300), "e": (450, 1900, 2600),
         "i": (300, 2200, 2900), "eo": (600, 1000, 2500)}
    out = []
    for p, d, v in zip(pitches, durs, vowels):
        n = n_of(d)
        f0 = np.linspace(p, p * rng.uniform(0.9, 1.08), n)
        ph = TAU * np.cumsum(f0) / SR
        x = np.zeros(n)
        F = V[v]
        for k in range(1, 40):
            fk = p * k
            if fk > 5000:
                break
            g = sum(np.exp(-0.5 * ((fk - fc) / (90 + 0.06 * fc)) ** 2) * w for fc, w in zip(F, (1, 0.6, 0.25)))
            g += 0.02 / k
            x += g * np.sin(k * ph)
        if buzz:
            x = np.sign(x) * np.abs(x) ** 0.6
        x += breath * spectrum_filter(rng.standard_normal(n), lo=1500, hi=6000, circular=False) * 0.3
        out.append(x * env_ar(n, 0.03, 0.06))
    return np.concatenate(out)


def wood_tap(f=420, rng=None):
    d = 0.35
    n = n_of(d)
    x = sum(a * osc(f * r, d) * env_exp(n, dec) for r, a, dec in ((1, 1, 0.06), (2.3, 0.5, 0.03), (4.1, 0.3, 0.015)))
    c = click(0.012, rng, 800, 5000)
    x[: len(c)] += 0.4 * c
    return x


def glass(f=2100, rng=None):
    d = 1.4
    n = n_of(d)
    x = sum(a * osc(f * r, d) * env_exp(n, dec) for r, a, dec in ((1, 1, 0.45), (2.32, 0.5, 0.25), (3.97, 0.3, 0.12)))
    c = click(0.004, rng, 3000, 12000)
    x[: len(c)] += 0.6 * c
    return x


# ─────────────────────────────────────────────
# 효과음
# ─────────────────────────────────────────────

def sfx_all():
    R = lambda s: np.random.default_rng(s)
    S = {}

    # ── 공명어: 에코 ──
    S["echo_soft"] = reverb(resonance(330, 1.6, "wish", a=0.4, r=0.9), 2.2, 0.35)
    S["echo_pity"] = reverb(mix_len(resonance(196, 2.4, "wish", a=0.5, r=1.2, glide_to=185),
                                    0.7 * resonance(247, 2.4, "wish", a=0.6, r=1.2, glide_to=233)), 3.0, 0.4)
    S["echo_curious"] = reverb(resonance(300, 1.7, "open", a=0.15, r=0.5, glide_to=450), 2.2, 0.35)
    S["echo_confused"] = reverb(mix_len(resonance(300, 1.9, "cloudy", a=0.2, r=0.7),
                                        resonance(317, 1.9, "cloudy", a=0.3, r=0.7, glide_to=290)), 2.2, 0.35)
    S["echo_ack"] = reverb(np.concatenate([resonance(440, 0.22, "clear", a=0.01, r=0.08),
                                           resonance(660, 0.4, "clear", a=0.01, r=0.25)]), 1.6, 0.3)
    wary = resonance(150, 2.2, "cloudy", a=0.3, r=0.8, bright=0.8)
    wary *= 0.6 + 0.4 * np.sin(TAU * 3 * np.arange(len(wary)) / SR) ** 2
    S["echo_wary"] = reverb(wary, 2.5, 0.35)
    S["echo_single_voice"] = reverb(resonance(392, 3.0, "clear", a=0.6, r=1.2, voices=1, bright=0.3), 3.5, 0.4)
    sil = resonance(349, 1.3, "wish", a=0.5, r=0.01)
    S["echo_silence"] = mix_len(np.concatenate([sil, np.zeros(n_of(0.6))]), 0.05 * reverb(sil, 1.0, 1.0))
    one = resonance(330, 0.7, "wish", a=0.05, r=0.4)
    eb = np.zeros(n_of(3.0))
    for i, g in enumerate((1, 0.55, 0.3)):
        place(eb, one, i * 0.75, gain=g)
    S["echo_says_echo"] = reverb(eb, 2.5, 0.4)
    S["echo_same_silence_pain"] = reverb(mix_len(resonance(311, 2.0, "pain", a=0.05, r=0.6),
                                                 0.8 * resonance(330, 2.0, "pain", a=0.05, r=0.6)), 2.0, 0.3)
    S["echo_relief"] = reverb(mix_len(resonance(523, 2.2, "wish", a=0.2, r=1.0, glide_to=392),
                                      0.6 * resonance(784, 2.2, "wish", a=0.4, r=1.0, glide_to=587)), 3.0, 0.4)
    S["echo_question_lonely"] = reverb(mix_len(resonance(262, 2.4, "open", a=0.3, glide_to=349, cut=True),
                                               0.5 * resonance(196, 2.4, "open", a=0.4, cut=True)), 2.8, 0.4)
    ls = resonance(110, 4.0, "cloudy", a=1.5, r=2.0, bright=0.2)
    S["echo_long_silence"] = reverb(ls * 0.5, 3.0, 0.5)

    # ── 공명어: 코러스 ──
    S["chorus_far"] = reverb(spectrum_filter(choir([midi(50), midi(57), midi(62)], 5.0, a=1.6, r=2.0, voices=7), hi=900, circular=False), 4.5, 0.6)
    ph = np.zeros(n_of(4.5))
    for i, m in enumerate((62, 65, 69, 67)):
        place(ph, choir([midi(m), midi(m - 12)], 1.4, a=0.25, r=0.6, voices=6, rng=R(10 + i)), i * 0.85)
    S["chorus_phrase"] = reverb(ph, 3.5, 0.5)
    S["chorus_message_wish"] = reverb(choir([midi(57), midi(64), midi(69), midi(73)], 5.0, a=1.2, r=2.0, voices=8, tone="wish"), 4.0, 0.5)
    S["chorus_harmony"] = reverb(mix_len(choir([midi(50), midi(57), midi(62), midi(66), midi(69), midi(76)], 7.0, a=2.5, r=2.5, voices=8, tone="clear", bright=0.5),
                                         0.5 * bell(midi(81), 6.0, 2.0)), 5.0, 0.55)
    S["chorus_plus_haewon_tone"] = reverb(mix_len(choir([midi(45), midi(52)], 5.0, a=1.2, r=1.5, voices=8),
                                                  np.concatenate([np.zeros(n_of(1.8)), 0.5 * resonance(220, 3.2, "clear", a=0.8, r=1.0, voices=1, bright=0.25)])), 3.5, 0.45)

    # ── 정우 ──
    t2 = T(3.0)
    two = np.sin(TAU * 110 * t2) + 0.55 * np.sin(TAU * np.cumsum(np.linspace(880, 990, len(t2))) / SR) + 0.3 * np.sin(TAU * 220 * t2)
    S["jungwoo_two_tone"] = reverb(two * env_ar(len(t2), 0.4, 0.8), 2.5, 0.35)
    S["jungwoo_chord"] = reverb(mix_len(resonance(147, 3.0, "cloudy", a=0.5, r=1.0), 0.7 * resonance(185, 3.0, "cloudy", a=0.6, r=1.0),
                                        0.6 * resonance(220, 3.0, "cloudy", a=0.7, r=1.0)), 3.0, 0.4)
    vl = formant_voice([118, 112, 105], [0.9, 0.8, 1.1], ["o", "a", "u"], R(21))
    S["jungwoo_voice_layer"] = reverb(mix_len(spectrum_filter(vl, hi=1800, circular=False), 0.6 * resonance(236, 3.0, "cloudy", a=0.6, r=0.8)), 2.5, 0.35)

    # ── 사람 소리, 기계 ──
    vs = formant_voice([180, 200, 170, 190, 160], [0.4, 0.5, 0.35, 0.6, 0.5], ["a", "eo", "o", "e", "u"], R(22))
    S["voice_as_sound"] = reverb(spectrum_filter(vs, hi=900, circular=False), 2.0, 0.45)
    bb = formant_voice([110, 110, 98, 131, 110, 110], [0.35, 0.3, 0.45, 0.3, 0.4, 0.5], ["a", "eo", "u", "i", "o", "a"], R(23), buzz=True, breath=0.0)
    bb = np.round(bb * 10) / 10  # 거친 디지털
    bb *= np.where((np.arange(len(bb)) // n_of(0.07)) % 5 == 4, 0.15, 1.0)
    S["babel_voice"] = reverb(spectrum_filter(bb, lo=200, hi=3500, circular=False), 0.6, 0.15)
    lw = formant_voice([105, 98, 92], [0.45, 0.4, 0.8], ["o", "a", "eo"], R(24))
    lw = spectrum_filter(lw, lo=250, hi=2800, circular=False)
    S["last_speaker_word"] = lw + 0.04 * spectrum_filter(noise(len(lw) / SR, R(25)), lo=2000, hi=8000, circular=False)

    rc = np.zeros(n_of(0.25))
    place(rc, click(0.012, R(30), 1200, 7000), 0.0)
    place(rc, 0.5 * thump(160, 0.08, 0.02), 0.0)
    place(rc, 0.6 * click(0.01, R(31), 2000, 8000), 0.07)
    S["recorder_click"] = rc
    st = spectrum_filter(noise(2.2, R(32)), lo=300, hi=3200, circular=False)
    crackle = np.zeros_like(st)
    idx = R(33).integers(0, len(st), 90)
    crackle[idx] = R(34).uniform(-4, 4, 90)
    flutter = 0.6 + 0.4 * np.sin(TAU * 7 * np.arange(len(st)) / SR) * np.sin(TAU * 0.7 * np.arange(len(st)) / SR)
    S["radio_static"] = (st * flutter + crackle) * env_ar(len(st), 0.05, 0.3)

    pb = np.zeros(n_of(1.3))
    for k in range(2):
        b = saw(150, 0.4, 6) * (0.7 + 0.3 * np.sign(np.sin(TAU * 30 * T(0.4))))
        place(pb, spectrum_filter(b, hi=600, circular=False) * env_ar(len(b), 0.01, 0.02), k * 0.65)
    S["phone_buzz"] = pb
    ring = np.zeros(n_of(6.0))
    for k in range(2):
        tr = T(2.0)
        r_ = (np.sin(TAU * 440 * tr) + np.sin(TAU * 480 * tr)) * (0.5 + 0.5 * np.sign(np.sin(TAU * 20 * tr)))
        place(ring, spectrum_filter(r_, hi=3000, circular=False) * env_ar(len(tr), 0.01, 0.02), k * 3.0)
    S["phone_ringing_long"] = ring
    ce = np.zeros(n_of(1.2))
    for k in range(3):
        place(ce, np.sin(TAU * 425 * T(0.18)) * env_ar(n_of(0.18), 0.005, 0.01), k * 0.36)
    S["call_end"] = ce

    ft = np.zeros(n_of(3.0))
    for k, at in enumerate((0.0, 0.8, 1.7, 1.95, 2.2)):
        place(ft, wood_tap(380 if k < 2 else 420, R(40 + k)), at, gain=1.0 if k < 2 else 0.8)
    S["father_table_tap"] = reverb(ft, 0.6, 0.15)
    gt = np.zeros(n_of(2.4))
    for k in range(3):
        place(gt, glass(2100 * (1 + 0.01 * k), R(50 + k)), k * 0.45)
    S["glass_tap_3"] = reverb(gt, 1.2, 0.25)

    ap = np.zeros(n_of(4.0))
    rng = R(60)
    for _ in range(420):
        at = rng.beta(2, 3) * 3.6
        c = click(rng.uniform(0.006, 0.014), np.random.default_rng(rng.integers(1 << 30)), rng.uniform(800, 1500), rng.uniform(3500, 7000))
        place(ap, c, at, gain=rng.uniform(0.3, 1.0))
    S["applause"] = reverb(ap, 1.4, 0.3)

    sk = mix_len(thump(55, 3.0, 0.9) * 1.5, spectrum_filter(noise(2.5, R(61)), hi=2500, circular=False) * env_exp(n_of(2.5), 0.5))
    S["strike"] = reverb(sk, 3.5, 0.4)
    wd = spectrum_filter(noise(4.5, R(62)), lo=120, hi=1200, circular=False)
    gust = 0.4 + 0.6 * np.sin(np.linspace(0, np.pi, len(wd))) ** 2 * (0.75 + 0.25 * np.sin(TAU * 0.9 * np.arange(len(wd)) / SR))
    S["wind_strong"] = wd * gust

    lh = np.zeros(n_of(5.0))
    for k in range(3):
        place(lh, bell(midi(69), 2.5, 1.0), k * 1.0, gain=0.8)
    S["lighthouse_3"] = reverb(lh, 3.0, 0.45)

    lone = resonance(262, 0.9, "open", a=0.1, r=0.4, glide_to=294)
    le = np.zeros(n_of(4.5))
    for i in range(5):
        place(le, spectrum_filter(lone, hi=4000 - 600 * i, circular=False), i * 0.6, gain=0.9 ** (i * 2))
    S["lonely_word_echo"] = reverb(le, 3.0, 0.45)
    lr = np.zeros(n_of(6.5))
    for i, at in enumerate((0.0, 1.3, 2.1, 3.4, 4.6)):
        place(lr, spectrum_filter(lone, hi=1500, circular=False), at, gain=0.5 * (0.85 ** i))
    S["lonely_word_repeat"] = reverb(lr, 4.0, 0.6)
    S["lonely_then_harmony"] = mix_len(S["lonely_word_echo"][: n_of(3.0)],
                                       np.concatenate([np.zeros(n_of(2.4)), S["chorus_harmony"]]) * 0.9)
    diss = mix_len(*[resonance(f, 1.5, "pain", a=0.02, r=0.5, bright=1.0) for f in (277, 294, 311, 330)])
    S["dissonance"] = reverb(diss, 1.5, 0.25)

    # ── UI·퍼즐·연출 ──
    S["ui_click"] = mix_len(0.6 * click(0.006, R(70), 2500, 9000), 0.35 * np.sin(TAU * 1250 * T(0.06)) * env_exp(n_of(0.06), 0.015))
    S["glyph_select"] = reverb(resonance(660, 0.35, "clear", a=0.005, r=0.25, voices=1), 0.8, 0.25)
    S["glyph_deselect"] = reverb(resonance(495, 0.3, "clear", a=0.005, r=0.2, voices=1), 0.8, 0.2)
    po = mix_len(choir([midi(74), midi(81)], 1.2, a=0.5, r=0.6, voices=5), 0.4 * spectrum_filter(noise(1.0, R(71)), lo=3000, hi=9000, circular=False) * env_ar(n_of(1.0), 0.6, 0.4))
    S["puzzle_open"] = reverb(po, 2.0, 0.4)
    ps = resonance(392, 0.7, "wish", a=0.05, r=0.4, glide_to=523)
    S["puzzle_send"] = reverb(ps, 1.6, 0.35)
    sv = np.zeros(n_of(1.6))
    for i, m in enumerate((74, 78, 81, 86)):
        place(sv, bell(midi(m), 1.4, 0.7), i * 0.09, gain=0.7)
    S["puzzle_solve"] = reverb(sv, 2.0, 0.35)
    S["puzzle_wrong"] = reverb(mix_len(resonance(233, 0.5, "pain", a=0.01, r=0.3), resonance(247, 0.5, "pain", a=0.01, r=0.3)), 0.8, 0.2)
    wl = np.zeros(n_of(1.6))
    for i, m in enumerate((81, 86, 93)):
        place(wl, bell(midi(m), 1.2, 0.6), i * 0.13, gain=0.5)
    S["word_learned"] = reverb(wl, 2.0, 0.4)
    sd = np.zeros(n_of(0.9))
    place(sd, keys(midi(76), 0.6, 0.3), 0)
    place(sd, keys(midi(83), 0.7, 0.35), 0.12)
    S["save_done"] = reverb(sd, 1.0, 0.25)
    S["timer_tick"] = wood_tap(1200, R(72))[: n_of(0.15)]
    S["title_card"] = reverb(mix_len(bell(midi(50), 4.0, 2.2), 0.6 * choir([midi(38), midi(45)], 4.0, a=0.5, r=2.0, voices=6)), 4.0, 0.5)
    S["rhythm_long"] = resonance(330, 0.7, "clear", a=0.03, r=0.25, voices=2)
    S["rhythm_short"] = resonance(330, 0.18, "clear", a=0.01, r=0.08, voices=2)

    cn = mix_len(spectrum_filter(noise(2.0, R(73)), lo=400, hi=6000, circular=False) * np.linspace(0, 1, n_of(2.0)) ** 2 * env_ar(n_of(2.0), 0.01, 0.3),
                 choir([midi(62), midi(69), midi(74)], 2.2, a=1.4, r=0.6, voices=6) * 1.3)
    S["connect"] = reverb(cn, 2.5, 0.4)
    dn = spectrum_filter(noise(1.6, R(74)), lo=200, hi=9000, circular=False) * env_exp(n_of(1.6), 0.35)
    S["disconnect"] = reverb(mix_len(dn, 0.5 * np.sin(TAU * 3520 * T(1.6)) * env_exp(n_of(1.6), 0.6)), 1.5, 0.3)
    rb = spectrum_filter(noise(1.8, R(75)), hi=90, circular=False, order=4) * 6 + thump(45, 1.8, 0.6)
    S["rumble"] = rb * env_ar(len(rb), 0.03, 0.8)
    cd = np.zeros(n_of(1.4))
    for i in range(4):
        place(cd, resonance(220 * 2 ** (i / 12), 0.25, "clear", a=0.005, r=0.15, voices=1, bright=0.9), i * 0.28)
    S["countdown"] = reverb(cd, 1.0, 0.2)
    S["clock_strike"] = reverb(mix_len(bell(midi(43), 4.0, 2.5), 0.5 * bell(midi(55), 3.0, 1.5)), 3.0, 0.4)
    fl = np.zeros(n_of(1.4))
    for i in range(3):
        place(fl, click(0.008, R(76 + i), 1500, 6000), i * 0.42)
        place(fl, 0.5 * click(0.006, R(80 + i), 2000, 7000), i * 0.42 + 0.12)
    S["flashlight_click"] = fl
    tl = np.zeros(n_of(3.6))
    for i in range(2):
        place(tl, choir([midi(57), midi(64)], 1.1, a=0.15, r=0.3, voices=6, tone="clear", rng=R(90 + i)), i * 1.4)
    S["tone_two_long"] = reverb(tl, 3.0, 0.5)
    ts = np.zeros(n_of(2.4))
    for i in range(3):
        place(ts, choir([midi(64), midi(69)], 0.28, a=0.02, r=0.12, voices=6, tone="clear", rng=R(95 + i)), i * 0.38)
    S["tone_three_short"] = reverb(ts, 3.0, 0.5)
    hs = mix_len(resonance(262, 1.4, "wish", a=0.3, r=0.2, glide_to=330), np.concatenate([np.zeros(n_of(1.2)), choir([midi(60), midi(64), midi(67), midi(71), midi(74)], 3.5, a=0.4, r=2.0, voices=7, tone="wish")]))
    S["harmony_sent"] = reverb(hs, 3.5, 0.5)
    bo = mix_len(resonance(330, 0.5, "clear", a=0.005, r=0.3, glide_to=250), resonance(440, 0.5, "clear", a=0.005, r=0.3, glide_to=520))
    S["rim_bounce"] = reverb(mix_len(bo, 0.6 * thump(200, 0.2, 0.05)), 1.0, 0.25)
    gl = np.zeros(n_of(1.0))
    for i, m in enumerate((88, 84, 91)):
        place(gl, np.sin(TAU * midi(m) * T(0.25)) * env_exp(n_of(0.25), 0.06), i * 0.07, gain=0.5)
    S["glyph_log"] = reverb(gl, 1.0, 0.3)
    pg = spectrum_filter(noise(0.7, R(100)), lo=1500, hi=8000, circular=False) * (env_exp(n_of(0.7), 0.15) + 0.6 * np.roll(env_exp(n_of(0.7), 0.08), n_of(0.25)))
    S["page"] = pg
    pn = spectrum_filter(noise(1.4, R(101)), lo=2500, hi=9000, circular=False)
    pn *= (np.abs(np.sin(TAU * 6.5 * np.arange(len(pn)) / SR)) ** 3) * env_ar(len(pn), 0.05, 0.2)
    S["pen"] = pn
    sh = np.zeros(n_of(2.0))
    rng = R(102)
    for _ in range(26):
        place(sh, 0.4 * np.sin(TAU * rng.uniform(2500, 6000) * T(0.3)) * env_exp(n_of(0.3), 0.05), rng.uniform(0, 1.6))
    S["glyph_shimmer"] = reverb(sh, 1.5, 0.4)
    S["shimmer"] = reverb(sh * 0.7, 2.0, 0.5)
    tc = resonance(392, 1.8, "clear", a=0.05, r=0.6)
    k = int(len(tc) * 0.35)
    tc[k:] = resonance(392, (len(tc) - k) / SR, "cloudy", a=0.01, r=0.6, glide_to=370)[: len(tc) - k]
    S["tone_cloudy"] = reverb(tc, 1.8, 0.35)
    S["fade_down"] = reverb(choir([midi(62), midi(69)], 3.0, a=0.2, r=2.5, voices=6, tone="cloudy") * np.linspace(1, 0.2, n_of(3.0)), 3.0, 0.5)
    dr = np.sin(TAU * np.cumsum(np.linspace(1400, 2600, n_of(0.12))) / SR) * env_exp(n_of(0.12), 0.03)
    S["drip"] = reverb(dr, 1.2, 0.35)
    return S


# ─────────────────────────────────────────────
# 반복 소리 (환경음, 자아 드론)
# ─────────────────────────────────────────────

def loop_noise(L, rng, lo=None, hi=None, order=2, peak=None):
    return spectrum_filter(rng.standard_normal(n_of(L)), lo=lo, hi=hi, order=order, circular=True, peak=peak)


def lfo(L, rate_cycles, phase=0.0):
    """길이 L 안에 정수 번 도는 느린 변화 (이음매 없음)."""
    n = n_of(L)
    return np.sin(TAU * rate_cycles * np.arange(n) / n + phase)


def amb_all():
    A = {}
    L = 40.0
    n = n_of(L)
    R = lambda s: np.random.default_rng(s)

    # 바다: 파도(느린 부풂) + 바람
    waves = np.zeros(n)
    rng = R(200)
    for i in range(14):
        wv = loop_noise(L, R(210 + i), lo=80, hi=rng.uniform(900, 1800))
        env = np.clip(lfo(L, rng.integers(5, 11), rng.uniform(0, TAU)), 0, None) ** 2.5
        waves += wv * env
    wind = loop_noise(L, R(201), lo=200, hi=900) * (0.5 + 0.25 * lfo(L, 3) + 0.15 * lfo(L, 7, 1.0))
    A["amb_sea"] = waves + 0.5 * wind

    # 기지 안: 환기 웅웅거림 + 멀리 바다
    hum = sum(np.sin(TAU * f * np.arange(n) / SR) * a for f, a in ((60, 1), (120, 0.5), (180, 0.15)))
    air = loop_noise(L, R(220), lo=100, hi=700)
    far = loop_noise(L, R(221), lo=60, hi=300) * (0.6 + 0.4 * np.clip(lfo(L, 6), 0, None))
    A["amb_station"] = 0.10 * hum + 1.0 * air + 0.8 * far

    # 공명실: 전기 웅웅 + 아주 작은 코러스 숨
    buzz = sum(np.sin(TAU * f * np.arange(n) / SR + p) * a for f, a, p in ((50, 1, 0), (100, 0.6, 1), (150, 0.3, 2), (200, 0.15, 3)))
    breath = np.zeros(n)
    for i, m in enumerate((50, 57, 62)):
        f = midi(m)
        breath += np.sin(TAU * f * np.arange(n) / SR * (1 + 0.002 * lfo(L, 2 + i))) * (0.5 + 0.5 * lfo(L, 3 + i, i))
    A["amb_resonance"] = 0.25 * buzz + 0.4 * loop_noise(L, R(230), lo=150, hi=1200) + 0.25 * breath

    # 코러스 기억: 물속. 낮게 걸러진 웅웅거림과 먼 화음
    under = loop_noise(L, R(240), hi=350, order=3) * (0.7 + 0.3 * lfo(L, 4))
    deep = np.zeros(n)
    for i, m in enumerate((38, 45, 50, 57, 64)):
        deep += np.sin(TAU * midi(m) * np.arange(n) / SR) * (0.4 + 0.6 * np.clip(lfo(L, 2 + i, i * 1.3), 0, None)) / (1 + i * 0.3)
    bubbles = np.zeros(n)
    rng = R(241)
    for _ in range(60):
        f0 = rng.uniform(500, 1500)
        b = np.sin(TAU * np.cumsum(np.linspace(f0, f0 * 1.6, n_of(0.05))) / SR) * env_exp(n_of(0.05), 0.012)
        place(bubbles, b, rng.uniform(0, L), wrap=True, gain=rng.uniform(0.1, 0.4))
    A["amb_chorus"] = reverb(under + 0.5 * deep + 0.3 * bubbles, 4.0, 0.5, circular=True, bright=1500)

    # 헬기
    tt = np.arange(n) / SR
    rotor = np.abs(np.sin(TAU * 11 * tt)) ** 8  # 11Hz 블레이드
    body = loop_noise(L, R(250), lo=60, hi=900)
    A["amb_helicopter"] = body * (0.35 + rotor) + 0.4 * np.sin(TAU * 44 * tt)

    # 요양원: 조용한 방 + 시계 + 먼 바다
    room = loop_noise(L, R(260), lo=100, hi=500) * 0.5
    clock = np.zeros(n)
    for i in range(int(L)):
        place(clock, wood_tap(1800 if i % 2 else 1600, R(300 + i))[: n_of(0.08)] * 0.4, i + 0.5, wrap=True)
    A["amb_room"] = room + clock + 0.5 * loop_noise(L, R(261), lo=60, hi=260) * (0.6 + 0.4 * np.clip(lfo(L, 5), 0, None))

    # 자아 드론: 자아가 낮을수록 커진다
    Ld = 24.0
    nd = n_of(Ld)
    dr = np.zeros(nd)
    for i, (m, a) in enumerate(((50, 1.0), (57, 0.7), (62, 0.6), (63, 0.25), (69, 0.35))):
        f = midi(m)
        for v in range(5):
            det = 1 + (v - 2) * 0.0025
            dr += a * np.sin(TAU * f * det * np.arange(nd) / SR + v) * (0.6 + 0.4 * lfo(Ld, 1 + (i + v) % 3, v))
    A["ego_drone"] = reverb(dr, 3.0, 0.5, circular=True, bright=2500)
    return A


# ─────────────────────────────────────────────
# 음악 (모두 원형 합성이라 끊김 없이 반복)
# ─────────────────────────────────────────────

def chord(root, kind):
    shapes = {"m9": (0, 7, 10, 14, 15), "maj7": (0, 7, 11, 16), "m7": (0, 7, 10, 15), "sus": (0, 7, 12, 17),
              "maj9": (0, 7, 11, 14, 16), "add9": (0, 7, 14, 16), "m": (0, 7, 12, 15), "maj": (0, 7, 12, 16)}
    return [midi(root + s) for s in shapes[kind]]


def render_loop(L, events, rev=3.5, mix=0.4, bright=4000):
    """events: (시작 초, 신호, 이득). 끝을 넘는 꼬리는 앞으로 감는다."""
    buf = np.zeros(n_of(L))
    for at, sig, g in events:
        place(buf, sig, at % L, wrap=True, gain=g)
    return reverb(buf, rev, mix, circular=True, bright=bright)


def lighthouse_motif(at, base, timbre="bell"):
    """두 번 길게, 세 번 짧게."""
    ev = []
    for i in range(2):
        s = bell(base, 3.0, 1.4) if timbre == "bell" else keys(base, 2.2, 1.0)
        ev.append((at + i * 1.2, s, 0.35))
    for i in range(3):
        s = bell(base * 1.5, 1.5, 0.5) if timbre == "bell" else keys(base * 1.5, 1.2, 0.4)
        ev.append((at + 2.8 + i * 0.32, s, 0.22))
    return ev


def bgm_all():
    B = {}
    R = lambda s: np.random.default_rng(s)

    # 시작 화면: 느린 패드, 16초마다 등대 리듬
    L = 64.0
    prog = [(50, "m9"), (46, "maj7"), (43, "m9"), (45, "sus")] * 2
    ev = []
    for i, (r, k) in enumerate(prog):
        ev.append((i * 8, pad(chord(r, k), 10.5, a=2.5, r=3.0), 0.9))
        ev.append((i * 8, pad([midi(r - 12)], 10.0, a=2.0, r=3.0, lp=400), 0.6))
    for at in (4, 36):
        ev += lighthouse_motif(at, midi(69))
    B["bgm_title"] = render_loop(L, ev, 4.5, 0.45)

    # 일상: 부드러운 건반, 드문드문
    L = 64.0
    prog = [(53, "maj7"), (57, "m7"), (50, "m7"), (46, "maj7")]
    ev = []
    rng = R(400)
    for bar in range(16):
        r, k = prog[bar % 4]
        notes = chord(r, k)
        ev.append((bar * 4, pad(notes, 5.5, a=1.2, r=1.5, lp=1500), 0.35))
        ev.append((bar * 4, keys(midi(r - 12), 3.5, 1.4), 0.45))
        for step in range(8):
            if rng.random() < (0.55 if step % 2 == 0 else 0.25):
                f = notes[rng.integers(1, len(notes))] * (2 if rng.random() < 0.4 else 1)
                ev.append((bar * 4 + step * 0.5 + rng.uniform(0, 0.02), keys(f, 2.2, 0.9), rng.uniform(0.18, 0.3)))
    B["bgm_daily"] = render_loop(L, ev, 2.5, 0.3)

    # 공명: 낮은 지속음 위에 공명어 소리가 떠다닌다
    L = 48.0
    ev = [(0, pad([midi(38), midi(45)], L + 4, a=0.01, r=0.01, lp=600), 0.8)]
    rng = R(410)
    for i in range(14):
        m = rng.choice([62, 64, 65, 69, 72, 74, 76])
        tone = rng.choice(["wish", "clear", "cloudy", "open"])
        d = rng.uniform(1.8, 3.5)
        ev.append((rng.uniform(0, L), resonance(midi(m), d, tone, a=0.6, r=1.2, rng=R(420 + i)), 0.3))
    for at in (6, 30):
        ev += lighthouse_motif(at, midi(74))
    B["bgm_resonance"] = render_loop(L, ev, 5.0, 0.55, bright=3000)

    # 기억: 물속 합창
    L = 56.0
    prog = [(51, "m"), (47, "maj"), (54, "maj"), (49, "sus")]
    ev = []
    for i in range(8):
        r, k = prog[i % 4]
        ev.append((i * 7, choir(chord(r, k), 9.5, a=2.5, r=3.0, voices=6, tone="cloudy", rng=R(430 + i), lp=1400), 0.9))
    for at in (10, 38):
        ev.append((at, bell(midi(75), 4.0, 2.0), 0.25))
    B["bgm_memory"] = spectrum_filter(render_loop(L, ev, 5.0, 0.6, bright=1800), hi=1600, circular=True)

    # 긴장: 심장 박동 같은 낮은 맥, 되풀이 음형
    L = 48.0
    bpm = 72
    beat = 60 / bpm
    ev = []
    nb = int(round(L / beat))
    beat = L / nb
    for b in range(nb):
        ev.append((b * beat, thump(52, 0.6, 0.18), 1.0))
        ev.append((b * beat + 0.22, thump(48, 0.5, 0.14), 0.55))
    ost = [48, 51, 55, 56]
    for e in range(nb * 2):
        f = midi(ost[e % 4] + (12 if (e // 8) % 4 == 3 else 0))
        s = spectrum_filter(saw(f, 0.45, 10), hi=900, circular=False) * env_ar(n_of(0.45), 0.005, 0.25)
        ev.append((e * beat / 2, s, 0.18))
    for i, (r, k) in enumerate([(48, "m"), (48, "m"), (44, "maj"), (49, "maj")]):
        ev.append((i * L / 4, pad(chord(r, k), L / 4 + 2, a=2.0, r=2.0, lp=1200), 0.5))
    B["bgm_tension"] = render_loop(L, ev, 2.0, 0.3)

    # 엔딩: 따뜻하고 조금 쓸쓸하게. 마지막에 등대 리듬
    L = 64.0
    prog = [(52, "m7"), (48, "maj7"), (55, "maj"), (50, "add9")]
    ev = []
    melody = [71, 69, 67, 69, 71, 74, 72, 71]
    for bar in range(8):
        r, k = prog[bar % 4]
        ev.append((bar * 8, pad(chord(r, k), 10.0, a=2.0, r=3.0, lp=1800), 0.55))
        for j, f in enumerate(chord(r, k)):
            ev.append((bar * 8 + j * 0.35, keys(f * 2, 4.0, 2.0), 0.18))
        ev.append((bar * 8 + 4, keys(midi(melody[bar]), 3.5, 1.6), 0.32))
    ev += lighthouse_motif(52, midi(67), "keys")
    B["bgm_ending"] = render_loop(L, ev, 3.5, 0.4)

    # 어울림: 서로 다른 두 소리가 하나의 화음으로 피어난다
    L = 48.0
    ev = []
    for i in range(4):
        at = i * 12
        ev.append((at, resonance(midi(62), 5.0, "wish", a=1.0, r=1.5, rng=R(450 + i)), 0.45))
        ev.append((at + 1.5, resonance(midi(66), 5.0, "wish", a=1.0, r=1.5, rng=R(460 + i)), 0.45))
        ev.append((at + 3.0, choir([midi(50), midi(57), midi(62), midi(66), midi(69), midi(73)], 11.0, a=3.0, r=3.5, voices=7, tone="clear", rng=R(470 + i)), 0.8))
        ev.append((at + 6.0, bell(midi(78 + (i % 2) * 3), 4.0, 2.0), 0.2))
    B["bgm_harmony"] = render_loop(L, ev, 5.0, 0.55)
    return B


def main():
    which = set(sys.argv[1:]) or {"sfx", "amb", "bgm"}  # "level": 음량만 맞추기
    if "sfx" in which:
        print("효과음")
        for k, x in sfx_all().items():
            write(os.path.join(OUT, "SFX", k + ".wav"), trim_tail(x), peak=0.85)
    if "amb" in which:
        print("환경음")
        for k, x in amb_all().items():
            write(os.path.join(OUT, "Ambience", k + ".wav"), x, peak=0.7, loop=True, target_db=LOOP_LEVEL["Ambience"])
    if "bgm" in which:
        print("음악")
        for k, x in bgm_all().items():
            write(os.path.join(OUT, "BGM", k + ".wav"), x, peak=0.8, loop=True, target_db=LOOP_LEVEL["BGM"])
    if "level" in which:
        # 다시 만들지 않고 이미 있는 음악·환경음 파일의 음량만 맞춘다
        print("음량 맞추기")
        for folder, db in LOOP_LEVEL.items():
            for name in sorted(os.listdir(os.path.join(OUT, folder))):
                if not name.endswith(".wav"):
                    continue
                path = os.path.join(OUT, folder, name)
                with wave.open(path, "rb") as w:
                    data = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(float) / 32768
                write(path, data, peak=np.max(np.abs(data)), loop=True, target_db=db)


if __name__ == "__main__":
    main()
