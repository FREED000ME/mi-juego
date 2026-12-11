#!/usr/bin/env python3
"""Simulador de reglas de Cromacorre (espejo de Assets/Scripts/Motor.cs + Juego.cs).

Comprueba con una búsqueda en anchura sobre las entradas de cada paso
(nada, izquierda, derecha, abajo) que:
  1. la meta se puede alcanzar;
  2. cada estrella se puede recoger y después llegar a la meta;
  3. (informativo) si las tres estrellas caben en una sola carrera.

Uso: python3 tools/simulador.py Assets/Cromacorre/Niveles/*.json
"""
import json, sys
from collections import deque

BLOQUES = {'#': ('neutro', -1), '=': ('normal', 0), 'R': ('normal', 1), 'Y': ('normal', 2),
           'A': ('normal', 4), 'N': ('normal', 3), 'V': ('normal', 6), 'L': ('normal', 5),
           'X': ('cerrojo', -1)}
for _d in '1234567':
    BLOQUES[_d] = ('puerta', int(_d))
CELDAS = set('PMrya~kc^e*SoOqQ!?')
DIRS = {'N': (0, 0, 1), 'S': (0, 0, -1), 'E': (1, 0, 0), 'O': (-1, 0, 0)}
# Mismo orden que Juego.ArribaDe en C#
EJES = [(0, -1, 0), (0, 1, 0), (-1, 0, 0), (1, 0, 0), (0, 0, -1), (0, 0, 1)]
PAREJA = {'o': 'O', 'O': 'o', 'q': 'Q', 'Q': 'q'}


