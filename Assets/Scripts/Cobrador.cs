using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    /// <summary>El Cobrador: la torre de peaje que camina. Tres fases: las rodillas, la caja fuerte y la cabeza.
    /// Al romperse llueven monedas.</summary>
    public class Cobrador : Jefe
    {
        class Parte : Blanco
        {
            public Cobrador j; public Transform g; public float vida, max, radio; public int fase; public Vector3 off;
            public Vector3 Pos { get { return g.TransformPoint(off); } }
            public float Radio { get { return radio; } }
            public bool Vivo { get { return j.activo && vida > 0 && j.fase == fase && j.listo; } }
            public void Recibir(float d, Vector3 p) { if (!Vivo) return; vida -= d; j.flash = .08f; j.m.Destello(.35f); Sonidos.En("clic", p, .6f, .55f); if (vida <= 0) j.Rota(this); }
        }
        readonly Modelo m; readonly List<Parte> ps = new List<Parte>(); readonly Transform pi, pd, caja, cabeza, bi, bd;
        int fase, ronda; bool listo; float t, cad, flash, muerte, hinca, paso; Vector3 p;

        public Cobrador(Transform padre)
        {
            m = Modelo.Crear("el_cobrador", padre, 1); pi = m.G("pierna_i"); pd = m.G("pierna_d"); caja = m.G("caja"); cabeza = m.G("cabeza"); bi = m.G("brazo_i"); bd = m.G("brazo_d");
            ps.Add(new Parte { j = this, g = pi, max = 230, radio = 3.4f, fase = 0, off = new Vector3(-.8f, -8, -3.3f) });
            ps.Add(new Parte { j = this, g = pd, max = 230, radio = 3.4f, fase = 0, off = new Vector3(.8f, -8, -3.3f) });
            ps.Add(new Parte { j = this, g = caja, max = 420, radio = 6.5f, fase = 1, off = new Vector3(0, 0, -.7f) });
            ps.Add(new Parte { j = this, g = cabeza, max = 380, radio = 5.5f, fase = 2, off = new Vector3(0, 2.6f, -4.3f) }); Reiniciar();
        }
        public override IEnumerable<Blanco> Blancos() { foreach (var x in ps) yield return x; }
        public override float Vida { get { float a = 0, b = 0; foreach (var x in ps) { a += Mathf.Max(0, x.vida); b += x.max; } return a / b; } }
        public override bool Muriendo { get { return muerte > 0; } }
        public override void Reiniciar()
        {
            activo = listo = false; muerte = flash = hinca = 0; fase = 0; foreach (var x in ps) { x.vida = x.max; x.g.gameObject.SetActive(true); }
            pi.localRotation = pd.localRotation = Quaternion.identity; m.Destello(0); m.go.SetActive(false); m.tr.rotation = Quaternion.identity;
        }
        public override void Entrar()
        {
            Reiniciar(); activo = true; t = 0; cad = 3; ronda = 0; p = new Vector3(0, -1, 330); m.go.SetActive(true); Sonidos.Toca("temblor", 1, .55f); Vibrar.Ms(700, 140);
            Juego.I.ui.Titulo("EL COBRADOR", "Rómpele las rodillas, la caja fuerte y la cabeza");
        }
        int Quedan(int f) { int n = 0; foreach (var x in ps) if (x.fase == f && x.vida > 0) n++; return n; }

        void Rota(Parte x)
        {
            Vector3 q = x.Pos; Efectos.Explosion(q, 6, new Color(.3f, .32f, .38f, 1)); Sonidos.En("explosion", q, 1, .9f); Juego.I.nave.sacudida = .6f; Vibrar.Ms(220, 230); Juego.I.Ganar(30, q); Juego.I.xpVuelo += 10;
            var ui = Juego.I.ui; var en = Juego.I.enemigos;
            if (x.fase == 0)
            {
                if (Quedan(0) == 1) ui.Radio("CAFETERA", "Una rodilla menos. Cojea con dignidad.", true);
                else { fase = 1; t = 0; cad = 1.8f; ronda = 0; en.Limpiar(); ui.Titulo("¡DE RODILLAS!", "Ábrele la caja fuerte"); ui.Radio("VÍBORA", "Esa caja guarda el peaje de todo el cielo.", true); Sonidos.Toca("alerta", 1, .8f); }
            }
            else if (x.fase == 1)
            {
                x.g.gameObject.SetActive(false); fase = 2; t = 0; cad = 1.2f; en.Limpiar(); Juego.I.capsulas.Soltar(q, 0); for (int i = 0; i < 40; i++) Monedas(q, 18);
                ui.Titulo("¡LA CAJA ESTÁ ABIERTA!", "Ahora la cabeza"); ui.Radio("REMEDIOS", "¡No recojas monedas, niña! ¡Dispara!", true);
            }
            else
            {
                activo = false; muerte = 4.5f; en.Limpiar(); ui.Aviso("¡EL COBRADOR CAYÓ!"); ui.Destello(new Color(1, .85f, .4f)); Juego.I.Ganar(120, q);
                ui.Radio("VÍBORA", "...nunca vi a nadie romper el peaje. Te debo una.", true);
            }
        }
        static void Monedas(Vector3 q, float fuerza) { Efectos.Chispas(q + Random.insideUnitSphere * 3, 3, new Color(1, .78f, .2f), fuerza); }

        public override void Tick(Nave n, float dt)
        {
            if (flash > 0) { flash -= dt; if (flash <= 0) m.Destello(0); }
            if (muerte > 0) { Morir(dt); return; }
            if (!activo) return; t += dt; cad -= dt; var en = Juego.I.enemigos;
            bool cojo = Quedan(0) < 2; hinca = Mathf.MoveTowards(hinca, fase > 0 ? 1 : 0, dt * .8f);
            // camina hacia atrás para no dejarte pasar; de rodillas solo se arrastra
            float zMeta = fase == 0 ? 105 : 95; p.z = Mathf.Lerp(p.z, zMeta, dt * .6f); listo = p.z < 170;
            paso += dt * (fase == 0 ? (cojo ? 1.4f : 2.2f) : .6f); float sw = Mathf.Sin(paso);
            p.x = Mathf.Lerp(p.x, Mathf.Sin(t * .35f) * (fase == 0 ? 12 : 7), dt); p.y = -1 - 7.5f * hinca + Mathf.Abs(Mathf.Cos(paso)) * (1 - hinca) * 1.2f;
            pi.localRotation = Quaternion.Euler(sw * 22 * (1 - hinca) - 70 * hinca, 0, 0); pd.localRotation = Quaternion.Euler(-sw * 22 * (1 - hinca) - 70 * hinca, 0, 0);
            if (Mathf.Abs(sw) > .98f && Random.value < dt * 6 && fase == 0) { Juego.I.nave.sacudida = Mathf.Max(Juego.I.nave.sacudida, .15f); Sonidos.En("temblor", m.tr.position, .5f, 1.4f); }
            float ab = Mathf.Sin(t * 1.3f) * 25; bi.localRotation = Quaternion.Euler(0, 0, -ab - 10); bd.localRotation = Quaternion.Euler(0, 0, ab + 10);
            m.tr.position = p; m.tr.rotation = Quaternion.Euler(0, Mathf.Sin(t * .35f) * -8, sw * 3 * (1 - hinca));
            if (!listo || cad > 0) return; ronda++;
            Vector3 ojo = cabeza.TransformPoint(new Vector3(0, 2.6f, -4.6f)), boca = m.tr.TransformPoint(new Vector3(0, 23, -6));
            if (fase == 0)
            {   // monedas en abanico y, de vez en cuando, patrullas
                if (ronda % 8 == 0 && en.Vivos < 3) { en.Formacion(3, Random.Range(-10f, 10f), 16, 0); cad = 2; }
                else { for (int k = -2; k <= 2; k++) en.Dispara(boca, n.pos + new Vector3(k * 5, 0, 0), 60, 8, 0, .5f); Sonidos.En("olla", boca, .8f, 1.5f); cad = 1.3f; }
            }
            else if (fase == 1)
            {   // de rodillas: escupe pantallas y dispara con el ojo
                if (ronda % 4 == 0) { en.Lavadora(boca, new Vector3(Random.Range(-10f, 10f), 8, -50)); cad = 1.2f; } else { en.Dispara(ojo, n.pos + (Vector3)n.vel * .5f, 80, 8, 0, 1.5f); cad = .45f; }
            }
            else
            {   // sin caja: rayo de monedas en espiral desde la cabeza
                float g = ronda * .5f; for (int q = 0; q < 6; q++) { float a = g + q * Mathf.PI / 3; en.Dispara(ojo, n.pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 8, 62, 8, 0, .3f); } cad = .7f;
                if (ronda % 10 == 0 && en.Vivos < 3) en.Cazador();
            }
        }
        /// <summary>Se viene abajo y llueven monedas.</summary>
        void Morir(float dt)
        {
            float antes = muerte; muerte -= dt; float k = 1 - muerte / 4.5f;
            p.y -= dt * 6 * k; m.tr.position = p + Random.insideUnitSphere * .4f * (1 - k); m.tr.rotation = Quaternion.Euler(-30 * k, 0, 14 * k);
            if (Random.value < dt * 30) Monedas(p + new Vector3(Random.Range(-20f, 20f), 40, Random.Range(-30f, 0)), 4);
            if (Random.value < dt * 5) { var q = m.tr.TransformPoint(Random.insideUnitSphere * 9 + Vector3.up * 20); Efectos.Explosion(q, 4, new Color(.3f, .3f, .35f, 1)); Sonidos.En("explosion", q, .8f, 1); }
            if (antes > 2 && muerte <= 2) Juego.I.ui.Radio("LUCERO", "...la nana suena en los anuncios... sigue la tormenta...", true);
            if (muerte <= 0) { m.go.SetActive(false); Juego.I.Ganaste(); }
        }
    }
}
