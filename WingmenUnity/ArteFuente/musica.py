# Música del menú de Flores y Plomería: una bossa nova romántica con un toque cómico.
# Se sintetiza todo con numpy (piano eléctrico, vibráfono, contrabajo, shaker y aro), sin samples.
# El archivo sale como un loop perfecto: el final empata con el principio.
#   python musica.py   ->   Assets/Resources/musica_menu.wav
import os
import wave

import numpy as np

SR = 44100
BPM = 108
COMPASES = 16
BEAT = 60.0 / BPM
LARGO = int(round(COMPASES * 4 * BEAT * SR))
SALIDA = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "musica_menu.wav")

rng = np.random.default_rng(7)
mezcla = np.zeros((2, LARGO))


def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def pegar(senal, inicio_beats, pan=0.0, gan=1.0):
    """Suma una señal mono a la mezcla, dando la vuelta al final para que el loop sea continuo."""
    i0 = int(round(inicio_beats * BEAT * SR)) % LARGO
    izq, der = gan * np.sqrt(0.5 * (1 - pan)), gan * np.sqrt(0.5 * (1 + pan))
    n = len(senal)
    pos = 0
    while pos < n:
        a = (i0 + pos) % LARGO
        k = min(n - pos, LARGO - a)
        mezcla[0, a:a + k] += senal[pos:pos + k] * izq
        mezcla[1, a:a + k] += senal[pos:pos + k] * der
        pos += k


def tiempo(seg):
    return np.arange(int(seg * SR)) / SR


def envolvente(t, dur, ataque, decaimiento, suelta=0.08):
    env = np.minimum(1.0, t / ataque) * np.exp(-t * decaimiento)
    fin = np.clip((dur + suelta - t) / suelta, 0, 1)
    return env * fin


# ---------- instrumentos ----------
def piano(midi, dur):
    f = hz(midi)
    t = tiempo(dur + 0.1)
    s = np.sin(2 * np.pi * f * t) + 0.28 * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t * 3)
    s += 0.12 * np.sin(2 * np.pi * 7.03 * f * t) * np.exp(-t * 30)          # el "tin" de la tecla
    s *= 1 + 0.18 * np.sin(2 * np.pi * 4.6 * t)                               # trémolo
    return s * envolvente(t, dur, 0.006, 1.1)


def vibrafono(midi, dur):
    f = hz(midi)
    t = tiempo(dur + 0.6)
    s = np.sin(2 * np.pi * f * t) + 0.22 * np.sin(2 * np.pi * 4 * f * t) * np.exp(-t * 7)
    s += 0.08 * np.sin(2 * np.pi * 10 * f * t) * np.exp(-t * 25)
    s *= 1 + 0.3 * np.sin(2 * np.pi * 5.5 * t)                                # motor del vibráfono
    return s * envolvente(t, dur + 0.45, 0.003, 1.5, suelta=0.25)


def contrabajo(midi, dur):
    f = hz(midi)
    t = tiempo(dur + 0.05)
    s = np.sin(2 * np.pi * f * t) + 0.35 * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t * 6)
    s = np.tanh(1.6 * s)
    return s * envolvente(t, dur, 0.01, 2.2, suelta=0.05)


def shaker(fuerte):
    t = tiempo(0.09)
    ruido = rng.standard_normal(len(t))
    ruido = np.diff(ruido, prepend=0)                                          # quita los graves
    return ruido * np.minimum(1, t / 0.012) * np.exp(-t * 55) * fuerte


def aro():
    t = tiempo(0.06)
    return (np.sin(2 * np.pi * 1750 * t) * 0.7 + rng.standard_normal(len(t)) * 0.4) * np.exp(-t * 110)


def bombo():
    t = tiempo(0.25)
    f = 48 + 50 * np.exp(-t * 30)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 11)


# ---------- armonía (un acorde por compás, o dos) ----------
# (compás, beat, voces del piano, nota del bajo, quinta del bajo)
FMAJ9 = [57, 60, 64, 67]
F7 = [57, 60, 63, 67]
GM9 = [58, 62, 65, 69]
C13 = [58, 62, 64, 69]
AM7 = [55, 60, 64, 67]
D7B9 = [54, 57, 60, 63]
BBMAJ9 = [57, 60, 62, 65]
BBM6 = [58, 61, 65, 67]
D9 = [54, 60, 64, 69]

ACORDES = [
    (FMAJ9, 41, 48), (FMAJ9, 41, 48), (GM9, 43, 50), (C13, 36, 43),
    (AM7, 45, 40), (D7B9, 38, 45), (GM9, 43, 50), (C13, 36, 43),
    (FMAJ9, 41, 48), (F7, 41, 48), (BBMAJ9, 46, 41), (BBM6, 46, 41),
    (AM7, 45, 40), (D9, 38, 45), (GM9, 43, 50), (FMAJ9, 41, 48),
]
# En el compás 15 el segundo tiempo pasa a C13 (turnaround)
CAMBIO_15 = (C13, 36, 43)

