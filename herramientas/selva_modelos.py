# Genera los modelos de texto del Mundo 3, Selva Bocanube: python3 selva_modelos.py
import math, random, os
D = '/home/claude/chatarra-celeste/Assets/Resources/Modelos/'
R = random.Random(7)
VERDE, LIMA, ROSA, NIEBLA = '#0F3D2E', '#8DB600', '#E0457B', '#CFE3D4'
TRONCO, TRONCO2, MUSGO, HOJA, HOJA2 = '#5B4433', '#433123', '#4E7A2C', '#2F6B3A', '#3F8A3E'
CERA, CERA2, MIEL = '#E8A33A', '#B9741C', '#FFC85A'
DOM, DOM2, VENENO = '#3B3F46', '#24272C', '#C8E03A'
f = lambda v: ('%.2f' % v).rstrip('0').rstrip('.') if abs(v) >= .005 else '0'

class M:
    def __init__(s, n): s.n, s.l = n, ['# ' + n + ' (Selva Bocanube)']
    def p(s, k, x, y, z, a, b, c, rx=0, ry=0, rz=0, col='#FFFFFF', lados=None):
        s.l.append(' '.join([k] + [f(v) for v in (x, y, z, a, b, c, rx, ry, rz)] + [col] + ([str(lados)] if lados else [])))
    def caja(s, *a, **k): s.p('caja', *a, **k)
    def cil(s, *a, **k): s.p('cil', *a, **k)
    def cono(s, *a, **k): s.p('cono', *a, **k)
    def esf(s, *a, **k): s.p('esf', *a, **k)
    def tubo(s, a, b, r, col): s.l.append('tubo ' + ' '.join(f(v) for v in (*a, *b, r)) + ' ' + col)
    def grupo(s, n, x, y, z): s.l.append('grupo %s %s %s %s' % (n, f(x), f(y), f(z)))
    def curva(s, pts, r0, r1, col):
        for i in range(len(pts) - 1):
            k = i / max(1, len(pts) - 2); s.tubo(pts[i], pts[i + 1], r0 + (r1 - r0) * k, col)
    def guardar(s):
        open(D + s.n + '.txt', 'w').write('\n'.join(s.l) + '\n'); print(s.n, len(s.l) - 1)

def liana(m, x, y, z, largo, col=MUSGO, r=.12):
    pts = [(x + math.sin(i * .9) * .6, y - largo * i / 6, z + math.cos(i * .7) * .5) for i in range(7)]; m.curva(pts, r, r * .7, col)
    for i in range(1, 6, 2): m.esf(pts[i][0] + .4, pts[i][1], pts[i][2], .9, .3, .5, 0, R.uniform(0, 180), 20, col=HOJA2, lados=6)

def copa(m, x, y, z, ancho, n=7):
    for i in range(n):
        a = i * 2.39; r = ancho * .45 * math.sqrt((i + .5) / n)
        m.esf(x + math.cos(a) * r, y + R.uniform(-1.5, 2.5), z + math.sin(a) * r, ancho * .55, ancho * .32, ancho * .55, col=[VERDE, HOJA, HOJA2, '#1F5236'][i % 4], lados=9)

def flor(m, x, y, z, e=1, col=ROSA):
    for i in range(5):
        a = i * 72; m.esf(x + math.cos(math.radians(a)) * .5 * e, y, z + math.sin(math.radians(a)) * .5 * e, .7 * e, .16 * e, .45 * e, 0, -a, 0, col=col, lados=6)
    m.esf(x, y + .1 * e, z, .35 * e, .35 * e, .35 * e, col='#FFE36B!', lados=6)

