using UnityEngine;

namespace Chatarra
{
    public enum Zona { AlaI, AlaD, Motor, Morro, Alerones, Cabina }

    /// <summary>La Tosferina: vuelo, Aliento, casco por zonas, maniobras. Está siempre en z = 0; el mundo viene hacia ella.</summary>
    public class Nave
    {
        public Vector3 pos; public Vector2 vel; public float velocidad = 30, aliento = 100, casco = 100;
        public readonly float[] zona = new float[6];
        public float CascoMax { get { return 100 + 10 * Garaje.mejora[2]; } } public float agua; public bool cubierto; float rebote;
        public float escudo = 3; public bool escudoArriba; public int pulsos = 2;
        public float invul, turbo, ahogo, forzado, trompo, holl, sacudida;
        public Maniobra man; public float manT; public Vector2 fuerza;
        public float respiro; public bool respiroUsado; public int golpes;
        public Quaternion actitud = Quaternion.identity, giro = Quaternion.identity;
        float roll, pitch, yaw, tosT; float tiempo;

        public void Reiniciar()
        {
            pos = new Vector3(0, 2.2f, 0); vel = Vector2.zero; velocidad = 8; aliento = 100; casco = CascoMax; agua = rebote = 0; cubierto = false; escudo = 3; pulsos = 2;
            for (int i = 0; i < 6; i++) zona[i] = 0;
            invul = turbo = ahogo = forzado = trompo = holl = sacudida = manT = respiro = tiempo = 0; man = Maniobra.Ninguna; respiroUsado = false; golpes = 0;
            roll = pitch = yaw = 0; fuerza = Vector2.zero; actitud = giro = Quaternion.identity; tosT = 6;
        }
        /// <summary>Cuánto empeora el manejo: nunca más de 35 %.</summary>
        float Pena(float x) { return 1 - Mathf.Min(.35f, x); }
        public float Puntería { get { return Pena(zona[(int)Zona.Morro] * .10f); } }

