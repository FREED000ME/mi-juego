using UnityEngine;

namespace Chatarra
{
    /// <summary>Lo que ve Chispa desde adentro. La cabina también es la interfaz, y cambia con la nave, el tema, el traje, las mejoras y el arma.</summary>
    public class Cabina
    {
        static readonly string[] Claves = { "prop", "aler", "blin", "motor", "cab" };
        readonly Transform raiz, mando, caI, caD; readonly Armario ar; Modelo m, mej, pecera, pajaro;
        readonly Modelo[,] armas = new Modelo[9, 2]; readonly Modelo[] mejC = new Modelo[2]; int armaPuesta = -1, armaNueva; float cambio = 1;
        float culI, culD, helice, brinco; Quaternion mirada = Quaternion.identity; int nave;
        static readonly Vector3 PI = new Vector3(-.47f, -.34f, 1), PD = new Vector3(.47f, -.34f, 1);

        public Cabina(Transform padre)
        {
            raiz = Hijo("Cabina", padre, Vector3.zero); mando = Hijo("mando", raiz, new Vector3(0, -.43f, .60f)); caI = Hijo("canon_i", raiz, PI); caD = Hijo("canon_d", raiz, PD); ar = new Armario(raiz);
            for (int k = 0; k < 2; k++) mejC[k] = Modelo.Crear("mejora_canon", k == 0 ? caI : caD); Vestir(0, 0, 0); Arma(0, true);
        }
        static Transform Hijo(string n, Transform p, Vector3 pos) { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = pos; return t; }

        public void Vestir(int nave, int tema, int traje)
        {
            this.nave = nave; int p = Garaje.Paleta(nave, tema); ar.Vaciar(); m = ar.Pon("cabina", p); mej = ar.Pon("mejoras_cabina"); ar.Pon(nave == 1 ? "timon" : "volante", 0, mando); ar.Pon("manos_" + traje, 0, mando);
            pecera = nave == 1 ? ar.Pon("gaviota_cabina") : null; pajaro = nave == 2 ? ar.Pon("colibri_cabina") : null; if (nave == 3) ar.Pon("navaja_cabina"); if (nave == 4) ar.Pon("pararrayos_cabina"); if (tema > 0) ar.Pon("tema_" + tema + "_cabina"); ar.Listo(); Armario.Niveles(mej, Claves, Garaje.mejora);
            for (int k = 0; k < 2; k++) for (int n = 1; n <= 3; n++) mejC[k].G("n" + n).gameObject.SetActive(Garaje.mejora[5] >= n);
        }
        /// <summary>El arma vieja se guarda en el capó y sale la nueva, con su propio modelo.</summary>
        public void Arma(int i, bool ya = false) { armaNueva = i; if (ya) { Montar(i); cambio = 1; } else if (i != armaPuesta) cambio = 0; }
        void Montar(int i)
        {
            for (int k = 0; k < 2; k++)
            {
                if (armaPuesta >= 0 && armas[armaPuesta, k] != null) armas[armaPuesta, k].go.SetActive(false);
                if (armas[i, k] == null) armas[i, k] = Modelo.Crear("arma_" + i, k == 0 ? caI : caD); armas[i, k].go.SetActive(true);
            }
            armaPuesta = i;
        }
        public int ArmaPuesta { get { return armaPuesta; } }
        public void Ver(bool v) { raiz.gameObject.SetActive(v); }
        public Vector3 Punto(Vector3 local) { return raiz.TransformPoint(local); }
        public void Culatazo(bool izq) { if (izq) culI = .16f; else culD = .16f; }
        public void Golpe(Zona z, float d) { Juego.I.ui.Grieta(z, d); brinco = 1; }
        public void Cinta(Zona z, bool habia) { Juego.I.ui.QuitarGrieta(); Juego.I.ui.Aviso(habia ? "REPARADO CON CINTA: " + Nombre(z) : "CASCO REPARADO"); }
        public static string Nombre(Zona z) { return new[] { "ALA IZQUIERDA", "ALA DERECHA", "MOTOR", "MORRO", "ALERONES", "VIDRIO" }[(int)z]; }

