# Genera el arte 2D de WINGMEN (caras, globos, letreros y patrones) como SVG y lo convierte a PNG.
# Uso:  python ArteFuente/generar.py      (necesita ImageMagick: comando "magick")
# Los PNG quedan en Assets/Arte/ y los SVG en ArteFuente/svg/ por si quieres editarlos.
import os
import subprocess

AQUI = os.path.dirname(os.path.abspath(__file__))
SVG_DIR = os.path.join(AQUI, "svg")
PNG_DIR = os.path.join(AQUI, "..", "Assets", "Arte")
os.makedirs(SVG_DIR, exist_ok=True)
os.makedirs(PNG_DIR, exist_ok=True)

TINTA = "#1d1016"
BOCA_INT = "#5a0f24"
LENGUA = "#ff6b81"
RUBOR = "#ff6f9a"
SUDOR = "#7fd0ff"
ROJO = "#ff2d55"

EXPRESIONES = ["neutral", "feliz", "risa", "enamorada", "confundida", "molesta", "sorprendida"]
OJO_I, OJO_D = (170, 215), (342, 215)


def guardar(nombre, ancho, alto, cuerpo, fondo="none"):
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{ancho}" height="{alto}" viewBox="0 0 {ancho} {alto}">'
           f'<defs><filter id="brillo" x="-30%" y="-30%" width="160%" height="160%"><feGaussianBlur stdDeviation="7"/></filter></defs>'
           f'{cuerpo}</svg>')
    ruta_svg = os.path.join(SVG_DIR, nombre + ".svg")
    with open(ruta_svg, "w", encoding="utf-8") as f:
        f.write(svg)
    subprocess.run(["magick", "-background", fondo, ruta_svg, os.path.join(PNG_DIR, nombre + ".png")], check=True)


def linea(d, ancho=10, color=TINTA, extra=""):
    return f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{ancho}" stroke-linecap="round" stroke-linejoin="round" {extra}/>'


def espejo_x(x):
    return 512 - x


# ================= OJOS =================
def pestanas(cx, cy, lado, abajo=False):
    # lado: -1 ojo izquierdo, 1 derecho. Tres pestañas hacia afuera.
    s = ""
    for i, (dx, dy, lx, ly) in enumerate([(30, -42, 22, -16), (40, -28, 28, -6), (45, -10, 26, 6)]):
        x0, y0 = cx + dx * lado, cy + (dy if not abajo else 8 + i * 4)
        x1, y1 = x0 + lx * lado, y0 + (ly if not abajo else 10)
        s += linea(f"M{x0} {y0} L{x1} {y1}", 7)
    return s


def ojo_abierto(cx, cy, escala=1.0, pupila_dx=0, pupila_dy=8, r_pupila=28, con_pestanas=True, lado=1, rx=46, ry=56):
    rx, ry, rp = rx * escala, ry * escala, r_pupila * escala
    s = f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" fill="#fff" stroke="{TINTA}" stroke-width="7"/>'
    s += f'<circle cx="{cx + pupila_dx}" cy="{cy + pupila_dy}" r="{rp}" fill="{TINTA}"/>'
    s += f'<circle cx="{cx + pupila_dx + rp * 0.35}" cy="{cy + pupila_dy - rp * 0.4}" r="{max(5, rp * 0.32)}" fill="#fff"/>'
    if con_pestanas:
        s += pestanas(cx, cy - (ry - 56), lado)
    return s


def ojo_cerrado(cx, cy, lado, con_pestanas=True):
    s = linea(f"M{cx - 44} {cy} Q{cx} {cy + 30} {cx + 44} {cy}", 10)
    if con_pestanas:
        x = cx + 40 * lado
        s += linea(f"M{x} {cy + 4} L{x + 16 * lado} {cy + 16}", 7)
    return s


def ojo_feliz(cx, cy):
    return linea(f"M{cx - 42} {cy + 14} Q{cx} {cy - 36} {cx + 42} {cy + 14}", 11)


def ojo_risa(cx, cy, lado):
    # izquierdo ">" , derecho "<"
    if lado < 0:
        return linea(f"M{cx - 32} {cy - 26} L{cx + 30} {cy} L{cx - 32} {cy + 26}", 11)
    return linea(f"M{cx + 32} {cy - 26} L{cx - 30} {cy} L{cx + 32} {cy + 26}", 11)


