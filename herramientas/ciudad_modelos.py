# Genera los modelos de texto del Mundo 4, Ciudad Plomo y Neón: python3 ciudad_modelos.py
import math, random, sys
sys.path.insert(0, '/home/claude/chatarra-celeste/herramientas')
from selva_modelos_base import M, f
R = random.Random(11)
PLOMO, PLOMO2, PLOMO3 = '#23262F', '#2E323C', '#3A3E48'
CIAN, MAGENTA, AMBAR = '#19E3FF', '#FF2E93', '#FFB000'
NEON = [CIAN + '!', MAGENTA + '!', AMBAR + '!', '#8A5CFF!']

def ventanas(m, cx, cz, w, d, y0, y1, paso=5.5, luces=.55):
    # franjas de ventanas en las cuatro caras; muchas apagadas para que no parezca un panal
    for y in [y0 + 3 + i * paso for i in range(int((y1 - y0 - 4) / paso))]:
        for cara in range(4):
            if R.random() > luces: continue
            col = R.choice(['#FFE3A0!', '#9FEFFF!', '#FFD07A!', '#3C4250', '#3C4250'])
            largo = (w if cara < 2 else d) * R.uniform(.35, .9)
            if cara == 0: m.caja(cx + R.uniform(-.2, .2) * w, y, cz - d / 2 - .06, largo, 1.6, .1, col=col)
            if cara == 1: m.caja(cx + R.uniform(-.2, .2) * w, y, cz + d / 2 + .06, largo, 1.6, .1, col=col)
            if cara == 2: m.caja(cx - w / 2 - .06, y, cz + R.uniform(-.2, .2) * d, .1, 1.6, largo, col=col)
            if cara == 3: m.caja(cx + w / 2 + .06, y, cz + R.uniform(-.2, .2) * d, .1, 1.6, largo, col=col)

def antena(m, x, y, z, alto):
    m.tubo((x, y, z), (x, y + alto, z), .25, '#4A4F5A'); m.esf(x, y + alto + .4, z, .7, .7, .7, col='#FF3030!', lados=6)

def edificios():
    m = M('edificio_a'); h = 110
    m.caja(0, h / 2, 0, 20, h, 20, col=PLOMO2); m.caja(0, 1.5, 0, 22, 3, 22, col=PLOMO)
    for y in (30, 60, 90): m.caja(0, y, 0, 20.6, .6, 20.6, col=CIAN + '!')
    ventanas(m, 0, 0, 20, 20, 3, h); m.caja(4, h + 2.5, 3, 6, 5, 6, col=PLOMO3); m.cil(-5, h + 3, -4, 4, 6, 4, col='#4A4F5A', lados=8)
    antena(m, -6, h, 6, 14); antena(m, 6, h, -6, 8); m.guardar()

    m = M('edificio_b'); y = 0
    for i, (w, hh) in enumerate(((28, 55), (21, 45), (14, 40))):
        m.caja(0, y + hh / 2, 0, w, hh, w, col=[PLOMO, PLOMO2, PLOMO3][i]); ventanas(m, 0, 0, w, w, y, y + hh, luces=.5)
        m.caja(0, y + hh + .3, 0, w + .6, .6, w + .6, col=[MAGENTA, CIAN, AMBAR][i] + '!'); y += hh
    antena(m, 0, y, 0, 22); m.guardar()

    m = M('edificio_c'); h = 92
    m.cil(0, h / 2, 0, 18, h, 18, col=PLOMO2, lados=12)
    for k in range(9): m.cil(0, 8 + k * 10, 0, 18.6, .7, 18.6, col=(CIAN if k % 2 else MAGENTA) + '!', lados=12)
    for k in range(22):
        a = R.uniform(0, 6.28); yy = R.uniform(5, h - 4); m.caja(math.cos(a) * 9.1, yy, math.sin(a) * 9.1, 2.6, 1.4, .1, 0, -math.degrees(a) + 90, 0, col=R.choice(['#FFE3A0!', '#9FEFFF!']))
    m.cono(0, h + 5, 0, 13, 10, 13, col=PLOMO3, lados=12); antena(m, 0, h + 10, 0, 16); m.guardar()