        public void Tick(Nave n, Armas a, Camera cam, float dt, float t)
        {
            Quaternion act = n.giro * n.actitud;
            float tiembla = .0016f + (n.velocidad / 100) * .0022f + n.zona[4] * .006f + (n.ahogo > 0 ? .008f : 0);
            Vector3 vib = new Vector3(Mathf.PerlinNoise(t * 31, 0) - .5f, Mathf.PerlinNoise(0, t * 34) - .5f, 0) * tiembla * 2;
            raiz.position = n.pos + act * (vib + new Vector3(0, -.075f, 0)); raiz.rotation = act;
            // la cámara gira solo el 60 % de lo que gira la nave: el horizonte sigue siendo un descanso
            cam.transform.position = n.pos;
            float s = n.sacudida * n.sacudida;
            Quaternion sac = Quaternion.Euler((Mathf.PerlinNoise(t * 23, 3) - .5f) * 14 * s, (Mathf.PerlinNoise(5, t * 21) - .5f) * 14 * s, (Mathf.PerlinNoise(t * 19, 9) - .5f) * 16 * s);
            cam.transform.rotation = n.giro * Quaternion.Slerp(Quaternion.identity, n.actitud, .6f) * sac;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, n.turbo > 0 ? 76 : 62 + n.velocidad * .04f, 1 - Mathf.Exp(-dt * 5));

            helice += dt * (n.ahogo > 0 ? 420 : 900 + n.velocidad * 14); bool nueva = Garaje.mejora[0] > 0, gira = n.ahogo <= 0;
            m.G("helice").localRotation = Quaternion.Euler(0, 0, helice); if (m.G("helice").gameObject.activeSelf == gira) m.G("helice").gameObject.SetActive(!gira);
            Color cAspa = nueva ? new Color(.86f, .90f, .94f, .15f) : new Color(.20f, .13f, .09f, .20f);
            if (gira) for (int i = 0; i < 5; i++) { float g = (helice * .13f + i * 72) * Mathf.Deg2Rad; Vector3 d = act * new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0), l = act * new Vector3(-Mathf.Sin(g), Mathf.Cos(g), 0); Efectos.Aspa(Punto(new Vector3(0, -.56f, 2.52f)) + d * .52f, d * .60f, l * .24f, cAspa); }
            mando.localRotation = Quaternion.Euler(0, 0, -n.vel.x * 2.6f);
            m.G("aguja_aliento").localRotation = Quaternion.Euler(0, 0, 125 - n.aliento * 2.5f);
            m.G("aguja_altura").localRotation = Quaternion.Euler(0, 0, 130 - n.pos.y * 7);
            m.G("calor").localScale = new Vector3(1, Mathf.Max(.02f, a.calor), Mathf.Max(.02f, a.calor));
            for (int i = 1; i <= 3; i++) m.G("foco" + i).localScale = Vector3.one * (a.focos >= i ? 1.15f : .45f);
            if (Garaje.mejora[3] >= 3) mej.G("motor3").localScale = Vector3.one * (1 + .10f * Mathf.Sin(t * 6));
            if (Garaje.mejora[4] >= 2) mej.G("cab2").localRotation = Quaternion.Euler(0, 0, n.holl > .04f || n.agua > .05f ? 12 + 48 * Mathf.Sin(t * 7) : 62);
            if (Garaje.mejora[0] >= 3) Efectos.Aro(Punto(new Vector3(0, -.58f, 2.4f)), .48f, .035f, new Color(.2f, .6f, .65f, 1) * (n.turbo > 0 ? 1.3f : .5f), 22);
            if (pajaro != null) pajaro.G("colibri").localRotation = Quaternion.Euler(Mathf.Sin(t * 5.3f) * 14 + n.vel.y * .6f, Mathf.Sin(t * 1.7f) * 20, -n.vel.x * .8f);
            if (pecera != null) { pecera.G("pez").localPosition = new Vector3(-.605f + Mathf.Sin(t * 1.3f) * .022f, -.168f + Mathf.Sin(t * 2.1f) * .015f, .775f); pecera.G("pez").localScale = new Vector3(Mathf.Cos(t * 1.3f) > 0 ? -.75f : .75f, .75f, .75f); }