def corazon(cx, cy, tam, color=ROJO, borde=6):
    k = tam / 100.0
    d = (f"M{cx} {cy + 38 * k} C{cx - 70 * k} {cy - 5 * k} {cx - 45 * k} {cy - 55 * k} {cx} {cy - 25 * k} "
         f"C{cx + 45 * k} {cy - 55 * k} {cx + 70 * k} {cy - 5 * k} {cx} {cy + 38 * k} Z")
    s = f'<path d="{d}" fill="{color}" stroke="{TINTA}" stroke-width="{borde}" stroke-linejoin="round"/>'
    s += f'<ellipse cx="{cx - 18 * k}" cy="{cy - 18 * k}" rx="{9 * k}" ry="{6 * k}" fill="#fff" opacity="0.8"/>'
    return s


def ojo_molesto(cx, cy, lado, con_pestanas=True):
    # Párpado a media asta, inclinado hacia el centro de la cara.
    interior = 1 if lado < 0 else -1  # hacia dónde está la nariz
    y_ext, y_int = cy - 14, cy + 4
    x_ext, x_int = cx - 60 * interior, cx + 60 * interior
    clip_id = f"clip{cx}"
    s = (f'<clipPath id="{clip_id}"><polygon points="{x_ext},{y_ext} {x_int},{y_int} {x_int},{cy + 90} {x_ext},{cy + 90}"/></clipPath>'
         f'<g clip-path="url(#{clip_id})">'
         f'<ellipse cx="{cx}" cy="{cy}" rx="46" ry="56" fill="#fff" stroke="{TINTA}" stroke-width="7"/>'
         f'<circle cx="{cx + 6 * interior}" cy="{cy + 16}" r="26" fill="{TINTA}"/></g>')
    s += linea(f"M{cx - 50 * interior} {y_ext + 1} L{cx + 50 * interior} {y_int - 1}", 11)
    if con_pestanas:
        s += linea(f"M{cx - 48 * interior} {y_ext} L{cx - 66 * interior} {y_ext - 12}", 7)
    return s


def cejas(tipo, color="#2a1612", grosor=15):
    def par(d_izq):
        # d_izq: lista de puntos (x,y) para una curva Q de la ceja izquierda; la derecha es espejo
        (x0, y0), (x1, y1), (x2, y2) = d_izq
        izq = linea(f"M{x0} {y0} Q{x1} {y1} {x2} {y2}", grosor, color)
        der = linea(f"M{espejo_x(x0)} {y0} Q{espejo_x(x1)} {y1} {espejo_x(x2)} {y2}", grosor, color)
        return izq + der

    if tipo == "neutral":
        return par([(122, 140), (168, 118), (214, 132)])
    if tipo == "feliz":
        return par([(122, 128), (168, 104), (214, 120)])
    if tipo == "risa":
        return par([(124, 122), (168, 96), (212, 116)])
    if tipo == "enamorada":
        return par([(124, 134), (172, 112), (214, 100)])  # preocupadas-felices: lo de adentro más alto
    if tipo == "confundida":
        izq = linea("M122 112 Q168 76 214 106", grosor, color)
        der = linea(f"M{espejo_x(214)} 140 Q{espejo_x(168)} 146 {espejo_x(122)} 134", grosor, color)
        return izq + der
    if tipo == "molesta":
        return par([(120, 128), (170, 136), (220, 160)])
    if tipo == "sorprendida":
        return par([(118, 104), (168, 66), (216, 96)])
    if tipo == "preocupada":
        return par([(122, 146), (170, 126), (216, 112)])
    return ""


def rubor():
    s = ""
    for cx in (118, 394):
        s += f'<ellipse cx="{cx}" cy="300" rx="42" ry="20" fill="{RUBOR}" opacity="0.55"/>'
        for i in range(3):
            x = cx - 18 + i * 16
            s += linea(f"M{x} 308 L{x + 10} 290", 4, "#ff4f86", 'opacity="0.7"')
    return s