        public void Tick(Entrada en, float dt)
        {
            tiempo += dt; invul -= dt; turbo -= dt; ahogo -= dt; trompo -= dt; sacudida = Mathf.Max(0, sacudida - dt * 2.2f); holl = Mathf.Clamp01(holl - (Garaje.mejora[4] >= 2 ? .05f * dt : 0)); agua = Mathf.Max(0, agua - dt * (Garaje.mejora[4] >= 2 ? .9f : .35f)); rebote -= dt;
            float zI = zona[0], zD = zona[1], zM = zona[2], zA = zona[4];

            // ---- motor: más de 4 s a fondo y se ahoga
            float gas = ahogo > 0 ? .12f : en.gas;
            if (en.gas > .88f && turbo <= 0 && ahogo <= 0) forzado += dt; else forzado = Mathf.Max(0, forzado - dt * 1.6f);
            if (forzado > 4) { forzado = 0; Toser(true); }
            if (en.turbo && aliento >= 25 && ahogo <= 0 && turbo <= 0) { aliento -= 25; turbo = 1.5f + .2f * Garaje.mejora[0]; Sonidos.Toca("turbo", .9f); Vibrar.Ms(120, 110); }
            float vMax = (26 + 40 * gas) * (1 + .06f * Garaje.mejora[0]) * Pena(zM * .15f) + (turbo > 0 ? (Juego.I.mision == 3 ? 52 : 38) : 0); if (Juego.I.mision == 3) vMax *= 1.12f;
            if (tiempo < 4) vMax *= Mathf.Clamp01(.25f + tiempo / 4);
            velocidad = Mathf.Lerp(velocidad, vMax, 1 - Mathf.Exp(-dt * 1.8f));
            aliento = Mathf.Min(100, aliento + 12 * (1 + .08f * Garaje.mejora[3]) * Pena(zM * .25f) * dt);
            tosT -= dt * (1 + zM * 2); if (tosT <= 0) { tosT = Random.Range(9f, 16f); Toser(false); }

            // ---- mover
            float lat = 27 * (Juego.I.mision == 2 ? 1.15f : Juego.I.mision == 3 ? 1.08f : 1) * (1 + .07f * Garaje.mejora[1]) * Pena(zI * .12f + zD * .12f);
            Vector2 e = trompo > 0 ? new Vector2(Mathf.Sin(tiempo * 11), Mathf.Cos(tiempo * 9)) * .5f : en.eje;
            Vector2 quiero;
            if (Juego.I.op.modo == ModoVuelo.Directo && en.piloto == null && en.haySensor)
            {
                Vector2 meta = new Vector2(e.x * 25, 19 + e.y * 17);
                quiero = Vector2.ClampMagnitude((meta - (Vector2)pos) * 4.5f, lat * 1.35f);
            }
            else quiero = new Vector2(e.x * lat, e.y * lat * .82f);
            quiero.x += (zD - zI) * 2.6f * (1 - .25f * Garaje.mejora[1]);                                     // la nave se va hacia el ala rota
            quiero += new Vector2(Mathf.Sin(tiempo * 3.1f), Mathf.Cos(tiempo * 2.3f)) * zA * 2.6f + fuerza; // sin alerones, baila
            fuerza = Vector2.zero;
            if (tiempo < 3.2f) quiero = new Vector2(quiero.x * .3f, tiempo < 1.1f ? 0 : 5.5f);
            vel = Vector2.Lerp(vel, quiero, 1 - Mathf.Exp(-dt * 5.5f));

            // ---- maniobras
            if (en.maniobra != Maniobra.Ninguna && manT <= 0 && trompo <= 0 && tiempo > 3) Iniciar(en.maniobra);
            giro = Quaternion.identity;
            if (manT > 0)
            {
                float dur = man == Maniobra.Rizo ? 1.45f : man == Maniobra.Picada ? .7f : .62f;
                manT -= dt; float k = Mathf.Clamp01(1 - manT / dur), s = Mathf.SmoothStep(0, 1, k);
                bool suave = Juego.I.op.suave;
                if (man == Maniobra.TonelI || man == Maniobra.TonelD)
                {
                    float sg = man == Maniobra.TonelI ? -1 : 1; pos.x += sg * 15 / dur * dt;
                    giro = Quaternion.Euler(0, 0, -sg * (suave ? 22 * Mathf.Sin(k * Mathf.PI) : 360 * s));
                }
                else if (man == Maniobra.Rizo) { giro = Quaternion.Euler(suave ? -16 * Mathf.Sin(k * Mathf.PI) : -360 * s, 0, 0); pos.y += Mathf.Sin(k * Mathf.PI * 2) * 13 * dt; }
                else { pos.y -= 17 / dur * dt; giro = Quaternion.Euler(20 * Mathf.Sin(k * Mathf.PI), 0, 0); Efectos.Humo(pos + new Vector3(0, -.6f, 4), Vector3.zero, 1.6f, new Color(.15f, .13f, .12f, .7f), 1.6f); }
                if (manT <= 0) { man = Maniobra.Ninguna; giro = Quaternion.identity; }
            }
            pos += (Vector3)vel * dt; pos.z = 0;
            pos.x = Mathf.Clamp(pos.x, -27, 27); pos.y = Mathf.Clamp(pos.y, 2.2f, 37);
            if (Juego.I.mapa.EsMar) Agua(dt);
            else if (pos.y < 4.5f && Juego.I.mision == 0 && Random.value < dt * 30) Efectos.Polvo(new Vector3(pos.x + Random.Range(-3f, 3f), .3f, Random.Range(5f, 12f)), 1.1f, 1);

            float f = 1 - Mathf.Exp(-dt * 7);
            roll = Mathf.Lerp(roll, -vel.x * 1.35f, f); pitch = Mathf.Lerp(pitch, -vel.y * .75f, f); yaw = Mathf.Lerp(yaw, vel.x * .42f, f);
            float tr = trompo > 0 ? Mathf.Sin(tiempo * 14) * 26 * trompo : 0;
            actitud = Quaternion.Euler(pitch, yaw, roll + tr);

            // ---- defensa
            escudoArriba = en.escudo && escudo >= .05f && manT <= 0;
            if (!escudoArriba) escudo = Mathf.Min(3, escudo + dt / 8);
            if (en.pulso && pulsos > 0) { pulsos--; Juego.I.Pulso(); }
            if (en.frote > 0 && holl > 0) { holl -= en.frote / 520; if (holl <= 0) Juego.I.ui.Aviso("VIDRIO LIMPIO"); }

            // ---- último respiro
            if (respiro > 0) { respiro -= dt; if (respiro <= 0) Juego.I.Perder(); }

            // ---- humo del motor: más roto, más negro
            float mal = Mathf.Max(zM, 1 - casco / CascoMax);
            if (Random.value < dt * (3 + mal * 20)) Efectos.Humo(Juego.I.cabina.Punto(new Vector3(.58f, -.08f, 2)), new Vector3(.5f, .9f, -velocidad * .12f), .05f + mal * .12f, Garaje.Humo(new Color(.13f, .11f, .10f, .35f + mal * .35f)), .7f, false);
            if (casco < 25 && Random.value < dt * 14) Efectos.Chispas(Juego.I.cabina.Punto(new Vector3(Random.Range(-.4f, .4f), -.3f, 1.7f)), 1, new Color(1, .5f, .15f), 1.5f);
        }

