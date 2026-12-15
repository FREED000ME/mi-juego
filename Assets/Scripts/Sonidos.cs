using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>Efectos de sonido sintetizados por código (sin archivos de audio).</summary>
    public class Sonidos : MonoBehaviour
    {
        static Sonidos inst;
        const int F = 22050;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> fuentes = new List<AudioSource>();
        AudioSource viento, sirena, lluvia;
        int siguiente;
        public static float Volumen = 1f;
        static System.Random rnd = new System.Random(5);

        void Awake()
        {
            inst = this;
            for (int i = 0; i < 10; i++) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; fuentes.Add(a); }
            Crear("salto", .3f, (t, k) => Ruido() * Env(t, .01f, .28f) * .5f * (1 - t / .3f));
            Crear("aterrizar", .25f, (t, k) => (Mathf.Sin(2 * Mathf.PI * 70 * t) * .8f + Ruido() * .3f) * Env(t, .003f, .22f));
            Crear("choque", .5f, (t, k) => (Ruido() * .8f + Mathf.Sin(2 * Mathf.PI * 55 * t) * .6f) * Env(t, .002f, .45f));
            Crear("grind", .35f, (t, k) => (Ruido() * .4f + Mathf.Sin(2 * Mathf.PI * 940 * t) * .3f + Mathf.Sin(2 * Mathf.PI * 1410 * t) * .2f) * Env(t, .01f, .33f));
            Crear("timbre", .9f, (t, k) => { float a = Env(t, .002f, .4f) + (t > .22f ? Env(t - .22f, .002f, .6f) : 0); return (Mathf.Sin(2 * Mathf.PI * 2100 * t) + .6f * Mathf.Sin(2 * Mathf.PI * 3170 * t)) * .35f * a; });
            Crear("moneda", .35f, (t, k) => Cuadrada(t < .08f ? 988 : (t < .16f ? 1319 : 1568), t) * .25f * Env(t, .002f, .33f));
            Crear("medalla", 1.1f, (t, k) => { float[] n = { 523, 659, 784, 1047 }; int i = Mathf.Min(3, (int)(t / .15f)); return (Mathf.Sin(2 * Mathf.PI * n[i] * t) + .3f * Cuadrada(n[i], t)) * .35f * Env(t, .01f, 1.05f); });
            Crear("logro", .8f, (t, k) => { float[] n = { 784, 988, 1175, 1568 }; int i = Mathf.Min(3, (int)(t / .1f)); return Mathf.Sin(2 * Mathf.PI * n[i] * t) * .3f * Env(t, .01f, .75f); });
            Crear("ladrido", .2f, (t, k) => (Ruido() * .5f + Mathf.Sin(2 * Mathf.PI * (380 - t * 900) * t)) * Env(t, .005f, .18f) * .7f);
            Crear("claxon", .4f, (t, k) => (Cuadrada(415, t) + Cuadrada(523, t)) * .15f * Env(t, .01f, .38f));
            Crear("bocina_tren", 1.4f, (t, k) => (Sierra(311, t) + Sierra(392, t) + Sierra(466, t)) * .1f * Env(t, .05f, 1.3f));
            Crear("campana", .3f, (t, k) => Mathf.Sin(2 * Mathf.PI * 1480 * t) * .4f * Mathf.Exp(-t * 14f));
            Crear("agua", .5f, (t, k) => Mathf.Sin(2 * Mathf.PI * (500 + 400 * Mathf.Sin(t * 60f)) * t) * .2f * Env(t, .01f, .48f));
            Crear("click", .05f, (t, k) => Ruido() * .3f * (1 - t / .05f));
            Crear("error", .3f, (t, k) => Cuadrada(140, t) * .2f * Env(t, .01f, .28f));
            Crear("ay", .25f, (t, k) => Mathf.Sin(2 * Mathf.PI * (700 - t * 1200) * t) * .3f * Env(t, .01f, .24f));
            Crear("compra", .4f, (t, k) => (Mathf.Sin(2 * Mathf.PI * 1200 * t) * (t < .1f ? 1 : 0) + Mathf.Sin(2 * Mathf.PI * 1600 * t) * (t >= .1f ? 1 : 0)) * .3f * Env(t, .005f, .38f));
            Crear("sirena", 2f, (t, k) => { float f = 800 + 350 * Mathf.Sin(2 * Mathf.PI * t * .5f); return Mathf.Sin(2 * Mathf.PI * f * t + Mathf.Sin(t * 4) * 3) * .25f; });
            Crear("viento", 2f, (t, k) => Ruido() * .25f);

            viento = gameObject.AddComponent<AudioSource>();
            viento.clip = clips["viento"]; viento.loop = true; viento.volume = 0; viento.Play();
            Crear("lluvia", 2f, (t, k) => Ruido() * .22f + (Random01() > .9985f ? Ruido() * .6f : 0f));
            lluvia = gameObject.AddComponent<AudioSource>();
            lluvia.clip = clips["lluvia"]; lluvia.loop = true; lluvia.volume = 0; lluvia.Play();
            sirena = gameObject.AddComponent<AudioSource>();
            sirena.clip = clips["sirena"]; sirena.loop = true; sirena.volume = 0; sirena.Play();
        }

        static float Random01() => (float)rnd.NextDouble();
        public static void Lluvia(float v) { if (inst != null && inst.lluvia != null) inst.lluvia.volume = Mathf.Clamp01(v) * .45f * Volumen; }
        static float Ruido() => (float)(rnd.NextDouble() * 2 - 1);
        static float Env(float t, float ataque, float dur) => t < ataque ? t / ataque : Mathf.Clamp01(1 - (t - ataque) / Mathf.Max(.001f, dur - ataque));
        static float Cuadrada(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t) > 0 ? 1 : -1;
        static float Sierra(float f, float t) => 2f * (t * f - Mathf.Floor(t * f + .5f));

        void Crear(string nombre, float dur, System.Func<float, int, float> gen)
        {
            int n = Mathf.CeilToInt(dur * F);
            var datos = new float[n];
            float filtro = 0;
            for (int i = 0; i < n; i++)
            {
                float s = gen(i / (float)F, i);
                filtro += (s - filtro) * .35f; // suaviza un poco
                datos[i] = Mathf.Clamp(filtro, -1, 1);
            }
            // fundido corto en los extremos para que los bucles no truenen
            for (int i = 0; i < Mathf.Min(200, n); i++) { datos[i] *= i / 200f; datos[n - 1 - i] *= i / 200f; }
            var c = AudioClip.Create(nombre, n, 1, F, false);
            c.SetData(datos, 0);
            clips[nombre] = c;
        }

        public static void Reproducir(string nombre, float volumen = 1f, float tono = 1f)
        {
            if (inst == null || !inst.clips.TryGetValue(nombre, out var c)) return;
            var f = inst.fuentes[inst.siguiente];
            inst.siguiente = (inst.siguiente + 1) % inst.fuentes.Count;
            f.pitch = tono * Random.Range(.95f, 1.05f);
            f.PlayOneShot(c, volumen * Volumen);
        }

        public static void Reproducir3D(string nombre, Vector3 pos, float volumen)
        {
            if (inst == null || Camera.main == null) return;
            float d = Vector3.Distance(pos, Camera.main.transform.position);
            float v = volumen * Mathf.Clamp01(1f - d / 90f);
            if (v > .03f) Reproducir(nombre, v);
        }

        void Update()
        {
            if (Juego.Instancia == null || Juego.Instancia.jugador == null) return;
            var j = Juego.Instancia.jugador;
            viento.volume = Mathf.Lerp(viento.volume, Mathf.Clamp01(Mathf.Abs(j.Velocidad) / 20f) * .35f * Volumen * (Time.timeScale > 0 ? 1 : 0), 4f * Time.unscaledDeltaTime);
            viento.pitch = .7f + Mathf.Abs(j.Velocidad) / 30f;
            float mejor = 999f;
            foreach (var a in Trafico.Autos)
                if (a != null && (a.emergencia || (a.Persiguiendo && a.tipo == "policia")))
                    mejor = Mathf.Min(mejor, Vector3.Distance(a.transform.position, j.transform.position));
            sirena.volume = Mathf.Lerp(sirena.volume, Mathf.Clamp01(1f - mejor / 110f) * .45f * Volumen * (Time.timeScale > 0 ? 1 : 0), 3f * Time.unscaledDeltaTime);
        }
    }
}
