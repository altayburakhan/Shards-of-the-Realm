"""Lanetli Şövalye'nin sesleri: CC0 kaynaklardan (artisticdude, "RPG Sound Pack", opengameart.org/content/rpg-sound-pack)
saf Python ile işlenip birleştirilir. Bağımlılık yok (numpy/ffmpeg gerekmez).

Kullanım: python3 knight_voice.py "<RPG Sound Pack klasörü>" "<Assets/_Project/Audio/Sfx>"

Tını:
  - Hasar (KnightHurt): zırh şıngırtısı + miğfer içinden boğuk, derin inleme (ses kalınlaştırılır, alçak geçiren süzgeç,
    kısa geri beslemeli gecikme ile miğferin oyuk, metalik tınısı).
  - Kılıç (KnightSwing): ağır, kalınlaştırılmış savurma + arkasında metalik çınlama.
  - Yankı, hayalet, kılıç yağmuru, zincir, öfke, ölüm: aynı malzemeden, yankılı ve kalın.
Çıktı: 44.1 kHz, tek kanal, 16 bit WAV; her ses kimliği için bir klasör (AudioBuilder klasör adını SfxId sayar).
"""
import math
import os
import struct
import sys
import wave

RATE = 44100


def load(path):
    """WAV'ı tek kanal, -1..1 float liste ve RATE örnekleme hızında okur (16/24 bit)."""
    w = wave.open(path)
    channels, width, rate, frames = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
    raw = w.readframes(frames)
    w.close()
    samples = []
    step = width * channels
    scale = float(1 << (8 * width - 1))
    for i in range(0, len(raw) - step + 1, step):
        total = 0.0
        for c in range(channels):
            chunk = raw[i + c * width:i + (c + 1) * width]
            if width == 2:
                value = struct.unpack('<h', chunk)[0]
            elif width == 3:
                value = int.from_bytes(chunk, 'little', signed=True)
            else:
                value = chunk[0] - 128
            total += value / scale
        samples.append(total / channels)
    return speed(samples, rate / RATE) if rate != RATE else samples


def speed(samples, factor):
    """Hız/perde değişimi (factor < 1: yavaş ve kalın), doğrusal ara değer."""
    if factor == 1.0 or not samples:
        return list(samples)
    length = int(len(samples) / factor)
    out = []
    for i in range(length):
        pos = i * factor
        j = int(pos)
        frac = pos - j
        a = samples[j]
        b = samples[j + 1] if j + 1 < len(samples) else a
        out.append(a + (b - a) * frac)
    return out


def lowpass(samples, cutoff):
    """Tek kutuplu alçak geçiren süzgeç (boğukluk)."""
    rc = 1.0 / (2 * math.pi * cutoff)
    dt = 1.0 / RATE
    alpha = dt / (rc + dt)
    out = []
    y = 0.0
    for x in samples:
        y += alpha * (x - y)
        out.append(y)
    return out


def highpass(samples, cutoff):
    low = lowpass(samples, cutoff)
    return [x - l for x, l in zip(samples, low)]


def comb(samples, delay_ms, feedback, mix):
    """Kısa geri beslemeli gecikme: miğfer/zırh içinin oyuk, metalik tınısı."""
    d = max(1, int(RATE * delay_ms / 1000))
    buf = [0.0] * d
    out = []
    for i, x in enumerate(samples):
        delayed = buf[i % d]
        y = x + delayed * feedback
        buf[i % d] = y
        out.append(x * (1 - mix) + y * mix)
    return out


def echo(samples, taps):
    """Yankı: (gecikme sn, kazanç) çiftleri; sonu uzar."""
    tail = int(max(t for t, _ in taps) * RATE) if taps else 0
    out = list(samples) + [0.0] * tail
    for delay, gain in taps:
        offset = int(delay * RATE)
        for i, x in enumerate(samples):
            out[i + offset] += x * gain
    return out


def gain(samples, g):
    return [x * g for x in samples]


def trim(samples, start=0.0, end=None):
    a = int(start * RATE)
    b = len(samples) if end is None else int(end * RATE)
    return samples[a:b]


def fade(samples, fade_in=0.005, fade_out=0.08):
    n = len(samples)
    fi = max(1, int(fade_in * RATE))
    fo = max(1, int(fade_out * RATE))
    out = list(samples)
    for i in range(min(fi, n)):
        out[i] *= i / fi
    for i in range(min(fo, n)):
        out[n - 1 - i] *= i / fo
    return out


def mix(*layers):
    """(örnekler, başlangıç sn, kazanç) katmanlarını üst üste koyar."""
    length = max(int(start * RATE) + len(s) for s, start, _ in layers)
    out = [0.0] * length
    for s, start, g in layers:
        offset = int(start * RATE)
        for i, x in enumerate(s):
            out[offset + i] += x * g
    return out


def normalize(samples, peak=0.89):
    top = max((abs(x) for x in samples), default=0.0)
    return gain(samples, peak / top) if top > 0 else samples


def trim_silence(samples, threshold=0.01):
    start = next((i for i, x in enumerate(samples) if abs(x) > threshold), 0)
    end = len(samples) - next((i for i, x in enumerate(reversed(samples)) if abs(x) > threshold), 0)
    return samples[max(0, start - int(0.003 * RATE)):end]


