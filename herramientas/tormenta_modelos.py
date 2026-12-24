# Genera los modelos de texto del Mundo 5, Techo de Tormentas: python3 tormenta_modelos.py
import math, random, sys
sys.path.insert(0, '/home/claude/chatarra-celeste/herramientas')
from selva_modelos_base import M, f
R = random.Random(23)
TORM, TORM2, AZUL, ROJO, BLANCO = '#1B1F3B', '#2A3058', '#3D7BFF', '#FF4B3E', '#F4F7FF'
NUBE = ['#4A5378', '#5C6690', '#3A4266', '#6E78A0']
COBRE, COBRE2 = '#B8733A', '#7A4A24'

def bulto(m, x, y, z, r, n=6, cols=NUBE):
    for i in range(n):
        a = i * 2.4; k = r * .55 * math.sqrt((i + .5) / n)
        m.esf(x + math.cos(a) * k, y + R.uniform(-.3, .4) * r, z + math.sin(a) * k, r * R.uniform(.6, .9), r * R.uniform(.45, .7), r * R.uniform(.6, .9), col=cols[i % len(cols)], lados=8)

def rayo(m, a, b, n=6, r=.25, col=BLANCO + '!'):
    p = a
    for i in range(1, n + 1):
        k = i / n; q = (a[0] + (b[0] - a[0]) * k + (R.uniform(-1, 1) * 3 if i < n else 0), a[1] + (b[1] - a[1]) * k, a[2] + (b[2] - a[2]) * k + (R.uniform(-1, 1) * 2 if i < n else 0))
        m.tubo(p, q, r, col); p = q

