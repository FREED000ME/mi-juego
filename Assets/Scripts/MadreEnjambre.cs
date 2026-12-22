using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    /// <summary>Madre Enjambre: la reina avispa a la que el Dominio le atornilló cuatro antenas y un collar.
    /// No se la mata: se le arrancan las antenas y después el collar, y se va libre.</summary>
    public class MadreEnjambre : Jefe
    {
        class Parte : Blanco
        {
            public MadreEnjambre j; public Transform g; public float vida, max, radio; public int fase; public Vector3 off;
            public Vector3 Pos { get { return g.TransformPoint(off); } }
            public float Radio { get { return radio; } }
            public bool Vivo { get { return j.activo && vida > 0 && j.fase == fase && j.listo; } }
            public void Recibir(float d, Vector3 p) { if (!Vivo) return; vida -= d; j.flash = .08f; j.m.Destello(.35f); Sonidos.En("clic", p, .6f, .7f); if (vida <= 0) j.Rota(this); }
        }
        readonly Modelo m; readonly List<Parte> ps = new List<Parte>(); readonly Transform[] antenas = new Transform[4]; readonly Transform collar;
        int fase, ronda; bool listo; float t, cad, flash, libre, embestida; Vector3 p, collarV;
        static readonly Vector3[] Punta = { new Vector3(-3.4f, 8, -3.4f), new Vector3(3.4f, 8, -3.4f), new Vector3(-3.4f, 10.5f, -3.4f), new Vector3(3.4f, 10.5f, -3.4f) };

        public MadreEnjambre(Transform padre)
        {
            m = Modelo.Crear("madre_enjambre", padre, 1.5f);
            for (int i = 0; i < 4; i++) { antenas[i] = m.G("antena" + (i + 1)); ps.Add(new Parte { j = this, g = antenas[i], max = 120, radio = 3.4f, fase = 0, off = Punta[i] }); }
            collar = m.G("collar"); ps.Add(new Parte { j = this, g = collar, max = 340, radio = 8.5f, fase = 1, off = Vector3.zero }); Reiniciar();
        }
        public override IEnumerable<Blanco> Blancos() { foreach (var x in ps) yield return x; }
        public override float Vida { get { float a = 0, b = 0; foreach (var x in ps) { a += Mathf.Max(0, x.vida); b += x.max; } return a / b; } }
        public override bool Muriendo { get { return libre > 0; } }
        public override void Reiniciar()
        {
            activo = listo = false; libre = flash = embestida = 0; fase = 0; foreach (var x in ps) { x.vida = x.max; x.g.gameObject.SetActive(true); }
            collar.localPosition = new Vector3(0, -1.2f, -4.2f) * 1; collar.localRotation = Quaternion.identity; m.Destello(0); m.go.SetActive(false); m.tr.rotation = Quaternion.identity;
        }
        public override void Entrar()
        {
            Reiniciar(); activo = true; t = 0; cad = 3; ronda = 0; p = new Vector3(0, 40, 360); m.go.SetActive(true); Sonidos.Toca("temblor", 1, .7f); Vibrar.Ms(700, 120);
            Juego.I.ui.Titulo("MADRE ENJAMBRE", "No la mates: arráncale las cuatro antenas");
        }
        int Quedan(int f) { int n = 0; foreach (var x in ps) if (x.fase == f && x.vida > 0) n++; return n; }

        void Rota(Parte x)
        {
            Vector3 q = x.Pos; Efectos.Explosion(q, 5, new Color(.35f, .36f, .4f, 1)); Sonidos.En("explosion", q, .9f, 1.1f); Juego.I.nave.sacudida = .5f; Vibrar.Ms(200, 220); Juego.I.Ganar(25, q); Juego.I.xpVuelo += 8;
            var ui = Juego.I.ui;
            if (x.fase == 0)
            {
                x.g.gameObject.SetActive(false); int q2 = Quedan(0);
                if (q2 == 3) ui.Radio("CAFETERA", "Una antena menos. Dejó de zumbar en código.", true);
                if (q2 == 2) { Juego.I.capsulas.Soltar(q, 0); ui.Radio("ABUELA CEIBA", "Así, niña. Esos fierros le gritan órdenes en la cabeza.", true); }
                if (q2 == 0) { fase = 1; t = 0; cad = 1.6f; ronda = 0; Juego.I.enemigos.Limpiar(); ui.Titulo("¡EL COLLAR!", "Es lo último que la amarra"); ui.Radio("VÍBORA", "Si le quitas el collar, se nos escapa. ¡Deténganla!", true); Sonidos.Toca("alerta", 1, .8f); }
            }
            else
            {
                activo = false; libre = 9; collarV = new Vector3(0, 6, 4); Juego.I.enemigos.Limpiar(); ui.Aviso("¡LA REINA ES LIBRE!"); ui.Destello(new Color(1, .95f, .7f));
                ui.Radio("ABUELA CEIBA", "Ya está. Escucha: ahora zumba la nana.", true);
            }
        }
        public override void Tick(Nave n, float dt)
        {
            if (flash > 0) { flash -= dt; if (flash <= 0) m.Destello(0); }
            float r = Juego.I.reloj; float al = Mathf.Sin(r * 46) * 28; m.G("ala_i").localRotation = Quaternion.Euler(0, 0, -al); m.G("ala_d").localRotation = Quaternion.Euler(0, 0, al);
            if (libre > 0) { Irse(dt); return; }
            if (!activo) return; t += dt; cad -= dt; var en = Juego.I.enemigos;
            Vector3 boca = m.tr.TransformPoint(new Vector3(0, -2, -10));
            if (fase == 0)
            {
                p.z = Mathf.Lerp(p.z, 100, dt * .7f); p.x = Mathf.Sin(t * .42f) * 15; p.y = Mathf.Lerp(p.y, 15 + Mathf.Sin(t * .9f) * 4, dt * 1.2f); listo = p.z < 160;
                if (listo && cad <= 0)
                {
                    ronda++;
                    if (ronda % 9 == 0 && en.Vivos < 3) { en.Formacion(3, Random.Range(-10f, 10f), 17, 2); Sonidos.En("avispa", boca, 1, .6f); cad = 2.2f; }
                    else if (ronda % 3 == 0) { for (int k = -2; k <= 2; k++) en.Dispara(boca, n.pos + (Vector3)n.vel * .5f + new Vector3(k * 6, Mathf.Abs(k) * -2, 0), 52, 8, 0, .6f); Sonidos.En("olla", boca, .8f, 1.3f); cad = 1.4f; }
                    else { en.Dispara(boca, n.pos + (Vector3)n.vel * .6f, 70, 8, 0, 2); cad = .35f + .12f * Quedan(0); }
                }
            }
            else
            {
                // sin antenas se vuelve loca: embiste y suelta espirales
                embestida += dt; float k = Mathf.Repeat(embestida, 8); float zMeta = k > 5.2f && k < 6.6f ? 48 : 96;
                p.z = Mathf.Lerp(p.z, zMeta, dt * (zMeta < 60 ? 2.2f : 1)); p.x = Mathf.Lerp(p.x, k > 5 ? n.pos.x : Mathf.Sin(t * .6f) * 16, dt * 1.4f); p.y = Mathf.Lerp(p.y, k > 5 ? n.pos.y + 4 : 17, dt * 1.4f); listo = true;
                if (cad <= 0 && zMeta > 60) { ronda++; float g = ronda * .55f; for (int q = 0; q < 5; q++) { float a = g + q * Mathf.PI * 2 / 5; en.Dispara(boca, n.pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 9, 56, 8, 0, .4f); } cad = .75f; if (ronda % 9 == 0) { en.Lavadora(boca, new Vector3(Random.Range(-8f, 8f), 6, -48)); } }
                if (zMeta < 60 && Random.value < dt * 2) Sonidos.En("turbo", m.tr.position, .7f, 1.6f);
            }
            m.tr.position = p; m.tr.rotation = Quaternion.Euler(Mathf.Sin(r * 1.3f) * 4, Mathf.Sin(t * .42f) * -12, Mathf.Sin(r * .9f) * 6);
        }
        /// <summary>Se va libre: el collar cae al río, ella sube y el enjambre zumba la nana.</summary>
        void Irse(float dt)
        {
            float antes = libre; libre -= dt; float k = 1 - libre / 9;
            collarV.y -= 18 * dt; collar.position += collarV * dt; collar.Rotate(140 * dt, 60 * dt, 0);
            p += new Vector3(Mathf.Sin(k * 6) * 2, 2 + 14 * k, 6 + 26 * k) * dt; m.tr.position = p; m.tr.rotation = Quaternion.Euler(-24 * k, 0, Mathf.Sin(k * 9) * 8);
            if (Random.value < dt * 14) Efectos.Punto(p + Random.insideUnitSphere * 12, .8f, new Color(1, .85f, .3f, .8f));
            if (antes > 8 && libre <= 8) Sonidos.Toca("nana", 1, 1); if (antes > 3.5f && libre <= 3.5f) Juego.I.ui.Radio("LUCERO", "...si la reina canta... yo también estoy cerca... más arriba...", true);
            if (libre <= 0) { m.go.SetActive(false); Juego.I.Ganaste(); }
        }
    }
}