def anuncio():
    m = M('anuncio')  # cartel de neón con un ojo que te sigue ("anuncios que te reconocen")
    m.caja(0, 0, 0, 22, 12, 1, col='#15171C'); m.caja(0, 0, -.55, 20.6, 10.6, .1, col='#3B0F2A')
    for (x, y, w, h) in ((0, 6, 22.4, .4), (0, -6, 22.4, .4), (-11, 0, .4, 12.4), (11, 0, .4, 12.4)): m.caja(x, y, -.6, w, h, .2, col=MAGENTA + '!')
    for k in range(5): m.caja(-7 + k * 3.5, -4.2, -.65, 2.4, .5, .1, col=CIAN + '!')
    m.tubo((-6, -6, 0), (-6, -16, 0), .4, '#4A4F5A'); m.tubo((6, -6, 0), (6, -16, 0), .4, '#4A4F5A')
    m.grupo('ojo', 0, 1, -.8)
    m.esf(0, 0, 0, 7.4, 4.6, 1.2, col='#F2F6FF!', lados=12); m.esf(0, 0, -.5, 3.4, 3.4, .6, col=CIAN + '!', lados=12); m.esf(0, 0, -.8, 1.6, 1.6, .3, col='#0A0B10', lados=10)
    m.esf(.7, .7, -.95, .5, .5, .1, col='#FFFFFF!', lados=6); m.guardar()

def calle():
    m = M('puente_peatonal')  # pasarela de vidrio entre torres: se salta o se pasa por debajo
    m.caja(0, 0, 0, 104, 4.4, 7, col='#2E4A5A'); m.caja(0, -2.4, 0, 104, .5, 7.4, col=PLOMO3)
    for y in (2.3, -2.3): m.caja(0, y, -3.6, 104, .25, .25, col=CIAN + '!')
    for k in range(13): m.caja(-48 + k * 8, 0, -3.55, .3, 4.4, .2, col=PLOMO)
    for k in range(5): x = -36 + k * 18; m.esf(x, .2, 0, .8, 1.8, .8, col='#1C1E24', lados=6)  # siluetas caminando
    m.guardar()

    m = M('auto_volador')
    m.caja(0, 0, 0, 2.4, 1.1, 5, col=R.choice(['#C1272D', '#E8E4D8', '#2B5DAA'])); m.caja(0, .8, -.3, 2, .8, 2.6, col='#9FEFFF'); m.caja(0, -.65, 0, 2.2, .1, 4.6, col=CIAN + '!')
    for s in (-1, 1): m.caja(s * .9, .1, 2.52, .5, .25, .05, col='#FF3030!'); m.caja(s * .9, .1, -2.52, .5, .25, .05, col='#FFF3C0!')
    m.guardar()

    m = M('farola')
    m.tubo((0, 0, 0), (0, 12, 0), .25, '#4A4F5A'); m.tubo((0, 12, 0), (2.4, 12.8, 0), .2, '#4A4F5A'); m.caja(2.6, 12.6, 0, 1.8, .4, .8, col='#FFD07A!')
    m.caja(0, 6, -.3, .1, 3, .5, col=R.choice(NEON)); m.guardar()

def metro():
    m = M('tunel')  # 40 m de túnel: paredes de azulejo, techo con lámparas, vías en el suelo
    for s in (-1, 1):
        m.caja(s * 29, 16, 0, 2, 34, 40, col='#4F5A5A'); m.caja(s * 27.9, 4, 0, .1, 1.2, 40, col=AMBAR)
        for k in range(4): m.caja(s * 27.9, 12, -15 + k * 10, .1, 6, 7, col=R.choice(['#7A3E1C', '#3B6E6A', '#6A3B6E', '#2B5DAA']))  # carteles viejos
        m.tubo((s * 27.6, 22, -20), (s * 27.6, 21, 20), .3, '#1C1E24'); m.tubo((s * 27.6, 23, -20), (s * 27.6, 22.4, 20), .2, '#1C1E24')
    m.caja(0, 33.5, 0, 60, 3, 40, col='#353B3E')
    for k in range(4): m.caja(0, 31.9, -15 + k * 10, 1.2, .3, 6, col='#FFE3A0!')
    for x in (-8, -5, 5, 8): m.caja(x, -.4, 0, .4, .3, 40, col='#8C8780')
    for k in range(10): m.caja(-6.5, -.55, -18 + k * 4, 4.2, .2, .8, col='#3E2A1E'); m.caja(6.5, -.55, -18 + k * 4, 4.2, .2, .8, col='#3E2A1E')
    m.guardar()

    m = M('pilar')
    m.caja(0, 16, 0, 5, 34, 5, col='#6A6A62')
    for k in range(4): m.caja(0, 3 + k * 1.4, -2.56, 5.1, .7, .1, col=['#FFB000', '#15171C'][k % 2])
    for k in range(3): m.caja(R.uniform(-1, 1), R.uniform(8, 20), -2.56, R.uniform(1.5, 3.5), R.uniform(1, 3), .1, col=R.choice(NEON))
    m.esf(0, 30, -2.6, .6, .6, .3, col='#FF3030!', lados=6); m.guardar()

