using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    /// <summary>Ánima: un leviatán hecho de relámpagos. Solo es sólido cuando brilla.
    /// Fase 1: tres núcleos en el lomo. Fase 2: el ojo de la cabeza.</summary>
    public class Anima : Jefe
    {
        class Parte : Blanco
        {
            public Anima j; public Transform g; public float vida, max, radio; public int fase; public Vector3 off;
            public Vector3 Pos { get { return g.TransformPoint(off); } }
            public float Radio { get { return radio; } }
            public bool Vivo { get { return j.activo && vida > 0 && j.fase == fase && j.Solido; } }
            public void Recibir(float d, Vector3 p) { if (!Vivo) return; vida -= d; j.flash = .08f; Sonidos.En("clic", p, .6f, 1.6f); if (vida <= 0) j.Rota(this); }
        }
        readonly Modelo m; readonly List<Parte> ps = new List<Parte>(); readonly Transform cabeza, mandibula; readonly Transform[] segs = new Transform[5]; readonly Vector3[] base0 = new Vector3[5];
        int fase, ronda; float t, cad, flash, muerte, ciclo, aviso; Vector3 p;
        /// <summary>Brilla 3,5 s de cada 6,5 s (más seguido en la fase 2): solo entonces se le puede dar.</summary>
        bool Solido { get { return ciclo < (fase == 0 ? 4.6f : 4.8f); } }

        public Anima(Transform padre)
        {
            m = Modelo.Crear("anima", padre, 1.7f); cabeza = m.G("cabeza"); mandibula = m.G("mandibula");
            for (int i = 0; i < 5; i++) { segs[i] = m.G("seg" + (i + 1)); base0[i] = segs[i].localPosition; }
            foreach (int i in new[] { 0, 2, 4 }) { float r = 5.4f - (i + 1) * .55f; ps.Add(new Parte { j = this, g = segs[i], max = 130, radio = 5.5f, fase = 0, off = new Vector3(0, -r * .3f, -1.5f) }); }
            ps.Add(new Parte { j = this, g = cabeza, max = 280, radio = 7, fase = 1, off = new Vector3(0, 1.4f, -9) }); Reiniciar();
        }
        public override IEnumerable<Blanco> Blancos() { foreach (var x in ps) yield return x; }
        public override float Vida { get { float a = 0, b = 0; foreach (var x in ps) { a += Mathf.Max(0, x.vida); b += x.max; } return a / b; } }
        public override bool Muriendo { get { return muerte > 0; } }
        public override void Reiniciar()
        {
            activo = false; muerte = flash = ciclo = aviso = 0; fase = 0; foreach (var x in ps) x.vida = x.max;
            for (int i = 0; i < 5; i++) { segs[i].localPosition = base0[i]; segs[i].localScale = Vector3.one; } m.Destello(0); m.go.SetActive(false); m.tr.rotation = Quaternion.identity; m.tr.localScale = Vector3.one * 1.7f;
        }
        public override void Entrar()
        {
            Reiniciar(); activo = true; t = 0; cad = 3; ronda = 0; ciclo = 5; p = new Vector3(0, 60, 340); m.go.SetActive(true); Sonidos.Toca("temblor", 1, .45f); Sonidos.Toca("bobina", 1, .5f); Vibrar.Ms(700, 160);
            Juego.I.ui.Titulo("ÁNIMA", "Solo es sólida cuando brilla: dispara entonces");
        }
        int Quedan(int f) { int n = 0; foreach (var x in ps) if (x.fase == f && x.vida > 0) n++; return n; }
        void Rota(Parte x)
        {
            Vector3 q = x.Pos; Efectos.Explosion(q, 6, new Color(.6f, .75f, 1, 1)); Sonidos.En("bobina", q, 1, .8f); Juego.I.nave.sacudida = .5f; Vibrar.Ms(200, 230); Juego.I.Ganar(30, q); Juego.I.xpVuelo += 10;
            var ui = Juego.I.ui; var en = Juego.I.enemigos;
            if (x.fase == 0)
            {
                int k = ps.IndexOf(x); segs[k * 2].localScale = Vector3.one * .6f; int qd = Quedan(0);
                if (qd == 2) ui.Radio("CAFETERA", "Un núcleo menos. Huele a ozono y a victoria.", true);
                if (qd == 1) { Juego.I.capsulas.Soltar(q, 0); ui.Radio("VÍBORA", "Mi escuadrón no se acerca. Te cubro yo.", true); }
                if (qd == 0) { fase = 1; t = 0; ciclo = 0; cad = 1.5f; en.Limpiar(); ui.Titulo("¡EL OJO!", "Brilla más seguido. Apúntale a la cabeza"); Sonidos.Toca("alerta", 1, .8f); }
            }
            else { activo = false; muerte = 5; en.Limpiar(); ui.Aviso("¡ÁNIMA SE DESHACE!"); ui.Destello(new Color(.85f, .9f, 1)); ui.Radio("REMEDIOS", "Escucha... ya no truena. Qué silencio tan raro.", true); }
        }
        public override void Tick(Nave n, float dt)
        {
            float r = Juego.I.reloj;
            if (muerte > 0) { Deshacer(dt); return; }
            if (!activo) return; t += dt; cad -= dt; var en = Juego.I.enemigos; var ui = Juego.I.ui;
            bool antes = Solido; ciclo = Mathf.Repeat(ciclo + dt, fase == 0 ? 6.5f : 6); bool ahora = Solido;
            if (ahora && !antes) { ui.Aviso("¡BRILLA! ¡AHORA!"); Sonidos.Toca("bobina", .6f, 1.2f); }
            m.Destello(flash > 0 ? .9f : ahora ? .45f + .15f * Mathf.Sin(r * 20) : 0); if (flash > 0) flash -= dt;
            // nada como una anguila, en ondas
            p.z = Mathf.Lerp(p.z, 110, dt * .6f); p.x = Mathf.Sin(t * .3f) * 11; p.y = Mathf.Lerp(p.y, 22 + Mathf.Sin(t * .7f) * 6, dt);
            m.tr.position = p; m.tr.rotation = Quaternion.Euler(Mathf.Sin(t * .7f) * 6, Mathf.Cos(t * .4f) * -14, 0);
            for (int i = 0; i < 5; i++) segs[i].localPosition = base0[i] + new Vector3(Mathf.Sin(t * 1.6f - i * .9f) * 1.6f, Mathf.Sin(t * 1.2f - i * .7f) * 1.1f, 0);
            cabeza.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 6, Mathf.Sin(t * 2.2f + .9f) * 10, 0); mandibula.localRotation = Quaternion.Euler(cad < .4f ? 22 : 4, 0, 0);
            if (cad > 0 || p.z > 170) return; ronda++;
            Vector3 boca = cabeza.TransformPoint(new Vector3(0, -1, -11));
            if (fase == 0)
            {
                if (ronda % 12 == 0 && en.Vivos < 2) { en.Formacion(3, Random.Range(-10f, 10f), 16, 2); cad = 2; }
                else if (ronda % 3 == 0) { for (int k = -2; k <= 2; k++) en.Dispara(boca, n.pos + new Vector3(k * 6, Mathf.Abs(k) * 2, 0), 64, 8, 0, .5f); Sonidos.En("bobina", boca, .6f, 1.4f); cad = 1.5f; }
                else { en.Dispara(boca, n.pos + (Vector3)n.vel * .5f, 80, 8, 0, 1.5f); cad = .5f; }
            }
            else
            {
                float g = ronda * .6f; for (int q = 0; q < 6; q++) { float a = g + q * Mathf.PI / 3; en.Dispara(boca, n.pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 9, 66, 8, 0, .3f); } cad = .8f;
                if (ronda % 12 == 0 && en.Vivos < 2) en.Cazador();
            }
        }
        /// <summary>Se deshace en chispas y la tormenta se calla.</summary>
        void Deshacer(float dt)
        {
            float antes = muerte; muerte -= dt; float k = 1 - muerte / 5;
            m.tr.localScale = Vector3.one * 1.7f * (1 - k * .8f); m.tr.position += new Vector3(0, 4, 8) * dt; m.Destello(Mathf.Sin(k * 40) > 0 ? 1 : .2f);
            if (Random.value < dt * 30) Efectos.Punto(m.tr.position + Random.insideUnitSphere * 30, .9f, new Color(.7f, .85f, 1, .9f));
            if (antes > 3 && muerte <= 3) Juego.I.ui.Radio("LUCERO", "...Chispa... vi tu luz desde aquí... sigo más arriba, donde no hay aire...", true);
            if (muerte <= 0) { m.go.SetActive(false); Juego.I.Ganaste(); }
        }
    }
}
