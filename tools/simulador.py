#!/usr/bin/env python3
"""Simulador de reglas de Cromacorre (espejo de Assets/Scripts/Motor.cs).
Comprueba que cada nivel tenga solución con una búsqueda en anchura sobre las
entradas posibles en cada paso: nada, izquierda, derecha, abajo.
Uso: python3 tools/simulador.py Assets/Cromacorre/Niveles/*.json
"""
import json, sys
from collections import deque

BLOQUES = {'#': ('neutro', -1), '=': ('normal', 0), 'R': ('normal', 1), 'Y': ('normal', 2),
           'A': ('normal', 4), 'N': ('normal', 3), 'V': ('normal', 6), 'L': ('normal', 5),
           'X': ('cerrojo', -1)}
for d in '1234567':
    BLOQUES[d] = ('puerta', int(d))
CELDAS = {'P', 'M', 'r', 'y', 'a', '~', 'k', 'c', '^', 'e'}
DIRS = {'N': (0, 0, 1), 'S': (0, 0, -1), 'E': (1, 0, 0), 'O': (-1, 0, 0)}


def add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def neg(a): return (-a[0], -a[1], -a[2])
def mul(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def cross(a, b):  # igual que Vector3.Cross de Unity
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def cargar(ruta):
    d = json.load(open(ruta, encoding='utf-8'))
    bloques, celdas, inicio = {}, {}, None
    for y, capa in enumerate(d['capas']):
        filas = capa['filas']
        for i, fila in enumerate(filas):
            z = len(filas) - 1 - i
            for x, ch in enumerate(fila):
                if ch in BLOQUES:
                    bloques[(x, y, z)] = BLOQUES[ch]
                elif ch in CELDAS:
                    if ch == 'P': inicio = (x, y, z)
                    else: celdas[(x, y, z)] = ch
                elif ch not in '. ':
                    raise ValueError(f'{ruta}: símbolo desconocido {ch!r} en capa {y} fila {i}')
    assert inicio, 'falta P'
    return d, bloques, celdas, inicio


def mezclar(c, t):
    return {'r': 1, 'y': 2, 'a': 4}[t] | c


class Motor:
    def __init__(self, bloques, celdas):
        self.b, self.c = bloques, celdas
        self.llaves_total = sum(1 for v in celdas.values() if v == 'k')

    def bloque(self, q, abiertas):
        if q in abiertas: return None
        return self.b.get(q)

    def pisable(self, q, color, abiertas):
        b = self.bloque(q, abiertas)
        return b is not None and b[0] == 'normal' and b[1] == color

    def paso(self, p, n, f, color, llaves, abiertas, entrada):
        """Devuelve (estado nuevo, evento) o (None, 'muerte')."""
        r = cross(n, f)
        if entrada in (-1, 1):
            d = mul(r, entrada)
            s = add(p, d)
            bs = self.bloque(s, abiertas)
            if bs is None and self.pisable(sub(s, n), color, abiertas):
                f = d  # gira en el suelo y sigue con el paso normal
            elif bs is not None and self.pisable(s, color, abiertas):
                return (p, neg(d), f, color, llaves, abiertas), 'lateral_concavo'
            elif bs is None and self.bloque(sub(s, n), abiertas) is None and self.pisable(sub(p, n), color, abiertas):
                return (sub(s, n), d, f, color, llaves, abiertas), 'lateral_convexo'
        elif entrada == 2:
            q = sub(p, mul(n, 2))
            if self.bloque(q, abiertas) is None and self.pisable(sub(p, n), color, abiertas):
                return (q, neg(n), f, color, llaves, abiertas), 'abajo'

        a = add(p, f)
        ba = self.bloque(a, abiertas)
        if ba is not None:
            if ba[0] == 'puerta' and ba[1] == color:
                abiertas = abiertas | {a}
            elif ba[0] == 'cerrojo' and llaves >= self.llaves_total:
                abiertas = abiertas | {a}
            elif self.pisable(a, color, abiertas):
                return (p, neg(f), n, color, llaves, abiertas), 'concavo'
            else:
                return None, 'choque'
        bajo = sub(a, n)
        if self.bloque(bajo, abiertas) is not None:
            if self.pisable(bajo, color, abiertas):
                return (a, n, f, color, llaves, abiertas), 'plano'
            return None, 'color'
        return (sub(a, n), f, neg(n), color, llaves, abiertas), 'convexo'

    def llegar(self, estado, recogidas):
        p, n, f, color, llaves, abiertas = estado
        ch = self.c.get(p)
        if ch in ('r', 'y', 'a'): color = mezclar(color, ch)
        elif ch == '~': color = 0
        elif ch == 'k' and p not in recogidas:
            llaves += 1
            recogidas = recogidas | {p}
        elif ch == '^': return None, recogidas, 'picos'
        elif ch == 'M': return 'META', recogidas, 'meta'
        return (p, n, f, color, llaves, abiertas), recogidas, ch


def resolver(ruta, max_pasos=400):
    d, bloques, celdas, inicio = cargar(ruta)
    m = Motor(bloques, celdas)
    f0 = DIRS[d.get('direccion', 'N')]
    ini = (inicio, (0, 1, 0), f0, 0, 0, frozenset())
    cola = deque([(ini, frozenset(), [])])
    vistos = {(ini, frozenset())}
    nombres = {0: '·', -1: 'I', 1: 'D', 2: 'B'}
    while cola:
        est, rec, camino = cola.popleft()
        if len(camino) > max_pasos: continue
        for e in (0, -1, 1, 2):
            nuevo, ev = m.paso(*est, e)
            if nuevo is None: continue
            if nuevo[0] != est[0]:
                nuevo, rec2, ev2 = m.llegar(nuevo, rec)
                if nuevo == 'META':
                    return camino + [nombres[e]]
                if nuevo is None: continue
            else:
                rec2 = rec
            clave = (nuevo, rec2)
            if clave in vistos: continue
            vistos.add(clave)
            cola.append((nuevo, rec2, camino + [nombres[e]]))
    return None


if __name__ == '__main__':
    ok = True
    for ruta in sys.argv[1:]:
        sol = resolver(ruta)
        if sol:
            entradas = [(i, s) for i, s in enumerate(sol) if s != '·']
            print(f'✔ {ruta}: {len(sol)} pasos; entradas {entradas}')
        else:
            ok = False
            print(f'✘ {ruta}: SIN SOLUCIÓN')
    sys.exit(0 if ok else 1)