def cristal():
    m = M('cristal_piso')  # piso de oficinas de la torre de cristal, cruza todo el camino
    m.caja(0, 0, 0, 100, 1.4, 16, col='#B9D6DE'); m.caja(0, .75, -8.05, 100, .2, .2, col=CIAN + '!'); m.caja(0, -.75, -8.05, 100, .2, .2, col=CIAN + '!')
    for k in range(10):
        x = -45 + k * 10 + R.uniform(-2, 2); m.caja(x, 1.3, R.uniform(-4, 4), 3, 1.2, 1.6, col='#E8E4D8'); m.caja(x, 2.3, 0, 1.2, .9, .1, col='#9FEFFF!')
        if k % 3 == 0: m.cil(x + 3, 1.2, 4, .8, 1.2, .8, col='#8A5A3A', lados=6); m.esf(x + 3, 2.8, 4, 1.4, 1.6, 1.4, col='#3F8A3E', lados=7)
    for k in range(6): m.tubo((-40 + k * 16, -.7, 0), (-40 + k * 16, -6, 0), .08, '#C8CCD4'); m.caja(-40 + k * 16, -6.3, 0, 1.6, .4, 1.6, col='#FFF3C0!')
    m.guardar()

    m = M('cristal_pared')  # fachada interior de vidrio, 200 m, mira a +x
    for k in range(25):
        z = -96 + k * 8; m.caja(0, 30, z, .6, 60, .6, col='#C8CCD4'); m.caja(.2, 30, z + 4, .1, 60, 7.4, col=['#7FB7C6', '#8FC3D0', '#6FA9BA'][k % 3])
    for y in (10, 25, 40, 55): m.caja(.4, y, 0, .3, .4, 200, col=['#C8CCD4', CIAN + '!'][int(y) % 2])
    m.guardar()