def save(samples, path):
    samples = fade(normalize(samples))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    w = wave.open(path, 'wb')
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(RATE)
    w.writeframes(b''.join(struct.pack('<h', int(max(-1.0, min(1.0, x)) * 32767)) for x in samples))
    w.close()
    print(path, f"{len(samples) / RATE:.2f}s")


def helmet_voice(samples, pitch=0.78):
    """Miğfer içinden boğuk ses: kalın, alçak geçiren, metalik oyuk tını."""
    voice = speed(trim_silence(samples), pitch)
    voice = lowpass(voice, 1400)
    voice = comb(voice, 3.1, 0.55, 0.45)
    return highpass(voice, 70)


def main(source, target):
    def src(folder, name):
        return load(os.path.join(source, folder, name))

    armor = src('inventory', 'armor-light.wav')
    chain1 = src('inventory', 'chainmail1.wav')
    chain2 = src('inventory', 'chainmail2.wav')
    ring = src('inventory', 'metal-ringing.wav')
    metal1 = src('inventory', 'metal-small1.wav')
    metal3 = src('inventory', 'metal-small3.wav')
    swings = [src('battle', n) for n in ('swing.wav', 'swing2.wav', 'swing3.wav')]
    unsheathe = [src('battle', n) for n in ('sword-unsheathe2.wav', 'sword-unsheathe4.wav')]
    groans = [src('NPC/ogre', 'ogre2.wav'), src('NPC/ogre', 'ogre4.wav'), src('NPC/giant', 'giant4.wav')]
    shades = [src('NPC/shade', n) for n in ('shade3.wav', 'shade5.wav', 'shade10.wav', 'shade13.wav')]
    roar = src('NPC/giant', 'giant2.wav')
    death_groan = src('NPC/gutteral beast', 'mnstr14.wav')

    def out(sfx, index, samples):
        save(samples, os.path.join(target, sfx, f"{sfx.lower()}_{index}.wav"))

    # Hasar: zırh şıngırtısı önde, boğuk inleme hemen arkasında.
    clanks = [armor, chain1, chain2]
    for i, (clank, groan) in enumerate(zip(clanks, groans), 1):
        out('KnightHurt', i, mix((trim_silence(clank), 0.0, 0.55), (helmet_voice(groan), 0.03, 1.0)))

    # Kılıç: kalın savurma + metalik çınlama (kılıcın ağırlığı).
    for i, swing in enumerate(swings, 1):
        heavy = lowpass(speed(trim_silence(swing), 0.7), 3500)
        tail = speed(trim_silence(unsheathe[i % 2]), 0.85)
        out('KnightSwing', i, mix((heavy, 0.0, 1.0), (trim(tail, 0.0, 0.35), 0.06, 0.35)))

    # Yankı: aynı savurmanın kalın, uzak, yankılı hayaleti.
    for i in range(2):
        ghost = lowpass(speed(trim_silence(swings[i]), 0.55), 1800)
        out('KnightEcho', i + 1, echo(mix((ghost, 0.0, 1.0), (trim_silence(shades[i]), 0.0, 0.3)),
                                      [(0.09, 0.45), (0.18, 0.25), (0.27, 0.12)]))

    # Hayalet yansımaların geçişi: ruh fısıltısı + hızlı savurma.
    for i in range(2):
        whoosh = speed(trim_silence(swings[i + 1]), 0.6)
        out('KnightPhantom', i + 1, echo(mix((trim_silence(shades[i + 2]), 0.0, 0.8), (whoosh, 0.05, 0.7)),
                                         [(0.07, 0.35), (0.14, 0.15)]))

    # Düşen hayalet kılıç: metal saplanma + kısa çınlama.
    for i, hit in enumerate((metal1, metal3), 1):
        out('KnightBlade', i, mix((speed(trim_silence(hit), 0.8), 0.0, 1.0), (trim(trim_silence(ring), 0.0, 0.3), 0.02, 0.3)))

    # Ruh zinciri: zincir şakırtısı + metalik gerilme.
    out('KnightChain', 1, mix((trim_silence(chain2), 0.0, 1.0), (speed(trim_silence(ring), 0.7), 0.05, 0.4)))
    out('KnightChain', 2, mix((trim_silence(chain1), 0.0, 1.0), (speed(trim_silence(metal3), 0.6), 0.04, 0.5)))

    # Öfke: miğfer içinden kalın kükreme + zırh, yankılı.
    out('KnightRage', 1, echo(mix((helmet_voice(roar, 0.72), 0.0, 1.0), (trim_silence(chain2), 0.0, 0.4)),
                              [(0.12, 0.3), (0.24, 0.15)]))

    # Ölüm: uzun boğuk inleme, zırhın yere yığılması.
    collapse = mix((trim_silence(chain1), 0.0, 0.8), (trim_silence(armor), 0.18, 0.9), (trim_silence(chain2), 0.32, 0.6))
    out('KnightDeath', 1, mix((helmet_voice(death_groan, 0.7), 0.0, 1.0), (collapse, 0.45, 0.8)))


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