def gota(cx, cy, tam=1.0, color=SUDOR):
    k = tam
    d = f"M{cx} {cy - 38 * k} C{cx + 26 * k} {cy - 2 * k} {cx + 26 * k} {cy + 24 * k} {cx} {cy + 24 * k} C{cx - 26 * k} {cy + 24 * k} {cx - 26 * k} {cy - 2 * k} {cx} {cy - 38 * k} Z"
    return (f'<path d="{d}" fill="{color}" stroke="{TINTA}" stroke-width="5"/>'
            f'<ellipse cx="{cx - 8 * k}" cy="{cy + 6 * k}" rx="{5 * k}" ry="{8 * k}" fill="#fff" opacity="0.8"/>')


def vena(cx, cy):
    s = ""
    for ang in (0, 90, 180, 270):
        s += f'<g transform="rotate({ang} {cx} {cy})">' + linea(f"M{cx + 8} {cy - 30} Q{cx + 8} {cy - 8} {cx + 30} {cy - 8}", 9, ROJO) + "</g>"
    return s


def lineas_susto():
    s = ""
    for x0, y0, x1, y1 in [(70, 90, 40, 60), (442, 90, 472, 60), (256, 40, 256, 8)]:
        s += linea(f"M{x0} {y0} L{x1} {y1}", 8)
    return s


def pregunta():
    return f'<text x="440" y="130" font-family="Arial Black" font-size="96" fill="{TINTA}" transform="rotate(14 440 100)">?</text>'


def ojos(expr, cerrados=False, pestanas_on=True):
    (xi, yi), (xd, yd) = OJO_I, OJO_D
    s = cejas(expr)
    if cerrados and expr not in ("feliz", "risa"):
        s += ojo_cerrado(xi, yi, -1, pestanas_on) + ojo_cerrado(xd, yd, 1, pestanas_on)
    elif expr == "neutral":
        s += ojo_abierto(xi, yi, lado=-1, con_pestanas=pestanas_on) + ojo_abierto(xd, yd, lado=1, con_pestanas=pestanas_on)
    elif expr == "feliz":
        s += ojo_feliz(xi, yi) + ojo_feliz(xd, yd) + rubor()
    elif expr == "risa":
        s += ojo_risa(xi, yi, -1) + ojo_risa(xd, yd, 1) + rubor() + gota(92, 250, 0.6) + gota(420, 250, 0.6)
    elif expr == "enamorada":
        s += corazon(xi, yi + 4, 120) + corazon(xd, yd + 4, 120) + rubor()
    elif expr == "confundida":
        s += ojo_abierto(xi, yi, 1.12, pupila_dx=10, lado=-1, con_pestanas=pestanas_on)
        s += ojo_abierto(xd, yd + 6, 0.78, pupila_dx=-6, lado=1, con_pestanas=pestanas_on)
        s += gota(452, 178, 0.9) + pregunta()
    elif expr == "molesta":
        s += ojo_molesto(xi, yi, -1, pestanas_on) + ojo_molesto(xd, yd, 1, pestanas_on) + vena(438, 92)
    elif expr == "sorprendida":
        s += ojo_abierto(xi, yi, 1.0, 0, 2, 12, pestanas_on, -1, 56, 62) + ojo_abierto(xd, yd, 1.0, 0, 2, 12, pestanas_on, 1, 56, 62)
        s += lineas_susto()
    return s