def escenario():
    m = M('nube_torre')  # cumulonimbo a los lados del camino
    for k in range(6): bulto(m, R.uniform(-4, 4), 6 + k * 12, R.uniform(-4, 4), 18 - k * 1.2, 5)
    bulto(m, 0, 76, 0, 30, 7, ['#6E78A0', '#7E88B0', '#5C6690'])
    m.guardar()

    m = M('yunque')  # celda de tormenta en el camino, con un rayo adentro: se esquiva de lado
    for k in range(7): bulto(m, R.uniform(-1, 1), 2 + k * 9, R.uniform(-1, 1), 7.5, 4, ['#2A3058', '#3A4266', '#4A5378'])
    rayo(m, (0, 60, -6), (1, 4, -6.5), 8, .3); rayo(m, (2, 40, -6.2), (5, 22, -5), 3, .18)
    m.esf(0, 30, -6.8, 2.4, 2.4, .4, col='#9FC0FF!', lados=8); m.guardar()

    m = M('pared_ojo')  # pared del ojo de la tormenta: nube curva y altísima, se ve de lejos
    for k in range(9):
        z = -80 + k * 20
        for y in range(0, 110, 18): m.esf(R.uniform(-4, 4), y + R.uniform(-3, 3), z, 16, 14, 16, col=R.choice(NUBE), lados=8)
    m.guardar()

    m = M('avion_lucero')  # el secreto: el avión de Lucero, vacío y con el motor aún tibio
    m.cil(0, 0, 0, 1.6, 7, 1.6, 90, 0, 0, col='#E8E4D8', lados=12); m.cono(0, 0, -4.6, 1.6, 2.2, 1.6, 90, 0, 0, col='#E8E4D8', lados=12)
    m.cil(0, 0, 3.4, 1.7, .5, 1.7, 90, 0, 0, col='#2B5DAA', lados=12); m.cil(0, 0, 3.75, .7, .3, .7, 90, 0, 0, col='#FFB000!', lados=10)
    for y in (.9, -.9): m.caja(0, y, -.4, 11, .15, 1.8, col='#E8E4D8'); m.caja(0, y, -1.2, 11.1, .16, .3, col='#2B5DAA')
    for s in (-1, 1): m.tubo((s * 3.5, -.9, -.4), (s * 3.5, .9, -.4), .07, '#5A4A3A')
    m.caja(0, .9, 3.0, .15, 1.6, 1.4, col='#E8E4D8'); m.caja(0, .15, 3.2, 4, .12, 1.2, col='#E8E4D8')
    m.caja(0, 1.0, 1.2, 1.2, .5, 1.4, col='#1C1E24'); m.caja(0, 1.6, .7, 1.1, .8, .1, 25, 0, 0, col='#BFE8FF')
    m.caja(0, 2.0, 1.6, .9, .08, .5, 0, 20, 0, col='#E0457B')  # una bufanda que quedó en el asiento
    m.caja(0, 0, 3.86, 3.2, .2, .1, 0, 0, 30, col='#5A4A3A')
    m.esf(-5.6, .9, -.4, .35, .35, .35, col='#FF3030!', lados=6); m.esf(5.6, .9, -.4, .35, .35, .35, col='#30FF60!', lados=6); m.esf(0, 1.75, 3.9, .3, .3, .3, col='#F4F7FF!', lados=6)
    m.caja(0, 1.05, 1.2, 1.0, .3, 1.2, col='#FFE3A0!'); m.guardar()

    m = M('chorro_azul')  # chorro azul que sube desde las nubes: se esquiva
    bulto(m, 0, 0, 0, 7, 5, ['#2A3058', '#3A4266'])
    for k in range(10):
        y = 2 + k * 6; r = 1.2 + k * .35; m.cono(math.sin(k) * .6, y, math.cos(k) * .6, r, 6.5, r, 180, 0, 0, col=['#3D7BFF!', '#6FA0FF!', '#2A5CE0!'][k % 3], lados=8)
    for k in range(4): m.cono(R.uniform(-3, 3), 62 + k * 2, R.uniform(-3, 3), 2.5, 5, 2.5, col='#9FC0FF!', lados=6)
    m.guardar()

    m = M('duende_rojo')  # duende de la alta atmósfera: medusa roja con tentáculos que cuelgan
    m.esf(0, 0, 0, 9, 3, 9, col='#FF4B3E!', lados=12); m.esf(0, 1.6, 0, 5, 2, 5, col='#FF8A70!', lados=10)
    for k in range(12):
        a = k * 30; x, z = math.cos(math.radians(a)) * 6, math.sin(math.radians(a)) * 6; largo = R.uniform(8, 13)
        m.curva([(x, -1, z), (x * 1.1 + R.uniform(-1, 1), -largo * .5, z * 1.1), (x * .9, -largo, z * .9)], .35, .15, ['#FF4B3E!', '#C62C6E!'][k % 2])
    m.guardar()

    m = M('elfo_anillo')  # anillo rojo que se agranda (elfo)
    for k in range(20): a = k * 18; m.caja(math.cos(math.radians(a)) * 20, 0, math.sin(math.radians(a)) * 20, 6.6, .5, 1.2, 0, -a + 90, 0, col='#FF6A50!')
    m.guardar()

    m = M('aguila_granizo')  # águila de hielo que cruza a lo lejos
    m.esf(0, 0, 0, 1, .8, 2.6, col='#DDEBFF', lados=8); m.cono(0, .1, -1.8, .4, .8, .4, -90, 0, 0, col='#FFD07A', lados=6)
    for s in (-1, 1): m.caja(s * 3, .3, .2, 5, .12, 1.6, 0, s * -8, s * 14, col='#BFD8FF'); m.caja(s * 5.4, .9, .6, 1.6, .1, 1, 0, s * -20, s * 24, col='#F4F7FF')
    m.caja(0, 0, 2.6, 1.6, .1, 1.4, col='#BFD8FF'); m.guardar()

