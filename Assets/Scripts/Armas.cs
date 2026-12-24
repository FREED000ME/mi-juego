using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    /// <summary>Algo a lo que se puede apuntar.</summary>
    public interface Blanco { Vector3 Pos { get; } float Radio { get; } bool Vivo { get; } void Recibir(float d, Vector3 p); }

    public class DatoArma
    {
        public string nombre, sonido; public Color color; public float daño, cadencia, vel, calor, cono, alcance; public int perdigones;
    }

    public class Armas
    {
        // El índice es también el de la mira: forma y color propios (ver Interfaz.DibujarMira).
        public static readonly DatoArma[] D =
        {
            new DatoArma { nombre = "TUBOS DE PLOMERÍA", sonido = "tubo", color = new Color(1f, .70f, .28f), daño = 3.4f, cadencia = 6f, vel = 230, calor = .030f, cono = 8, alcance = 190, perdigones = 1 },
            new DatoArma { nombre = "OLLA A PRESIÓN", sonido = "olla", color = new Color(1f, .40f, .34f), daño = 4.5f, cadencia = 1.25f, vel = 170, calor = .16f, cono = 11, alcance = 105, perdigones = 9 },
            new DatoArma { nombre = "CAÑÓN NAVAJA", sonido = "navaja", color = new Color(.25f, .95f, 1f), daño = 5.6f, cadencia = 9f, vel = 340, calor = .022f, cono = 5.5f, alcance = 270, perdigones = 1 },
            new DatoArma { nombre = "AVISPAS", sonido = "avispa", color = new Color(1f, .35f, .78f), daño = 19, cadencia = 2.6f, vel = 95, calor = .05f, cono = 20, alcance = 230, perdigones = 1 },
            new DatoArma { nombre = "BOBINA", sonido = "bobina", color = new Color(.55f, .66f, 1f), daño = 13, cadencia = 4f, vel = 0, calor = .045f, cono = 13, alcance = 130, perdigones = 1 },
            new DatoArma { nombre = "ARPÓN DE GRÚA", sonido = "arpon", color = new Color(1f, .93f, .25f), daño = 36, cadencia = 1.5f, vel = 210, calor = .07f, cono = 7.5f, alcance = 200, perdigones = 1 },
            new DatoArma { nombre = "ESCUPE SEMILLAS", sonido = "semilla", color = new Color(.62f, .95f, .22f), daño = 15, cadencia = 3.4f, vel = 150, calor = .05f, cono = 12, alcance = 210, perdigones = 1 },
            new DatoArma { nombre = "MISILES CERROJO", sonido = "cerrojo", color = new Color(1f, .28f, .3f), daño = 16, cadencia = 1.6f, vel = 70, calor = .07f, cono = 26, alcance = 240, perdigones = 4 },
            new DatoArma { nombre = "RIEL DE TRUENO", sonido = "trueno", color = new Color(.7f, .85f, 1f), daño = 55, cadencia = 1.3f, vel = 600, calor = .12f, cono = 5, alcance = 290, perdigones = 1 },
        };

        struct Bala { public Vector3 p, v; public int arma; public float t, daño; public Blanco obj, ultimo; public bool especial, izq; public int rebotes; }
        struct Rayo { public Vector3 a, b; public float t; }
        readonly Bala[] bs = new Bala[140]; readonly List<Rayo> rayos = new List<Rayo>();

        public int actual, equipada; public int temporal = -1; public float temporalT;
        public float calor, trabada, carga; public float focos = 3; public Blanco objetivo; public Vector3 apunta;
        float cad; bool izq; int rafaga;

        public void Reiniciar()
        {
            for (int i = 0; i < bs.Length; i++) bs[i].t = 0; rayos.Clear();
            actual = equipada = 0; Juego.I.cabina.Arma(0, true); temporal = -1; temporalT = 0; calor = trabada = carga = cad = 0; focos = 3; objetivo = null; apunta = new Vector3(0, 10, 120);
        }
        public void Cambiar()
        {
            if (temporal >= 0) actual = actual == 0 ? 1 : actual == 1 ? temporal : 0; else actual = 1 - Mathf.Min(1, actual);
            if (actual < 2) equipada = actual; Anunciar();
        }
        public void Recoger(int arma) { temporal = arma; temporalT = 20; actual = arma; calor = 0; trabada = 0; Anunciar(); }
        void Anunciar() { Juego.I.cabina.Arma(actual); Juego.I.ui.MiraNueva(actual); Sonidos.Toca("cambio", .8f, .9f + actual * .08f); Vibrar.Ms(25, 100); cad = .12f; rafaga = 0; }

        public void Tick(Entrada en, Nave n, float dt)
        {
            cad -= dt; trabada -= dt; focos = Mathf.Min(3, focos + dt / 14);
            if (en.cambiarArma) Cambiar();
            if (temporal >= 0) { temporalT -= dt; if (temporalT <= 0) { bool usando = actual == temporal; temporal = -1; if (usando) { actual = equipada; Anunciar(); Juego.I.ui.Aviso("SE GASTÓ EL ARMA TEMPORAL"); } } }
            var d = D[actual];
            bool puede = n.manT <= 0 && n.trompo <= 0;
            bool dispara = en.fuego && puede && trabada <= 0 && !en.especial;
            calor = Mathf.Max(0, calor - dt * (dispara ? .06f : .42f));

            // ---- puntería asistida: el blanco más cercano al centro de la nariz
            Vector3 nariz = Quaternion.Slerp(Quaternion.identity, n.actitud, .35f) * Vector3.forward;
            objetivo = null; float mejor = d.cono;
            foreach (var b in Juego.I.Blancos())
            {
                if (!b.Vivo || (b is Enemigo cr && cr.Criatura)) continue; Vector3 r = b.Pos - n.pos; if (r.z < 10 || r.z > d.alcance + 60) continue;
                float ang = Vector3.Angle(nariz, r) - Mathf.Atan2(b.Radio, r.z) * Mathf.Rad2Deg; if (ang < mejor) { mejor = ang; objetivo = b; }
            }
            Vector3 meta = objetivo != null ? objetivo.Pos : n.pos + nariz * 120;
            apunta = Vector3.Lerp(apunta, meta, 1 - Mathf.Exp(-dt * (objetivo != null ? 16 : 10)));

            if (dispara && cad <= 0) Disparar(d, n, nariz);

            // ---- especial: la Gran Tos
            if (en.especial && puede && focos >= 1) { carga = Mathf.Min(1, carga + dt / 1.6f); n.sacudida = Mathf.Max(n.sacudida, carga * .12f); }
            else if (carga > 0)
            {
                if (carga > .35f && focos >= 1 && puede)
                {
                    focos -= 1; Poner(new Bala { p = Boca(n, true), v = (apunta - n.pos).normalized * 120, arma = actual, t = 2.2f, daño = 50 + 110 * carga, especial = true });
                    Sonidos.Toca("tos", 1, .8f); Sonidos.Toca("olla", .9f, .7f); n.sacudida = Mathf.Max(n.sacudida, .45f); Vibrar.Ms(160, 230);
                    for (int i = 0; i < 9; i++) Efectos.Humo(Boca(n, i % 2 == 0), Random.insideUnitSphere * 3, .35f, Garaje.Humo(new Color(.12f, .1f, .1f, .6f)), 1, false);
                }
                carga = 0;
            }
            Mover(dt);
        }
        static Vector3 Boca(Nave n, bool i) { return Juego.I.cabina.Punto(new Vector3(i ? -.47f : .47f, -.34f, 2.75f)); }
        void Poner(Bala b) { for (int i = 0; i < bs.Length; i++) if (bs[i].t <= 0) { bs[i] = b; return; } }

        /// <summary>Misiles Cerrojo: cuatro misiles, cada uno a un blanco distinto (los más cercanos delante de ti).</summary>
        void Cerrojo(Vector3 o, Vector3 dir, DatoArma d, float dm)
        {
            var bl = new List<Blanco>(); foreach (var x in Juego.I.Blancos()) { if (!x.Vivo || (x is Enemigo cr && cr.Criatura)) continue; Vector3 v = x.Pos - o; if (v.z > 8 && v.magnitude < d.alcance && Vector3.Angle(dir, v) < 40) bl.Add(x); }
            bl.Sort((a, b) => (a.Pos - o).sqrMagnitude.CompareTo((b.Pos - o).sqrMagnitude)); if (bl.Count == 0 && objetivo != null) bl.Add(objetivo);
            for (int i = 0; i < 4; i++)
            {
                var ob = bl.Count > 0 ? bl[i % bl.Count] : null; Vector3 abre = new Vector3(i % 2 == 0 ? -1 : 1, i < 2 ? .6f : -.6f, 0) * 22;
                Poner(new Bala { p = o, v = dir * d.vel + abre, arma = 7, t = d.alcance / d.vel + .6f, daño = dm, obj = ob, izq = izq });
            }
        }
        void Disparar(DatoArma d, Nave n, Vector3 nariz)
        {
            izq = !izq; Vector3 o = Boca(n, izq); cad = 1 / d.cadencia;
            if (actual == 1) { rafaga++; if (rafaga >= 3) { rafaga = 0; cad = 1.5f; } }
            Vector3 meta = objetivo != null ? objetivo.Pos : n.pos + nariz * 150;
            Vector3 dir = (meta - o).normalized; float disp = (1 - n.Puntería) * 9 + (actual == 1 ? 4.5f : actual == 0 ? .5f : 0);
            float dm = d.daño * n.Puntería * (1 + .10f * Garaje.mejora[5]);
            if (actual == 4) Cadena(o, dm);
            else if (actual == 7) Cerrojo(o, dir, d, dm);
            else for (int i = 0; i < d.perdigones; i++)
                Poner(new Bala { p = o, v = Quaternion.Euler(Random.insideUnitSphere * disp) * dir * d.vel + (actual == 3 ? Random.insideUnitSphere * 26 : Vector3.zero), arma = actual, t = d.alcance / d.vel, daño = dm, obj = objetivo, izq = izq });
            calor += d.calor; Juego.I.cabina.Culatazo(izq);
            Sonidos.Toca(d.sonido, actual == 1 ? .8f : .42f, Random.Range(.93f, 1.07f), izq ? -.3f : .3f); if (actual != 2 || izq) Vibrar.Ms(actual == 1 ? 35 : 10, actual == 1 ? 180 : 60);
            Efectos.Punto(o, actual == 1 ? .45f : .24f, d.color); Efectos.Chispas(o, 2, d.color, 3);
            if (calor >= 1) { calor = 1; trabada = 1.8f; Sonidos.Toca("clic", 1, .5f); Juego.I.ui.Aviso("ARMA TRABADA: DÉJALA ENFRIAR"); }
        }
        void Cadena(Vector3 o, float dm)
        {
            Vector3 a = o; var dados = new List<Blanco>(); Blanco b = objetivo;
            if (b == null) { rayos.Add(new Rayo { a = o, b = apunta + Random.insideUnitSphere * 8, t = .1f }); return; }
            for (int k = 0; k < 4 && b != null; k++)
            {
                dados.Add(b); rayos.Add(new Rayo { a = a, b = b.Pos, t = .14f }); a = b.Pos; b.Recibir(dm * (k == 0 ? 1 : .7f), b.Pos);
                Blanco sig = null; float mj = 42; foreach (var x in Juego.I.Blancos()) { if (!x.Vivo || dados.Contains(x)) continue; float q = (x.Pos - a).magnitude; if (q < mj) { mj = q; sig = x; } }
                b = sig;
            }
        }
        void Mover(float dt)
        {
            for (int i = 0; i < bs.Length; i++)
            {
                if (bs[i].t <= 0) continue; var b = bs[i]; b.t -= dt; var col = D[b.arma].color;
                if ((b.arma == 3 || b.arma == 7 || b.arma == 6 && b.rebotes > 0) && !b.especial && b.obj != null && b.obj.Vivo)
                {
                    float v = Mathf.Min(170, b.v.magnitude + 130 * dt); b.v = Vector3.RotateTowards(b.v.normalized, (b.obj.Pos - b.p).normalized, (b.arma == 6 ? 9 : b.arma == 7 ? 7 : 5.5f) * dt, 0) * v;
                    if ((b.arma == 3 || b.arma == 7) && Random.value < dt * 40) Efectos.Humo(b.p, Vector3.zero, .25f, new Color(1, .8f, .9f, .35f), .5f);
                }
                Vector3 q = b.p + b.v * dt; bool fin = false;
                foreach (var o in Juego.I.Blancos())
                {
                    if (!o.Vivo || o == b.ultimo) continue; float r = o.Radio + (b.especial ? 3 : .35f);
                    if (Distancia(o.Pos, b.p, q) > r) continue;
                    o.Recibir(b.daño, q); Efectos.Chispas(q, b.especial ? 20 : 3, col, 9); if (b.especial) Efectos.Explosion(q, 4, col); if ((b.arma == 5 || b.arma == 8) && !b.especial) b.ultimo = o;
                    else if (b.arma == 6 && !b.especial && b.rebotes < 3)
                    {   // la semilla rebota al enemigo vivo más cercano
                        Blanco sig = null; float mj = 55; foreach (var x in Juego.I.Blancos()) { if (!x.Vivo || x == o || (x is Enemigo cr && cr.Criatura)) continue; float dd = (x.Pos - q).magnitude; if (dd < mj) { mj = dd; sig = x; } }
                        if (sig == null) fin = true; else { b.v = (sig.Pos - q).normalized * 165; b.obj = sig; b.ultimo = o; b.rebotes++; b.daño *= .85f; b.t = 1.2f; Sonidos.En("semilla", q, .5f, 1.3f + .15f * b.rebotes); Efectos.Chispas(q, 6, new Color(.55f, .4f, .2f), 6); }
                    }
                    else fin = true; break;
                }
                if (!fin && Juego.I.capsulas.Tiro(b.p, q, b.arma == 5 && !b.especial)) fin = true;
                if (!fin && q.y < .2f) { if (Juego.I.mapa.EsMar) Efectos.Espuma(q, Vector3.up * 8, 1); else Efectos.Polvo(q, .8f, 2); fin = true; }
                b.p = q; if (fin) b.t = 0; bs[i] = b; if (fin) continue;
                Vector3 dir = b.v.normalized;
                if (b.especial) { Efectos.Punto(b.p, 2.6f, new Color(1, .55f, .2f)); Efectos.Punto(b.p, 1.1f, Color.white); Efectos.Humo(b.p, Vector3.zero, 1, new Color(.12f, .1f, .1f, .5f), .8f); }
                else { if (b.arma == 5) { Vector3 bo = Boca(Juego.I.nave, b.izq); Efectos.Trazo(bo, b.p, .035f, new Color(.9f, .85f, .6f, .8f)); } float l = b.arma == 1 ? 1.6f : b.arma == 2 ? 7 : b.arma == 8 ? 16 : 3.2f; if (b.arma == 6) { Efectos.Punto(b.p, .42f, new Color(.55f, .38f, .18f, 1)); if (Random.value < .3f) Efectos.Humo(b.p, Vector3.zero, .3f, new Color(.6f, .95f, .3f, .3f), .5f); } Efectos.Trazo(b.p - dir * l, b.p, b.arma == 3 ? .34f : .20f, col); Efectos.Trazo(b.p - dir * l * .5f, b.p, .08f, Color.white); }
            }
            for (int i = rayos.Count - 1; i >= 0; i--)
            {
                var r = rayos[i]; r.t -= dt; rayos[i] = r; Vector3 ant = r.a; const int N = 9;
                for (int k = 1; k <= N; k++) { Vector3 q = Vector3.Lerp(r.a, r.b, k / (float)N) + (k < N ? Random.insideUnitSphere * (r.b - r.a).magnitude * .05f : Vector3.zero); Efectos.Trazo(ant, q, .32f, D[4].color); Efectos.Trazo(ant, q, .09f, Color.white); ant = q; }
                if (r.t <= 0) rayos.RemoveAt(i);
            }
        }
        public static float Distancia(Vector3 c, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float k = ab.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector3.Dot(c - a, ab) / ab.sqrMagnitude); return (a + ab * k - c).magnitude;
        }
    }
}