# ================= BOCAS =================
def boca(expr, abierta, labio=TINTA):
    def interior(d):
        return (f'<path d="{d}" fill="{BOCA_INT}" stroke="{labio}" stroke-width="8" stroke-linejoin="round"/>')

    if expr == "neutral":
        if not abierta:
            return linea("M214 360 Q256 388 298 360", 10, labio)
        return (f'<ellipse cx="256" cy="368" rx="28" ry="22" fill="{BOCA_INT}" stroke="{labio}" stroke-width="8"/>'
                f'<ellipse cx="256" cy="380" rx="16" ry="8" fill="{LENGUA}"/>')
    if expr == "feliz":
        if not abierta:
            return linea("M192 348 Q256 414 320 348", 11, labio) + linea("M186 340 L198 354", 8, labio) + linea("M326 340 L314 354", 8, labio)
        return (interior("M192 344 L320 344 Q320 424 256 424 Q192 424 192 344 Z")
                + f'<path d="M198 348 L314 348 L310 368 L202 368 Z" fill="#fff"/>'
                + f'<ellipse cx="256" cy="408" rx="34" ry="13" fill="{LENGUA}"/>')
    if expr == "risa":
        w = 70 if not abierta else 92
        return (interior(f"M{256 - w} 336 L{256 + w} 336 Q{256 + w} {440 if abierta else 420} 256 {446 if abierta else 424} Q{256 - w} {440 if abierta else 420} {256 - w} 336 Z")
                + f'<path d="M{262 - w} 341 L{250 + w} 341 L{244 + w} 362 L{268 - w} 362 Z" fill="#fff"/>'
                + f'<ellipse cx="256" cy="{420 if abierta else 404}" rx="{w * 0.5}" ry="16" fill="{LENGUA}"/>')
    if expr == "enamorada":
        if not abierta:
            return linea("M214 356 Q235 384 256 360 Q277 384 298 356", 9, labio)
        return (f'<ellipse cx="256" cy="366" rx="20" ry="20" fill="{BOCA_INT}" stroke="{labio}" stroke-width="8"/>'
                f'<ellipse cx="256" cy="376" rx="11" ry="6" fill="{LENGUA}"/>')
    if expr == "confundida":
        if not abierta:
            return linea("M206 372 Q221 354 236 372 T266 372 T300 364", 9, labio)
        return f'<ellipse cx="282" cy="370" rx="16" ry="18" fill="{BOCA_INT}" stroke="{labio}" stroke-width="8"/>'
    if expr == "molesta":
        if not abierta:
            return linea("M206 384 Q256 346 306 384", 11, labio)
        s = f'<rect x="204" y="344" width="104" height="48" rx="14" fill="#fff" stroke="{labio}" stroke-width="8"/>'
        s += linea("M206 368 L306 368", 5, labio)
        for x in (230, 256, 282):
            s += linea(f"M{x} 346 L{x} 390", 5, labio)
        return s
    if expr == "sorprendida":
        if not abierta:
            return f'<ellipse cx="256" cy="372" rx="18" ry="22" fill="{BOCA_INT}" stroke="{labio}" stroke-width="8"/>'
        return (f'<ellipse cx="256" cy="380" rx="30" ry="44" fill="{BOCA_INT}" stroke="{labio}" stroke-width="8"/>'
                f'<ellipse cx="256" cy="404" rx="16" ry="10" fill="{LENGUA}"/>')
    return ""


# ================= ROSTROS (detalles de cada personaje) =================
def rostro_valeria():
    # delineado de gato y lunar: sarcástica y con estilo
    s = linea("M122 200 L92 176", 10) + linea("M390 200 L420 176", 10)
    s += f'<circle cx="332" cy="318" r="7" fill="{TINTA}"/>'
    return s


def rostro_renata():
    # curita en el cachete (gajes del oficio de chef) y cicatriz de quemada en la ceja
    s = '<g transform="rotate(-24 392 312)">'
    s += f'<rect x="350" y="296" width="84" height="32" rx="14" fill="#f2c79b" stroke="{TINTA}" stroke-width="5"/>'
    s += f'<rect x="378" y="298" width="28" height="28" fill="#e8b585"/>'
    for x, y in [(384, 306), (398, 306), (384, 318), (398, 318)]:
        s += f'<circle cx="{x}" cy="{y}" r="2.5" fill="#b07a50"/>'
    s += "</g>"
    s += linea("M190 112 L182 132", 6, "#f2c79b")
    return s


def rostro_mariana():
    # lentes enormes y pecas
    s = ""
    for cx, cy in (OJO_I, OJO_D):
        s += f'<circle cx="{cx}" cy="{cy}" r="78" fill="#bfe8ff" fill-opacity="0.14" stroke="#4a2a1c" stroke-width="13"/>'
        s += f'<path d="M{cx - 40} {cy - 50} L{cx - 20} {cy - 62}" stroke="#fff" stroke-width="8" stroke-linecap="round" opacity="0.7"/>'
    s += linea("M248 206 Q256 196 264 206", 10, "#4a2a1c")
    s += linea("M92 200 L30 190", 11, "#4a2a1c") + linea("M420 200 L482 190", 11, "#4a2a1c")
    for x, y in [(110, 320), (130, 334), (100, 342), (402, 320), (382, 334), (412, 342), (246, 300), (268, 296)]:
        s += f'<circle cx="{x}" cy="{y}" r="5" fill="#b8693e" opacity="0.8"/>'
    return s


