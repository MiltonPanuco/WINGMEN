# Logo de Flores y Plomería para el menú principal: un corazón con un destapacaños encajado,
# flores a los lados y el nombre como rótulo de camioneta.
#   python logo.py   ->   Assets/Resources/logo_menu.png
import os
import subprocess

AQUI = os.path.dirname(os.path.abspath(__file__))
SVG = os.path.join(AQUI, "svg", "logo_menu.svg")
PNG = os.path.join(AQUI, "..", "Assets", "Resources", "logo_menu.png")
TINTA = "#1d1016"


def flor(cx, cy, r, petalo="#ff7aa8", centro="#ffd23f", giro=0):
    p = []
    for k in range(5):
        p.append(f'<ellipse cx="{cx}" cy="{cy - r}" rx="{r * 0.55}" ry="{r}" fill="{petalo}" stroke="{TINTA}" '
                 f'stroke-width="5" transform="rotate({giro + k * 72} {cx} {cy})"/>')
    p.append(f'<circle cx="{cx}" cy="{cy}" r="{r * 0.45}" fill="{centro}" stroke="{TINTA}" stroke-width="5"/>')
    return "".join(p)


def hoja(cx, cy, giro):
    return (f'<path d="M{cx},{cy} q30,-34 70,-6 q-34,34 -70,6z" fill="#5fbf6a" stroke="{TINTA}" stroke-width="5" '
            f'transform="rotate({giro} {cx} {cy})"/>')


def texto(x, y, t, tam, fuente, relleno, borde=TINTA, grosor=0, extra=""):
    # El contorno va en una copia detrás (el renderizador no respeta paint-order).
    base = f'x="{x}" y="{y}" font-family="{fuente}" font-size="{tam}" text-anchor="middle" {extra}'
    capas = ""
    if grosor:
        capas += (f'<text x="{x + 7}" y="{y + 8}" font-family="{fuente}" font-size="{tam}" text-anchor="middle" {extra} '
                  f'fill="{TINTA}" stroke="{TINTA}" stroke-width="{grosor}" stroke-linejoin="round">{t}</text>')
        capas += f'<text {base} fill="{borde}" stroke="{borde}" stroke-width="{grosor}" stroke-linejoin="round">{t}</text>'
    return capas + f'<text {base} fill="{relleno}">{t}</text>'


W, H = 1200, 660
partes = []

# Corazón con el destapacaños encajado
partes.append(f'<g transform="translate(600 75) rotate(-8 0 80)">'
              f'<path d="M0,170 C-140,80 -120,-10 -55,0 C-20,5 -5,30 0,45 C5,30 20,5 55,0 C120,-10 140,80 0,170z" '
              f'fill="#ff4f8b" stroke="{TINTA}" stroke-width="8"/>'
              f'<path d="M-30,30 q-30,8 -38,40" fill="none" stroke="#ffb3cd" stroke-width="10" stroke-linecap="round"/>'
              f'</g>')
partes.append(f'<g transform="translate(600 125) rotate(18)">'
              f'<rect x="-12" y="-105" width="24" height="135" rx="8" fill="#c98a4b" stroke="{TINTA}" stroke-width="7"/>'
              f'<path d="M-58,40 Q-58,-5 0,-5 Q58,-5 58,40 Z" fill="#d6283f" stroke="{TINTA}" stroke-width="8"/>'
              f'<rect x="-64" y="34" width="128" height="16" rx="7" fill="#a8172c" stroke="{TINTA}" stroke-width="7"/>'
              f'</g>')

# Flores a los lados
partes.append(hoja(150, 330, -30) + hoja(140, 345, 200))
partes.append(flor(130, 280, 46, giro=10))
partes.append(flor(210, 380, 30, petalo="#ffa94d", giro=30))
partes.append(hoja(1050, 330, 210) + hoja(1060, 345, -20))
partes.append(flor(1070, 280, 46, giro=-12))
partes.append(flor(990, 380, 30, petalo="#b48cff", giro=5))

# Nombre
partes.append(texto(600, 372, "FLORES", 150, "Arial Black", "#ffe27a", grosor=14))
partes.append(texto(600, 492, "y PLOMERÍA", 108, "Arial Black", "#ffe27a", grosor=12))
partes.append(texto(600, 568, "Hnos. López", 58, "Segoe Script", "#ffffff", grosor=8))
partes.append(texto(600, 630, "«Destapamos su corazón»", 38, "Arial", "#ffd0e0", grosor=7,
                    extra='font-style="italic" font-weight="bold"'))

svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">{"".join(partes)}</svg>'
with open(SVG, "w", encoding="utf-8") as f:
    f.write(svg)
os.makedirs(os.path.dirname(PNG), exist_ok=True)
subprocess.run(["magick", "-background", "none", SVG, PNG], check=True)
print("logo_menu.png listo")