# ------------------------------------------------------------------ escenografía
def arbol():
    m = M('arbol_selva'); m.curva([(0, 0, 0), (.4, 14, .3), (-.3, 30, .1), (.5, 46, -.2)], 2.4, 1.5, TRONCO)
    for i in range(6):
        a = i * 60 + 15; c, s_ = math.cos(math.radians(a)), math.sin(math.radians(a))
        m.caja(c * 2.6, 2.6, s_ * 2.6, .5, 5.6, 3.6, 0, -a, -c * 0 + 18, col=TRONCO2)
    for i in range(9): m.esf(R.uniform(-1.6, 1.6), R.uniform(4, 40), R.uniform(-1.6, 1.6), 1.2, 1.8, 1.2, col=MUSGO, lados=7)
    for (x, z) in ((-6, 2), (5, -3), (2, 6)): m.tubo((.3, 38, 0), (x, 45, z), .7, TRONCO)
    copa(m, 0, 49, 0, 22, 9)
    for i in range(7): a = i * 51; liana(m, math.cos(a) * R.uniform(5, 10), 44, math.sin(a) * R.uniform(5, 10), R.uniform(18, 32))
    for i in range(6): a = i * 1.3; flor(m, math.cos(a) * 2.4, 12 + i * 5, math.sin(a) * 2.4, 1.1)
    m.guardar()

def rama():
    m = M('rama'); m.curva([(-52, -1.5, 0), (-30, .5, .5), (-8, -.4, -.4), (12, .6, .3), (34, -.2, -.3), (52, -1.8, 0)], 1.9, 1.5, TRONCO)
    for i in range(16): x = -46 + i * 6.1 + R.uniform(-1, 1); m.esf(x, 1.3, R.uniform(-.6, .6), 3.2, 1.1, 2.2, col=[MUSGO, HOJA2][i % 2], lados=7)
    for i in range(9): x = -40 + i * 10 + R.uniform(-2, 2); liana(m, x, -.8, R.uniform(-.5, .5), R.uniform(3.5, 7.5), r=.14)
    for i in range(6): x = -35 + i * 14; flor(m, x, 2.2, .4, 1.3, [ROSA, '#FF9BC0', LIMA][i % 3])
    for i in range(5): x = -44 + i * 22; m.esf(x, 2.6, 0, 1.6, 1.4, 1.6, col='#C1366A', lados=7); m.cono(x, 3.6, 0, .9, 1.6, .9, col=LIMA, lados=6)
    m.guardar()

def cascada():
    m = M('cascada'); col = ['#9DE3D2', NIEBLA, '#6CC7B6', '#E8F7F0']
    for i in range(8):
        m.esf(R.uniform(-4, 4), .5, R.uniform(-4, 4), 4.5, 2.2, 4, col='#56605A', lados=7)
    m.cil(0, .4, 0, 9, .5, 9, col='#3E9A8C', lados=14)
    for i in range(12):
        y = 2 + i * 5.2; r = 3.2 - i * .12; m.cil(math.sin(i * 1.7) * .4, y, math.cos(i * 1.3) * .4, r, 5.4, r, col=col[i % 4], lados=10)
    for i in range(18):
        a = i * 2.4; y = R.uniform(4, 62); m.esf(math.cos(a) * 3.3, y, math.sin(a) * 3.3, .9, 1.6, .9, col='#F4FFFB!', lados=6)
    for i in range(7): a = i * .9; m.esf(math.cos(a) * 4.5, 64 + R.uniform(-1, 2), math.sin(a) * 4.5, 4, 2, 4, col=NIEBLA, lados=8)
    m.guardar()

def pared():
    m = M('pared_canon')
    for i in range(9):
        z = -40 + i * 10; h = R.uniform(42, 62); m.caja(R.uniform(-2, 2), h / 2, z, 12 + R.uniform(-2, 3), h, 11, 0, R.uniform(-8, 8), R.uniform(-4, 4), col=['#5E5A4E', '#6B6656', '#4F4C43'][i % 3])
        for k in range(3): m.esf(R.uniform(-5, 5), R.uniform(8, h), z + R.uniform(-4, 4), 4, 2.2, 4, col=[MUSGO, HOJA][k % 2], lados=7)
        copa(m, 0, h + 1, z, 12, 3)
    for i in range(3):
        z = -30 + i * 30; m.l.append('tubo 6.4 0 %s 6.4 58 %s .9 %s' % (f(z), f(z + 1), NIEBLA))
        for y in range(4, 58, 9): m.esf(6.8, y, z, 1.4, 2.4, 1.4, col='#F4FFFB!', lados=6)
    m.guardar()