# ================= CARAS DE NPCs (completas) =================
def cara_npc(nombre):
    (xi, yi), (xd, yd) = OJO_I, OJO_D
    s = ""
    if nombre == "aburrido":
        s += cejas("neutral")
        for cx, cy in (OJO_I, OJO_D):
            # medio ojo: solo la mitad de abajo, con la pupila pegada al párpado
            s += f'<path d="M{cx - 44} {cy - 4} A44 40 0 0 0 {cx + 44} {cy - 4} Z" fill="#fff" stroke="{TINTA}" stroke-width="7" stroke-linejoin="round"/>'
            s += f'<path d="M{cx - 18} {cy - 4} A18 18 0 0 0 {cx + 18} {cy - 4} Z" fill="{TINTA}"/>'
            s += linea(f"M{cx - 50} {cy - 4} L{cx + 50} {cy - 4}", 11)
        s += linea("M216 372 L296 372", 10)
    elif nombre == "feliz":
        s += cejas("feliz") + ojo_feliz(xi, yi) + ojo_feliz(xd, yd) + rubor() + boca("feliz", True)
        s += linea("M452 120 L452 160", 7, "#ffd84a") + linea("M432 140 L472 140", 7, "#ffd84a")
    elif nombre == "enojado":
        s += cejas("molesta") + ojo_molesto(xi, yi, -1, False) + ojo_molesto(xd, yd, 1, False) + boca("molesta", True) + vena(440, 90)
    elif nombre == "nervioso":
        s += cejas("preocupada")
        s += ojo_abierto(xi, yi, 1, -20, 6, 16, False) + ojo_abierto(xd, yd, 1, -20, 6, 16, False)
        s += linea("M206 372 Q221 356 236 372 T266 372 T306 368", 9) + gota(456, 170, 0.9) + gota(66, 230, 0.7)
    elif nombre == "dormido":
        s += cejas("neutral") + ojo_cerrado(xi, yi, -1, False) + ojo_cerrado(xd, yd, 1, False)
        s += f'<ellipse cx="256" cy="372" rx="22" ry="16" fill="{BOCA_INT}" stroke="{TINTA}" stroke-width="7"/>'
        s += gota(290, 410, 0.55)
    elif nombre == "presumido":
        s += cejas("feliz")
        s += linea(f"M{xi - 42} {yi} Q{xi} {yi - 26} {xi + 42} {yi}", 10) + linea(f"M{xd - 42} {yd} Q{xd} {yd - 26} {xd + 42} {yd}", 10)
        s += linea("M232 350 Q262 368 300 344", 9)
        s += (f'<path d="M256 318 C226 300 186 312 170 336 C196 326 222 330 256 336 C290 330 316 326 342 336 C326 312 286 300 256 318 Z" '
              f'fill="#3a2016" stroke="{TINTA}" stroke-width="5"/>')
    elif nombre == "selfie":
        s += cejas("feliz") + ojo_abierto(xi, yi, 1, 0, 8, 28, True, -1) + linea(f"M{xd - 40} {yd + 6} L{xd + 40} {yd - 6}", 11)
        s += f'<path d="M226 360 Q256 330 286 360 Q256 396 226 360 Z" fill="#ff5c8d" stroke="{TINTA}" stroke-width="7"/>'
        s += rubor()
    elif nombre == "desesperado":
        s += cejas("preocupada")
        s += ojo_abierto(xi, yi, 1.0, 0, 0, 10, False, -1, 52, 60) + ojo_abierto(xd, yd, 1.0, 0, 0, 10, False, 1, 52, 60)
        s += f'<rect x="210" y="350" width="92" height="40" rx="12" fill="#fff" stroke="{TINTA}" stroke-width="8"/>' + linea("M212 370 L300 370", 5)
        s += gota(456, 170, 1.0) + gota(60, 200, 0.8) + gota(430, 300, 0.6)
    elif nombre == "galan":
        s += cejas("preocupada")
        s += ojo_abierto(xi, yi, 1, 4, 10, 22, False) + ojo_abierto(xd, yd, 1, 4, 10, 22, False)
        s += f'<path d="M190 344 L322 344 Q318 402 256 402 Q194 402 190 344 Z" fill="#fff" stroke="{TINTA}" stroke-width="8"/>'
        s += linea("M196 366 L316 366", 5)
        for x in (220, 246, 272, 298):
            s += linea(f"M{x} 346 L{x} 398", 4)
        s += gota(452, 160, 1.0) + gota(70, 190, 0.7)
    elif nombre == "chismoso":
        s += cejas("sorprendida") + ojo_abierto(xi, yi, 1, 24, 6, 22, False) + ojo_abierto(xd, yd, 1, 24, 6, 22, False)
        s += f'<ellipse cx="272" cy="372" rx="16" ry="20" fill="{BOCA_INT}" stroke="{TINTA}" stroke-width="7"/>'
        s += linea("M330 360 Q346 368 340 384", 6)  # mano tapándose
    elif nombre == "gato":
        for cx, cy in (OJO_I, OJO_D):
            s += f'<path d="M{cx - 52} {cy} Q{cx} {cy - 56} {cx + 52} {cy} Q{cx} {cy + 56} {cx - 52} {cy} Z" fill="#ffd23f" stroke="{TINTA}" stroke-width="7"/>'
            s += f'<ellipse cx="{cx}" cy="{cy}" rx="9" ry="34" fill="{TINTA}"/>'
        s += f'<path d="M238 300 L274 300 L256 322 Z" fill="#ff8fab" stroke="{TINTA}" stroke-width="5"/>'
        s += linea("M256 322 L256 340 M226 346 Q241 362 256 340 Q271 362 286 346", 7)
        for y, dy in ((318, -10), (338, 0), (358, 10)):
            s += linea(f"M180 {y} L80 {y + dy}", 4) + linea(f"M332 {y} L432 {y + dy}", 4)
    return s


