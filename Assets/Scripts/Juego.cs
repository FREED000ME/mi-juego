using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chatarra
{
    public enum Estado { Portada, Listo, Volando, Pausa, Ajustes, Fin }

    public class Opciones
    {
        public ModoVuelo modo; public float sensibilidad = .5f, ritmo = 1; public bool invertir, suave, autofuego, vibrar = true, casco = true;
        public void Leer()
        {
            modo = (ModoVuelo)PlayerPrefs.GetInt("modo", 0); sensibilidad = PlayerPrefs.GetFloat("sens", .5f); ritmo = PlayerPrefs.GetFloat("ritmo", 1); invertir = PlayerPrefs.GetInt("inv", 0) == 1;
            suave = PlayerPrefs.GetInt("suave", 0) == 1; autofuego = PlayerPrefs.GetInt("auto", 0) == 1; vibrar = PlayerPrefs.GetInt("vibra", 1) == 1; casco = PlayerPrefs.GetInt("casco", 1) == 1;
        }
        public void Cambiar(string k)
        {
            switch (k)
            {
                case "modo": modo = (ModoVuelo)(((int)modo + 1) % 3); break;
                case "sens": sensibilidad = sensibilidad > .95f ? 0 : Mathf.Round(sensibilidad * 4 + 1) / 4; break;
                case "inv": invertir = !invertir; break;
                case "suave": suave = !suave; break;
                case "auto": autofuego = !autofuego; break;
                case "vibra": vibrar = !vibrar; break;
                case "vel": ritmo = ritmo > .99f ? .7f : ritmo > .8f ? 1 : .85f; break;
                case "casco": casco = !casco; break;
            }
            PlayerPrefs.SetInt("modo", (int)modo); PlayerPrefs.SetFloat("sens", sensibilidad); PlayerPrefs.SetFloat("ritmo", ritmo); PlayerPrefs.SetInt("inv", invertir ? 1 : 0); PlayerPrefs.SetInt("suave", suave ? 1 : 0);
            PlayerPrefs.SetInt("auto", autofuego ? 1 : 0); PlayerPrefs.SetInt("vibra", vibrar ? 1 : 0); PlayerPrefs.SetInt("casco", casco ? 1 : 0); PlayerPrefs.Save();
        }
    }

    /// <summary>Dirige la misión. Todo avanza con Tick(dt), así las pruebas pueden volarla sin teléfono.</summary>
    public class Juego : MonoBehaviour
    {
        public static Juego I;
        public Camera cam; public Estado estado; public float reloj, tiempo; public readonly Opciones op = new Opciones();
        public Nave nave; public Entrada entrada; public Cabina cabina; public Armas armas; public Enemigos enemigos; public Jefe jefe; public Capsulas capsulas; public Escenario mapa; public Interfaz ui;
        public int tuercas, formaciones, respetadas, banco, nivel = 1, xp; public bool gano;
        readonly List<Blanco> blancos = new List<Blanco>(); Modelo porFuera; bool listo;
        struct Evento { public float t; public System.Action f; } readonly List<Evento> guion = new List<Evento>(); int sigEv;

        public List<Blanco> Blancos() { return blancos; }
        public static string Uno(params string[] s) { return s[Random.Range(0, s.Length)]; }
        public static MeshRenderer Pintar(GameObject g, Material m)
        {
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return r;
        }

        void Start() { Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; Arrancar(); }
        void Update() { Tick(Mathf.Min(Time.deltaTime, .05f)); }
        void OnApplicationPause(bool p) { if (p && listo && estado == Estado.Volando) Ir(Estado.Pausa); }

        public void Arrancar()
        {
            I = this; op.Leer(); banco = PlayerPrefs.GetInt("banco", 0); nivel = PlayerPrefs.GetInt("nivel", 1); xp = PlayerPrefs.GetInt("xp", 0);
            if (cam == null) cam = Camera.main; cam.nearClipPlane = .06f; cam.farClipPlane = 700; Ambiente();
            Efectos.Iniciar(transform, cam); Sonidos.Iniciar(gameObject);
            entrada = new Entrada(); entrada.ActivarSensor(); nave = new Nave(); armas = new Armas(); cabina = new Cabina(transform); mapa = new Escenario(transform); enemigos = new Enemigos(transform); jefe = new Jefe(transform); capsulas = new Capsulas(transform);
            ui = new Interfaz(transform, cam); porFuera = Modelo.Crear("tosferina", transform, 1.15f); Guion(); listo = true; Ir(Estado.Portada);
        }
        static void Ambiente()
        {
            Shader.SetGlobalVector("_SolDir", new Vector3(-.50f, .34f, .80f).normalized); Shader.SetGlobalColor("_SolColor", new Color(1.02f, .72f, .42f)); Shader.SetGlobalColor("_AmbCielo", new Color(.62f, .62f, .70f)); Shader.SetGlobalColor("_AmbSuelo", new Color(.52f, .36f, .26f));
            Shader.SetGlobalColor("_NieblaColor", new Color(.93f, .70f, .47f)); Shader.SetGlobalColor("_NieblaSol", new Color(1, .86f, .56f)); Shader.SetGlobalColor("_CieloAlto", new Color(.30f, .52f, .62f)); Shader.SetGlobalFloat("_NieblaDens", .0042f);
            RenderSettings.skybox = Recursos.I.cielo;
        }

        // ================================================================ guion de la misión
        void En(float t, System.Action f) { guion.Add(new Evento { t = t, f = f }); }
        void Dice(float t, string q, string s) { En(t, () => ui.Radio(q, s, true)); }
        void Guion()
        {
            guion.Clear();
            En(.6f, () => ui.Titulo("VALLE DEL ÓXIDO", "Misión 1: Cobradores en el gallinero"));
            Dice(2.0f, "REMEDIOS", "¡Chispa! ¡Vuelan el taller! ¡Sácalos de mis gallinas!");
            Dice(8, "CAFETERA", "Inclina despacio. La avioneta tampoco sabe volar.");
            En(11, () => enemigos.Formacion(3, 0, 17, 0)); Dice(14, "CAFETERA", "Buitres de Chapa. Los tres juntos sueltan premio.");
            En(27, () => enemigos.Formacion(5, -8, 20, 0)); En(36, () => capsulas.Soltar(new Vector3(6, 18, 130), 0)); Dice(37, "CAFETERA", "Una cápsula. Atraviésala y mira cómo cambia tu mira.");
            En(43, () => { enemigos.Formacion(4, 8, 16, 1); enemigos.Torreta(-16); });
            En(52, () => { mapa.zona = 1; ui.Titulo("CAÑÓN DE ALAS", "Cien aviones que nadie quiso enterrar"); }); Dice(55, "LUCERO", "...si alguien oye esto... sigue la tos... sigue...");
            En(60, () => { enemigos.Torreta(15); enemigos.Torreta(-15, 370); enemigos.Toro(10); }); Dice(63, "REMEDIOS", "¿Esa voz...? No. Son cosas de la radio vieja.");
            En(70, () => enemigos.Formacion(6, 0, 20, 2)); En(82, () => enemigos.Cazador()); En(96, () => { enemigos.Formacion(5, 6, 18, 0); capsulas.Soltar(new Vector3(-8, 20, 130), 1); });
            En(108, () => { mapa.zona = 2; enemigos.Gusano(1); });
            En(118, () => { ui.Titulo("BOSQUE DE TORRES", "Pasa entre ellas o paga el trompo"); enemigos.Toro(-10); }); En(126, () => enemigos.Formacion(4, -6, 22, 1)); En(134, () => { enemigos.Cazador(); capsulas.Soltar(new Vector3(0, 20, 130), 2); });
            En(146, () => { enemigos.Gusano(-1); enemigos.Torreta(18); }); En(154, () => { enemigos.Formacion(6, 0, 20, 2); enemigos.Toro(0); }); En(166, () => { mapa.zona = 3; capsulas.Soltar(new Vector3(5, 18, 130), 0); });
            Dice(170, "CAFETERA", "Detecto dientes. Muchos. Del tamaño de una cocina."); En(176, () => jefe.Entrar()); Dice(182, "REMEDIOS", "¡Esa cosa se comió mi lavadora!");
        }

        // ================================================================ estados
        public void Ir(Estado e)
        {
            var antes = estado; estado = e; ui.Mostrar(e); bool afuera = e == Estado.Portada || (e == Estado.Ajustes && antes == Estado.Portada) || (e == Estado.Listo); porFuera.go.SetActive(afuera); cabina.Ver(!afuera); Sonidos.Pausa(e == Estado.Pausa || e == Estado.Ajustes);
            if ((e == Estado.Portada || e == Estado.Listo) && antes != Estado.Ajustes && !(e == Estado.Listo && antes == Estado.Portada)) { Limpio(); nave.velocidad = 0; }
           
        }
        void Limpio() { nave.Reiniciar(); armas.Reiniciar(); enemigos.Reiniciar(); jefe.Reiniciar(); capsulas.Reiniciar(); mapa.Reiniciar(); Efectos.Reiniciar(); ui.Reiniciar(); tiempo = 0; sigEv = 0; tuercas = formaciones = respetadas = 0; gano = false; }
        public void Despegar() { Limpio(); entrada.Reiniciar(); Ir(Estado.Volando); Sonidos.Toca("tos", 1); }

        public void Tick(float dt)
        {
            if (!listo) return; reloj += dt; Shader.SetGlobalFloat("_Reloj", reloj); Efectos.Comenzar();
            if (estado == Estado.Volando) Volar(dt * op.ritmo * (nave.respiro > 0 ? .55f : 1));
            else if (porFuera.go.activeSelf) Portada(dt);
            else Efectos.Tick(estado == Estado.Fin ? dt : 0, 0);
            Efectos.Subir(); ui.Tick(this, dt); Sonidos.Tick(entrada.gas, nave.velocidad, estado == Estado.Volando, nave.ahogo > 0);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Escape)) { if (estado == Estado.Volando) Ir(Estado.Pausa); else if (estado == Estado.Portada) Application.Quit(); else if (estado == Estado.Pausa) Ir(Estado.Volando); }
#endif
        }
        void Volar(float dt)
        {
            tiempo += dt; entrada.Tick(dt); if (entrada.pausa) { Ir(Estado.Pausa); return; }
            while (sigEv < guion.Count && tiempo >= guion[sigEv].t) guion[sigEv++].f();
            nave.Tick(entrada, dt); mapa.Tick(nave, dt); cabina.Tick(nave, armas, cam, dt, reloj);
            enemigos.Tick(nave, dt, reloj); jefe.Tick(nave, dt);
            blancos.Clear(); foreach (var e in enemigos.todos) if (e.vivo) blancos.Add(e); if (jefe.activo) blancos.AddRange(jefe.Blancos());
            armas.Tick(entrada, nave, dt); capsulas.Tick(nave, dt, reloj); Efectos.Tick(dt, nave.velocidad);
        }
        void Portada(float dt)
        {
            porFuera.tr.position = new Vector3(1, .1f, 8); porFuera.tr.rotation = Quaternion.Euler(-6, 205, 0); float tos = Mathf.Repeat(reloj, 5); porFuera.G("helice").localRotation = Quaternion.Euler(0, 0, reloj * (tos > 4.2f ? 90 : 620));
            float a = Mathf.Sin(reloj * .13f) * .35f; Vector3 c = new Vector3(0, 2.0f, 8); cam.transform.position = c + new Vector3(Mathf.Sin(a) * 10.5f + 1, .9f, -Mathf.Cos(a) * 10.5f); cam.transform.rotation = Quaternion.LookRotation(c + Vector3.up * .5f - cam.transform.position); cam.fieldOfView = 50;
            Vector3 esc = porFuera.tr.TransformPoint(new Vector3(.8f, 1.7f, 1.6f)); if (Random.value < dt * 9) Efectos.Humo(esc, new Vector3(.4f, 1.1f, .3f), .16f, new Color(.12f, .1f, .09f, .5f), 1.6f, false);
            if (tos > 4.2f && Random.value < dt * 16) Efectos.Humo(esc, new Vector3(1, 2, .5f), .3f, new Color(.08f, .06f, .06f, .7f), 1.4f, false);
            mapa.Tick(nave, 0); Efectos.Tick(dt, 0);
        }

        // ================================================================ sucesos
        public void Ganar(int n, Vector3 p) { tuercas += n; if (n > 0) Efectos.Chispas(p, 6, new Color(1, .85f, .35f), 12); }
        public void Respetar() { respetadas++; ui.Aviso("CRIATURA RESPETADA  +XP"); ui.Radio("CAFETERA", "Nos dejó pasar. Creo que oyó la tos.", true); Sonidos.Toca("capsula", .6f, .7f); }
        public void Pulso()
        {
            enemigos.Limpiar(); Sonidos.Toca("pulso", 1); Vibrar.Ms(220, 200); nave.sacudida = .4f; nave.invul = Mathf.Max(nave.invul, .6f); ui.Destello(new Color(.7f, .95f, 1)); Vector3 p = nave.pos + Vector3.forward * 14;
            for (int i = 1; i < 5; i++) Efectos.Aro(p, i * 5, .5f, new Color(.5f, .9f, 1, 1), 28); foreach (var e in new List<Enemigo>(enemigos.todos)) if (e.vivo && e.tipo == Tipo.Lavadora) enemigos.Matar(e);
        }
        public void Perder()
        {
            if (estado != Estado.Volando) return; Guardar(0); Sonidos.Toca("tos", 1, .6f); Sonidos.Toca("explosion", .8f, .7f);
            ui.Final("LA TOSFERINA SE ACOSTÓ", "REMEDIOS: \"Nada está roto del todo. Ven, la arreglamos.\"\n\nTuercas rescatadas: " + tuercas + "\nDerribados: " + enemigos.derribados); Ir(Estado.Fin);
        }
        public void Ganaste()
        {
            if (estado != Estado.Volando) return; gano = true; bool limpio = nave.golpes == 0; int oleadas = 7; float extra = (limpio ? .2f : 0) + (formaciones >= oleadas ? .1f : 0) + (respetadas > 0 ? .1f : 0); int gana = Mathf.RoundToInt(100 * (1 + extra)); tuercas += 250; int antes = nivel; Guardar(gana); Sonidos.Toca("capsula", 1);
            ui.Final("¡MISIÓN CUMPLIDA!", "REMEDIOS: \"Baja ya, que se enfría la cena.\"\n\nXP +" + gana + (nivel > antes ? "     ¡SUBES AL NIVEL " + nivel + "!" : "") + "\nTuercas +" + tuercas + "     Formaciones " + formaciones + "     Criaturas respetadas " + respetadas + (limpio ? "\n¡SIN UN RASGUÑO!" : "\nImpactos recibidos: " + nave.golpes)); Ir(Estado.Fin);
        }
        void Guardar(int ganaXp)
        {
            banco += tuercas; xp += ganaXp; while (nivel < 41 && xp >= Costo(nivel)) { xp -= Costo(nivel); nivel++; }
            if (entrada.piloto != null) return; PlayerPrefs.SetInt("banco", banco); PlayerPrefs.SetInt("nivel", nivel); PlayerPrefs.SetInt("xp", xp); PlayerPrefs.Save();
        }
        public static int Costo(int n) { return Mathf.RoundToInt(100 * Mathf.Pow(n, 1.5f)); }
    }
}