def panal():
    m = M('panal_pared')  # pared de celdas hexagonales, mirando a +x (se gira para el otro lado)
    for fila in range(8):
        for c in range(31):
            y = 2 + fila * 5.6; z = -99 + c * 6.6 + (3.3 if fila % 2 else 0)
            lleno = (fila * 7 + c * 3) % 6 == 0
            m.cil(0, y, z, 6.6, 2.4, 6.6, 0, 30, 90, col=(MIEL + '!') if lleno else (CERA if (fila + c) % 3 else CERA2), lados=6)
    m.guardar()
    m = M('panal_gota')  # cera que cuelga del techo de la colmena: se pasa por debajo
    for i in range(9):
        x = -40 + i * 10 + R.uniform(-2, 2); largo = R.uniform(8, 13)
        m.cono(x, 30 - largo / 2, 0, 4.2, largo, 4.2, 180, 0, 0, col=[CERA, CERA2][i % 2], lados=6)
        m.esf(x, 30 - largo - .6, 0, 1.2, 1.6, 1.2, col=MIEL + '!', lados=6)
    m.caja(0, 31, 0, 104, 3, 9, col=CERA2)
    for i in range(14): m.cil(-45 + i * 7, 32.8, 0, 4, 1, 4, 0, 0, 0, col=CERA, lados=6)
    m.guardar()

def ceiba():
    m = M('ceiba')  # la Abuela Ceiba: tronco enorme con cara dormida y flores que brillan
    m.curva([(0, 0, 0), (1, 30, 0), (-1, 70, 0), (0, 96, 0)], 9, 6, '#7D6A57')
    for i in range(8):
        a = i * 45; c, s_ = math.cos(math.radians(a)), math.sin(math.radians(a)); m.caja(c * 9, 7, s_ * 9, 2, 16, 12, 0, -a, 0, col='#6E5C4A')
    for (x, y, z) in ((-3.2, 46, -8.5), (3.2, 46, -8.5)):
        m.esf(x, y, z, 3.2, 1.2, 1.4, col='#3D2F24', lados=8); m.esf(x, y - .6, z - .1, 3.0, .5, 1.2, col='#2A1F18', lados=8)
    m.esf(0, 40, -9.2, 2.2, 2.8, 1.6, col='#6E5C4A', lados=8)
    m.esf(0, 35, -8.8, 4.2, .9, 1.3, col='#3D2F24', lados=8)
    for (x, z) in ((-26, 4), (24, -6), (6, 22), (-10, -20)): m.curva([(0, 84, 0), (x * .5, 92, z * .5), (x, 96, z)], 3, 1.6, '#7D6A57')
    copa(m, 0, 102, 0, 64, 12)
    for i in range(26):
        a = i * 2.4; r = R.uniform(10, 30); flor(m, math.cos(a) * r, 98 + R.uniform(-4, 6), math.sin(a) * r, 2.2, [ROSA, '#FFB3D1', LIMA][i % 3])
    for i in range(14): a = i * 25; liana(m, math.cos(math.radians(a)) * 24, 92, math.sin(math.radians(a)) * 24, R.uniform(30, 60), r=.35)
    for i in range(30): a = i * 1.7; m.esf(math.cos(a) * 9.6, R.uniform(10, 80), math.sin(a) * 9.6, 2.4, 3.6, 2.4, col=MUSGO, lados=6)
    m.guardar()