# ================= GLOBOS DE TEXTO =================
def globo(nombre, texto, tam=44, ancho=512, alto=256, lado_cola=0.35):
    lineas_txt = texto.split("\n")
    cola_x = ancho * lado_cola
    s = (f'<path d="M30 24 H{ancho - 30} Q{ancho - 8} 24 {ancho - 8} 46 V{alto - 86} Q{ancho - 8} {alto - 64} {ancho - 30} {alto - 64} '
         f'H{cola_x + 50} L{cola_x - 10} {alto - 10} L{cola_x + 6} {alto - 64} H30 Q8 {alto - 64} 8 {alto - 86} V46 Q8 24 30 24 Z" '
         f'fill="#fff" stroke="{TINTA}" stroke-width="9" stroke-linejoin="round"/>')
    alto_util = alto - 88
    y0 = 24 + alto_util / 2 - (len(lineas_txt) - 1) * tam * 0.55 + tam * 0.36
    for i, l in enumerate(lineas_txt):
        s += (f'<text x="{ancho / 2}" y="{y0 + i * tam * 1.1}" font-family="Arial Black" font-size="{tam}" '
              f'fill="{TINTA}" text-anchor="middle">{l}</text>')
    guardar("globo_" + nombre, ancho, alto, s)


# ================= LETREROS =================
def letreros():
    # Neón "Cupido" con corazón flechado
    s = ""
    for capa in ("brillo", "nitido"):
        f = 'filter="url(#brillo)"' if capa == "brillo" else ""
        ancho = 16 if capa == "brillo" else 0
        s += (f'<text x="560" y="176" font-family="Segoe Script" font-size="150" text-anchor="middle" '
              f'fill="{"none" if capa == "brillo" else "#ffd1e6"}" stroke="#ff3d8b" stroke-width="{ancho}" {f}>Cupido</text>')
    corazon_neon = "M150 190 C40 120 70 40 150 90 C230 40 260 120 150 190 Z"
    s += f'<path d="{corazon_neon}" fill="none" stroke="#ff3d8b" stroke-width="22" filter="url(#brillo)"/>'
    s += f'<path d="{corazon_neon}" fill="none" stroke="#ffd1e6" stroke-width="8"/>'
    s += linea("M40 190 L260 70", 8, "#ffe27a") + linea("M240 66 L262 70 L254 92", 8, "#ffe27a")
    guardar("letrero_cupido", 1024, 256, s)

    s = (f'<text x="256" y="78" font-family="Arial Black" font-size="50" fill="#fff6c9" text-anchor="middle">NUNCA FALLA*</text>'
         f'<text x="440" y="118" font-family="Arial" font-style="italic" font-size="22" fill="#ffd24c" text-anchor="middle">*casi nunca</text>')
    guardar("letrero_nunca", 512, 128, s)

    # Pizarrón con el menú del día
    s = (f'<rect x="0" y="0" width="512" height="640" rx="18" fill="#7a4a2a"/>'
         f'<rect x="22" y="22" width="468" height="596" rx="8" fill="#243b2f"/>')
    tiza = 'font-family="Segoe Print" fill="#f4f1e6"'
    filas = [
        (86, 58, "HOY", True), (160, 31, "Combo Primera Cita $499", False), (200, 26, "2 platos, 1 vino, 0 garantías", True),
        (270, 31, "Pastel \"Ya supéralo\" $120", False), (336, 31, "Limonada del perdón $50", False),
        (402, 31, "Mezcal \"Ahí la llevas\" $150", False), (478, 26, "Si te dejan plantado:", True),
        (514, 26, "el postre va por la casa", True), (590, 24, "Wi-Fi: noseasantisocial", True),
    ]
    for y, tam, t, centro in filas:
        x, anc = (256, "middle") if centro else (44, "start")
        s += f'<text x="{x}" y="{y}" {tiza} font-size="{tam}" text-anchor="{anc}">{t}</text>'
    s += corazon(440, 90, 50, "#ff7aa8", 4)
    guardar("pizarron", 512, 640, s)

    # Rotulado de la Van "disfrazada"
    s = (f'<text x="512" y="92" font-family="Arial Black" font-size="60" fill="#ffe27a" stroke="{TINTA}" stroke-width="5" text-anchor="middle">FLORES Y PLOMERÍA</text>'
         f'<text x="512" y="150" font-family="Segoe Script" font-size="46" fill="#fff" text-anchor="middle">Hnos. López</text>'
         f'<text x="512" y="214" font-family="Arial" font-style="italic" font-weight="bold" font-size="36" fill="#fff" text-anchor="middle">"Destapamos su corazón"  ·  Tel. 555-NO-ES-VAN</text>')
    for cx in (70, 954):
        for ang in range(0, 360, 72):
            s += f'<ellipse cx="{cx}" cy="96" rx="20" ry="36" fill="#ff7aa8" stroke="{TINTA}" stroke-width="4" transform="rotate({ang} {cx} 126)"/>'
        s += f'<circle cx="{cx}" cy="126" r="16" fill="#ffd23f" stroke="{TINTA}" stroke-width="4"/>'
    guardar("van_rotulo", 1024, 256, s)

    # Cuadro "empleado del mes" con un gato
    s = (f'<rect x="0" y="0" width="256" height="320" fill="#c9962b" stroke="{TINTA}" stroke-width="8"/>'
         f'<rect x="22" y="22" width="212" height="212" fill="#f4e1c1"/>'
         f'<g transform="translate(28 28) scale(0.39)">{cara_gato_fondo()}{cara_npc("gato")}</g>'
         f'<rect x="22" y="246" width="212" height="56" fill="#2a1a10"/>'
         f'<text x="128" y="270" font-family="Arial Black" font-size="19" fill="#ffd24c" text-anchor="middle">EMPLEADO</text>'
         f'<text x="128" y="294" font-family="Arial Black" font-size="19" fill="#ffd24c" text-anchor="middle">DEL MES</text>')
    guardar("cuadro_empleado", 256, 320, s)

    s = (f'<rect x="6" y="6" width="500" height="244" rx="16" fill="#fff8e7" stroke="{TINTA}" stroke-width="8"/>'
         f'<text x="256" y="88" font-family="Arial Black" font-size="36" fill="{ROJO}" text-anchor="middle">FAVOR DE NO LLORAR</text>'
         f'<text x="256" y="134" font-family="Arial Black" font-size="36" fill="{ROJO}" text-anchor="middle">EN EL BAÑO</text>'
         f'<text x="256" y="196" font-family="Arial" font-style="italic" font-size="26" fill="{TINTA}" text-anchor="middle">(hay fila)  -La gerencia</text>')
    guardar("letrero_bano", 512, 256, s)


