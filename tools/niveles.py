#!/usr/bin/env python3
"""Define los 15 niveles de Cromacorre y los guarda en Assets/Cromacorre/Niveles/.
Cada nivel añade un efecto nuevo y es un poco más largo que el anterior.
Uso: python3 tools/niveles.py && python3 tools/simulador.py Assets/Cromacorre/Niveles/*.json
"""
import os, glob
from constructor import Torre

OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'Cromacorre', 'Niveles')
D, I = +1, -1


def extra(t, pasos, primero=D):
    """Alarga el nivel con un zigzag (giro, tramo, giro de vuelta) antes de la meta."""
    lado = primero
    while pasos > 0:
        a = min(3, pasos)
        t.girar(lado).recto(a)
        pasos -= a
        b = min(4, max(1, pasos))
        t.girar(-lado).recto(b)
        pasos -= b
        lado = -lado
    return t


def carril_mancha(t, i, ancho=2):
    """Carril perpendicular al camino en la celda i de la ruta, con una mancha que lo cruza."""
    q = t.ruta[i]
    apoyo = (q[0], q[1] - 1, q[2])
    ch = t.bloques[apoyo]
    for j in range(1, ancho + 1):
        for s in (+1, -1):
            t.bloque((apoyo[0] + s * j, apoyo[1], apoyo[2]), ch)
    t.celda((q[0] - ancho, q[1], q[2]), 'e')


def n01():
    t = Torre('1 · Cristal', 'Desliza a la derecha o a la izquierda para girar. Solo pisas tu color.',
              2.3, cielo=0, efecto='Girar')
    t.recto(4).girar(D).recto(3).tinta('r').recto(4, lado=(3, I, '*'))
    t.girar(I).recto(5, abajo=(3, '*')).girar(I).recto(3).girar(D).recto(5, lado=(3, D, '*')).meta_final()
    return t


def n02():
    t = Torre('2 · Paredes', 'Si chocas con una pared de tu color, la subes. Sin suelo al lado, ruedas a la pared del bloque.',
              2.4, cielo=1, efecto='Subir paredes y rodar')
    t.recto(2).tinta('r').recto(3).subir(2).recto(5, muros=(4,), lado=(2, I, '*'))
    t.bajar(2).recto(3).subir(3).recto(4, abajo=(2, '*')).girar(D).recto(5, muros=(3,), lado=(5, D, '*')).meta_final()
    return t


def n03():
    t = Torre('3 · Mezcla', 'Rojo + amarillo = naranja. Las puertas solo se abren con su color.',
              2.5, cielo=2, efecto='Mezclas y puertas')
    t.recto(2).tinta('r').recto(3).tinta('y').recto(2).puerta().recto(4, lado=(2, I, '*'))
    t.en_camino('~').recto(2).tinta('a').recto(2).tinta('y').recto(3, abajo=(2, '*')).puerta()
    t.recto(2).girar(I).recto(2).en_camino('~').recto(1).tinta('r').recto(1).tinta('a').recto(2).puerta()
    t.recto(4, lado=(3, D, '*'), abajo=(1, 'S')).meta_final()
    return t


def n04():
    t = Torre('4 · Bajo el puente', 'Desliza hacia abajo para pasar debajo del bloque, y otra vez para volver arriba.',
              2.6, cielo=3, efecto='Pasar por debajo')
    t.recto(2).tinta('a').recto(3).slalom().recto(5, abajo=(3, '*')).girar(D).recto(3)
    t.slalom(largo=8, arriba=2, debajo=6).recto(4, lado=(2, I, '*')).subir(2).recto(5, abajo=(4, '*')).meta_final()
    return t


def n05():
    t = Torre('5 · Dos llaves', 'Junta todas las llaves para abrir el cerrojo. Algunas están en los costados o debajo.',
              2.7, cielo=4, efecto='Llaves y cerrojo')
    t.recto(2).tinta('y').recto(5, lado=(3, D, 'k')).girar(I).recto(4, abajo=(2, '*')).girar(D)
    t.recto(5, abajo=(3, 'k')).subir(2).recto(5, lado=(2, I, '*')).cerrojo().recto(4, abajo=(2, '*'))
    extra(t, 14)
    t.meta_final()
    return t