def helecho():
    m = M('helecho')
    for i in range(9):
        a = i * 40; m.caja(math.cos(math.radians(a)) * 2.4, 1.8, math.sin(math.radians(a)) * 2.4, .9, .12, 5.2, 35, -a + 90, 0, col=[HOJA, HOJA2, LIMA][i % 3])
    m.esf(0, .5, 0, 1.6, 1, 1.6, col=VERDE, lados=7); m.guardar()
    m = M('flor_gigante'); m.tubo((0, 0, 0), (.6, 9, .3), .5, '#3F7A2A')
    for i in range(3): m.caja(.3, 2 + i * 2.6, 0, 3.6, .1, 1.4, 0, i * 120, 25, col=HOJA2)
    for i in range(7):
        a = i * 360 / 7; m.esf(.6 + math.cos(math.radians(a)) * 2.4, 9.4, .3 + math.sin(math.radians(a)) * 2.4, 4, .5, 2.2, 0, -a, 12, col=[ROSA, '#F27AA4'][i % 2], lados=7)
    m.esf(.6, 9.9, .3, 1.8, 1, 1.8, col='#FFE36B!', lados=8)
    for i in range(6): m.tubo((.6, 9.9, .3), (.6 + math.cos(i) * 1.4, 11.8, .3 + math.sin(i) * 1.4), .08, LIMA)
    m.guardar()

def caracol():
    m = M('caracol_catedral')  # un caracol gigante con una catedral de concha; va despacio por la orilla
    m.esf(0, 2, -6, 7, 4.2, 22, col='#C9B88E', lados=12); m.esf(0, 3.5, -17, 5.6, 6, 6, col='#D4C49A', lados=10)
    for s in (-1, 1): m.tubo((s * 1.6, 6, -18), (s * 2.6, 12, -21), .5, '#D4C49A'); m.esf(s * 2.6, 12.3, -21, 1.3, 1.3, 1.3, col='#1C1512', lados=8)
    for i in range(5):
        y = 6 + i * 5; r = 11 - i * 1.9; m.cil(0, y, -2, r, 5, r * .9, 0, 0, 0, col=['#E8D7B0', '#CDB487', '#B89C6E'][i % 3], lados=12)
        for k in range(8): a = k * 45 + i * 20; m.caja(math.cos(math.radians(a)) * r * .98, y, -2 + math.sin(math.radians(a)) * r * .88, 1.2, 3, .3, 0, -a + 90, 0, col=[ROSA + '!', LIMA + '!', '#6EC6FF!'][(k + i) % 3])
    m.cono(0, 33, -2, 3.6, 9, 3.4, col='#B89C6E', lados=8)
    for s in (-1, 1): m.cono(s * 5.4, 26, -2, 1.6, 8, 1.6, col='#CDB487', lados=6); m.cono(0, 26, -2 + s * 5, 1.6, 8, 1.6, col='#CDB487', lados=6)
    m.esf(0, 39, -2, .9, .9, .9, col='#FFE36B!', lados=6); m.guardar()

