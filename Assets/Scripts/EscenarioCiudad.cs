using UnityEngine;

namespace Chatarra
{
    /// <summary>Ciudad Plomo y Neón. 0 tráfico vertical · 1 túneles del metro · 2 torre de cristal por dentro · 3 puente del peaje.
    /// Llueve de noche, los anuncios te miran pasar y el tráfico vuela por encima.</summary>
    public class EscenarioCiudad : Escenario
    {
        const int NL = 80; readonly Vector3[] lluvia = new Vector3[NL]; float lluviaK;
        static float H(float x, float z) { return -.6f + Mathf.Clamp01((Mathf.Abs(x) - 60) / 40) * 2; }
        static Mesh Suelo()
        {
            var m = new Malla(); Color asf = Modelo.Col("#1E2027"), asf2 = Modelo.Col("#272A33"), raya = Modelo.Col("#8C8F99"), cian = Modelo.Col("#1C6E7C"), acera = Modelo.Col("#3A3E48"); const float P = 10;
            for (float x = -220; x < 220; x += P) for (float z = 0; z < L; z += P)
                {
                    Vector3 p0 = new Vector3(x, H(x, z), z), p1 = new Vector3(x + P, H(x + P, z), z), p2 = new Vector3(x + P, H(x + P, z + P), z + P), p3 = new Vector3(x, H(x, z + P), z + P);
                    float h = Mathf.Abs(Mathf.Sin(x * 12.9f + z * 7.23f)), cx = Mathf.Abs(x + P * .5f); Color k;
                    if ((cx > 9 && cx < 11 || cx > 19 && cx < 21) && ((int)(z / P)) % 2 == 0) k = raya; else if (cx < 30) k = Color.Lerp(asf, asf2, h); else k = Color.Lerp(acera, asf, h * .5f);
                    if (cx < 30 && h > .93f) k = Color.Lerp(k, cian, .6f);   // charcos con el reflejo del neón
                    k.a = 1; m.Quad(p0, p1, p2, p3, Vector3.up, k);
                }
            return m.Crear("suelo_ciudad");
        }
        public EscenarioCiudad(Transform abuelo) : base(abuelo, "Ciudad")
        {
            var suelo = Suelo();
            for (int i = 0; i < N; i++)
            {
                var t = new Tramo { tr = new GameObject("tramo" + i).transform }; t.tr.SetParent(go.transform, false); var g = new GameObject("suelo"); g.transform.SetParent(t.tr, false); g.AddComponent<MeshFilter>().sharedMesh = suelo; Juego.Pintar(g, Recursos.I.mundo);
                Pieza(t, "edificio_a", 3, 1); Pieza(t, "edificio_b", 2, 1); Pieza(t, "edificio_c", 2, 1); Pieza(t, "anuncio", 2, 1); Pieza(t, "puente_peatonal", 1, 1); Pieza(t, "auto_volador", 4, 1.4f); Pieza(t, "farola", 6, 1);
                Pieza(t, "tunel", 5, 1); Pieza(t, "pilar", 3, 1); Pieza(t, "cristal_pared", 2, 1); Pieza(t, "cristal_piso", 1, 1); Pieza(t, "arco_peaje", 1, 1); Pieza(t, "torre_puente", 2, 1); Pieza(t, "azotea_huerto", 1, 1); ts.Add(t);
            }
        }
        public override void Reiniciar()
        {
            zona = 0; az = new System.Random(44); for (int i = 0; i < N; i++) { ts[i].z = (i - 1) * L + 60; Armar(ts[i], i < 2); }
            for (int i = 0; i < NL; i++) lluvia[i] = new Vector3(R(-40, 40), R(0, 45), R(4, 110)); lluviaK = 1; Mover(0);
        }
        protected override void Armar(Tramo t, bool libre)
        {
            t.obst.Clear(); bool calle = zona == 0 || zona == 3; int n = 0;
            foreach (var kv in t.p) for (int i = 0; i < kv.Value.Count; i++)
                {
                    var m = kv.Value[i]; float s = (i + n++) % 2 == 0 ? -1 : 1, x = 0, y = 0, z = R(8, L - 8), giro = R(0, 4) * 90; bool ver = true;
                    switch (kv.Key)
                    {
                        case "edificio_a": case "edificio_b": case "edificio_c": ver = calle; x = s * (zona == 0 ? R(40, 70) : R(70, 140)); z = R(10, L - 10); break;
                        case "anuncio": ver = zona == 0; x = s * R(31, 36); y = R(22, 40); giro = s < 0 ? -35 : 35; break;
                        case "puente_peatonal":
                            ver = zona == 0 && !libre; giro = 0; z = 100 + R(-35, 35);
                            if (ver) { bool bajo = az.Next(2) == 0; y = bajo ? 8 : 22; t.obst.Add(bajo ? new Vector4(0, z, 40, 12.7f) : new Vector4(0, z, 40, -17.3f)); }
                            break;
                        case "auto_volador": ver = calle; x = R(-110, 110); y = R(44, 80); giro = 90; break;
                        case "farola": ver = calle; x = s * 27; giro = s < 0 ? 0 : 180; z = 16 + i * 33; break;
                        case "tunel": ver = zona == 1; giro = 0; z = 20 + i * 40; if (ver) t.obst.Add(new Vector4(0, z, 40, -28)); break;
                        case "pilar": ver = zona == 1 && !libre; giro = 0; x = i == 1 ? R(-5, 5) : (i == 0 ? -1 : 1) * R(13, 20); z = 40 + i * 60 + R(-8, 8); if (ver) t.obst.Add(new Vector4(x, z, 3.2f, 80)); break;
                        case "cristal_pared": s = i % 2 == 0 ? -1 : 1; ver = zona == 2; x = s * 31; z = 100; giro = s < 0 ? 0 : 180; break;
                        case "cristal_piso":
                            ver = zona == 2 && !libre; giro = 0; z = 100 + R(-35, 35);
                            if (ver) { bool bajo = az.Next(2) == 0; y = bajo ? 7 : 20; t.obst.Add(bajo ? new Vector4(0, z, 40, 10.2f) : new Vector4(0, z, 40, -16.8f)); }
                            break;
                        case "arco_peaje": ver = zona == 3 && !libre; giro = 0; z = 100 + R(-30, 30); if (ver) t.obst.Add(new Vector4(0, z, 40, -15.5f)); break;
                        case "torre_puente": s = i % 2 == 0 ? -1 : 1; ver = zona == 3; x = s * 42; z = 50 + i * 100; giro = 0; break;
                        case "azotea_huerto": ver = zona == 3; x = (t.tr.GetSiblingIndex() % 2 == 0 ? -1 : 1) * R(62, 80); giro = R(-20, 20); break;
                    }
                    m.go.SetActive(ver); m.tr.localPosition = new Vector3(x, y, z); m.tr.localRotation = Quaternion.Euler(0, giro, 0);
                }
        }
        protected override void Mover(float d)
        {
            float dt = paso; Vector3 yo = Juego.I != null && Juego.I.nave != null ? Juego.I.nave.pos : Vector3.up * 10;
            foreach (var tr in ts)
            {
                tr.z -= d; tr.tr.localPosition = new Vector3(0, 0, tr.z);
                var autos = tr.p["auto_volador"]; for (int i = 0; i < autos.Count; i++) { var a = autos[i]; if (!a.go.activeSelf) continue; var p = a.tr.localPosition; p.x += dt * (i % 2 == 0 ? 34 : -28); if (p.x > 120) p.x = -120; if (p.x < -120) p.x = 120; a.tr.localPosition = p; a.tr.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 90 : -90, 0); }
                foreach (var a in tr.p["anuncio"]) if (a.go.activeSelf) { var ojo = a.G("ojo"); Vector3 v = ojo.position - yo; if (v.sqrMagnitude > 1) ojo.rotation = Quaternion.Slerp(ojo.rotation, Quaternion.LookRotation(v), 1 - Mathf.Exp(-dt * 6)); }
            }
            if (Juego.I == null || Juego.I.estado != Estado.Volando) return;
            lluviaK = Mathf.MoveTowards(lluviaK, zona == 0 || zona == 3 ? 1 : 0, dt * .5f);
            if (lluviaK > .01f) for (int i = 0; i < NL; i++)
                {
                    var p = lluvia[i]; p.y -= dt * 50; p.z -= d; if (p.y < 0 || p.z < 3) p = new Vector3(R(-40, 40), R(30, 48), R(6, 110)); lluvia[i] = p;
                    if (i < NL * lluviaK) Efectos.Trazo(p, p + new Vector3(0, 2.8f, 1.4f), .045f, i % 7 == 0 ? new Color(1, .4f, .75f, .4f) : new Color(.6f, .9f, 1, .35f));
                }
        }
    }
}