def peaje():
    m = M('arco_peaje')  # arco del peaje del Almirante: se pasa por debajo
    for s in (-1, 1):
        m.caja(s * 32, 12, 0, 5, 24, 6, col=PLOMO3); m.caja(s * 32, 26, 0, 7, 4, 8, col=PLOMO2)
        m.caja(s * 32, 6, -3.05, 3, 4, .1, col='#FFE3A0!')
    m.caja(0, 23, 0, 70, 5, 6, col=PLOMO2); m.caja(0, 20.4, -3.1, 70, .4, .2, col=AMBAR + '!')
    for k in range(7):
        x = -24 + k * 8; m.cil(x, 23, -3.1, 3.2, .2, 3.2, 90, 0, 0, col=AMBAR, lados=12); m.cil(x, 23, -3.25, 2.2, .2, 2.2, 90, 0, 0, col='#B07A00', lados=12)
        m.esf(x, 19.6, -1, .6, .6, .6, col=('#FF3030!' if k % 2 else AMBAR + '!'), lados=6)
    for k in range(9): m.caja(-28 + k * 7, 18.6, 0, 6, .5, .5, col=['#C1272D', '#E8E4D8'][k % 2])
    m.guardar()

    m = M('torre_puente')  # torre del puente colgante, con tirantes
    for s in (-1, 1): m.caja(s * 5, 45, 0, 3.5, 90, 4, col='#5A5F6A')
    for y in (40, 70, 88): m.caja(0, y, 0, 14, 3, 4.4, col='#4A4F5A')
    for k in range(6): m.tubo((s * 0, 86, 0), (0, 2, -20 - k * 12), .3, '#8C9099'); m.tubo((0, 86, 0), (0, 2, 20 + k * 12), .3, '#8C9099')
    m.esf(0, 91, 0, 1.2, 1.2, 1.2, col='#FF3030!', lados=6); m.guardar()

    m = M('azotea_huerto')  # el secreto: un huerto en una azotea con un telescopio prohibido
    m.caja(0, 14, 0, 26, 28, 22, col=PLOMO); ventanas(m, 0, 0, 26, 22, 0, 28)
    m.caja(0, 28.3, 0, 26.4, .6, 22.4, col=PLOMO3)
    for k in range(4):
        x = -8 + k * 5.4; m.caja(x, 29.1, 2, 4, 1, 9, col='#6B4A2E')
        for j in range(4): m.esf(x + R.uniform(-1, 1), 30.2, -1.5 + j * 2.2, 1, R.uniform(.8, 1.6), 1, col=R.choice(['#3F8A3E', '#5EA33A', '#2F6B3A']), lados=6)
        m.esf(x, 31, 5, .4, .4, .4, col=R.choice(['#E0457B', '#FFB000', '#C1272D']), lados=6)
    m.tubo((7, 28.6, -7), (7.6, 31.5, -7.4), .15, '#4A4F5A'); m.cil(7.8, 33, -7.6, .8, 4.2, .8, 35, 20, 0, col='#C9A24A', lados=8); m.esf(9, 34.8, -8.4, .7, .7, .7, col='#9FEFFF!', lados=6)
    for k in range(9): x = -12 + k * 3; m.esf(x, 33 + .5 * math.sin(k), 9, .35, .35, .35, col='#FFE3A0!', lados=6)
    m.tubo((-12, 33, 9), (12, 33, 9), .03, '#2A2622'); m.tubo((-12, 28.6, 9), (-12, 33, 9), .1, '#4A4F5A'); m.tubo((12, 28.6, 9), (12, 33, 9), .1, '#4A4F5A')
    m.guardar()