# ------------------------------------------------------------------ enemigos (miran hacia -z)
def enemigos():
    m = M('dron_fumigacion')  # hace de buitre: los "ala" son los brazos con rotor
    m.cil(0, 0, 0, 2.2, 1.6, 2.2, 90, 0, 0, col=DOM, lados=10); m.esf(0, .2, 0, 2.0, 1.5, 2.4, col=VENENO, lados=10)
    m.esf(0, .2, -1.3, 1.2, 1, .6, col=DOM2, lados=8); m.esf(-.4, .35, -1.55, .3, .3, .2, col='#FF4B3E!', lados=6); m.esf(.4, .35, -1.55, .3, .3, .2, col='#FF4B3E!', lados=6)
    m.caja(0, -1.1, 0, 3.6, .12, .12, col=DOM2)
    for x in (-1.6, -.5, .5, 1.6): m.cono(x, -1.35, 0, .22, .4, .22, 180, 0, 0, col=VENENO + '!', lados=5)
    m.caja(0, .2, 1.3, .2, .8, .7, col=DOM)
    for g, s in (('ala_i', -1), ('ala_d', 1)):
        m.grupo(g, s * 1.0, .2, 0); m.caja(s * 1.1, 0, 0, 2.2, .14, .3, col=DOM2); m.cil(s * 2.3, .15, 0, .6, .35, .6, col=DOM, lados=8)
        m.cil(s * 2.3, .38, 0, 2.6, .05, .3, col='#9AA0A6', lados=4); m.cil(s * 2.3, .38, 0, .3, .05, 2.6, col='#9AA0A6', lados=4)
    m.guardar()

    m = M('talador')  # hace de triciclo kamikaze: la "helice" es la sierra
    m.caja(0, 0, 0, 2.6, 1.8, 3.0, col='#D9A21B'); m.caja(0, .2, 1.4, 2.2, 1.4, 1.0, col=DOM)
    m.caja(0, 1.2, .3, 1.6, .5, 1.6, col=DOM2); m.esf(-.6, .4, -1.52, .4, .4, .1, col='#FF4B3E!', lados=6); m.esf(.6, .4, -1.52, .4, .4, .1, col='#FF4B3E!', lados=6)
    for s in (-1, 1): m.tubo((s * 1.3, -.2, -.6), (s * .5, -.2, -2.1), .18, DOM2)
    m.cil(0, -.9, .6, .7, .7, .7, 90, 0, 0, col=DOM, lados=8); m.tubo((0, -.9, 1.1), (0, -.9, 2.2), .25, '#2A2622')
    m.grupo('helice', 0, -.2, -2.3)
    m.cil(0, 0, 0, 3.2, .12, 3.2, 90, 0, 0, col='#C9CED3', lados=16); m.cil(0, 0, -.05, 1.0, .16, 1.0, 90, 0, 0, col=DOM2, lados=8)
    for i in range(8): a = i * 45; m.caja(math.cos(math.radians(a)) * 1.65, math.sin(math.radians(a)) * 1.65, 0, .35, .35, .1, 0, 0, a + 45, col='#F4F4EC')
    m.guardar()

    m = M('avispon_dominio')  # hace de cazador: un avispón de lata que copió a las avispas
    m.esf(0, 0, 1.3, 1.5, 1.4, 2.4, col='#E8C21B', lados=10)
    for z in (.7, 1.5, 2.2): m.cil(0, 0, z, 1.45, .25, 1.35, 90, 0, 0, col=DOM2, lados=10)
    m.esf(0, .1, -.5, 1.2, 1.1, 1.2, col=DOM, lados=9); m.esf(0, .1, -1.6, 1.0, .9, .9, col='#E8C21B', lados=8)
    m.esf(-.45, .3, -1.95, .45, .5, .3, col='#FF4B3E!', lados=6); m.esf(.45, .3, -1.95, .45, .5, .3, col='#FF4B3E!', lados=6)
    m.cono(0, -.3, 3.3, .35, 1.4, .35, 90, 0, 0, col=DOM2, lados=6)
    for s in (-1, 1):
        m.caja(s * 1.9, .9, -.3, 3, .06, 1.2, 0, s * 10, s * 18, col='#BFE8FF'); m.tubo((s * .5, -.6, -.5), (s * 1.3, -1.4, -.9), .08, DOM2)
        m.tubo((s * .3, .7, -2), (s * .8, 1.5, -2.6), .06, DOM2)
    m.guardar()

    m = M('flor_escupe')  # hace de torreta: una flor carnívora que escupe semillas
    m.tubo((0, 0, 0), (.3, 2.6, 0), .6, '#3F7A2A')
    for i in range(5): a = i * 72; m.caja(math.cos(math.radians(a)) * 1.8, .4, math.sin(math.radians(a)) * 1.8, 3.4, .12, 1.3, 0, -a, 8, col=HOJA2)
    m.grupo('canon', .3, 3.2, 0)
    m.esf(0, 0, 0, 2.6, 2.4, 2.6, col='#B3265A', lados=10)
    for i in range(6): a = i * 60; m.esf(math.cos(math.radians(a)) * 1.3, math.sin(math.radians(a)) * 1.3, .9, 1.6, 1.6, .5, 0, 0, a, col=ROSA, lados=7)
    m.cil(0, 0, -1.2, 1.2, .5, 1.2, 90, 0, 0, col='#3A0F1C', lados=10); m.cil(0, 0, -1.35, .8, .3, .8, 90, 0, 0, col=LIMA + '!', lados=8)
    for s in (-1, 1): m.esf(s * .7, 1.1, -1.0, .35, .35, .25, col='#FFE36B!', lados=6)
    m.guardar()

    m = M('barril_veneno')  # hace de lavadora: barril de fumigar que tiran desde arriba
    m.cil(0, 0, 0, 1.8, 2.4, 1.8, col='#D9A21B', lados=12); m.cil(0, .7, 0, 1.85, .2, 1.85, col=DOM2, lados=12); m.cil(0, -.7, 0, 1.85, .2, 1.85, col=DOM2, lados=12)
    m.caja(0, 0, -.92, .9, .9, .05, 0, 0, 45, col='#1C1512'); m.esf(0, 0, -.95, .3, .3, .05, col=VENENO + '!', lados=6)
    m.cil(.4, 1.3, 0, .4, .4, .4, col=DOM, lados=6); m.esf(.4, 1.6, 0, .5, .3, .5, col=VENENO + '!', lados=6)
    m.guardar()

    m = M('globo_vigilancia')  # hace de mina: globo espía del Dominio, revienta si te acercas
    m.esf(0, 1.2, 0, 3.4, 3.8, 3.4, col='#E4E4DC', lados=12)
    for i in range(6): a = i * 30; m.esf(0, 1.2, 0, 3.45, 3.85, .25, 0, a, 0, col='#9AA0A6', lados=12)
    m.tubo((0, -.7, 0), (0, -1.6, 0), .05, DOM2); m.esf(0, -2.1, 0, 1.1, 1.0, 1.1, col=DOM, lados=8)
    m.cil(0, -2.1, -.55, .6, .3, .6, 90, 0, 0, col=DOM2, lados=8); m.esf(0, -2.1, -.72, .4, .4, .1, col='#FF4B3E!', lados=8)
    m.caja(0, 2.4, -1.72, 1.6, .5, .05, col='#C1272D'); m.guardar()

    m = M('polilla_luna')  # hace de manta: polilla enorme y mansa que se posa en el vidrio
    m.esf(0, 0, 0, .9, .8, 3.4, col='#D8E8C8', lados=8); m.esf(0, .1, -1.8, .9, .8, .8, col='#E8F4DC', lados=8)
    for s in (-1, 1):
        m.tubo((s * .2, .4, -2.1), (s * 1.0, 1.0, -3.4), .05, '#C9B88E'); m.caja(s * 1.05, 1.0, -3.4, .7, .05, .25, 0, 0, 0, col='#C9B88E')
        m.esf(s * .38, .2, -2.15, .3, .3, .2, col='#1C1512', lados=6)
    for g, s in (('ala_i', -1), ('ala_d', 1)):
        m.grupo(g, s * .5, .2, 0)
        m.esf(s * 2.4, 0, -.6, 4.6, .1, 3.2, 0, s * -12, 0, col='#B8E0A0', lados=10); m.esf(s * 2.0, .04, 1.6, 3.4, .1, 2.8, 0, s * 18, 0, col='#A8D890', lados=10)
        m.esf(s * 2.6, .1, -.6, 1.2, .1, 1.2, col='#F2C230!', lados=8); m.tubo((s * 3.0, 0, 2.6), (s * 3.6, 0, 5.2), .25, '#B8E0A0')
    m.guardar()

