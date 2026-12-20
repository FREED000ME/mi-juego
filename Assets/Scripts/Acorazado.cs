using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    /// <summary>Acorazado Aduana: cuatro torretas, un vuelo por dentro de la bodega y el puente de mando, que silba la nana al hundirse.</summary>
    public class Acorazado : Jefe
    {
        class Parte : Blanco
        {
            public Acorazado j; public Transform g; public float vida, max, radio; public int fase, i; public Vector3 off; public Modelo m;
            public Vector3 Pos { get { return g.TransformPoint(off); } }
            public float Radio { get { return radio; } }
            public bool Vivo { get { return j.activo && vida > 0 && j.fase == fase && j.listo; } }
            public void Recibir(float d, Vector3 p) { if (!Vivo) return; vida -= d; j.flash = .08f; j.quien = m; m.Destello(.4f); Sonidos.En("clic", p, .6f, .6f); if (vida <= 0) j.Rota(this); }
        }
        readonly Modelo m; readonly List<Parte> ps = new List<Parte>(); readonly List<Modelo> cal = new List<Modelo>(); Modelo quien;
        int fase; bool listo; float t, cad, flash, muerte, abre; int ronda; Vector3 p;
        public Acorazado(Transform padre)
        {
            m = Modelo.Crear("acorazado", padre, 1.35f); for (int i = 1; i <= 4; i++) ps.Add(new Parte { j = this, m = m, g = m.G("torre" + i), max = 105, radio = 6, fase = 0, i = i, off = new Vector3(0, 1.6f, 0) });
            for (int i = 0; i < 3; i++) { var c = Modelo.Crear("caldera", padre, 1); cal.Add(c); ps.Add(new Parte { j = this, m = c, g = c.tr, max = 115, radio = 6, fase = 2, i = i }); }
            ps.Add(new Parte { j = this, m = m, g = m.G("puente"), max = 330, radio = 10.5f, fase = 4, off = new Vector3(0, 1, 0) }); Reiniciar();
        }
        public override IEnumerable<Blanco> Blancos() { foreach (var x in ps) yield return x; }
        public override float Vida { get { float a = 0, b = 0; foreach (var x in ps) { a += Mathf.Max(0, x.vida); b += x.max; } return a / b; } }
        public override bool Muriendo { get { return muerte > 0; } }
        public override void Reiniciar()
        {
            activo = listo = false; muerte = flash = abre = 0; fase = 0; foreach (var x in ps) { x.vida = x.max; x.m.Destello(0); if (x.fase == 0) x.g.gameObject.SetActive(true); } m.go.SetActive(false); foreach (var c in cal) c.go.SetActive(false); m.tr.rotation = Quaternion.identity;
        }
        public override void Entrar()
        {
            Reiniciar(); activo = true; t = 0; cad = 3; ronda = 0; p = new Vector3(0, -8, 440); m.go.SetActive(true); Sonidos.Toca("silbato", 1, .5f); Vibrar.Ms(700, 120);
            Juego.I.ui.Titulo("ACORAZADO ADUANA", "Primero las torretas de la cubierta");
        }
        EscenarioMar Mar { get { return (EscenarioMar)Juego.I.mapa; } }
        int Quedan(int f) { int n = 0; foreach (var x in ps) if (x.fase == f && x.vida > 0) n++; return n; }

        void Rota(Parte x)
        {
            Vector3 q = x.Pos; Efectos.Explosion(q, 8, new Color(.8f, .85f, .82f, 1)); Sonidos.En("explosion", q, 1, .7f); Juego.I.nave.sacudida = .6f; Vibrar.Ms(220, 230); Juego.I.Ganar(25, q); Juego.I.xpVuelo += 8;
            if (x.fase == 0) { x.g.gameObject.SetActive(false); if (Quedan(0) == 2) Juego.I.capsulas.Soltar(q, 0); if (Quedan(0) == 0) Fase(1); }
            else if (x.fase == 2) { x.m.go.SetActive(false); if (Quedan(2) == 1) Juego.I.capsulas.Soltar(new Vector3(0, 18, 90), 2); if (Quedan(2) == 0) Fase(3); }
            else { activo = false; muerte = 8.5f; Juego.I.enemigos.Limpiar(); Juego.I.ui.Aviso("¡SE HUNDE LA ADUANA!"); Juego.I.ui.Radio("REMEDIOS", "Chispa... ese silbato. Esa es mi nana. ¿Quién se la enseñó?", true); }
        }
        void Fase(int f)
        {
            fase = f; t = 0; cad = 1.5f; ronda = 0; listo = false; var ui = Juego.I.ui; Juego.I.enemigos.Limpiar();
            if (f == 1) { ui.Titulo("¡SE ABRE LA PROA!", "Adentro. No hay otra salida"); Sonidos.Toca("temblor", 1, .8f); ui.Radio("CAFETERA", "Sugiero no entrar. Veo que entramos.", true); }
            if (f == 2)
            {
                ui.Destello(new Color(1, .9f, .7f)); Mar.Saltar(4); m.go.SetActive(false); for (int i = 0; i < 3; i++) { cal[i].go.SetActive(true); cal[i].tr.position = new Vector3((i - 1) * 17, 14 + (i == 1 ? 6 : 0), 260 + i * 20); }
                ui.Titulo("LA BODEGA", "Revienta las tres calderas"); Sonidos.Toca("explosion", .8f, .5f);
            }
            if (f == 3) { ui.Titulo("¡POR LA CHIMENEA!", ""); Sonidos.Toca("turbo", 1, .7f); Juego.I.nave.turbo = 2.4f; ui.Radio("CAFETERA", "Arriba hay luz. Eso suele ser bueno.", true); }
            if (f == 4)
            {
                ui.Destello(Color.white); Mar.Saltar(3); foreach (var c in cal) c.go.SetActive(false); m.go.SetActive(true); p = new Vector3(0, -24, 190); abre = 1; ui.Titulo("EL PUENTE DE MANDO", "Es lo último que le queda"); Juego.I.capsulas.Soltar(new Vector3(-6, 20, 130), 0);
            }
        }
        public override void Tick(Nave n, float dt)
        {
            if (flash > 0) { flash -= dt; if (flash <= 0 && quien != null) quien.Destello(0); }
            if (muerte > 0) { Morir(dt); return; }
            if (!activo) return; t += dt; cad -= dt; var en = Juego.I.enemigos; float r = Juego.I.reloj;
            switch (fase)
            {
                case 0: // cubierta
                    p.z = Mathf.Lerp(p.z, 96, dt * .75f); p.x = Mathf.Sin(t * .35f) * 9; listo = p.z < 150;
                    foreach (var x in ps) if (x.fase == 0 && x.vida > 0) x.g.rotation = Quaternion.Slerp(x.g.rotation, Quaternion.LookRotation(x.g.position - n.pos), 1 - Mathf.Exp(-dt * 3));
                    if (listo && cad <= 0)
                    {
                        var x = ps[ronda++ % 4]; int c = 0; while (x.vida <= 0 && c++ < 4) x = ps[ronda++ % 4]; Vector3 o = x.Pos - x.g.forward * 11; bool pesada = ronda % 4 == 0;
                        en.Dispara(o + x.g.right, n.pos + (Vector3)n.vel * .6f, pesada ? 46 : 66, pesada ? 13 : 8, pesada ? 1 : 0, 3); if (!pesada) en.Dispara(o - x.g.right, n.pos + (Vector3)n.vel * .6f, 66, 8, 0, 3); Sonidos.En("olla", o, .8f, .5f); cad = .55f + Quedan(0) * .16f;
                        if (ronda % 7 == 0) en.Lancha(Random.value < .5f ? -22 : 22);
                    }
                    break;
                case 1: // se abre la proa y te traga
                    abre = Mathf.MoveTowards(abre, 1, dt * .9f); p.x = Mathf.Lerp(p.x, n.pos.x, dt * 1.5f); if (t > 1.3f) p.z -= dt * 55 * (t - 1.3f); n.invul = .3f; if (p.z < 8) { Fase(2); return; } break;
                case 2: // bodega
                    for (int i = 0; i < 3; i++)
                    {
                        if (ps[4 + i].vida <= 0) continue; var tr = cal[i].tr; tr.position = Vector3.Lerp(tr.position, new Vector3((i - 1) * 17 + Mathf.Sin(r * .8f + i) * 4, 15 + (i == 1 ? 6 : 0) + Mathf.Sin(r * 1.1f + i * 2) * 4, 78 + i * 6), dt * 1.3f); tr.rotation = Quaternion.Euler(0, 0, Mathf.Sin(r * 1.3f + i) * 8);
                        if (Random.value < dt * 8) Efectos.Humo(tr.TransformPoint(new Vector3(9, 12, 0)), new Vector3(3, 4, 0), 1.2f, new Color(1, .95f, .9f, .35f), 1, false);
                    }
                    listo = t > 2.6f;
                    if (listo && cad <= 0) { int i = ronda++ % 3, c = 0; while (ps[4 + i].vida <= 0 && c++ < 3) i = ronda++ % 3; Vector3 o = cal[i].tr.TransformPoint(new Vector3(0, -1.8f, -6)); for (int k = -1; k < 2; k++) en.Dispara(o, n.pos + (Vector3)n.vel * .5f + new Vector3(k * 9, 0, 0), 54, 8, 0, 1); Sonidos.En("olla", o, 1, .7f); cad = .9f + .25f * Quedan(2); }
                    break;
                case 3: // chimenea
                    n.invul = .3f; n.fuerza += Vector2.up * 16; n.sacudida = Mathf.Max(n.sacudida, .35f); if (t > 2.3f) { Fase(4); return; } break;
                case 4: // puente
                    p.z = Mathf.Lerp(p.z, 88, dt * .9f); p.x = Mathf.Sin(t * .45f) * 13; p.y = -21 + Mathf.Sin(t * .7f) * 1.5f; listo = t > 2.5f;
                    if (Random.value < dt * 7) Efectos.Humo(m.tr.TransformPoint(new Vector3(Random.Range(-10f, 10f), 16, Random.Range(0f, 50f))), Vector3.up * 8, 3, new Color(.12f, .1f, .1f, .55f), 2, false);
                    if (listo && cad <= 0)
                    {
                        ronda++; Vector3 o = m.G("puente").TransformPoint(new Vector3(0, 0, -6));
                        if (ronda % 6 == 0) { for (int i = 0; i < 4; i++) en.Mina(new Vector3(-18 + i * 12, 10 + Random.Range(0, 18), 120 + i * 9)); Sonidos.En("silbato", o, .8f); cad = 2.4f; }
                        else { float g = ronda * .7f; for (int k = 0; k < 4; k++) { float a = g + k * Mathf.PI / 2; en.Dispara(o, n.pos + (Vector3)n.vel * .4f + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 7, 58, 8, 0, .5f); } cad = .85f; }
                    }
                    break;
            }
            m.tr.position = p; m.tr.rotation = Quaternion.Euler(Mathf.Sin(r * .7f) * 1.5f, 0, Mathf.Sin(r * .5f) * 2.5f); m.G("puerta_i").localRotation = Quaternion.Euler(0, 85 * abre, 0); m.G("puerta_d").localRotation = Quaternion.Euler(0, -85 * abre, 0);
        }
        void Morir(float dt)
        {
            float antes = muerte; muerte -= dt; float k = 1 - muerte / 8.5f; p.y -= dt * (2 + 8 * k); p.z += dt * 4; m.tr.position = p; m.tr.rotation = Quaternion.Euler(-34 * k, 8 * k, 20 * k);
            if (Random.value < dt * 5) { Vector3 q = m.tr.TransformPoint(new Vector3(Random.Range(-11f, 11f), Random.Range(12f, 34f), Random.Range(0f, 50f))); Efectos.Explosion(q, 4.5f, new Color(1, .5f, .2f, 1)); Sonidos.En("explosion", q, .5f, 1.1f); }
            if (Random.value < dt * 30) Efectos.Espuma(new Vector3(p.x + Random.Range(-18f, 18f), 1, p.z + Random.Range(-4f, 50f)), Vector3.up * 14, 3);
            if (antes > 7 && muerte <= 7) Sonidos.Toca("nana", 1, 1); if (antes > 2.4f && muerte <= 2.4f) Juego.I.ui.Radio("LUCERO", "...mamá... si la oyes... canta tú también...", true); if (muerte <= 0) Juego.I.Ganaste();
        }
    }
}