            MoverArma(a, dt, t);
            Cafetera(n, a, dt, t);
            if (n.escudoArriba)
            {
                Color c = Color.Lerp(new Color(1, .35f, .2f, .5f), new Color(.45f, .85f, 1, .5f), n.escudo / 3);
                Vector3 p = Punto(new Vector3(0, .02f, 2.2f)); Efectos.Aro(p, .95f, .05f, c, 26); Efectos.Aro(p, .62f, .025f, c * .7f, 22); Efectos.Punto(p, 1.0f, new Color(c.r, c.g, c.b, .16f));
            }
        }
        void MoverArma(Armas a, float dt, float t)
        {
            if (cambio < 1)
            {
                float antes = cambio; cambio = Mathf.Min(1, cambio + dt * 2.6f);
                if (antes < .4f && cambio >= .4f) { Montar(armaNueva); Color c = Armas.D[armaNueva].color; Efectos.Chispas(Punto(PI + Vector3.up * .15f), 8, c, 1.6f); Efectos.Chispas(Punto(PD + Vector3.up * .15f), 8, c, 1.6f); }
            }
            float baja = cambio < .4f ? cambio / .4f : 1 - Mathf.SmoothStep(0, 1, (cambio - .4f) / .6f), salta = cambio > .4f ? Mathf.Sin((cambio - .4f) / .6f * Mathf.PI) * .05f : 0;
            culI = Mathf.Max(0, culI - dt * 1.6f); culD = Mathf.Max(0, culD - dt * 1.6f); float sube = armaPuesta == 0 ? 0 : .05f;
            caI.localPosition = PI + new Vector3(0, sube + salta - baja * .5f, -culI); caD.localPosition = PD + new Vector3(0, sube + salta - baja * .5f, -culD);
            caI.localRotation = Quaternion.Euler(baja * 35, 0, baja * -60); caD.localRotation = Quaternion.Euler(baja * 35, 0, baja * 60);
            // cada arma respira a su manera
            Vector3 pun = new Vector3(0, .1f, 1.7f); Transform q = Random.value < .5f ? caI : caD;
            if (armaPuesta == 4 && Random.value < dt * 9) Efectos.Chispas(q.TransformPoint(pun), 2, Armas.D[4].color, .9f);
            if (armaPuesta == 1 && Random.value < dt * 7) Efectos.Humo(q.TransformPoint(new Vector3(.09f, .42f, .55f)), new Vector3(0, .6f, -.6f), .035f, new Color(1, 1, 1, .4f), .5f, false);
            if (armaPuesta == 2 && a.calor > .3f) Efectos.Punto(q.TransformPoint(new Vector3(0, .03f, 1.8f)), .10f * a.calor, Armas.D[2].color);
        }
        void Cafetera(Nave n, Armas a, float dt, float t)
        {   // mira hacia el peligro y salta con los golpes
            var b = a.objetivo; float yaw = b != null && b.Vivo ? Mathf.Clamp((b.Pos.x - n.pos.x) * 1.5f, -60, 60) : Mathf.Sin(t * .7f) * 18;
            if (Juego.I.enemigos.HayDetras) { yaw = 0; brinco = Mathf.Max(brinco, .7f); }
            mirada = Quaternion.Slerp(mirada, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 6)); brinco = Mathf.Max(0, brinco - dt * 2.5f);
            m.G("cafetera").localRotation = mirada * Quaternion.Euler(0, 0, Mathf.Sin(t * 26) * 9 * brinco);
            m.G("cafetera").localPosition = new Vector3(.47f, -.285f + Mathf.Abs(Mathf.Sin(t * 13)) * .035f * brinco, .90f);
        }
    }
}
