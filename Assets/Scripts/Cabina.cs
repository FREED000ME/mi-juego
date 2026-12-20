using UnityEngine;

namespace Chatarra
{
    /// <summary>Lo que ve Chispa desde adentro. La cabina también es la interfaz.</summary>
    public class Cabina
    {
        readonly Modelo m; readonly Transform tr; float culI, culD, helice, mira, brinco; Quaternion mirada = Quaternion.identity;
        Vector3 pI, pD;
        public Cabina(Transform padre) { m = Modelo.Crear("cabina", padre); tr = m.tr; pI = m.G("tubo_i").localPosition; pD = m.G("tubo_d").localPosition; }
        public void Ver(bool v) { m.go.SetActive(v); }
        public Vector3 Punto(Vector3 local) { return tr.TransformPoint(local); }
        public void Culatazo(bool izq) { if (izq) culI = .16f; else culD = .16f; }
        public void Brinco() { brinco = 1; }
        public void Golpe(Zona z, float d) { Juego.I.ui.Grieta(z, d); brinco = 1; }
        public void Cinta(Zona z, bool habia) { Juego.I.ui.QuitarGrieta(); Juego.I.ui.Aviso(habia ? "REPARADO CON CINTA: " + Nombre(z) : "CASCO REPARADO"); }
        public static string Nombre(Zona z) { return new[] { "ALA IZQUIERDA", "ALA DERECHA", "MOTOR", "MORRO", "ALERONES", "VIDRIO" }[(int)z]; }

        public void Tick(Nave n, Armas ar, Camera cam, float dt, float t)
        {
            Quaternion act = n.giro * n.actitud;
            float tiembla = .0016f + (n.velocidad / 100) * .0022f + n.zona[4] * .006f + (n.ahogo > 0 ? .008f : 0);
            Vector3 vib = new Vector3(Mathf.PerlinNoise(t * 31, 0) - .5f, Mathf.PerlinNoise(0, t * 34) - .5f, 0) * tiembla * 2;
            tr.position = n.pos + act * (vib + new Vector3(0, -.075f, 0)); tr.rotation = act;
            // la cámara gira solo el 60 % de lo que gira la nave: el horizonte sigue siendo un descanso
            cam.transform.position = n.pos;
            float s = n.sacudida * n.sacudida;
            Quaternion sac = Quaternion.Euler((Mathf.PerlinNoise(t * 23, 3) - .5f) * 14 * s, (Mathf.PerlinNoise(5, t * 21) - .5f) * 14 * s, (Mathf.PerlinNoise(t * 19, 9) - .5f) * 16 * s);
            cam.transform.rotation = n.giro * Quaternion.Slerp(Quaternion.identity, n.actitud, .6f) * sac;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, n.turbo > 0 ? 76 : 62 + n.velocidad * .04f, 1 - Mathf.Exp(-dt * 5));

            helice += dt * (n.ahogo > 0 ? 420 : 900 + n.velocidad * 14); m.G("helice").localRotation = Quaternion.Euler(0, 0, helice);
            bool gira = n.ahogo <= 0; if (m.G("helice").gameObject.activeSelf == gira) m.G("helice").gameObject.SetActive(!gira);
            if (gira) for (int i = 0; i < 5; i++) { float a = (helice * .13f + i * 72) * Mathf.Deg2Rad; Vector3 d = act * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0), l = act * new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0); Efectos.Aspa(Punto(new Vector3(0, -.56f, 2.52f)) + d * .52f, d * .60f, l * .24f, new Color(.20f, .13f, .09f, .20f)); }
            m.G("volante").localRotation = Quaternion.Euler(0, 0, -n.vel.x * 2.6f);
            m.G("aguja_aliento").localRotation = Quaternion.Euler(0, 0, 125 - n.aliento * 2.5f);
            m.G("aguja_altura").localRotation = Quaternion.Euler(0, 0, 130 - n.pos.y * 7);
            m.G("calor").localScale = new Vector3(1, Mathf.Max(.02f, ar.calor), Mathf.Max(.02f, ar.calor));
            for (int i = 1; i <= 3; i++) m.G("foco" + i).localScale = Vector3.one * (ar.focos >= i ? 1.15f : .45f);
            culI = Mathf.Max(0, culI - dt * 1.6f); culD = Mathf.Max(0, culD - dt * 1.6f);
            m.G("tubo_i").localPosition = pI + Vector3.back * culI; m.G("tubo_d").localPosition = pD + Vector3.back * culD;

            // Cafetera mira hacia el peligro y salta con los golpes
            var b = ar.objetivo; float yaw = b != null && b.Vivo ? Mathf.Clamp((b.Pos.x - n.pos.x) * 1.5f, -60, 60) : Mathf.Sin(t * .7f) * 18;
            if (Juego.I.enemigos.HayDetras) { yaw = 0; brinco = Mathf.Max(brinco, .7f); }
            mirada = Quaternion.Slerp(mirada, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 6)); brinco = Mathf.Max(0, brinco - dt * 2.5f);
            m.G("cafetera").localRotation = mirada * Quaternion.Euler(0, 0, Mathf.Sin(t * 26) * 9 * brinco);
            m.G("cafetera").localPosition = new Vector3(.47f, -.285f + Mathf.Abs(Mathf.Sin(t * 13)) * .035f * brinco, .90f);

            if (n.escudoArriba)
            {
                Color c = Color.Lerp(new Color(1, .35f, .2f, .5f), new Color(.45f, .85f, 1, .5f), n.escudo / 3);
                Vector3 p = Punto(new Vector3(0, .02f, 2.2f)); Efectos.Aro(p, .95f, .05f, c, 26); Efectos.Aro(p, .62f, .025f, c * .7f, 22); Efectos.Punto(p, 1.0f, new Color(c.r, c.g, c.b, .16f));
            }
        }
    }
}