# ------------------------------------------------------------------ la Madre Enjambre
def reina():
    m = M('madre_enjambre')
    m.esf(0, 0, 6, 8, 7, 13, col='#E8B21B', lados=14)
    for i in range(5): m.cil(0, 0, 1.6 + i * 2.2, 8.1, .8, 7.1, 90, 0, 0, col='#2A1F18', lados=14)
    m.cono(0, -.6, 13.4, 1.4, 5, 1.4, 90, 0, 0, col='#2A1F18', lados=8)
    m.esf(0, .6, -2, 6, 5.4, 6.4, col='#3A2A1E', lados=12)
    m.esf(0, .8, -6.6, 5.6, 5, 4.6, col='#E8B21B', lados=12)
    for s in (-1, 1):
        m.esf(s * 2.4, 1.6, -8.2, 2.6, 3.4, 1.8, 0, s * 20, 0, col='#5A1E3A', lados=10); m.esf(s * 2.6, 2.0, -8.9, .8, .8, .4, col='#FFC0DA!', lados=6)
        m.tubo((s * 1.6, -1.6, -8.6), (s * .6, -3.4, -9.6), .45, '#2A1F18')
        for k in range(3): z = -3 + k * 2.2; m.curva([(s * 4, -2.6, z), (s * 7, -5.4, z - 1), (s * 8, -9.5, z - 2)], .45, .3, '#2A1F18')
    m.cil(0, 3.6, -6, 1.6, .5, 1.6, col='#FFE36B!', lados=8)
    for i in range(5): a = i * 72; m.cono(math.cos(math.radians(a)) * 1.6, 4.4, -6 + math.sin(math.radians(a)) * 1.6, .5, 1.6, .5, col='#FFE36B!', lados=5)
    m.grupo('collar', 0, -1.2, -4.2)
    m.cil(0, 0, 0, 7, 1.6, 6.4, 80, 0, 0, col=DOM, lados=12); m.cil(0, 0, -.2, 7.2, .5, 6.6, 80, 0, 0, col='#C1272D!', lados=12)
    for i in range(6): a = i * 60; m.caja(math.cos(math.radians(a)) * 3.5, math.sin(math.radians(a)) * 3.2, 0, 1.2, 1.2, 2, 0, 0, a, col=DOM2)
    for n, (x, y, z) in enumerate(((-2.2, 4.2, -9), (2.2, 4.2, -9), (-1, 5.2, -8.4), (1, 5.2, -8.4)), 1):
        m.grupo('antena%d' % n, x, y, z); s = -1 if x < 0 else 1; alto = 7 if n < 3 else 9.5
        m.tubo((0, 0, 0), (s * 2.6, alto * .6, -2.4), .38, DOM); m.tubo((s * 2.6, alto * .6, -2.4), (s * 3.4, alto, -3.4), .3, DOM)
        m.cil(s * 3.4, alto + .4, -3.4, 1.6, .25, 1.6, 0, 0, 0, col=DOM2, lados=8); m.esf(s * 3.4, alto + 1.0, -3.4, 1.1, 1.1, 1.1, col='#FF4B3E!', lados=8)
        m.cil(0, 0, 0, 1.4, .8, 1.4, col='#C1272D', lados=8)
    for g, s in (('ala_i', -1), ('ala_d', 1)):
        m.grupo(g, s * 4, 4.6, -1.5)
        m.esf(s * 8, .6, 1, 17, .3, 7, 0, s * -14, s * 8, col='#D8F0FF', lados=12); m.esf(s * 6.5, .2, 5.5, 12, .3, 5, 0, s * 12, s * 4, col='#C4E6FA', lados=12)
        for k in range(4): m.tubo((0, .4, 0), (s * (5 + k * 3.5), .8, -1 + k * 1.6), .12, '#7A5A2A')
    m.guardar()