# ---------- melodía (compás, beat, nota, duración) ----------
MELODIA = [
    (0, 1.5, 69, .5), (0, 2, 72, 1), (0, 3, 76, 1.5),
    (1, .5, 74, .5), (1, 1, 72, .5), (1, 1.5, 69, 2.5),
    (2, 0, 70, .5), (2, .5, 74, 1), (2, 1.5, 77, 1), (2, 2.5, 76, .5), (2, 3, 74, 1),
    (3, 0, 72, 1.5), (3, 1.5, 70, .5), (3, 2, 67, 2),
    (4, .5, 72, .5), (4, 1, 76, 1), (4, 2, 79, 1), (4, 3, 76, 1),
    (5, 0, 78, 1.5), (5, 1.5, 75, .5), (5, 2, 72, 2),
    (6, 0, 74, 1), (6, 1, 70, .5), (6, 1.5, 67, 1), (6, 2.5, 69, .5), (6, 3, 70, 1),
    (7, 0, 76, 2), (7, 2, 72, .5), (7, 2.5, 74, .5), (7, 3, 76, 1),
    (8, 0, 77, 2), (8, 2, 76, .5), (8, 2.5, 72, 1.5),
    (9, 0, 75, 1), (9, 1, 72, .5), (9, 1.5, 69, 1), (9, 2.5, 65, 1.5),
    (10, .5, 74, .5), (10, 1, 77, 1.5), (10, 2.5, 81, 1.5),
    (11, 0, 79, 1), (11, 1, 77, .5), (11, 1.5, 73, 2.5),
    (12, 0, 72, 1), (12, 1, 76, .5), (12, 1.5, 79, 1), (12, 2.5, 76, 1.5),
    (13, 0, 78, 1), (13, 1, 74, .5), (13, 1.5, 69, 2.5),
    (14, 0, 70, .5), (14, .5, 74, .5), (14, 1, 77, 1), (14, 2, 76, .5), (14, 2.5, 79, .5), (14, 3, 82, 1),
    (15, 0, 81, 1), (15, 1, 77, 2),
]

# Ritmo del piano: dos compases que se alternan, con anticipaciones de bossa
RITMO_A = [(0, .9), (1.5, .45), (3, .7)]
RITMO_B = [(.5, .45), (2, .45), (3.5, .4)]

for c, (voces, raiz, quinta) in enumerate(ACORDES):
    base = c * 4
    ritmo = RITMO_A if c % 2 == 0 else RITMO_B
    for beat, dur in ritmo:
        v, r, q = (CAMBIO_15 if c == 14 and beat >= 2 else (voces, raiz, quinta))
        hum = rng.uniform(-0.01, 0.01)
        for j, n in enumerate(v):
            pegar(piano(n, dur), base + beat + hum + j * 0.004, pan=-0.25 + j * 0.05, gan=0.11)
    # contrabajo: raíz, quinta, quinta, raíz (bossa)
    for beat, nota, dur in [(0, raiz, 1.4), (1.5, quinta, .45), (2, quinta if c != 14 else 36, 1.4), (3.5, raiz if c != 14 else 43, .45)]:
        pegar(contrabajo(nota, dur), base + beat, pan=0.05, gan=0.42)
    # batería suave
    for k in range(16):
        acento = 1.0 if k % 4 == 2 else 0.55 if k % 2 == 0 else 0.35
        pegar(shaker(acento), base + k * 0.25 + rng.uniform(-0.006, 0.006), pan=0.45, gan=0.05)
    clave = [0, 1.5, 3] if c % 2 == 0 else [1, 2]
    for b in clave:
        pegar(aro(), base + b, pan=-0.35, gan=0.09)
    for b in (0, 2):
        pegar(bombo(), base + b, gan=0.3)
    pegar(bombo(), base + 1.5, gan=0.15)

for c, beat, nota, dur in MELODIA:
    pegar(vibrafono(nota, dur * BEAT / BEAT * 0.95), c * 4 + beat, pan=0.2, gan=0.16)


# ---------- reverb (convolución circular: la cola también da la vuelta) ----------
def reverb(canal, semilla):
    r = np.random.default_rng(semilla)
    t = np.arange(int(1.6 * SR)) / SR
    ir = r.standard_normal(len(t)) * np.exp(-t * 3.2)
    ir[: int(0.012 * SR)] = 0
    ir /= np.sqrt(np.sum(ir ** 2))
    h = np.zeros(LARGO)
    h[: len(ir)] = ir
    return np.fft.irfft(np.fft.rfft(canal) * np.fft.rfft(h), n=LARGO)


humedo = np.stack([reverb(mezcla[0], 1), reverb(mezcla[1], 2)])
final = mezcla + 0.28 * humedo
final = np.tanh(final / np.max(np.abs(final)) * 1.2) * 0.89

datos = (final.T * 32767).astype(np.int16)
os.makedirs(os.path.dirname(SALIDA), exist_ok=True)
with wave.open(SALIDA, "wb") as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes(datos.tobytes())
print(f"musica_menu.wav: {LARGO / SR:.1f} s en {os.path.abspath(SALIDA)}")