        /// <summary>Rozar el agua enfría las armas, frena un poco, salpica el vidrio y la Gaviota rebota.</summary>
        void Agua(float dt)
        {
            float sup = EscenarioMar.Altura(pos.x, 6); if (pos.y > sup + 4.2f) return;
            Juego.I.armas.calor = Mathf.Max(0, Juego.I.armas.calor - dt * 1.4f); velocidad *= 1 - dt * .16f; agua = Mathf.Min(1, agua + dt * .7f);
            for (int s = -1; s < 2; s += 2) if (Random.value < dt * 45) Efectos.Espuma(new Vector3(pos.x + s * 1.6f, sup + .3f, Random.Range(3f, 9f)), new Vector3(s * 5, 6, 0), .5f);
            if (pos.y < sup + 2.4f) { pos.y = sup + 2.4f; if (rebote <= 0) { rebote = .5f; vel.y = 9; Sonidos.Toca("salpica", .8f, Random.Range(.9f, 1.1f)); Vibrar.Ms(40, 120); agua = 1; for (int i = 0; i < 10; i++) Efectos.Espuma(pos + new Vector3(Random.Range(-3f, 3f), -2, Random.Range(4f, 9f)), new Vector3(Random.Range(-6f, 6f), 10, 0), .8f); } }
        }
        void Iniciar(Maniobra m)
        {
            float costo = m == Maniobra.Rizo ? 35 : 20;
            if (aliento < costo) { Juego.I.ui.Aviso("SIN ALIENTO"); Sonidos.Toca("clic", .7f, .6f); return; }
            aliento -= costo; man = m; manT = m == Maniobra.Rizo ? 1.45f : m == Maniobra.Picada ? .7f : .62f; invul = Mathf.Max(invul, manT * .85f);
            Sonidos.Toca("giro", .9f, m == Maniobra.Rizo ? .7f : 1.1f, m == Maniobra.TonelI ? -.6f : m == Maniobra.TonelD ? .6f : 0); Vibrar.Ms(45, 120);
            if (m == Maniobra.Rizo) Juego.I.enemigos.Rizo();
        }
        public void Toser(bool fuerte)
        {
            Sonidos.Toca("tos", fuerte ? 1 : .5f, Random.Range(.92f, 1.08f)); Vibrar.Ms(fuerte ? 130 : 40, 140);
            if (fuerte) { ahogo = 1.5f; sacudida = Mathf.Max(sacudida, .35f); holl += .12f; Juego.I.ui.Radio("CAFETERA", Juego.Uno("El motor se ahogó. Le pasa al 100 % de los impacientes.", "Cof detectado. Suelta el gas, por favor.", "Respira, motor. Yo no puedo, pero tú sí.")); }
            for (int i = 0; i < (fuerte ? 12 : 4); i++) Efectos.Humo(Juego.I.cabina.Punto(new Vector3(.58f, -.06f, 2)), new Vector3(0, 1, -2), .12f, Garaje.Humo(new Color(.1f, .08f, .08f, .6f)), .9f, false);
        }
        public void Trompo()
        {
            if (invul > 0) return;
            Daño(12, pos + new Vector3(Random.Range(-1f, 1f), 0, 2), true); trompo = 1.05f; invul = 1.5f; Juego.I.ui.Aviso("¡TROMPO!");
        }

