using UnityEngine;

namespace Chatarra
{
    /// <summary>Techo de Tormentas. 0 muro de nubes · 1 ojo de la tormenta · 2 campo de chorros azules · 3 salón de duendes y elfos.
    /// Mecánica: los rayos. Avisan, y si te pegan con el escudo arriba te dan un pulso; sin escudo, apagan la cabina tres segundos.</summary>
    public class EscenarioTormenta : Escenario
    {
        const int NG = 60; readonly Vector3[] granizo = new Vector3[NG];
        Modelo lucero; int zonaAntes; float rayoT = 9, avisoT, apagon, rayoVis; Vector3 rayoA, rayoB; System.Random azR = new System.Random(3);
        public override bool Alerta { get { return avisoT > 0; } }
        static float H(float x, float z) { float w = Mathf.PI * 2 / L; return -3 + 1.6f * Mathf.Sin(z * w * 3 + x * .08f) + 1.2f * Mathf.Sin(z * w * 5 - x * .05f) + Mathf.Clamp01((Mathf.Abs(x) - 40) / 80) * 10; }
        static Mesh Suelo()
        {
            var m = new Malla(); Color a = Modelo.Col("#4A5378"), b = Modelo.Col("#6E78A0"), c = Modelo.Col("#2A3058"); const float P = 10;
            for (float x = -220; x < 220; x += P) for (float z = 0; z < L; z += P)
                {
                    Vector3 p0 = new Vector3(x, H(x, z), z), p1 = new Vector3(x + P, H(x + P, z), z), p2 = new Vector3(x + P, H(x + P, z + P), z + P), p3 = new Vector3(x, H(x, z + P), z + P);
                    float h = Mathf.Abs(Mathf.Sin(x * 12.9f + z * 7.23f)); Color k = Color.Lerp(Color.Lerp(c, a, h), b, Mathf.Clamp01((p0.y + 2) / 6)); k.a = 1; m.Quad(p0, p1, p2, p3, Vector3.up, k);
                }
            return m.Crear("suelo_tormenta");
        }
        public EscenarioTormenta(Transform abuelo) : base(abuelo, "Tormenta")
        {
            var suelo = Suelo(); lucero = Modelo.Crear("avion_lucero", go.transform, 1.3f); lucero.go.SetActive(false);
            for (int i = 0; i < N; i++)
            {
                var t = new Tramo { tr = new GameObject("tramo" + i).transform }; t.tr.SetParent(go.transform, false); var g = new GameObject("suelo"); g.transform.SetParent(t.tr, false); g.AddComponent<MeshFilter>().sharedMesh = suelo; Juego.Pintar(g, Recursos.I.mundo);
                Pieza(t, "nube_torre", 6, 1); Pieza(t, "yunque", 3, 1); Pieza(t, "pared_ojo", 2, 1); Pieza(t, "chorro_azul", 3, 1);
                Pieza(t, "duende_rojo", 3, 1); Pieza(t, "elfo_anillo", 1, 1); Pieza(t, "aguila_granizo", 3, 1.5f); ts.Add(t);
            }
        }
        public override void Reiniciar()
        {
            zona = 0; zonaAntes = 0; lucero.go.SetActive(false); az = new System.Random(55); azR = new System.Random(3); rayoT = 9; avisoT = apagon = rayoVis = 0;
            for (int i = 0; i < N; i++) { ts[i].z = (i - 1) * L + 60; Armar(ts[i], i < 2); }
            for (int i = 0; i < NG; i++) granizo[i] = new Vector3(R(-40, 40), R(0, 45), R(4, 110)); Mover(0);
        }
        protected override void Armar(Tramo t, bool libre)
        {
            t.obst.Clear(); int n = 0;
            foreach (var kv in t.p) for (int i = 0; i < kv.Value.Count; i++)
                {
                    var m = kv.Value[i]; float s = (i + n++) % 2 == 0 ? -1 : 1, x = 0, y = 0, z = R(8, L - 8), giro = R(0, 360); bool ver = true;
                    switch (kv.Key)
                    {
                        case "nube_torre": ver = zona != 1; x = s * (zona == 0 ? R(36, 60) : R(55, 110)); y = -4; break;
                        case "yunque": ver = zona == 0 && !libre; giro = 0; x = i == 1 ? R(-6, 6) : (i == 0 ? -1 : 1) * R(14, 21); z = 35 + i * 60 + R(-8, 8); if (ver) t.obst.Add(new Vector4(x, z, 4.5f, 80)); break;
                        case "pared_ojo": s = i % 2 == 0 ? -1 : 1; ver = zona == 1; x = s * R(80, 95); z = 100; giro = s < 0 ? 0 : 180; y = -6; break;
                        case "chorro_azul": ver = zona == 2 && !libre; giro = 0; x = i == 1 ? R(-5, 5) : (i == 0 ? -1 : 1) * R(13, 20); z = 35 + i * 60 + R(-8, 8); y = -3; if (ver) t.obst.Add(new Vector4(x, z, 3.2f, 80)); break;
                        case "duende_rojo":
                            ver = zona == 3; x = R(-50, 50); y = R(46, 64); giro = R(0, 360);
                            if (ver && i == 0 && !libre && !(Juego.I != null && Juego.I.jefe != null && Juego.I.jefe.activo)) { x = 0; y = 27; z = 100 + R(-30, 30); t.obst.Add(new Vector4(0, z, 12, -12)); }
                            break;
                        case "elfo_anillo": ver = zona == 3; y = R(60, 75); giro = 0; break;
                        case "aguila_granizo": ver = zona != 1; x = R(-100, 100); y = R(30, 55); giro = i % 2 == 0 ? 90 : -90; break;
                    }
                    m.go.SetActive(ver); m.tr.localPosition = new Vector3(x, y, z); m.tr.localRotation = Quaternion.Euler(0, giro, 0);
                }
        }
        protected override void Mover(float d)
        {
            float dt = paso, r = Juego.I != null ? Juego.I.reloj : 0;
            foreach (var tr in ts)
            {
                tr.z -= d; tr.tr.localPosition = new Vector3(0, 0, tr.z);
                var ag = tr.p["aguila_granizo"]; for (int i = 0; i < ag.Count; i++) { var a = ag[i]; if (!a.go.activeSelf) continue; var p = a.tr.localPosition; p.x += dt * (i % 2 == 0 ? 22 : -22); p.y += Mathf.Sin(r * 2 + i) * dt * 2; if (p.x > 110) p.x = -110; if (p.x < -110) p.x = 110; a.tr.localPosition = p; a.tr.localRotation = Quaternion.Euler(Mathf.Sin(r * 3 + i) * 8, i % 2 == 0 ? 90 : -90, Mathf.Sin(r * 4 + i) * 10); }
                var el = tr.p["elfo_anillo"][0]; if (el.go.activeSelf) el.tr.localScale = Vector3.one * (.3f + Mathf.Repeat(r * .25f, 1) * 1.8f);
                foreach (var du in tr.p["duende_rojo"]) if (du.go.activeSelf) du.tr.localRotation = Quaternion.Euler(0, r * 10, Mathf.Sin(r + du.tr.localPosition.x) * 4);
            }
            // el avión de Lucero aparece una sola vez, al entrar al ojo de la tormenta
            if (zona == 1 && zonaAntes != 1) { lucero.go.SetActive(true); lucero.tr.localPosition = new Vector3(-14, 18, 560); lucero.tr.localRotation = Quaternion.Euler(0, 165, 6); }
            zonaAntes = zona;
            if (lucero.go.activeSelf) { var lp = lucero.tr.localPosition; lp.z -= d * .75f; lp.y = 18 + Mathf.Sin(r * .8f) * .6f; lucero.tr.localPosition = lp; lucero.tr.localRotation = Quaternion.Euler(Mathf.Sin(r * .6f) * 3, 165, 6 + Mathf.Sin(r * .7f) * 4); if (lp.z < -30 || zona != 1) lucero.go.SetActive(false); }
            if (Juego.I == null || Juego.I.estado != Estado.Volando) return;
            if (zona == 0 || zona == 2) for (int i = 0; i < NG; i++)
                {
                    var p = granizo[i]; p.y -= dt * 38; p.z -= d; if (p.y < 0 || p.z < 3) p = new Vector3(R(-40, 40), R(30, 48), R(6, 110)); granizo[i] = p;
                    Efectos.Punto(p, .14f, new Color(.85f, .92f, 1, .7f));
                }
            if (rayoVis > 0) { rayoVis -= dt; Rayo(rayoA, rayoB); }
        }
        void Rayo(Vector3 a, Vector3 b)
        {
            var z = new System.Random((int)(Juego.I.reloj * 30)); Vector3 p = a;
            for (int i = 1; i <= 7; i++) { float k = i / 7f; Vector3 q = Vector3.Lerp(a, b, k) + (i < 7 ? new Vector3((float)z.NextDouble() * 6 - 3, 0, (float)z.NextDouble() * 4 - 2) : Vector3.zero); Efectos.Trazo(p, q, .5f, new Color(.85f, .92f, 1, 1)); Efectos.Trazo(p, q, 1.6f, new Color(.4f, .55f, 1, .35f)); p = q; }
        }
        /// <summary>Rayos que avisan y golpean, y el apagón de la cabina.</summary>
        protected override void Extra(Nave n, float dt)
        {
            var ui = Juego.I.ui; if (apagon > 0) { apagon -= dt; if (apagon > .3f) ui.Apagon(); }
            if (zona == 1 || Juego.I.jefe.activo && Juego.I.mapa == this && Juego.I.jefe.Muriendo) return;
            rayoT -= dt;
            if (rayoT <= 1.4f && avisoT <= 0 && rayoT > 0) { avisoT = 1.4f; ui.Aviso("¡RAYO! ¡SUBE EL ESCUDO!"); Sonidos.Toca("alerta", .8f, 1.4f); ui.Destello(new Color(.6f, .7f, 1)); }
            if (avisoT > 0) avisoT -= dt;
            if (rayoT > 0) return;
            rayoT = 7 + (float)azR.NextDouble() * 6; avisoT = 0; rayoB = n.pos + new Vector3(0, 0, 3); rayoA = rayoB + new Vector3(((float)azR.NextDouble() - .5f) * 20, 60, 30); rayoVis = .3f;
            Sonidos.Toca("explosion", 1, .5f); Sonidos.Toca("bobina", 1, .7f); Vibrar.Ms(160, 255); n.sacudida = Mathf.Max(n.sacudida, .5f); ui.Destello(new Color(.9f, .95f, 1));
            if (n.escudoArriba) { n.pulsos = Mathf.Min(3, n.pulsos + 1); ui.Aviso("¡CARGA! +1 PULSO"); Juego.I.xpVuelo += 3; }
            else { apagon = 3; n.Daño(5, rayoA, true); ui.Radio("CAFETERA", "Apagón. No veo nada. Bueno, nunca veo nada.", true); }
        }
    }
}
