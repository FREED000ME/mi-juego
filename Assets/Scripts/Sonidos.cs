using System.Collections.Generic;
using UnityEngine;

namespace Cromacorre
{
    /// <summary>Sonidos sintetizados al vuelo (sin archivos de audio): cada color tiene su nota.</summary>
    public class Sonidos : MonoBehaviour
    {
        AudioSource fuente;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        const int Frec = 44100;

        void Awake()
        {
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0f;
        }

        AudioClip Clip(string clave, float duracion, System.Func<float, float> onda)
        {
            if (cache.TryGetValue(clave, out var c)) return c;
            int n = Mathf.CeilToInt(duracion * Frec);
            var datos = new float[n];
            for (int i = 0; i < n; i++) datos[i] = Mathf.Clamp(onda(i / (float)Frec), -1f, 1f);
            c = AudioClip.Create(clave, n, 1, Frec, false);
            c.SetData(datos, 0);
            cache[clave] = c;
            return c;
        }

        static float Env(float t, float dur, float ataque = 0.01f) =>
            Mathf.Min(1f, t / ataque) * Mathf.Clamp01(1f - t / dur);

        public void TocarColor(int color)
        {
            var notas = new List<float>();
            if (color <= 0) notas.Add(Colores.Nota(0));
            else
            {
                if ((color & 1) != 0) notas.Add(Colores.Nota(Colores.Rojo));
                if ((color & 2) != 0) notas.Add(Colores.Nota(Colores.Amarillo));
                if ((color & 4) != 0) notas.Add(Colores.Nota(Colores.Azul));
            }
            const float dur = 0.45f;
            var clip = Clip("color" + color, dur, t =>
            {
                float s = 0f;
                foreach (var f in notas) s += Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * f * t);
                return 0.28f * s / notas.Count * Env(t, dur);
            });
            fuente.PlayOneShot(clip, 0.9f);
        }

        public void Rebote()
        {
            const float dur = 0.09f;
            fuente.PlayOneShot(Clip("rebote", dur, t => 0.3f * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 140f * t)) * Env(t, dur, 0.003f)), 0.6f);
        }

        public void Giro()
        {
            const float dur = 0.12f;
            fuente.PlayOneShot(Clip("giro", dur, t => 0.22f * Mathf.Sin(2f * Mathf.PI * (380f + 1600f * t) * t) * Env(t, dur, 0.005f)), 0.7f);
        }

        public void Muerte()
        {
            const float dur = 0.6f;
            var azar = new System.Random(7);
            fuente.PlayOneShot(Clip("muerte", dur, t =>
                (0.35f * Mathf.Sin(2f * Mathf.PI * (300f - 380f * t) * t) + 0.15f * (float)(azar.NextDouble() * 2 - 1)) * Env(t, dur)), 1f);
        }

        public void Llave()
        {
            const float dur = 0.35f;
            fuente.PlayOneShot(Clip("llave", dur, t => 0.25f * Mathf.Sin(2f * Mathf.PI * (t < 0.12f ? 1318.5f : 1975.5f) * t) * Env(t, dur)), 1f);
        }

        public void Puerta()
        {
            const float dur = 0.4f;
            fuente.PlayOneShot(Clip("puerta", dur, t => 0.3f * Mathf.Sin(2f * Mathf.PI * (220f + 300f * t) * t) * Env(t, dur, 0.02f)), 1f);
        }

        public void Victoria()
        {
            const float dur = 1.1f;
            float[] arpegio = { 523.25f, 659.25f, 783.99f, 1046.5f };
            fuente.PlayOneShot(Clip("victoria", dur, t =>
            {
                int i = Mathf.Min(3, (int)(t / 0.14f));
                float f = arpegio[i];
                return 0.25f * (Mathf.Sin(2f * Mathf.PI * f * t) + 0.4f * Mathf.Sin(4f * Mathf.PI * f * t)) * Env(t, dur);
            }), 1f);
        }
        public void Portal()
        {
            const float dur = 0.5f;
            fuente.PlayOneShot(Clip("portal", dur, t => 0.22f * Mathf.Sin(2f * Mathf.PI * (300f + 1800f * t * t) * t) * (0.6f + 0.4f * Mathf.Sin(t * 90f)) * Env(t, dur, 0.02f)), 1f);
        }

        public void Estrella()
        {
            const float dur = 0.6f;
            float[] notas = { 1318.5f, 1568f, 2093f };
            fuente.PlayOneShot(Clip("estrella", dur, t =>
            {
                int i = Mathf.Min(2, (int)(t / 0.09f));
                return 0.2f * Mathf.Sin(2f * Mathf.PI * notas[i] * t) * Env(t, dur, 0.004f);
            }), 1f);
        }

        public void Medalla()
        {
            const float dur = 1.2f;
            float[] notas = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
            fuente.PlayOneShot(Clip("medalla", dur, t =>
            {
                int i = Mathf.Min(4, (int)(t / 0.1f));
                float f = notas[i];
                return 0.18f * (Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 1.5f * t)) * Env(t, dur, 0.01f);
            }), 1f);
        }

        /// <summary>Chapoteo: ruido filtrado con caída de tono (agua).</summary>
        public void Chapoteo()
        {
            const float dur = 0.7f;
            var azar = new System.Random(11);
            float y = 0f;
            fuente.PlayOneShot(Clip("chapoteo", dur, t =>
            {
                float ruido = (float)(azar.NextDouble() * 2 - 1);
                float corte = Mathf.Lerp(0.5f, 0.05f, t / dur);
                y += (ruido - y) * corte;
                float burbuja = 0.25f * Mathf.Sin(2f * Mathf.PI * (900f - 700f * t) * t) * Mathf.Exp(-t * 9f);
                return (0.55f * y + burbuja) * Env(t, dur, 0.005f);
            }), 1f);
        }
    }
}