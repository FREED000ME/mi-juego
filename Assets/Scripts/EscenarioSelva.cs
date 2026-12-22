using UnityEngine;

namespace Chatarra
{
    /// <summary>Selva Bocanube. 0 ríos del dosel · 1 cañón de cascadas invertidas · 2 la colmena · 3 claro de la reina.
    /// Aquí se vuela arriba y abajo: ramas bajas que se saltan, ramas altas y cera colgante que se pasan por debajo.</summary>
    public class EscenarioSelva : Escenario
    {
        const int NE = 46, NL = 70; readonly Vector3[] esporas = new Vector3[NE], lluvia = new Vector3[NL]; float lluviaK;
        static float H(float x, float z)
        {
            float w = Mathf.PI * 2 / L, a = Mathf.Abs(x), b = Mathf.Clamp01((a - 30) / 60);
            return -.6f + Mathf.Sin(z * w * 3 + x * .07f) * .25f + b * (6 + 5 * Mathf.Sin(z * w * 2 + x * .05f) + 3 * Mathf.Sin(z * w * 5 + x * .09f)) + b * b * 10;
        }
        static Mesh Suelo()
        {
            var m = new Malla(); Color rio = Modelo.Col("#2F7F78"), rio2 = Modelo.Col("#46A89A"), orilla = Modelo.Col("#5B6B3A"), a = Modelo.Col("#2E5B2A"), b = Modelo.Col("#3F7A2A"), c = Modelo.Col("#1F4228"); const float P = 10;
            for (float x = -220; x < 220; x += P) for (float z = 0; z < L; z += P)
                {
                    Vector3 p0 = new Vector3(x, H(x, z), z), p1 = new Vector3(x + P, H(x + P, z), z), p2 = new Vector3(x + P, H(x + P, z + P), z + P), p3 = new Vector3(x, H(x, z + P), z + P);
                    float h = Mathf.Abs(Mathf.Sin(x * 12.9f + z * 7.23f)), cx = Mathf.Abs(x + P * .5f); Color k;
                    if (cx < 16) { k = Color.Lerp(rio, rio2, h * .6f); p0.y = p1.y = p2.y = p3.y = -.9f; }
                    else if (cx < 26) k = Color.Lerp(orilla, b, h);
                    else k = Color.Lerp(Color.Lerp(a, b, h), c, Mathf.Clamp01((p0.y - 4) / 20));
                    k.a = 1; m.Quad(p0, p1, p2, p3, Vector3.up, k);
                }
            return m.Crear("suelo_selva");
        }
        public EscenarioSelva(Transform abuelo) : base(abuelo, "Selva")
        {
            var suelo = Suelo();
            for (int i = 0; i < N; i++)
            {
                var t = new Tramo { tr = new GameObject("tramo" + i).transform }; t.tr.SetParent(go.transform, false); var g = new GameObject("suelo"); g.transform.SetParent(t.tr, false); g.AddComponent<MeshFilter>().sharedMesh = suelo; Juego.Pintar(g, Recursos.I.mundo);
                Pieza(t, "arbol_selva", 6, 1); Pieza(t, "rama", 2, 1); Pieza(t, "cascada", 3, 1); Pieza(t, "pared_canon", 4, 1); Pieza(t, "panal_pared", 2, 1); Pieza(t, "panal_gota", 2, 1);
                Pieza(t, "ceiba", 1, 1); Pieza(t, "helecho", 8, 1.2f); Pieza(t, "flor_gigante", 4, 1); Pieza(t, "caracol_catedral", 1, 1); ts.Add(t);
            }
        }
        public override void Reiniciar()
        {
            zona = 0; az = new System.Random(31); for (int i = 0; i < N; i++) { ts[i].z = (i - 1) * L + 60; Armar(ts[i], i < 2); }
            for (int i = 0; i < NE; i++) esporas[i] = new Vector3(R(-60, 60), R(2, 40), R(0, 220)); for (int i = 0; i < NL; i++) lluvia[i] = new Vector3(R(-40, 40), R(0, 45), R(4, 110)); lluviaK = 0; Mover(0);
        }
        protected override void Armar(Tramo t, bool libre)
        {
            t.obst.Clear(); int n = 0;
            foreach (var kv in t.p) for (int i = 0; i < kv.Value.Count; i++)
                {
                    var m = kv.Value[i]; float s = (i + n++) % 2 == 0 ? -1 : 1, x = 0, y = 0, z = R(8, L - 8), giro = R(0, 360); bool ver = true;
                    switch (kv.Key)
                    {
                        case "arbol_selva": x = s * (zona == 0 ? R(33, 46) : zona == 3 ? R(55, 110) : R(60, 120)); ver = zona != 2; break;
                        case "rama":
                            ver = (zona == 0 || zona == 3) && !libre; x = 0; giro = 0; z = 55 + i * 95 + R(-10, 10);
                            if (ver) { bool baja = (i + (int)(t.z / L)) % 2 == 0; y = baja ? 6 : 20; t.obst.Add(baja ? new Vector4(0, z, 40, 9.5f) : new Vector4(0, z, 40, -16.5f)); }
                            break;
                        case "cascada": ver = zona == 1 && !libre; giro = 0; x = i == 1 ? R(-6, 6) : (i == 0 ? -1 : 1) * R(14, 20); z = 35 + i * 60 + R(-8, 8); if (ver) t.obst.Add(new Vector4(x, z, 4, 80)); break;
                        case "pared_canon": s = i % 2 == 0 ? -1 : 1; ver = zona == 1; x = s * R(41, 45); z = 50 + (i / 2) * 100; giro = s < 0 ? 0 : 180; break;
                        case "panal_pared": s = i % 2 == 0 ? -1 : 1; ver = zona == 2; x = s * 31; z = 100; giro = s < 0 ? 0 : 180; break;
                        case "panal_gota": ver = zona == 2 && !libre; x = 0; y = -1; giro = 0; z = 60 + i * 90 + R(-8, 8); if (ver) t.obst.Add(new Vector4(0, z, 40, -12)); break;
                        case "ceiba": ver = zona == 3; x = (t.tr.GetSiblingIndex() % 2 == 0 ? -1 : 1) * R(85, 110); giro = R(-30, 30) + (x < 0 ? 90 : -90); break;
                        case "helecho": x = s * R(27, 70); ver = zona != 2; y = H(x, z) - .3f; break;
                        case "flor_gigante": x = s * R(28, 60); ver = zona == 0 || zona == 3; y = H(x, z) - .3f; break;
                        case "caracol_catedral": x = s * R(58, 80); ver = zona == 0 || zona == 3; y = H(x, z) - 1; giro = s < 0 ? 15 : -15; break;
                    }
                    m.go.SetActive(ver); m.tr.localPosition = new Vector3(x, y, z); m.tr.localRotation = Quaternion.Euler(0, giro, 0);
                }
        }
        protected override void Mover(float d)
        {
            float t = Juego.I != null ? Juego.I.reloj : 0, dt = paso;
            foreach (var tr in ts)
            {
                tr.z -= d; tr.tr.localPosition = new Vector3(0, 0, tr.z);
                var c = tr.p["caracol_catedral"][0]; if (c.go.activeSelf) { var p = c.tr.localPosition; p.z -= dt * 1.2f; c.tr.localPosition = p; }
            }
            if (Juego.I == null || Juego.I.estado != Estado.Volando) return;
            // esporas que brillan en el claro y en el río; lluvia en el cañón
            bool claro = zona == 0 || zona == 3; Color ce = zona == 3 ? new Color(.85f, 1, .45f, .75f) : new Color(.9f, 1, .8f, .45f);
            for (int i = 0; i < NE; i++)
            {
                var p = esporas[i]; p.z -= d * .97f; p.y += Mathf.Sin(t * .7f + i) * dt * .6f; if (p.z < -5) p = new Vector3(R(-60, 60), R(2, 40), p.z + 220); esporas[i] = p;
                if ((claro || zona == 2) && p.z < 160) Efectos.Punto(p, .28f + .1f * Mathf.Sin(t * 3 + i), zona == 2 ? new Color(1, .8f, .35f, .7f) : ce);
            }
            lluviaK = Mathf.MoveTowards(lluviaK, zona == 1 ? 1 : 0, dt * .4f);
            if (lluviaK > .01f) for (int i = 0; i < NL; i++)
                {
                    var p = lluvia[i]; p.y -= dt * 46; p.z -= d; if (p.y < 0 || p.z < 3) p = new Vector3(R(-40, 40), R(30, 48), R(6, 110)); lluvia[i] = p;
                    if (i < NL * lluviaK) Efectos.Trazo(p, p + new Vector3(0, 2.6f, 1.2f), .05f, new Color(.8f, .95f, 1, .35f));
                }
        }
        /// <summary>Las cascadas suben: si pasas cerca te levantan.</summary>
        protected override void Extra(Nave n, float dt)
        {
            if (zona != 1) return;
            foreach (var t in ts) foreach (var o in t.obst)
                {
                    float z = o.y + t.z, dx = n.pos.x - o.x; if (Mathf.Abs(z - 6) > 16 || Mathf.Abs(dx) > 11) continue;
                    n.fuerza += Vector2.up * 26 + Vector2.right * Mathf.Sign(dx) * 10; if (Random.value < dt * 20) Efectos.Espuma(new Vector3(o.x + Random.Range(-3f, 3f), n.pos.y - 3, z), Vector3.up * 14, 1.2f);
                }
        }
    }
}