# ------------------------------------------------------------------ enemigos (miran hacia -z)
def enemigos():
    m = M('patrulla')  # hace de buitre: patrulla voladora, los "ala" son los brazos con rotor
    m.caja(0, 0, 0, 2.6, 1.1, 4.8, col='#E8E4D8'); m.caja(0, .2, .4, 2.7, .5, 2.2, col='#15171C'); m.caja(0, .8, .2, 2.1, .7, 2.4, col='#3C4250')
    m.caja(-.55, 1.25, .2, 1, .25, .5, col='#FF3030!'); m.caja(.55, 1.25, .2, 1, .25, .5, col='#2E7BFF!')
    for s in (-1, 1): m.caja(s * .85, .1, -2.42, .6, .3, .05, col='#FFF3C0!')
    for g, s in (('ala_i', -1), ('ala_d', 1)):
        m.grupo(g, s * 1.2, .3, 0); m.caja(s * 1.1, 0, 0, 2, .15, .4, col=PLOMO3); m.cil(s * 2.2, .2, 0, 1.0, .3, 1.0, col=PLOMO, lados=10); m.cil(s * 2.2, .25, 0, 1.1, .05, 1.1, col=CIAN + '!', lados=10)
    m.guardar()

    m = M('caza_vibora')  # hace de cazador: el caza de Víbora, negro y rojo
    m.cono(0, 0, -1.2, .9, 4.6, .7, -90, 0, 0, col='#15171C', lados=8); m.caja(0, 0, 1.2, 1.6, .9, 3.2, col='#15171C'); m.esf(0, .45, -.6, .7, .5, 1.6, col='#C1272D!', lados=8)
    for s in (-1, 1):
        m.caja(s * 2.3, -.1, .9, 3.4, .12, 2.6, 0, s * -18, 0, col='#8E1B24'); m.caja(s * 3.6, -.1, 1.8, .9, .1, 1, 0, 0, 0, col='#FF2E2E!')
        m.cil(s * .7, 0, 2.9, .5, .8, .5, 90, 0, 0, col='#2A2D35', lados=8); m.cil(s * .7, 0, 3.32, .38, .05, .38, 90, 0, 0, col='#FF6A3A!', lados=8)
        m.caja(s * .7, .8, 2.4, .1, 1.2, .9, s * 0, 0, s * 15, col='#8E1B24')
    m.guardar()

    m = M('moto_neon')  # hace de triciclo kamikaze: moto voladora, la "helice" es la rueda delantera
    m.caja(0, 0, .6, .9, 1, 3.4, col='#15171C'); m.caja(0, .5, .2, .7, .3, 1.2, col=MAGENTA + '!'); m.esf(0, .9, .9, .5, .5, .5, col='#C8CCD4', lados=8)
    m.cil(0, 0, 2.5, 1.6, .5, 1.6, 0, 0, 90, col='#2A2D35', lados=12); m.cil(0, 0, 2.5, 1.7, .2, 1.7, 0, 0, 90, col=CIAN + '!', lados=12)
    m.esf(0, .3, -1.4, .4, .3, .1, col='#FFF3C0!', lados=6)
    m.grupo('helice', 0, 0, -1.3)
    m.cil(0, 0, 0, 2.0, .45, 2.0, 90, 0, 0, col='#2A2D35', lados=12); m.cil(0, 0, -.1, 2.1, .2, 2.1, 90, 0, 0, col=MAGENTA + '!', lados=12)
    for k in range(3): m.caja(0, 0, 0, 1.8, .15, .1, 0, 0, k * 60, col='#C8CCD4')
    m.guardar()

    m = M('francotirador')  # hace de torreta: caseta de azotea con rifle y mira láser
    m.caja(0, 1.4, 0, 3.4, 2.8, 3.4, col=PLOMO3); m.caja(0, 3, 0, 3.8, .4, 3.8, col=PLOMO2); antena(m, 1.3, 3.2, 1.3, 2)
    m.grupo('canon', 0, 3.8, 0)
    m.esf(0, 0, 0, 1.3, 1.1, 1.3, col='#2A2D35', lados=8); m.esf(0, .1, -.9, .5, .4, .3, col='#FF3030!', lados=6)
    m.cil(0, 0, -2.4, .25, 3.6, .25, 90, 0, 0, col='#15171C', lados=6); m.cil(0, .45, -1.4, .3, 1.2, .3, 90, 0, 0, col='#4A4F5A', lados=6)
    m.tubo((0, .45, -2), (0, .45, -14), .03, '#FF3030!'); m.guardar()

    m = M('pantalla_anuncio')  # hace de lavadora: pantalla de anuncios que te tiran encima
    m.caja(0, 0, 0, 4.4, 2.8, .4, col='#15171C'); m.caja(0, 0, -.22, 4, 2.4, .05, col=MAGENTA + '!')
    m.esf(0, 0, -.27, 1.6, 1.0, .05, col='#F2F6FF!', lados=10); m.esf(0, 0, -.3, .6, .6, .05, col=CIAN + '!', lados=8)
    for s in (-1, 1): m.cil(s * 2.4, 1.5, 0, .7, .2, .7, col=PLOMO3, lados=8)
    m.guardar()

    m = M('baliza')  # hace de mina: baliza flotante de tránsito, revienta si te acercas
    m.cono(0, 0, 0, 1.6, 3.4, 1.6, col='#FF6A00', lados=8)
    for y in (-.4, .6): m.cil(0, y, 0, 1.6 - (y + 1.7) * .4, .3, 1.6 - (y + 1.7) * .4, col='#F2F6FF!', lados=8)
    m.cil(0, -1.8, 0, 2.4, .3, 2.4, col='#15171C', lados=8); m.esf(0, 1.9, 0, .5, .5, .5, col=AMBAR + '!', lados=6); m.guardar()

    m = M('polilla_neon')  # hace de manta: polilla de neón que come luz y apaga el tablero
    m.esf(0, 0, 0, .8, .7, 3, col='#2A1E3A'); m.esf(0, .1, -1.6, .8, .7, .7, col='#3A2A4E', lados=8)
    for s in (-1, 1): m.tubo((s * .2, .4, -1.9), (s * 1.1, 1.1, -3.2), .05, CIAN + '!'); m.esf(s * .36, .2, -1.95, .3, .3, .2, col=MAGENTA + '!', lados=6)
    for g, s in (('ala_i', -1), ('ala_d', 1)):
        m.grupo(g, s * .5, .2, 0)
        m.esf(s * 2.4, 0, -.5, 4.4, .1, 3, 0, s * -12, 0, col='#3A2A4E', lados=10); m.esf(s * 2.4, .04, -.5, 3, .1, 1.8, 0, s * -12, 0, col=MAGENTA + '!', lados=10)
        m.esf(s * 2.0, .04, 1.6, 3.2, .1, 2.6, 0, s * 18, 0, col='#2A1E3A', lados=10); m.esf(s * 2.0, .08, 1.6, 1.6, .1, 1.2, 0, s * 18, 0, col=CIAN + '!', lados=10)
    m.guardar()