        /// <summary>Recibe un impacto que viene de «desde». Devuelve false si se esquivó o se bloqueó.</summary>
        public bool Daño(float d, Vector3 desde, bool ignoraEscudo = false)
        {
            if (invul > 0 || respiro > 0 || Juego.I.estado != Estado.Volando) return false;
            if (escudoArriba && !ignoraEscudo)
            {
                escudo -= 1; invul = .12f; Sonidos.Toca("campana", .9f, Random.Range(.95f, 1.08f)); Vibrar.Ms(40, 130); sacudida = Mathf.Max(sacudida, .12f);
                Efectos.Chispas(pos + Vector3.forward * 3, 8, new Color(.7f, .95f, 1), 6); return false;
            }
            if (cubierto && !ignoraEscudo) { d *= .5f; Juego.I.ui.Aviso("LAS MANTAS TE CUBREN"); }
            golpes++; casco -= d; invul = .35f; sacudida = Mathf.Max(sacudida, .25f + d / 40); Vibrar.Golpe();
            Vector3 r = desde - pos; float lado = Mathf.Clamp(r.x, -3, 3) / 3;
            Zona z = Mathf.Abs(lado) > .45f && Random.value < .7f ? (lado < 0 ? Zona.AlaI : Zona.AlaD) : (Zona)Random.Range(2, 6);
            zona[(int)z] = Mathf.Min(1, zona[(int)z] + d / 28);
            Sonidos.Toca("golpe", 1, Random.Range(.85f, 1.1f), lado * .9f);
            Juego.I.cabina.Golpe(z, d); Efectos.Chispas(Juego.I.cabina.Punto(new Vector3(lado, -.2f, 1.6f)), 10, new Color(1, .75f, .4f), 3);
            holl += d * .006f;
            if (casco <= 0)
            {
                casco = 0;
                if (respiroUsado) { Juego.I.Perder(); return true; }
                respiroUsado = true; respiro = 4.2f; Juego.I.capsulas.Rescate(); Juego.I.ui.Aviso("ÚLTIMO RESPIRO: ATRAPA LA CÁPSULA VERDE"); Juego.I.ui.Radio("REMEDIOS", "¡Agárrate, mi vida! ¡La verde!", true);
            }
            else if (casco < 25) Juego.I.ui.Radio("REMEDIOS", Juego.Uno("Esa avioneta no la hice para esto. ¡Vuelve!", "¡Chispa! ¡Que se me enfría la cena!"));
            else if (casco < 50) Juego.I.ui.Radio("CAFETERA", Juego.Uno("Hay luz entrando por donde no hay ventana.", "Grietas: varias. Café: cero. Prioridades claras."));
            else Juego.I.ui.Radio("CAFETERA", Juego.Uno("Uy.", "Eso era un remache. Teníamos más.", "Impacto. Anotado con cariño."));
            return true;
        }
        public void Reparar(float c)
        {
            casco = Mathf.Min(CascoMax, casco + c); respiro = 0;
            int peor = 0; for (int i = 1; i < 6; i++) if (zona[i] > zona[peor]) peor = i;
            bool habia = zona[peor] > .01f; zona[peor] = 0; Juego.I.cabina.Cinta((Zona)peor, habia);
        }
    }
}
