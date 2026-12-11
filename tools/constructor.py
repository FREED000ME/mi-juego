#!/usr/bin/env python3
"""Constructor de niveles de Cromacorre por "tortuga".

Se describe la ruta del corredor (recto, girar, subir, bajar, portal…) y el
constructor coloca los bloques de apoyo y las celdas. Luego exporta el JSON por
capas que lee el juego. Siempre se comprueba con tools/simulador.py.
"""
import json

UP, DOWN = (0, 1, 0), (0, -1, 0)
CHAR = {0: '=', 1: 'R', 2: 'Y', 3: 'N', 4: 'A', 5: 'L', 6: 'V', -1: '#'}
DIR = {(0, 0, 1): 'N', (0, 0, -1): 'S', (1, 0, 0): 'E', (-1, 0, 0): 'O'}


def add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def mul(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


class Torre:
    def __init__(self, titulo, pista, velocidad=2.5, direccion=(0, 0, 1), forma='cubo', cielo=0, efecto=''):
        self.meta = dict(titulo=titulo, pista=pista, velocidad=velocidad, direccion=DIR[direccion],
                         forma=forma, cielo=cielo, efecto=efecto)
        self.bloques, self.celdas, self.din = {}, {}, []
        self.p, self.f, self.n, self.color = (0, 0, 0), direccion, UP, 0
        self.ruta = []          # celdas por las que pasa el corredor (en orden)
        self.celdas[self.p] = 'P'
        self.bloque(sub(self.p, self.n), self.ch())

    # --- utilidades
    def ch(self, c=None): return CHAR[self.color if c is None else c]

    def bloque(self, q, ch):
        if q in self.celdas:
            raise ValueError(f'{self.meta["titulo"]}: bloque {ch} sobre celda {self.celdas[q]} en {q}')
        prev = self.bloques.get(q)
        if prev is not None and prev != ch:
            raise ValueError(f'{self.meta["titulo"]}: choque de bloques {prev}/{ch} en {q}')
        self.bloques[q] = ch

    def celda(self, q, ch):
        if q in self.bloques:
            raise ValueError(f'{self.meta["titulo"]}: celda {ch} dentro de bloque en {q}')
        prev = self.celdas.get(q)
        if prev is not None and prev != ch:
            raise ValueError(f'{self.meta["titulo"]}: celda ocupada {prev}/{ch} en {q}')
        self.celdas[q] = ch

    @property
    def derecha(self): return cross(self.n, self.f)

    def avanzar(self, apoyo=None):
        self.p = add(self.p, self.f)
        self.bloque(sub(self.p, self.n), apoyo or self.ch())
        self.ruta.append(self.p)
        return self.p

    # --- segmentos
    def recto(self, k, lado=None, abajo=None, muros=(), apoyo=None, picos=(), celdas=None):
        """lado=(i, ±1, simbolo) pone una celda junto al apoyo i (1..k) del lado indicado;
        abajo=(i, simbolo) la pone debajo del apoyo i; muros = índices con '#' encima;
        picos = índices con picos en el camino; celdas = {i: simbolo} en el camino."""
        inicio = self.p
        for i in range(1, k + 1):
            q = self.avanzar(apoyo)
            if i in muros: self.bloque(q, '#')
            if i in picos: self.celda(q, '^')
            if celdas and i in celdas: self.celda(q, celdas[i])
        if lado:
            i, s, simb = lado
            q = add(inicio, mul(self.f, i))
            self.celda(add(sub(q, self.n), mul(self.derecha, s)), simb)
        if abajo:
            i, simb = abajo
            q = add(inicio, mul(self.f, i))
            self.celda(sub(q, mul(self.n, 2)), simb)
        return self

    def girar(self, lado, muro=True):
        """lado +1 = derecha, -1 = izquierda. El muro de enfrente hace que no girar sea un choque."""
        if muro: self.bloque(add(self.p, self.f), '#')
        self.f = mul(self.derecha, lado)
        return self

    def en_camino(self, simb):
        q = self.avanzar()
        self.celda(q, simb)
        if simb in 'rya': self.color = {'r': 1, 'y': 2, 'a': 4}[simb] | self.color
        elif simb == '~': self.color = 0
        elif simb == '!': self.color = 7 ^ self.color if 1 <= self.color <= 6 else self.color
        return self

    def tinta(self, t): return self.en_camino(t)

    def puerta(self, color=None):
        c = self.color if color is None else color
        q = add(self.p, self.f)
        self.bloque(q, str(c))
        self.bloque(sub(q, self.n), self.ch())
        self.p = q
        self.ruta.append(q)
        return self

    def cerrojo(self):
        q = add(self.p, self.f)
        self.bloque(q, 'X')
        self.bloque(sub(q, self.n), self.ch())
        self.p = q
        self.ruta.append(q)
        return self

    def subir(self, h):
        base = add(self.p, self.f)
        self.bloque(sub(base, self.n), self.ch())
        for j in range(h): self.bloque(add(base, mul(self.n, j)), self.ch())
        self.p = add(base, mul(self.n, h))
        self.ruta.append(self.p)
        return self

    def bajar(self, h):
        b = sub(self.p, self.n)
        p1 = add(sub(self.p, self.n), self.f)
        for j in range(1, h + 1): self.bloque(add(b, mul(DOWN, j)), self.ch())
        self.bloque(add(p1, mul(DOWN, h + 1)), self.ch())
        self.p = add(p1, mul(DOWN, h))
        self.ruta.append(self.p)
        return self

    def slalom(self, largo=7, arriba=3, debajo=6, estrella_abajo=None):
        """Tira flotante: muro arriba en 'arriba' y muro debajo en 'debajo'. Hay que pasar por
        debajo (deslizar abajo) y volver (abajo otra vez)."""
        inicio = self.p
        self.recto(largo, muros=(arriba,))
        self.bloque(sub(add(inicio, mul(self.f, debajo)), mul(self.n, 2)), '#')
        if estrella_abajo:
            self.celda(sub(add(inicio, mul(self.f, estrella_abajo)), mul(self.n, 2)), '*')
        return self

    def portal(self, salto, par='o'):
        q = self.avanzar()
        self.celda(q, par)
        d = add(q, salto)
        self.celda(d, par.upper())
        self.bloque(sub(d, self.n), self.ch())
        self.p = d
        self.ruta.append(d)
        return self

    def dinamico(self, simbolo, **props):
        self.din.append(dict(simbolo=simbolo, **props))
        return self

    def recto_dinamico(self, simbolos):
        """Cada carácter de 'simbolos' es el apoyo de un paso ('-' = apoyo normal del color actual)."""
        for s in simbolos:
            self.avanzar(None if s == '-' else s)
        return self

    def meta_final(self, k=1):
        for _ in range(k - 1): self.avanzar()
        q = self.avanzar()
        self.celda(q, 'M')
        return self

    def poner(self, q, simb):
        (self.bloque if simb in '#=RYANVLX1234567' or any(d['simbolo'] == simb for d in self.din) else self.celda)(q, simb)
        return self

    # --- exportar
    def json(self):
        todo = list(self.bloques) + list(self.celdas)
        mn = [min(q[i] for q in todo) for i in range(3)]
        mx = [max(q[i] for q in todo) for i in range(3)]
        X, Y, Z = (mx[i] - mn[i] + 1 for i in range(3))
        grid = [[['.'] * X for _ in range(Z)] for _ in range(Y)]
        for q, c in list(self.bloques.items()) + list(self.celdas.items()):
            x, y, z = (q[i] - mn[i] for i in range(3))
            grid[y][z][x] = c
        capas = [{'filas': [''.join(grid[y][z]) for z in reversed(range(Z))]} for y in range(Y)]
        d = dict(self.meta)
        if self.din: d['dinamicos'] = self.din
        d['capas'] = capas
        return d

    def guardar(self, ruta):
        with open(ruta, 'w', encoding='utf-8') as fh:
            json.dump(self.json(), fh, ensure_ascii=False, indent=1)