# ------------------------------------------------------------------ enemigos (miran hacia -z)
def enemigos():
    m = M('cazatormentas')  # hace de buitre: dron con anemómetros en los brazos
    m.esf(0, 0, 0, 2, 1.4, 3, col='#C8CCD4', lados=10); m.esf(0, .2, -1.3, 1.1, .8, .5, col='#1B1F3B', lados=8); m.esf(0, .25, -1.5, .5, .5, .2, col='#3D7BFF!', lados=6)
    m.tubo((0, .7, .6), (0, 2.2, .8), .06, '#4A4F5A'); m.esf(0, 2.3, .8, .25, .25, .25, col='#FF4B3E!', lados=6)
    for g, s in (('ala_i', -1), ('ala_d', 1)):
        m.grupo(g, s * .9, .1, 0); m.caja(s * 1.4, 0, 0, 2.8, .14, .5, col='#8C9099')
        for k in range(3): a = k * 120; m.esf(s * 2.8 + math.cos(math.radians(a)) * .6, .3, math.sin(math.radians(a)) * .6, .35, .35, .35, col='#FFB000', lados=6)
    m.guardar()

    m = M('globo_sonda')  # hace de triciclo kamikaze: globo sonda cargado; la "helice" es el anemómetro
    m.esf(0, 1.8, 0, 3, 3.4, 3, col='#F4F7FF', lados=12); m.tubo((0, .1, 0), (0, -1.2, 0), .05, '#4A4F5A')
    m.caja(0, -1.8, 0, 1.4, 1.2, 1.4, col='#FF6A00'); m.esf(0, -1.8, -.72, .35, .35, .1, col='#FF4B3E!', lados=6)
    m.grupo('helice', 0, -1.8, -1.2)
    m.tubo((0, 0, 0), (0, 0, -.6), .06, '#4A4F5A')
    for k in range(3): a = k * 120; m.tubo((0, 0, -.6), (math.cos(math.radians(a)) * 1, math.sin(math.radians(a)) * 1, -.6), .05, '#4A4F5A'); m.esf(math.cos(math.radians(a)) * 1, math.sin(math.radians(a)) * 1, -.6, .3, .3, .3, col='#3D7BFF', lados=6)
    m.guardar()

    m = M('zepelin_pararrayos')  # hace de torreta: zepelín pequeño con un cañón pararrayos
    m.esf(0, 2.4, .5, 2.8, 2.4, 6, col='#8C9099', lados=12); m.caja(0, 2.4, 6, .2, 2.6, 2.4, col=TORM2); m.caja(0, 2.4, 6, 2.6, .2, 2.4, col=TORM2)
    m.caja(0, .3, .5, 1.4, 1, 2.6, col=TORM2); m.tubo((0, 4.7, .5), (0, 7.5, .5), .12, COBRE); m.esf(0, 7.6, .5, .3, .3, .3, col='#9FC0FF!', lados=6)
    m.grupo('canon', 0, .2, -.6)
    m.esf(0, 0, 0, .9, .8, .9, col=COBRE2, lados=8); m.cil(0, 0, -1.6, .35, 2.6, .35, 90, 0, 0, col=COBRE, lados=6)
    for k in range(3): m.cil(0, 0, -1 - k * .7, .7, .12, .7, 90, 0, 0, col='#E8E4D8', lados=8)
    m.esf(0, 0, -2.95, .3, .3, .3, col='#3D7BFF!', lados=6); m.guardar()

    m = M('bloque_granizo')  # hace de lavadora: bloque de granizo que cae encima
    for k in range(5): m.esf(R.uniform(-.8, .8), R.uniform(-.8, .8), R.uniform(-.8, .8), 1.6, 1.4, 1.6, R.uniform(0, 90), R.uniform(0, 90), 0, col=['#DDEBFF', '#BFD8FF', '#F4F7FF'][k % 3], lados=6)
    m.guardar()

    m = M('nube_electrica')  # hace de mina: nubecita cargada, revienta si te acercas
    bulto(m, 0, 0, 0, 2.6, 5, ['#2A3058', '#3A4266'])
    for k in range(4): a = k * 90; m.tubo((0, 0, 0), (math.cos(math.radians(a)) * 2.6, -1.4, math.sin(math.radians(a)) * 2.6), .07, '#9FC0FF!')
    m.esf(0, 0, -1.4, .5, .5, .3, col='#F4F7FF!', lados=6); m.guardar()

    m = M('medusa_plasma')  # hace de manta: medusa de plasma, mansa; se posa en el vidrio
    m.esf(0, 0, 0, 3, 1.8, 3, col='#7FA8FF', lados=10); m.esf(0, .2, 0, 2, 1.2, 2, col='#C8DCFF!', lados=8)
    for k in range(8): a = k * 45; m.curva([(math.cos(math.radians(a)) * 1.8, -.6, math.sin(math.radians(a)) * 1.8), (math.cos(math.radians(a)) * 2.0, -2.4, math.sin(math.radians(a)) * 2.0 + .6), (math.cos(math.radians(a)) * 1.6, -4.2, math.sin(math.radians(a)) * 1.6 + 1.4)], .12, .06, '#9FC0FF!')
    for g, s in (('ala_i', -1), ('ala_d', 1)):
        m.grupo(g, s * 2, 0, 0); m.esf(s * 1.4, -.2, 0, 2.2, .3, 2.6, 0, 0, s * -20, col='#5C84E0', lados=8)
    m.guardar()

