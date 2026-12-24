using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    /// <summary>Todo el sonido se sintetiza al arrancar: motor, tos, tiros, golpes y la nana de cinco notas.</summary>
    public static class Sonidos
    {
        const int SR = 22050;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioSource[] voces; static int sig; static AudioSource motor, viento, musica;
        static System.Random azar = new System.Random(5);
        static float N() { return (float)azar.NextDouble() * 2 - 1; }
        delegate float Onda(float t, float k);

        static void Hacer(string n, float dur, Onda f)
        {
            int c = (int)(dur * SR); var d = new float[c];
            for (int i = 0; i < c; i++) d[i] = Mathf.Clamp(f(i / (float)SR, i / (float)c), -1, 1);
            var a = AudioClip.Create(n, c, 1, SR, false); a.SetData(d, 0); clips[n] = a;
        }
        static float S(float f, float t) { return Mathf.Sin(6.28318f * f * t); }

        public static void Iniciar(GameObject go)
        {
            clips.Clear(); float lp = 0, lp2 = 0;
            Hacer("tubo", .16f, (t, k) => { lp = Mathf.Lerp(lp, N(), .5f); return (lp * .9f + S(190 - 500 * t, t) * .6f + S(1240, t) * .22f) * Mathf.Exp(-t * 26); });
            Hacer("olla", .4f, (t, k) => { lp = Mathf.Lerp(lp, N(), .3f); return (lp * 1.3f + S(95, t) * .8f) * Mathf.Exp(-t * 12); });
            Hacer("navaja", .12f, (t, k) => (S(1500 - 7000 * t, t) * .5f + N() * .4f) * Mathf.Exp(-t * 30));
            Hacer("avispa", .35f, (t, k) => S(260 + 240 * k + 30 * S(40, t), t) * .5f * Mathf.Sin(k * 3.14f) + N() * .12f * (1 - k));
            Hacer("bobina", .22f, (t, k) => N() * (Mathf.Repeat(t * 90, 1) < .4f ? .8f : .1f) * Mathf.Exp(-t * 11));
            Hacer("explosion", 1.1f, (t, k) => { lp = Mathf.Lerp(lp, N(), Mathf.Lerp(.35f, .03f, k)); return lp * 2.2f * Mathf.Exp(-t * 3.6f) + S(60 - 25 * k, t) * .5f * Mathf.Exp(-t * 5); });
            Hacer("golpe", .45f, (t, k) => { lp = Mathf.Lerp(lp, N(), .25f); return (lp * 1.2f + S(410, t) * .3f + S(673, t) * .25f) * Mathf.Exp(-t * 10); });
            Hacer("campana", .9f, (t, k) => (S(523, t) + S(1320, t) * .6f + S(2093, t) * .3f) * .4f * Mathf.Exp(-t * 5));
            Hacer("tos", .9f, (t, k) => { float g = t < .3f ? Mathf.Exp(-t * 9) : t < .5f ? .1f : Mathf.Exp(-(t - .5f) * 8); lp = Mathf.Lerp(lp, N(), .16f); return (lp * 2 + S(74, t) * .5f) * g; });
            Hacer("giro", .5f, (t, k) => { lp = Mathf.Lerp(lp, N(), .08f + .3f * Mathf.Sin(k * 3.14f)); return lp * 1.1f * Mathf.Sin(k * 3.14f); });
            Hacer("turbo", 1.2f, (t, k) => { lp = Mathf.Lerp(lp, N(), .1f + .2f * k); return (lp + S(90 + 160 * k, t) * .35f) * Mathf.Min(1, t * 8) * (1 - k); });
            Hacer("alerta", .34f, (t, k) => (S(t < .17f ? 880 : 1175, t) > 0 ? .25f : -.25f) * (1 - k * .5f));
            Hacer("clic", .07f, (t, k) => (N() * .5f + S(900, t) * .4f) * Mathf.Exp(-t * 70));
            Hacer("cambio", .3f, (t, k) => (S(t < .1f ? 440 : t < .2f ? 587 : 880, t) * .35f + N() * .1f * Mathf.Exp(-t * 40)) * (1 - k));
            Hacer("temblor", 1.8f, (t, k) => { lp = Mathf.Lerp(lp, N(), .03f); return (lp * 3 + S(38, t) * .4f) * Mathf.Sin(k * 3.14f); });
            Hacer("voz", .09f, (t, k) => (S(210, t) > 0 ? .13f : -.13f) * Mathf.Sin(k * 3.14f));
            int[] nana = { 74, 81, 79 };
            Hacer("capsula", .7f, (t, k) => { int q = Mathf.Min(2, (int)(t / .13f)); float u = t - q * .13f; return S(Midi(nana[q]), t) * .4f * Mathf.Exp(-u * 5); });
            Hacer("pulso", .8f, (t, k) => S(700 * Mathf.Exp(-t * 4) + 60, t) * .7f * (1 - k));
            // bucle de motor: un número entero de explosiones por vuelta para que no chasquee
            Hacer("motor", 1f, (t, k) =>
            {
                float p = Mathf.Repeat(t * 18, 1); int cil = (int)(t * 18) % 3; lp2 = Mathf.Lerp(lp2, N(), .22f);
                return (Mathf.Exp(-p * 7) * (S(72 + cil * 9, p / 18f * 1.6f) + lp2 * .9f) * (cil == 2 ? 1 : .7f)) * .6f;
            });
            Hacer("viento", 2f, (t, k) => { lp = Mathf.Lerp(lp, N(), .05f); return lp * 1.2f * (.7f + .3f * S(.5f, t)); });
            Hacer("salpica", .6f, (t, k) => { lp = Mathf.Lerp(lp, N(), .12f + .5f * k); return lp * 1.5f * Mathf.Exp(-t * 6) * Mathf.Min(1, t * 40); });
            Hacer("arpon", .5f, (t, k) => (S(330 - 260 * t, t) * .4f + N() * .5f) * Mathf.Exp(-t * 20) + S(1900 + 300 * S(31, t), t) * .10f * Mathf.Exp(-t * 6));
            Hacer("mejora", 1.1f, (t, k) => { int q = Mathf.Min(4, (int)(t / .11f)); float u = t - q * .11f; return (S(Midi(62 + new[] { 0, 7, 12, 16, 19 }[q]), t) * .35f + N() * .15f * Mathf.Exp(-u * 60)) * Mathf.Exp(-u * 4); });
            // la nana de Remedios: cinco notas. Como silbato de vapor y como canto
            int[] cinco = { 62, 69, 67, 65, 60 }; float[] cae = { 0, .75f, 1.25f, 1.5f, 2.5f, 4.2f };
            Hacer("nana", 4.2f, (t, k) => { int q = 0; while (q < 4 && t >= cae[q + 1]) q++; float u = t - cae[q], f = Midi(cinco[q] + 12); lp = Mathf.Lerp(lp, N(), .3f); return (S(f, t) * .34f + S(f * 1.5f, t) * .12f + S(f * 2.01f, t) * .10f + lp * .10f) * Mathf.Min(1, u * 14) * Mathf.Clamp01((cae[q + 1] - t) * 6); });
            Hacer("silbato", 1.8f, (t, k) => { lp = Mathf.Lerp(lp, N(), .3f); return (S(147, t) * .4f + S(220, t) * .3f + S(294.8f, t) * .2f + lp * .3f) * Mathf.Min(1, t * 8) * Mathf.Clamp01((1.8f - t) * 4); });
            Hacer("semilla", .32f, (t, k) => (S(190 + 900 * Mathf.Exp(-t * 30), t) * .5f + N() * .35f * Mathf.Exp(-t * 45)) * Mathf.Exp(-t * 11));
            Hacer("cerrojo", .42f, (t, k) => (S(520 + 700 * k, t) * .4f * (1 - k) + N() * .45f * Mathf.Exp(-t * 9) * Mathf.Min(1, t * 60)) * (1 - k));
            Hacer("trueno", .5f, (t, k) => (N() * .7f * Mathf.Exp(-t * 14) + S(70 + 40 * Mathf.Exp(-t * 20), t) * .6f * Mathf.Exp(-t * 6)) * (1 - k));
            Musica(); MusicaMar(); MusicaSelva(); MusicaCiudad(); MusicaTormenta();

            voces = new AudioSource[10];
            for (int i = 0; i < 10; i++) { voces[i] = go.AddComponent<AudioSource>(); voces[i].playOnAwake = false; }
            motor = Bucle(go, "motor", 0); viento = Bucle(go, "viento", 0); musica = Bucle(go, "musica", .5f);
        }
        static AudioSource Bucle(GameObject go, string n, float vol)
        {
            var a = go.AddComponent<AudioSource>(); a.clip = clips[n]; a.loop = true; a.volume = vol; a.Play(); return a;
        }
        static float Midi(int m) { return 440 * Mathf.Pow(2, (m - 69) / 12f); }

        /// <summary>Guitarra de cuerdas viejas (Karplus-Strong), latas y la nana original.</summary>
        static void Musica()
        {
            float beat = 60 / 96f; int pasos = 64; int total = (int)(pasos * beat * SR * .5f);
            var d = new float[total];
            int[][] ac = { new[] { 38, 45, 50, 53 }, new[] { 34, 41, 46, 50 }, new[] { 41, 48, 53, 57 }, new[] { 36, 43, 48, 52 } };
            for (int p = 0; p < pasos; p++)
            {
                int c0 = (int)(p * beat * .5f * SR); var a = ac[(p / 8) % 4];
                int[] patron = { 0, 2, 3, 2, 1, 2, 3, 2 };
                Cuerda(d, c0, Midi(a[patron[p % 8]]), .20f, .9955f);
                if (p % 8 == 0 || p % 8 == 5) Lata(d, c0, 130, .25f);
                if (p % 4 == 2) Lata(d, c0, 1900, .10f);
                if (p % 2 == 1) Lata(d, c0, 5200, .035f);
            }
            // nana: cinco notas, dos veces, la segunda más tímida
            int[] tiempo = { 0, 3, 5, 6, 10 }, nota = { 62, 69, 67, 65, 60 };
            for (int v = 0; v < 2; v++) for (int i = 0; i < 5; i++) Cuerda(d, (int)((32 * v + 16 + tiempo[i]) * beat * .5f * SR), Midi(nota[i] + 12 * v), v == 0 ? .34f : .24f, .9975f);
            float max = .01f; for (int i = 0; i < total; i++) max = Mathf.Max(max, Mathf.Abs(d[i]));
            for (int i = 0; i < total; i++) d[i] *= .8f / max;
            var clip = AudioClip.Create("musica", total, 1, SR, false); clip.SetData(d, 0); clips["musica"] = clip;
        }
        /// <summary>Mar de Grúas: acordeón de puerto en tres tiempos, sonar, cadenas y la misma nana.</summary>
        static void MusicaMar()
        {
            float paso = 60 / 132f; int pasos = 48, total = (int)(pasos * paso * SR); var d = new float[total]; int[][] ac = { new[] { 38, 57, 62, 65 }, new[] { 43, 58, 62, 67 }, new[] { 45, 57, 61, 64 }, new[] { 38, 57, 62, 65 } };
            for (int p = 0; p < pasos; p++)
            {
                int c0 = (int)(p * paso * SR); var a = ac[p / 6 % 4]; if (p % 3 == 0) Cuerda(d, c0, Midi(a[0] + (p % 6 == 3 ? 7 : 0)), .34f, .994f); else for (int i = 1; i < 4; i++) Fuelle(d, c0, Midi(a[i]), .045f, paso * .55f);
                if (p % 12 == 6) for (int i = 0; i < SR; i++) d[(c0 + i) % total] += S(1174, i / (float)SR) * .07f * Mathf.Exp(-i / (float)SR * 4.5f); if (p % 6 == 5) Lata(d, c0, 2600, .07f);
            }
            int[] tiempo = { 0, 3, 5, 6, 9 }, nota = { 62, 69, 67, 65, 60 }; float[] dur = { 2.8f, 1.8f, .9f, 2.8f, 3.2f };
            for (int v = 0; v < 2; v++) for (int i = 0; i < 5; i++) Fuelle(d, (int)((v * 24 + 12 + tiempo[i]) * paso * SR), Midi(nota[i] + 12), v == 0 ? .13f : .09f, dur[i] * paso);
            float max = .01f; for (int i = 0; i < total; i++) max = Mathf.Max(max, Mathf.Abs(d[i])); for (int i = 0; i < total; i++) d[i] *= .8f / max; var clip = AudioClip.Create("musica_mar", total, 1, SR, false); clip.SetData(d, 0); clips["musica_mar"] = clip;
        }
        static void Fuelle(float[] d, int c0, float f, float vol, float dur)
        {
            int n = (int)((dur + .08f) * SR); for (int i = 0; i < n; i++) { float t = i / (float)SR, e = Mathf.Min(1, t * 22) * Mathf.Clamp01((dur + .08f - t) * 12), x = 0; for (int h = 1; h < 6; h++) x += (S(f * h, t) + S(f * h * 1.006f, t)) / (h * 1.4f); d[(c0 + i) % d.Length] += x * vol * e; }
        }
        /// <summary>Selva Bocanube: marimba de madera, flauta de barro, lluvia y la nana en la flauta.</summary>
        static void MusicaSelva()
        {
            float paso = 60 / 112f * .5f; int pasos = 128, total = (int)(pasos * paso * SR); var d = new float[total]; var az = new System.Random(5);
            int[][] ac = { new[] { 45, 52, 57, 60, 64 }, new[] { 41, 48, 53, 57, 60 }, new[] { 43, 50, 55, 59, 62 }, new[] { 40, 47, 52, 55, 59 } };
            int[] patron = { 0, 3, 2, 4, 1, 3, 2, 4, 0, 4, 3, 2, 1, 4, 3, 4 };
            for (int p = 0; p < pasos; p++)
            {
                int c0 = (int)(p * paso * SR); var a = ac[p / 16 % 4];
                Marimba(d, c0, Midi(a[patron[p % 16]] + 12), p % 4 == 0 ? .30f : .20f); if (p % 8 == 0) Marimba(d, c0, Midi(a[0]), .34f); if (p % 16 == 10) Marimba(d, c0, Midi(a[1]), .22f);
                if (p % 4 == 2) Lata(d, c0, 3400, .045f); if (p % 8 == 6) Lata(d, c0, 260, .14f);
            }
            int[] tiempo = { 0, 6, 10, 12, 20 }, nota = { 62, 69, 67, 65, 60 }; float[] dur = { 5, 3.6f, 1.8f, 7, 9 };
            for (int v = 0; v < 2; v++) for (int i = 0; i < 5; i++) Flauta(d, (int)((v * 64 + 24 + tiempo[i]) * paso * SR), Midi(nota[i] + 12 - 2), v == 0 ? .16f : .11f, dur[i] * paso);
            float lp = 0; for (int i = 0; i < total; i++) { lp += ((float)az.NextDouble() * 2 - 1 - lp) * .08f; d[i] += lp * .05f * (1 + .5f * Mathf.Sin(i / (float)SR * .7f)); if (az.NextDouble() < .0004) for (int k = 0; k < 400 && i + k < total; k++) d[i + k] += ((float)az.NextDouble() - .5f) * .06f * Mathf.Exp(-k / 60f); }
            float max = .01f; for (int i = 0; i < total; i++) max = Mathf.Max(max, Mathf.Abs(d[i])); for (int i = 0; i < total; i++) d[i] *= .8f / max; var clip = AudioClip.Create("musica_selva", total, 1, SR, false); clip.SetData(d, 0); clips["musica_selva"] = clip;
        }
        static void Marimba(float[] d, int c0, float f, float vol)
        {
            int n = (int)(1.1f * SR); for (int i = 0; i < n; i++) { float t = i / (float)SR; d[(c0 + i) % d.Length] += (S(f, t) * Mathf.Exp(-t * 4.5f) + S(f * 3.93f, t) * .35f * Mathf.Exp(-t * 16) + S(f * 9.2f, t) * .12f * Mathf.Exp(-t * 40)) * vol * Mathf.Min(1, t * 400); }
        }
        static void Flauta(float[] d, int c0, float f, float vol, float dur)
        {
            int n = (int)((dur + .1f) * SR); float lp = 0; for (int i = 0; i < n; i++) { float t = i / (float)SR, e = Mathf.Min(1, t * 9) * Mathf.Clamp01((dur + .1f - t) * 5), vib = 1 + .006f * Mathf.Sin(t * 31 * Mathf.Min(1, t)); lp = Mathf.Lerp(lp, N(), .2f); d[(c0 + i) % d.Length] += (S(f * vib, t) + S(f * 2 * vib, t) * .18f + lp * .25f) * vol * e; }
        }
        /// <summary>Ciudad Plomo y Neón: bajo en arpegio de sintetizador, caja de ritmos y la nana en un sintetizador triste.</summary>
        static void MusicaCiudad()
        {
            float paso = 60 / 104f * .25f; int pasos = 256, total = (int)(pasos * paso * SR); var d = new float[total];
            int[] raiz = { 38, 34, 41, 36 }; int[] arp = { 0, 12, 7, 12, 3, 12, 7, 15 };
            for (int p = 0; p < pasos; p++)
            {
                int c0 = (int)(p * paso * SR); int r = raiz[p / 64 % 4];
                Sinte(d, c0, Midi(r + arp[p % 8]), .16f, paso * .9f, 1400);
                if (p % 8 == 0) Bombo(d, c0, .5f); if (p % 16 == 8) Lata(d, c0, 190, .22f); if (p % 2 == 1) Lata(d, c0, 5200, .035f);
                if (p % 32 == 0) Sinte(d, c0, Midi(r + 12 + 7), .05f, paso * 30, 700);
            }
            int[] tiempo = { 0, 12, 20, 24, 40 }, nota = { 62, 69, 67, 65, 60 }; float[] dur = { 10, 7, 3.5f, 14, 18 };
            for (int v = 0; v < 2; v++) for (int i = 0; i < 5; i++) Sinte(d, (int)((v * 128 + 48 + tiempo[i]) * paso * SR), Midi(nota[i] + 12 - 5), .13f, dur[i] * paso, 2600);
            float max = .01f; for (int i = 0; i < total; i++) max = Mathf.Max(max, Mathf.Abs(d[i])); for (int i = 0; i < total; i++) d[i] *= .8f / max; var clip = AudioClip.Create("musica_ciudad", total, 1, SR, false); clip.SetData(d, 0); clips["musica_ciudad"] = clip;
        }
        static void Sinte(float[] d, int c0, float f, float vol, float dur, float corte)
        {
            int n = (int)((dur + .12f) * SR); float lp = 0, a = Mathf.Clamp01(corte * 6.28f / SR);
            for (int i = 0; i < n; i++) { float t = i / (float)SR, saw = 2 * (f * t - Mathf.Floor(f * t + .5f)) + .6f * (2 * (f * 1.006f * t - Mathf.Floor(f * 1.006f * t + .5f))); lp += (saw - lp) * a; float e = Mathf.Min(1, t * 150) * Mathf.Clamp01((dur + .12f - t) * 8); d[(c0 + i) % d.Length] += lp * vol * e; }
        }
        static void Bombo(float[] d, int c0, float vol)
        {
            for (int i = 0; i < 6000; i++) { float t = i / (float)SR; d[(c0 + i) % d.Length] += Mathf.Sin(6.28318f * (45 * t + 60 * (1 - Mathf.Exp(-t * 30)) / 30 * 1)) * vol * Mathf.Exp(-t * 9); }
        }
        /// <summary>Techo de Tormentas: colchones graves, truenos lejanos, gotas de marimba y la nana en la flauta, despacio.</summary>
        static void MusicaTormenta()
        {
            float paso = 60 / 72f * .5f; int pasos = 96, total = (int)(pasos * paso * SR); var d = new float[total]; var az = new System.Random(9);
            int[][] ac = { new[] { 38, 45, 50, 53 }, new[] { 34, 41, 46, 50 }, new[] { 36, 43, 48, 52 }, new[] { 33, 40, 45, 48 } };
            for (int b = 0; b < 4; b++) { int c0 = (int)(b * 24 * paso * SR); foreach (int nt in ac[b]) Sinte(d, c0, Midi(nt), .07f, 24 * paso, 380); }
            for (int p = 0; p < pasos; p++) { int c0 = (int)(p * paso * SR); if (az.NextDouble() < .28) Marimba(d, c0, Midi(ac[p / 24 % 4][az.Next(4)] + 24), .07f); }
            for (int k = 0; k < 5; k++) { int c0 = (int)(az.NextDouble() * (total - SR * 3)); float lp = 0; for (int i = 0; i < SR * 3; i++) { float t = i / (float)SR; lp += (N() - lp) * .02f; d[c0 + i] += lp * 1.6f * Mathf.Exp(-t * 1.4f) * Mathf.Min(1, t * 20); } }
            int[] tiempo = { 0, 8, 13, 16, 26 }, nota = { 62, 69, 67, 65, 60 }; float[] dur = { 7, 4.5f, 2.5f, 9, 12 };
            for (int i = 0; i < 5; i++) Flauta(d, (int)((40 + tiempo[i]) * paso * SR), Midi(nota[i] + 12), .11f, dur[i] * paso);
            float max = .01f; for (int i = 0; i < total; i++) max = Mathf.Max(max, Mathf.Abs(d[i])); for (int i = 0; i < total; i++) d[i] *= .8f / max; var clip = AudioClip.Create("musica_tormenta", total, 1, SR, false); clip.SetData(d, 0); clips["musica_tormenta"] = clip;
        }
        public static void Tema(int mundo) { if (musica == null) return; var c = clips[mundo == 4 ? "musica_tormenta" : mundo == 3 ? "musica_ciudad" : mundo == 2 ? "musica_selva" : mundo == 1 ? "musica_mar" : "musica"]; if (musica.clip == c) return; musica.clip = c; musica.Play(); }
        static void Cuerda(float[] d, int c0, float f, float vol, float apaga)
        {
            int n = Mathf.Max(2, (int)(SR / f)); var b = new float[n]; for (int i = 0; i < n; i++) b[i] = N();
            int largo = (int)(1.9f * SR);
            for (int i = 0; i < largo; i++) { int j = i % n; float x = b[j]; b[j] = (x + b[(j + 1) % n]) * .5f * apaga; d[(c0 + i) % d.Length] += x * vol * Mathf.Min(1, (largo - i) / 2000f); }
        }
        static void Lata(float[] d, int c0, float f, float vol)
        {
            for (int i = 0; i < 2600; i++) { float t = i / (float)SR; d[(c0 + i) % d.Length] += (S(f, t) * .6f + S(f * 1.47f, t) * .3f + N() * .4f) * vol * Mathf.Exp(-t * 42); }
        }

        public static void Toca(string n, float vol = 1, float tono = 1, float pan = 0)
        {
            AudioClip c; if (voces == null || !clips.TryGetValue(n, out c)) return;
            var a = voces[sig]; sig = (sig + 1) % voces.Length;
            a.Stop(); a.clip = c; a.volume = vol; a.pitch = tono; a.panStereo = Mathf.Clamp(pan, -1, 1); a.Play();
        }
        /// <summary>Suena desde el lado del mundo donde está p.</summary>
        public static void En(string n, Vector3 p, float vol = 1, float tono = 1)
        {
            Vector3 d = p - Juego.I.nave.pos;
            Toca(n, vol * Mathf.Clamp01(1.15f - d.magnitude / 220), tono, d.x / (Mathf.Abs(d.z) * .5f + 12));
        }
        public static void Tick(float gas, float velocidad, bool volando, bool ahogado)
        {
            if (motor == null) return;
            motor.volume = Mathf.Lerp(motor.volume, volando ? (ahogado ? .12f : .34f) : 0, .1f);
            motor.pitch = ahogado ? .55f + .2f * Mathf.PerlinNoise(Juego.I.reloj * 9, 0) : .75f + gas * .75f;
            viento.volume = Mathf.Lerp(viento.volume, volando ? velocidad / 260 : .05f, .1f); viento.pitch = .7f + velocidad / 120;
            musica.volume = Mathf.Lerp(musica.volume, volando ? .34f : .55f, .02f);
        }
        public static void Pausa(bool p) { if (motor == null) return; if (p) { motor.Pause(); viento.Pause(); } else { motor.UnPause(); viento.UnPause(); } }
    }
}
