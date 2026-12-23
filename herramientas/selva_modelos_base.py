import math, random
D = '/home/claude/chatarra-celeste/Assets/Resources/Modelos/'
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