def add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def neg(a): return (-a[0], -a[1], -a[2])
def mul(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def cross(a, b):  # igual que Vector3.Cross de Unity
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def mezclar(c, t): return {'r': 1, 'y': 2, 'a': 4}[t] | c
def invertir(c): return 7 ^ c if 1 <= c <= 6 else c


class Dinamico:
    """Bloque que cambia con el número de paso k (igual que Mapa.Dinamico en C#)."""
    def __init__(self, base, d):
        self.base = base
        self.tipo = d['tipo']
        self.color = d.get('color', 0)
        self.colores = d.get('colores') or [self.color]
        self.periodo = max(1, d.get('periodo', 2))
        self.encendido = d.get('encendido', 1)
        self.desfase = d.get('desfase', 0)
        self.eje = {'x': (1, 0, 0), 'y': (0, 1, 0), 'z': (0, 0, 1)}[d.get('eje', 'x')]
        self.amplitud = max(1, d.get('amplitud', 1))

    def ciclo(self):
        if self.tipo == 'intermitente': return self.periodo
        if self.tipo == 'ciclo': return self.periodo * len(self.colores)
        return self.periodo * 2 * self.amplitud

    def en(self, k):
        """Devuelve (posición, color) o None si no está."""
        kk = k + self.desfase
        if self.tipo == 'intermitente':
            return (self.base, self.color) if kk % self.periodo < self.encendido else None
        if self.tipo == 'ciclo':
            return (self.base, self.colores[(kk // self.periodo) % len(self.colores)])
        s = (kk // self.periodo) % (2 * self.amplitud)
        o = s if s <= self.amplitud else 2 * self.amplitud - s
        return (add(self.base, mul(self.eje, o)), self.color)


def cargar(ruta):
    d = json.load(open(ruta, encoding='utf-8'))
    leyenda = {x['simbolo']: x for x in d.get('dinamicos', [])}
    bloques, celdas, dinamicos, inicio = {}, {}, [], None
    for y, capa in enumerate(d['capas']):
        filas = capa['filas']
        for i, fila in enumerate(filas):
            z = len(filas) - 1 - i
            for x, ch in enumerate(fila):
                p = (x, y, z)
                if ch in leyenda:
                    dinamicos.append(Dinamico(p, leyenda[ch]))
                elif ch in BLOQUES:
                    bloques[p] = BLOQUES[ch]
                elif ch in CELDAS:
                    if ch == 'P': inicio = p
                    elif ch != 'e': celdas[p] = ch
                elif ch not in '. ':
                    raise ValueError(f'{ruta}: símbolo desconocido {ch!r} en capa {y} fila {i}')
    assert inicio, 'falta P'
    return d, bloques, celdas, dinamicos, inicio


class Nivel:
    def __init__(self, ruta):
        self.d, self.estaticos, self.celdas, self.din, self.inicio = cargar(ruta)
        self.llaves_total = sum(1 for v in self.celdas.values() if v == 'k')
        self.estrellas = sorted(p for p, v in self.celdas.items() if v == '*')
        self.portales = {v: p for p, v in self.celdas.items() if v in PAREJA}
        L = 1
        for x in self.din:
            c = x.ciclo()
            a, b = L, c
            while b: a, b = b, a % b
            L = L * c // a
        self.L = L
        self._cache = {}

    def mapa(self, k):
        k %= self.L
        if k not in self._cache:
            m = dict(self.estaticos)
            for x in self.din:
                r = x.en(k)
                if r: m[r[0]] = ('normal', r[1])
            self._cache[k] = m
        return self._cache[k]


def arriba_de(m, p):
    for d in EJES:
        if add(p, d) in m: return neg(d)
    return (0, 1, 0)


def paso(m, p, n, f, color, llaves, total, abiertas, e):
    """Una decisión de Motor.Paso. Devuelve (p, n, f, abiertas, tipo) o (None, tipo)."""
    def bloque(q):
        return None if q in abiertas else m.get(q)
    def pisable(q):
        b = bloque(q)
        return b is not None and b[0] == 'normal' and b[1] == color
    r = cross(n, f)
    if e in (-1, 1):
        d = mul(r, e)
        s = add(p, d)
        bs = bloque(s)
        if bs is None and pisable(sub(s, n)):
            f = d
        elif bs is not None and pisable(s):
            return p, neg(d), f, abiertas, 'lateral_concavo'
        elif bs is None and bloque(sub(s, n)) is None and pisable(sub(p, n)):
            return sub(s, n), d, f, abiertas, 'lateral_convexo'
    elif e == 2:
        q = sub(p, mul(n, 2))
        if bloque(q) is None and pisable(sub(p, n)):
            return q, neg(n), f, abiertas, 'abajo'
    a = add(p, f)
    ba = bloque(a)
    if ba is not None:
        if (ba[0] == 'puerta' and ba[1] == color) or (ba[0] == 'cerrojo' and llaves >= total):
            abiertas = abiertas | {a}
        elif pisable(a):
            return p, neg(f), n, abiertas, 'concavo'
        else:
            return None, 'choque'
    bajo = sub(a, n)
    if bloque(bajo) is not None:
        if pisable(bajo): return a, n, f, abiertas, 'plano'
        return None, 'color'
    return sub(a, n), f, neg(n), abiertas, 'convexo'


def resolver(ruta, max_pasos=700):
    nv = Nivel(ruta)
    f0 = DIRS[nv.d.get('direccion', 'N')]
    idx = {p: i for i, p in enumerate(nv.estrellas)}
    # estado: p, n, f, color, llaves(frozenset), abiertas, inv, k%L, estrellas(mask)
    ini = (nv.inicio, (0, 1, 0), f0, 0, frozenset(), frozenset(), False, 0, 0)
    cola = deque([(ini, 0)])
    vistos = {ini}
    mascaras_meta = {}
    primera = None
    while cola:
        est, dist = cola.popleft()
        if dist > max_pasos: continue
        p, n, f, color, llaves, abiertas, inv, k, mask = est
        m = nv.mapa(k)
        m2 = nv.mapa(k + 1)
        for e in (0, -1, 1, 2):
            ee = -e if (inv and e in (-1, 1)) else e
            r = paso(m, p, n, f, color, len(llaves), nv.llaves_total, abiertas, ee)
            if r[0] is None: continue
            p2, n2, f2, ab2, tipo = r
            # tras el paso el mapa avanza: si el apoyo desaparece o un bloque ocupa tu celda, mueres
            def bl(q): return None if q in ab2 else m2.get(q)
            if bl(sub(p2, n2)) is None or bl(p2) is not None: continue
            col2, ll2, inv2, mask2 = color, llaves, inv, mask
            if p2 != p:
                ch = nv.celdas.get(p2)
                if ch in ('r', 'y', 'a'): col2 = mezclar(col2, ch)
                elif ch == '~': col2 = 0
                elif ch == '!': col2 = invertir(col2)
                elif ch == '?': inv2 = not inv2
                elif ch == 'k': ll2 = ll2 | {p2}
                elif ch == '*': mask2 |= 1 << idx[p2]
                elif ch == '^': continue
                elif ch in PAREJA:
                    dest = nv.portales[PAREJA[ch]]
                    nd = arriba_de(m2, dest)
                    cand = [f2, n2] + EJES
                    fd = next(c for c in cand if dot(c, nd) == 0)
                    p2, n2, f2 = dest, nd, fd
                elif ch == 'M':
                    mascaras_meta.setdefault(mask2, dist + 1)
                    if primera is None: primera = dist + 1
                    continue
            nuevo = (p2, n2, f2, col2, ll2, ab2, inv2, (k + 1) % nv.L, mask2)
            if nuevo in vistos: continue
            vistos.add(nuevo)
            cola.append((nuevo, dist + 1))
    return nv, primera, mascaras_meta


if __name__ == '__main__':
    ok = True
    for ruta in sys.argv[1:]:
        nv, pasos, mascaras = resolver(ruta)
        nombre = ruta.split('/')[-1]
        if pasos is None:
            ok = False
            print(f'✘ {nombre}: SIN SOLUCIÓN')
            continue
        n = len(nv.estrellas)
        por_estrella = [any(mk >> i & 1 for mk in mascaras) for i in range(n)]
        todas = (1 << n) - 1 in mascaras
        aviso = ''
        if n != 3: aviso += f' ⚠ tiene {n} estrellas (deberían ser 3)'
        if not all(por_estrella):
            ok = False
            aviso += f' ✘ estrellas inalcanzables: {[nv.estrellas[i] for i, v in enumerate(por_estrella) if not v]}'
        print(f'{"✔" if all(por_estrella) and n == 3 else "•"} {nombre}: meta en {pasos} pasos; '
              f'3 estrellas en una carrera: {"sí" if todas else "no"}{aviso}')
    sys.exit(0 if ok else 1)