def n06():
    t = Torre('6 · Portales', 'Entra en un portal y sales por su pareja. Mira bien hacia dónde sales.',
              2.7, cielo=5, efecto='Teletransportadores')
    t.recto(2).tinta('r').recto(3).portal((3, 3, 4)).recto(4, lado=(2, D, '*')).girar(D).recto(3)
    t.portal((2, 4, -3), 'q').recto(4, abajo=(3, '*')).subir(1).recto(3).girar(I).recto(4, lado=(3, I, '*'))
    extra(t, 19)
    t.meta_final()
    return t


def n07():
    t = Torre('7 · Complementos', 'El símbolo ! invierte tu color: rojo↔verde, amarillo↔morado, azul↔naranja.',
              2.8, cielo=6, efecto='Inversión de color')
    t.recto(2).tinta('r').recto(3).en_camino('!').recto(3).girar(D).recto(4, lado=(2, I, '*'))
    t.en_camino('!').recto(2).tinta('y').recto(3).en_camino('!').recto(4, abajo=(2, '*'))
    t.subir(2).recto(2).en_camino('!').recto(1).puerta().recto(4, lado=(3, D, '*'), abajo=(1, 'S'))
    extra(t, 11)
    t.meta_final()
    return t


def n08():
    t = Torre('8 · Espejo', 'El símbolo ? invierte los controles: derecha es izquierda hasta el próximo ?.',
              2.8, cielo=7, efecto='Controles invertidos')
    t.recto(2).tinta('a').recto(3).en_camino('?').recto(2).girar(D).recto(4, lado=(2, D, '*')).girar(I)
    t.recto(3).en_camino('?').recto(2).girar(I).recto(4, abajo=(2, '*')).en_camino('?').recto(2)
    t.girar(D).recto(5, lado=(3, I, '*')).en_camino('?').recto(2)
    extra(t, 17)
    t.meta_final()
    return t


def n09():
    t = Torre('9 · Parpadeo', 'Los bloques que parpadean desaparecen a ratos. Si se van bajo tus pies, caes.',
              2.9, cielo=8, efecto='Bloques intermitentes')
    t.dinamico('i', tipo='intermitente', color=2, periodo=4, encendido=3, desfase=0)
    t.dinamico('j', tipo='intermitente', color=2, periodo=4, encendido=3, desfase=2)
    t.recto(2).tinta('y').recto(3).recto_dinamico('-i-').recto(2, lado=(1, D, '*')).girar(I).recto_dinamico('-j-j')
    t.recto(3, abajo=(2, '*')).subir(2).recto_dinamico('i-ij').recto(3, lado=(2, I, '*'))
    extra(t, 19)
    t.meta_final()
    return t


def n10():
    t = Torre('10 · Camaleón', 'Estos bloques cambian de color con el ritmo. Písalos cuando sean de tu color.',
              3.0, cielo=9, efecto='Bloques de color cíclico')
    t.dinamico('h', tipo='ciclo', colores=[1, 4], periodo=2)
    t.dinamico('g', tipo='ciclo', colores=[1, 1, 2], periodo=1)
    t.recto(2).tinta('r').recto(3).recto_dinamico('h').recto(3, lado=(2, D, '*')).recto_dinamico('g')
    t.girar(D).recto(4, abajo=(2, '*')).recto_dinamico('hh').recto(2).subir(2).recto(2)
    t.recto_dinamico('g').recto(4, lado=(3, I, '*'))
    extra(t, 24)
    t.meta_final()
    return t


def n11():
    t = Torre('11 · Pistones', 'El mapa se mueve: hay plataformas que van y vienen. Llegan justo a tiempo si no te desvías.',
              3.0, cielo=10, efecto='Plataformas móviles')
    t.dinamico('m', tipo='movil', color=4, eje='x', amplitud=2, periodo=2)
    t.recto(2).tinta('a').recto(4)
    # plataforma que viene desde el costado hasta el camino
    t.avanzar('m')
    t.recto(3, lado=(2, D, '*')).girar(I).recto(4, abajo=(2, 'S')).recto(3, abajo=(2, '*'))
    t.subir(2).recto(5, lado=(4, D, '*'))
    extra(t, 30)
    t.meta_final()
    return t