def cara_gato_fondo():
    return (f'<path d="M60 150 L110 20 L200 110 L312 110 L402 20 L452 150 Q470 480 256 480 Q42 480 60 150 Z" '
            f'fill="#f08a3c" stroke="{TINTA}" stroke-width="12"/>')


# ================= PATRONES =================
def patrones():
    s = ""
    for i in range(4):
        for j in range(4):
            c = "#5c1a2a" if (i + j) % 2 == 0 else "#f2dcc0"
            s += f'<rect x="{i * 64}" y="{j * 64}" width="64" height="64" fill="{c}"/>'
    guardar("piso_ajedrez", 256, 256, s)

    s = '<rect width="256" height="256" fill="#f7d9cf"/>'
    for x in (0, 128):
        s += f'<rect x="{x}" y="0" width="64" height="256" fill="#efc2b6"/>'
    for x, y in ((32, 64), (160, 192), (32, 192), (160, 64)):
        if (x, y) in ((32, 64), (160, 192)):
            s += corazon(x, y, 34, "#e2607f", 0)
    s += '<rect x="62" y="0" width="4" height="256" fill="#e6a99a"/><rect x="190" y="0" width="4" height="256" fill="#e6a99a"/>'
    guardar("papel_tapiz", 256, 256, s)

    s = '<rect width="256" height="256" fill="#fffaf2"/>'
    for i in range(4):
        s += f'<rect x="{i * 64}" y="0" width="32" height="256" fill="#e0384f" opacity="0.45"/>'
        s += f'<rect x="0" y="{i * 64}" width="256" height="32" fill="#e0384f" opacity="0.45"/>'
    guardar("mantel_cuadros", 256, 256, s)