# ------------------------------------------------------------------ el Colibrí de Lata y su arma
def colibri():
    m = M('colibri_fuera')  # se monta sobre la tosferina: lata chafada, pico, cola y dos rotores
    m.cil(0, .55, .2, 2.5, 3.6, 2.3, 90, 0, 0, col='#B8C4BC', lados=12)
    for z in (-1.2, .1, 1.4): m.cil(0, .55, z, 2.55, .22, 2.35, 90, 0, 0, col='#B5541C', lados=12)
    m.caja(.7, 1.3, .6, 1.2, .1, 1.6, 8, 20, -14, col='#8C8780'); m.caja(-.8, .1, -.6, 1.0, .1, 1.3, -6, -15, 12, col='#8C8780')
    m.cono(0, .7, 3.6, .25, 2.6, .25, 90, 0, 0, col='#2A2622', lados=6)
    for i, a in enumerate((-30, -10, 10, 30)): m.caja(math.sin(math.radians(a)) * 1.2, .9 + abs(a) * .01, -3.2, .35, .06, 2.4, 10, a, 0, col=['#E0457B', '#3FA7A0', '#8DB600', '#E0457B'][i])
    for s in (-1, 1): m.tubo((s * .9, 1.4, .4), (s * 2.6, 3.4, .4), .09, '#8C8780'); m.cil(s * 2.6, 3.5, .4, .5, .5, .5, col='#2A2622', lados=8)
    for g, s in (('rotor_i', -1), ('rotor_d', 1)):
        m.grupo(g, s * 2.6, 3.8, .4)
        for k in range(3): a = k * 120; m.caja(math.cos(math.radians(a)) * 1.6, 0, math.sin(math.radians(a)) * 1.6, 3.2, .06, .4, 0, -a, 0, col='#D9E6E2')
    m.guardar()

    m = M('colibri_cabina')  # cabina abierta: hojas en el tablero, hamaquita y un colibrí que se mece
    for i in range(9):
        x = -1.0 + i * .25; m.caja(x, -.27 + (i % 3) * .02, .98, .12, .02, .34, 0, R.uniform(-40, 40), 0, col=[HOJA, HOJA2, LIMA][i % 3])
    for s in (-1, 1):
        for k in range(4): m.caja(s * (1.05 + k * .05), -.1 + k * .18, .7 - k * .05, .1, .32, .02, 0, s * 20, s * 25, col=[HOJA2, LIMA][k % 2])
        m.tubo((s * 1.0, .55, .9), (s * 1.3, .9, .7), .03, '#8C8780')
    m.curva([(-1.25, .1, -.1), (-1.2, -.08, .1), (-1.15, -.12, .35), (-1.1, -.06, .6), (-1.05, .12, .75)], .05, .05, '#E0457B')
    for k in range(5): m.tubo((-1.25 + k * .05, .1 + (k in (0, 4)) * 0, -.1 + k * .21), (-1.22 + k * .04, -.1, -.05 + k * .2), .012, '#F2C230')
    m.grupo('colibri', .55, -.27, .95)
    m.tubo((0, 0, 0), (0, .08, 0), .01, '#2A2622'); m.esf(0, .12, 0, .07, .06, .1, col='#3FA7A0', lados=6); m.esf(0, .15, -.06, .05, .05, .05, col='#E0457B', lados=6)
    m.cono(0, .15, -.13, .01, .08, .01, -90, 0, 0, col='#2A2622', lados=4); m.caja(-.06, .13, .01, .08, .01, .05, 0, 0, 30, col='#8DB600'); m.caja(.06, .13, .01, .08, .01, .05, 0, 0, -30, col='#8DB600')
    m.guardar()

    m = M('arma_6')  # Escupe Semillas: una calabaza seca con boquilla de flauta
    m.esf(0, 0, .55, .42, .38, .9, col='#C98B3A', lados=10); m.esf(0, 0, .55, .44, .40, .2, col='#7A4E2B', lados=10)
    m.tubo((0, .02, 1.0), (0, .02, 1.7), .07, '#8A6A3A'); m.cil(0, .02, 1.72, .2, .08, .2, 90, 0, 0, col='#5E3A1E', lados=8)
    for i in range(3): m.caja(0, .3, .2 + i * .3, .35, .03, .2, 0, i * 40, 15, col=[HOJA2, LIMA, HOJA][i])
    m.esf(0, .45, .55, .08, .08, .08, col='#8DB600!', lados=6); m.guardar()

for fn in (arbol, rama, cascada, pared, panal, ceiba, helecho, caracol, enemigos, reina, colibri): fn()