def n12():
    t = Torre('12 · Manchas', 'Las manchas patrullan el camino. Pasa cuando no estén o rueda al costado. Los discos guardan tu avance.',
              3.1, cielo=11, efecto='Enemigos y puntos de control')
    t.recto(2).tinta('r').recto(3).en_camino('c').recto(5, lado=(2, I, '*'))
    t.girar(D).recto(5, abajo=(3, '*')).en_camino('c').recto(3).subir(2).recto(6, lado=(5, D, '*'))
    extra(t, 29)
    t.meta_final()
    carril_mancha(t, 4)
    carril_mancha(t, 15)
    return t


def n13():
    t = Torre('13 · Panal', 'Torre de hexágonos: el limpiador te devuelve al cristal para mezclar de nuevo.',
              3.1, forma='hexagono', cielo=12, efecto='Formas: hexágonos')
    t.recto(2).tinta('y').recto(3).tinta('a').recto(4, lado=(2, D, '*')).subir(2).recto(3).en_camino('~')
    t.recto(2).tinta('r').recto(3).girar(I).recto(4, abajo=(3, '*')).tinta('y').recto(2).puerta()
    t.recto(3).bajar(2).recto(3).en_camino('!').recto(4, lado=(3, I, '*'))
    extra(t, 14)
    t.meta_final()
    return t


def n14():
    t = Torre('14 · Columnas', 'Picos en el camino: rodéalos por el costado o por debajo.',
              3.2, forma='cilindro', cielo=13, efecto='Formas: columnas y picos')
    t.recto(2).tinta('a').recto(6, picos=(4,), lado=(2, I, '*')).girar(D).recto(6, picos=(3,), abajo=(5, 'S'))
    t.subir(3).recto(6, picos=(2, 5), abajo=(3, '*')).girar(I).recto(4).en_camino('!').recto(3)
    t.slalom(largo=7, arriba=3, debajo=6).recto(5, picos=(3,), lado=(4, D, '*'))
    extra(t, 15)
    t.meta_final()
    return t


def n15():
    t = Torre('15 · Corona', 'La torre final: todo lo aprendido, a toda velocidad.',
              3.3, forma='gema', cielo=14, efecto='Formas: gemas · todo junto')
    t.dinamico('i', tipo='intermitente', color=3, periodo=4, encendido=3)
    t.recto(2).tinta('r').recto(2).tinta('y').recto(3, lado=(2, D, 'k')).subir(2).recto(3)
    t.portal((-3, 3, 2)).recto(4, abajo=(2, '*')).en_camino('?').recto(2).girar(I).recto(3)
    t.en_camino('?').recto(2).recto_dinamico('-i-').girar(D).recto(4, lado=(3, I, '*'))
    t.en_camino('!').recto(3, abajo=(2, 'k')).en_camino('!').recto(2).cerrojo().slalom(largo=7, arriba=3, debajo=6)
    t.recto(4, lado=(3, D, '*'))
    extra(t, 8)
    t.meta_final()
    return t


if __name__ == '__main__':
    for f in glob.glob(os.path.join(OUT, '*.json')): os.remove(f)
    for i, fn in enumerate([n01, n02, n03, n04, n05, n06, n07, n08, n09, n10, n11, n12, n13, n14, n15], 1):
        t = fn()
        nombre = t.meta['titulo'].split('·')[1].strip().lower().replace(' ', '_')
        for a, b in (('á', 'a'), ('é', 'e'), ('í', 'i'), ('ó', 'o'), ('ú', 'u'), ('ñ', 'n')): nombre = nombre.replace(a, b)
        t.guardar(os.path.join(OUT, f'{i:02d}_{nombre}.json'))
    print('niveles guardados')