# ------------------------------------------------------------------ El Cobrador
def cobrador():
    m = M('el_cobrador')  # torre de peaje que camina: piernas, caja fuerte y cabeza
    m.caja(0, 24, 0, 13, 16, 10, col=PLOMO3); m.caja(0, 16.4, 0, 14, 1.2, 11, col=PLOMO)
    for s in (-1, 1): m.caja(s * 4.2, 29, -5.05, 3, 3.6, .1, col='#FFE3A0!'); m.esf(s * 4.2, 28.6, -5.1, .8, 1.2, .2, col='#1C1E24', lados=6)
    m.caja(0, 31.6, -5.1, 8, .5, .2, col=MAGENTA + '!'); m.caja(0, 18.6, -5.1, 12, .4, .2, col=AMBAR + '!')
    for k in range(5): m.caja(0, 17.5 + k * 3.2, 5.05, 13.2, .3, .1, col='#4A4F5A')
    m.cil(0, 26, 5.4, 3, 1, 3, 90, 0, 0, col='#4A4F5A', lados=10)
    for g, s in (('pierna_i', -1), ('pierna_d', 1)):
        m.grupo(g, s * 4.4, 16, 0)
        m.tubo((0, 0, 0), (s * .8, -8, -1.4), 1.3, PLOMO2); m.esf(s * .8, -8, -1.4, 2.1, 2.1, 2.1, col=PLOMO, lados=8)
        m.cil(s * .8, -8, -3.3, 1.5, .4, 1.5, 90, 0, 0, col='#C1272D!', lados=8)
        m.tubo((s * .8, -8, -1.4), (s * .6, -15, 0), 1.1, PLOMO2); m.caja(s * .6, -15.6, -1, 3.6, 1.4, 6, col=PLOMO)
        for k in (-1, 0, 1): m.caja(s * .6 + k * 1.1, -15.9, -4.2, .8, .8, 1, col='#4A4F5A')
    m.grupo('caja', 0, 23, -5.2)
    m.cil(0, 0, 0, 7.4, .8, 7.4, 90, 0, 0, col='#5A5F6A', lados=14); m.cil(0, 0, -.45, 6.6, .3, 6.6, 90, 0, 0, col='#6E7480', lados=14)
    m.cil(0, 0, -.7, 2.2, .5, 2.2, 90, 0, 0, col='#C9A24A', lados=10); m.caja(0, 0, -1.0, .4, 1.8, .2, col='#8C6A1E')
    for k in range(8): a = k * 45; m.cil(math.cos(math.radians(a)) * 3.1, math.sin(math.radians(a)) * 3.1, -.65, .5, .4, .5, 90, 0, 0, col='#C8CCD4', lados=6)
    m.caja(2.6, -2.6, -.7, 1.4, .5, .4, col=AMBAR + '!')
    m.grupo('cabeza', 0, 32.4, 0)
    m.caja(0, 2.4, 0, 10, 4.8, 8, col=PLOMO2); m.cono(0, 6, 0, 8, 2.6, 6.4, col='#C1272D', lados=4)
    m.esf(0, 2.6, -4.1, 2.4, 2.4, .6, col='#F2F6FF!', lados=12); m.esf(0, 2.6, -4.5, 1.2, 1.2, .3, col=CIAN + '!', lados=10); m.esf(0, 2.6, -4.7, .5, .5, .2, col='#0A0B10', lados=8)
    m.esf(0, 7.8, 0, .9, .9, .9, col=AMBAR + '!', lados=6); m.caja(0, .4, -4.05, 6, .6, .1, col=MAGENTA + '!')
    for g, s in (('brazo_i', -1), ('brazo_d', 1)):
        m.grupo(g, s * 6.6, 28, -2)
        m.cil(0, 0, 0, 1.6, 1.2, 1.6, 0, 0, 90, col=PLOMO, lados=8)
        for k in range(8): m.caja(s * (1.6 + k * 1.6), 0, 0, 1.6, .7, .7, col=['#C1272D', '#E8E4D8'][k % 2])
        m.esf(s * 14.4, 0, 0, .6, .6, .6, col='#FF3030!', lados=6)
    m.guardar()