# ================= TODO =================
def main():
    for e in EXPRESIONES:
        guardar(f"ojos_{e}", 512, 512, ojos(e))
        guardar(f"ojos_{e}_cerrados", 512, 512, ojos(e, cerrados=True))
        grande = '<g transform="translate(256 372) scale(1.45) translate(-256 -372)">'
        guardar(f"boca_{e}", 512, 512, grande + boca(e, False, "#7a0f2c") + "</g>")
        guardar(f"boca_{e}_abierta", 512, 512, grande + boca(e, True, "#7a0f2c") + "</g>")
    guardar("rostro_V", 512, 512, rostro_valeria())
    guardar("rostro_R", 512, 512, rostro_renata())
    guardar("rostro_M", 512, 512, rostro_mariana())
    for n in ["aburrido", "feliz", "enojado", "nervioso", "dormido", "presumido", "selfie", "desesperado", "galan", "chismoso", "gato"]:
        guardar(f"npc_{n}", 512, 512, cara_npc(n))

    globo("zzz", "Zzz...", 72)
    globo("karen", "¿¡QUIÉN ES\nKAREN!?", 50)
    globo("blessed", "#cena #blessed\n#nofilter", 40, lado_cola=0.6)
    globo("fila", "¡¡YA SALGAAAN!!", 46)
    globo("chef", "¿¡QUIÉN PIDIÓ\nSIN CILANTRO!?", 42)
    globo("hostess", "¿Mesa para uno?", 46, lado_cola=0.7)
    globo("aburrido", "...ya me\nquiero ir", 48, lado_cola=0.25)
    globo("chisme", "¡No voltees!\nes su primera cita", 36, lado_cola=0.65)

    letreros()
    patrones()
    print("WINGMEN: arte generado en", os.path.normpath(PNG_DIR))


if __name__ == "__main__":
    main()