# ------------------------------------------------------------------ Ánima, el leviatán de relámpagos
def anima():
    m = M('anima')
    m.grupo('cabeza', 0, 0, -4)
    m.esf(0, 0, -3, 6, 4.6, 9, col='#5A82F0!', lados=12); m.esf(0, 1.4, -6, 4, 2.4, 5, col='#3D7BFF!', lados=10)
    for s in (-1, 1):
        m.esf(s * 3, 1.6, -9.6, 1.6, 1.2, .8, col='#F4F7FF!', lados=8); m.esf(s * 3, 1.6, -10.1, .7, .7, .3, col='#9FE8FF!', lados=6)
        for k in range(3): rayo(m, (s * 3, 3, -4 + k * 2), (s * (9 + k * 2), 8 + k, -2 + k * 3), 3, .18, '#9FC0FF!')
    m.cil(0, 0, -10.2, 5, .4, 3, 90, 0, 0, col='#F4F7FF!', lados=10)
    m.grupo('mandibula', 0, -2.4, -6)
    m.esf(0, -1, -2.4, 4.6, 1.6, 6, col='#4A6BD8!', lados=10)
    for k in range(6): m.cono(-2.5 + k, .4, -6.5 + abs(k - 2.5) * .5, .3, 1.4, .3, col=BLANCO + '!', lados=4)
    for i in range(1, 6):
        m.grupo('seg%d' % i, 0, 0, 2 + i * 9)
        r = 5.4 - i * .55; m.esf(0, 0, 0, r, r * .85, 6.5, col=['#5A82F0!', '#4A6BD8!'][i % 2], lados=10)
        m.esf(0, r * .7, 0, 1.2, 1.6, 3, col='#3D7BFF!', lados=6)
        for s in (-1, 1): rayo(m, (s * r * .8, 0, -2), (s * (r + 5), R.uniform(-2, 3), 2), 3, .14, '#9FC0FF!')
        if i in (1, 3, 5): m.esf(0, -r * .3, -r * .9 if False else -1.5, 2.2, 2.2, 2.2, col='#F4F7FF!', lados=10); m.esf(0, -r * .3, -3.2, 1.2, 1.2, .5, col='#FF4B3E!', lados=8)
    m.cono(0, 0, 58, 3, 8, 1, 90, 0, 0, col='#3D7BFF!', lados=8)
    m.guardar()

# ------------------------------------------------------------------ el Pararrayos y su arma
def pararrayos():
    m = M('pararrayos_fuera')  # costillas de cobre, alas largas, pararrayos arriba y un helecho dibujado por el rayo
    for k in range(6): z = -2 + k * .9; m.cil(0, .55, z, 2.4, .18, 2.2, 90, 0, 0, col=COBRE, lados=12)
    for s in (-1, 1):
        m.caja(s * 4.2, .6, .3, 6.6, .1, 1.5, 0, s * -6, 0, col='#2A3058'); m.caja(s * 7.4, .75, .1, .1, .6, 1.2, col=COBRE)
        for k in range(4): m.caja(s * (1.6 + k * .5), 1.18 + k * .02, .4 + k * .35, .5, .02, .08, 0, s * (30 + k * 20), 0, col='#1C1E24')
    m.tubo((0, 1.6, -.6), (0, 4.4, -.8), .08, COBRE); m.cono(0, 4.6, -.8, .2, .6, .2, col='#9FC0FF!', lados=6)
    for k in range(3): m.cil(0, 2.0 + k * .5, -.65, .35, .12, .35, col='#E8E4D8', lados=8)
    m.guardar()

    m = M('pararrayos_cabina')  # palancas de cerámica, guantes de goma y una luz azul
    for i, x in enumerate((-.35, -.2, .2, .35)):
        m.tubo((x, -.3, .85), (x, -.12, .8), .012, '#C8CCD4'); m.esf(x, -.1, .8, .03, .04, .03, col='#F4F2EA', lados=6)
    for s in (-1, 1): m.caja(s * .95, .1, .55, .12, .2, .05, 0, s * 20, s * 10, col='#E8C21B'); m.caja(s * .95, .23, .55, .03, .07, .03, 0, s * 20, s * 30, col='#E8C21B')
    m.esf(0, .92, .3, .06, .06, .06, col='#3D7BFF!', lados=6); m.tubo((0, .98, .3), (0, 1.1, .3), .01, '#2A2622')
    m.guardar()

    m = M('arma_8')  # Riel de Trueno: dos rieles de cobre con aisladores
    for x in (-.14, .14): m.caja(x, 0, .9, .08, .12, 1.8, col=COBRE)
    for k in range(4): m.cil(0, 0, .2 + k * .45, .26, .1, .26, 90, 0, 0, col='#F4F2EA', lados=8)
    m.caja(0, -.12, .4, .3, .1, .8, col='#2A3058'); m.esf(0, 0, 1.85, .07, .07, .07, col='#9FC0FF!', lados=6); m.guardar()

for fn in (escenario, enemigos, anima, pararrayos): fn()