# ------------------------------------------------------------------ la Navaja y su arma
def navaja():
    m = M('navaja_fuera')  # se monta sobre la tosferina: alas en flecha, dos turbinas y un faro de bicicleta
    m.cono(0, .7, 3.2, .9, 2.8, .9, 90, 0, 0, col='#15171C', lados=8)
    for s in (-1, 1):
        m.caja(s * 3.3, .55, -.3, 4.8, .12, 2.8, 0, s * -24, 0, col='#1C1E24'); m.caja(s * 5.4, .9, -1.4, .14, 1.2, 1.2, 0, 0, 0, col='#1C1E24')
        m.cil(s * 1.5, .45, -2.0, .9, 2.8, .9, 90, 0, 0, col='#2A2D35', lados=10); m.cil(s * 1.5, .45, -3.45, .7, .1, .7, 90, 0, 0, col='#19E3FF!', lados=10)
    m.cil(0, 1.25, 4.1, .42, .3, .42, 90, 0, 0, col='#C8CCD4', lados=10); m.cil(0, 1.25, 4.27, .3, .05, .3, 90, 0, 0, col='#FFF3C0!', lados=10)
    m.tubo((0, 1.0, 3.9), (0, 1.25, 4.0), .05, '#8C8780'); m.guardar()

    m = M('navaja_cabina')  # cabina cerrada con pantallas; Cafetera ofendida: no hay enchufe
    for s in (-1, 1):
        m.curva([(s * 1.2, -.25, 1.05), (s * 1.05, .5, .6), (s * .7, .85, -.1)], .04, .04, '#15171C')
    m.curva([(-.75, .85, -.1), (0, .98, .0), (.75, .85, -.1)], .04, .04, '#15171C'); m.tubo((0, .98, 0), (0, .2, 1.1), .03, '#15171C')
    for i, (x, col) in enumerate(((-.62, '#19E3FF!'), (0, '#0D3A44'), (.62, '#FF2E93!'))):
        m.caja(x, -.16, .98, .42, .26, .03, 18, 0, 0, col='#15171C'); m.caja(x, -.16, .965, .36, .2, .02, 18, 0, 0, col=col)
    for k in range(5): m.caja(-.02 + k * .03, -.2 + (k % 3) * .03, .955, .018, .06 + (k % 2) * .05, .01, 18, 0, 0, col='#19E3FF!')
    m.esf(0, -.16, .955, .05, .05, .01, col='#FFB000!', lados=6)
    m.curva([(.95, -.28, .75), (1.0, -.45, .6), (.98, -.62, .55)], .015, .015, '#2A2622'); m.caja(.98, -.66, .55, .05, .06, .03, col='#C8CCD4')
    m.guardar()

    m = M('arma_7')  # Misiles Cerrojo: cajón con cuatro tubos
    m.caja(0, 0, .6, .5, .5, 1.3, col='#2A2D35')
    for x in (-.12, .12):
        for y in (-.12, .12): m.cil(x, y, 1.27, .17, .1, .17, 90, 0, 0, col='#15171C', lados=8); m.cil(x, y, 1.3, .1, .05, .1, 90, 0, 0, col='#FF3030!', lados=6)
    m.caja(0, .3, .5, .3, .1, .5, col='#19E3FF!'); m.guardar()

for fn in (edificios, anuncio, calle, metro, cristal, peaje, enemigos, cobrador, navaja): fn()
