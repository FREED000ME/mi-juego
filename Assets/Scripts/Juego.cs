using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chatarra
{
    public enum Estado { Portada, Listo, Volando, Pausa, Ajustes, Fin, Mapa, Taller }

    public class Opciones
    {
        public ModoVuelo modo; public float sensibilidad = .5f, ritmo = 1; public int calidad; public bool invertir, suave, autofuego, vibrar = true, casco = true;
        public void Leer()
        {
            modo = (ModoVuelo)PlayerPrefs.GetInt("modo", 0); sensibilidad = PlayerPrefs.GetFloat("sens", .5f); ritmo = PlayerPrefs.GetFloat("ritmo", 1); invertir = PlayerPrefs.GetInt("inv", 0) == 1;
            suave = PlayerPrefs.GetInt("suave", 0) == 1; autofuego = PlayerPrefs.GetInt("auto", 0) == 1; vibrar = PlayerPrefs.GetInt("vibra", 1) == 1; casco = PlayerPrefs.GetInt("casco", 1) == 1; calidad = Mathf.Clamp(PlayerPrefs.GetInt("calidad", 0), 0, 3);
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
                case "calidad": calidad = (calidad + 1) % 4; PlayerPrefs.SetInt("calidad", calidad); if (Juego.I.calidad != null) Juego.I.calidad.Cambio(); break;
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
        public Nave nave; public Entrada entrada; public Cabina cabina; public Armas armas; public Enemigos enemigos; public Jefe jefe; public Capsulas capsulas; public Escenario mapa; public Interfaz ui; public Calidad calidad;
        public int mision, xpVuelo; Escenario[] mapas; Jefe[] jefes; bool enVuelo; float vueltaTaller, gira;
        public int tuercas, formaciones, respetadas, banco, nivel = 1, xp; public bool gano;
        readonly List<Blanco> blancos = new List<Blanco>(); Avioneta porFuera; bool listo;
        struct Evento { public float t; public System.Action f; } readonly List<Evento> guion = new List<Evento>(); int sigEv;

        public List<Blanco> Blancos() { return blancos; }
        public static string Uno(params string[] s) { return s[Random.Range(0, s.Length)]; }
        public static MeshRenderer Pintar(GameObject g, Material m)
        {
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return r;
        }

        void Start() { Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; Arrancar(); }
        void Update()
        {   // si un cuadro tarda, el tiempo se reparte en pasos: el juego nunca entra en cámara lenta
            float dt = Mathf.Min(Time.deltaTime, .13f); int pasos = Mathf.Clamp(Mathf.CeilToInt(dt / .034f), 1, 4);
            for (int i = 0; i < pasos; i++) { primero = i == 0; ultimo = i == pasos - 1; Tick(dt / pasos); } primero = ultimo = true;
            if (calidad != null) calidad.Tick(Time.unscaledDeltaTime, estado == Estado.Volando);
        }
        bool primero = true, ultimo = true;
        void OnApplicationPause(bool p) { if (p && listo && estado == Estado.Volando) Ir(Estado.Pausa); }

        public void Arrancar()
        {
            I = this; op.Leer(); banco = PlayerPrefs.GetInt("banco", 0); nivel = PlayerPrefs.GetInt("nivel", 1); xp = PlayerPrefs.GetInt("xp", 0); Garaje.Leer(nivel, xp);
            if (cam == null) cam = Camera.main; cam.nearClipPlane = .06f; cam.farClipPlane = 560; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; RenderSettings.skybox = null; QualitySettings.antiAliasing = 0; QualitySettings.vSyncCount = 0;
            Boveda.Iniciar(transform, cam); Ambiente.Poner(Ambiente.Tarde); if (Pantalla.fijoW == 0) calidad = new Calidad(transform, cam);
            Efectos.Iniciar(transform, cam); Sonidos.Iniciar(gameObject);
            entrada = new Entrada(); entrada.ActivarSensor(); nave = new Nave(); armas = new Armas(); cabina = new Cabina(transform); mapas = new Escenario[] { new Escenario(transform), new EscenarioMar(transform), new EscenarioSelva(transform), new EscenarioCiudad(transform), new EscenarioTormenta(transform) }; mapa = mapas[0]; enemigos = new Enemigos(transform); jefes = new Jefe[] { new Cosechadora(transform), new Acorazado(transform), new MadreEnjambre(transform), new Cobrador(transform), new Anima(transform) }; jefe = jefes[0]; capsulas = new Capsulas(transform);
            ui = new Interfaz(transform, cam); porFuera = new Avioneta(transform); Guion(); listo = true; Escena(0); Limpio(); nave.velocidad = 0; Ir(Estado.Portada);
        }
        /// <summary>Prepara un mundo: mapa, jefe, guion y la nave que le toca.</summary>
        void Escena(int m)
        {
            for (int i = 0; i < mapas.Length; i++) mapas[i].go.SetActive(i == m); foreach (var x in jefes) x.Reiniciar(); mapa = mapas[m]; jefe = jefes[m]; Guion(); Sonidos.Tema(m); if (m == 1) Boveda.Preparar(Ambiente.MarNoche, Ambiente.MarMadrugada, Ambiente.MarAlba, Ambiente.Bodega); if (m == 2) Boveda.Preparar(Ambiente.SelvaAlba, Ambiente.SelvaLluvia, Ambiente.Colmena, Ambiente.SelvaClaro); if (m == 3) Boveda.Preparar(Ambiente.CiudadNoche, Ambiente.Metro, Ambiente.Cristal, Ambiente.Peaje); if (m == 4) Boveda.Preparar(Ambiente.Tormenta, Ambiente.OjoTormenta, Ambiente.Chorros, Ambiente.Duendes);
        }
        public void Vestir(int tema, int traje) { porFuera.Vestir(mision, tema, traje); cabina.Vestir(mision, tema, traje); }

        // ================================================================ guion de la misión
        void En(float t, System.Action f) { guion.Add(new Evento { t = t, f = f }); }
        void Dice(float t, string q, string s) { En(t, () => ui.Radio(q, s, true)); }
        void Guion()
        {
            guion.Clear(); if (mapa != null && mapa == mapas[1]) { GuionMar(); return; } if (mapa != null && mapa == mapas[2]) { GuionSelva(); return; } if (mapa != null && mapa == mapas[3]) { GuionCiudad(); return; } if (mapa != null && mapa == mapas[4]) { GuionTormenta(); return; }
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

        void GuionMar()
        {
            En(.6f, () => ui.Titulo("MAR DE GRÚAS", "Misión 2: La aduana que cobra por la marea"));
            Dice(2.2f, "REMEDIOS", "Le puse flotadores. Uno es más grande. No preguntes."); Dice(8, "CAFETERA", "Roza el agua: enfría las armas. También moja a los copilotos.");
            En(12, () => enemigos.Formacion(4, 0, 17, 0)); Dice(20, "LUCERO", "...estoy sobre el mar... brilla como los ojos de mi niña...");
            En(25, () => { enemigos.Lancha(-12); enemigos.Lancha(14); }); Dice(26, "CAFETERA", "Lanchas saltarinas. Cuando ellas suban, tú no.");
            En(33, () => { capsulas.fija = 5; capsulas.Soltar(new Vector3(0, 18, 130), 0); }); Dice(34, "CAFETERA", "Arpón de grúa: atraviesa enemigos y engancha cápsulas.");
            En(38, () => enemigos.Formacion(5, 6, 20, 1)); En(42, () => mapa.zona = 1); En(46, () => enemigos.CampoMinas(7)); Dice(48, "CAFETERA", "Minas con cara de pez globo. Se asustan de cerca. Y explotan.");
            En(57, () => ui.Titulo("MERCADO FLOTANTE", "Todo se vende, hasta el viento")); Dice(60, "VENDEDORA", "¡Pan de alga! ¡Dos por un tornillo! ¡Agáchese, que pasa!");
            En(64, () => { enemigos.Formacion(5, -5, 18, 0); enemigos.Torreta(16); }); En(74, () => enemigos.Mantas()); En(82, () => { enemigos.Torreta(-17); enemigos.Lancha(0); }); En(93, () => enemigos.Cazador());
            En(96, () => mapa.zona = 2); En(102, () => { enemigos.Formacion(6, 0, 20, 2); capsulas.Soltar(new Vector3(-6, 20, 130), 1); });
            En(112, () => ui.Titulo("LA GRAN OLA", "Entra. No mires atrás")); Dice(115, "REMEDIOS", "Tu madre voló una de estas antes de que nacieras. Cantando.");
            En(118, () => enemigos.CampoMinas(6, 230)); En(127, () => { enemigos.Formacion(5, 0, 18, 1); enemigos.Lancha(10); }); En(137, () => { enemigos.Formacion(6, 0, 19, 2); capsulas.Soltar(new Vector3(4, 18, 130), 2); });
            En(140, () => mapa.zona = 3); En(148, () => enemigos.Cazador()); En(156, () => ui.Titulo("BAHÍA DE LA ADUANA", "Amanece, y el faro canta")); En(158, () => Sonidos.Toca("nana", .7f, 1)); Dice(160, "CAFETERA", "Ese faro silba lo mismo que tu abuela cuando cocina.");
            En(162, () => { enemigos.Formacion(5, 5, 18, 0); enemigos.Torreta(-15); enemigos.Lancha(-10); }); En(172, () => capsulas.Soltar(new Vector3(-5, 18, 130), 0)); Dice(174, "CAFETERA", "Barco enorme. Tiene su propio código postal."); En(180, () => jefe.Entrar()); Dice(186, "VÍBORA", "Aquí Valcárcel. Esa avioneta no debería volar. Húndanla.");
        }
        void GuionTormenta()
        {
            En(.6f, () => ui.Titulo("TECHO DE TORMENTAS", "Misión 5: El silencio de arriba"));
            Dice(2.2f, "REMEDIOS", "Costillas de cobre. Si te cae un rayo, que te caiga con estilo."); Dice(7, "CAFETERA", "Si suena el aviso, sube el escudo. El rayo te carga un pulso.");
            En(9, () => { capsulas.fija = 8; capsulas.Soltar(new Vector3(0, 14, 130), 0); }); Dice(11, "CAFETERA", "Riel de Trueno: atraviesa todo lo que tenga delante.");
            En(14, () => enemigos.Formacion(4, 0, 16, 0)); Dice(18, "CAFETERA", "Cazatormentas. Miden el viento. Y nos disparan.");
            En(22, () => { enemigos.Torreta(-15); enemigos.Torreta(15, 360); }); Dice(24, "REMEDIOS", "Zepelines con pararrayos. Como el tuyo, pero feos.");
            En(29, () => enemigos.Formacion(5, -6, 15, 1)); En(36, () => enemigos.Toro(6)); En(41, () => enemigos.CampoMinas(5)); Dice(42, "CAFETERA", "Nubecitas cargadas. No las abraces.");
            En(47, () => enemigos.Cazador()); Dice(48, "VÍBORA", "Mi escuadrón viene detrás. Yo no te disparo. Ellos sí.");
            En(54, () => { mapa.zona = 1; enemigos.Limpiar(); ui.Titulo("EL OJO DE LA TORMENTA", "Aquí no truena"); }); Dice(57, "CAFETERA", "Silencio. Mis sensores no saben qué hacer con el silencio.");
            Dice(63, "REMEDIOS", "Chispa... ese avión blanco. Es el de tu madre."); Dice(70, "CAFETERA", "Vacío. El motor sigue tibio. Estuvo aquí hace poco.");
            En(76, () => enemigos.Mantas()); Dice(78, "CAFETERA", "Medusas de plasma. Mansas. Se van solas.");
            En(90, () => { mapa.zona = 2; ui.Titulo("CAMPO DE CHORROS AZULES", "Los chorros suben: esquívalos"); }); Dice(93, "REMEDIOS", "Ahí abajo la tormenta escupe para arriba.");
            En(97, () => enemigos.Formacion(6, 0, 18, 2)); En(104, () => enemigos.Cazador()); En(110, () => { enemigos.Torreta(-16); enemigos.Formacion(4, 6, 16, 0); });
            En(118, () => capsulas.Soltar(new Vector3(-6, 16, 130), 1)); En(122, () => enemigos.Toro(-8)); En(128, () => enemigos.Formacion(5, 0, 14, 1));
            En(138, () => { mapa.zona = 3; ui.Titulo("SALÓN DE DUENDES", "Los duendes rojos cuelgan: pasa por abajo"); }); Dice(141, "CAFETERA", "Duendes y elfos. Así les dicen a los rayos de arriba. No es broma.");
            En(146, () => enemigos.Formacion(6, 0, 10, 2)); En(152, () => { enemigos.Cazador(); capsulas.Soltar(new Vector3(4, 10, 130), 2); }); En(158, () => enemigos.Formacion(5, 0, 10, 0));
            Dice(165, "CAFETERA", "Algo hecho de relámpagos nos está mirando.");
            En(172, () => jefe.Entrar()); Dice(177, "VÍBORA", "Ánima. Ni el Dominio se acerca a eso.");
        }
        void GuionCiudad()
        {
            En(.6f, () => ui.Titulo("CIUDAD PLOMO Y NEÓN", "Misión 4: El peaje del cielo"));
            Dice(2.2f, "REMEDIOS", "Le robaste un caza al Dominio. Y le pusiste mi faro de bici."); Dice(7, "CAFETERA", "Cabina sin enchufe. Protesto formalmente.");
            En(10, () => { capsulas.fija = 7; capsulas.Soltar(new Vector3(0, 14, 130), 0); }); Dice(12, "CAFETERA", "Misiles Cerrojo: cuatro misiles, cuatro blancos distintos.");
            En(14, () => enemigos.Formacion(4, 0, 15, 0)); Dice(19, "CAFETERA", "Patrullas. Multan por volar sin permiso. Y por volar.");
            En(22, () => { enemigos.Torreta(-15); enemigos.Torreta(15, 360); }); Dice(24, "REMEDIOS", "¡Francotiradores en las casetas! Mira el láser rojo.");
            En(29, () => enemigos.Formacion(5, -6, 14, 1)); Dice(33, "CAFETERA", "Ese anuncio te está mirando. No le devuelvas la mirada.");
            En(38, () => enemigos.Toro(6)); En(43, () => enemigos.CampoMinas(5)); En(48, () => enemigos.Cazador()); Dice(49, "VÍBORA", "Aquí Valcárcel. Ese caza es mío, chatarrera. Devuélvemelo.");
            En(54, () => { mapa.zona = 1; ui.Titulo("TÚNELES DEL METRO", "Esquiva los pilares"); }); Dice(57, "CAFETERA", "El metro dejó de pasar hace años. Creo.");
            En(61, () => enemigos.Formacion(6, 0, 14, 2)); En(68, () => enemigos.Cazador()); Dice(69, "VÍBORA", "En el túnel no puedes esconderte.");
            En(76, () => { enemigos.Torreta(-16); enemigos.Formacion(4, 6, 12, 0); }); En(84, () => capsulas.Soltar(new Vector3(-6, 14, 130), 1)); En(90, () => enemigos.Toro(-8));
            En(100, () => { mapa.zona = 2; ui.Titulo("TORRE DE CRISTAL", "Oficinas con vista. Esquiva los pisos"); }); Dice(103, "CAFETERA", "Aquí trabajan los que nunca vieron el suelo.");
            En(108, () => enemigos.Mantas()); Dice(110, "CAFETERA", "Polillas de neón. Comen luz. No les dispares, se van solas.");
            En(118, () => enemigos.Formacion(5, 0, 12, 1)); En(126, () => enemigos.Cazador()); Dice(127, "VÍBORA", "Vuelas raro. Vuelas como... alguien que conocí.");
            En(133, () => enemigos.Toro(5)); En(138, () => { enemigos.Formacion(6, 0, 12, 2); capsulas.Soltar(new Vector3(4, 12, 130), 2); });
            En(146, () => { mapa.zona = 3; ui.Titulo("PUENTE DEL PEAJE", "Nadie cruza sin pagar"); }); Dice(149, "REMEDIOS", "En esa azotea hay un huerto. Y un telescopio prohibido.");
            En(155, () => { enemigos.Formacion(5, 0, 14, 0); enemigos.Torreta(16); }); En(163, () => capsulas.Soltar(new Vector3(-5, 13, 130), 0)); Dice(165, "CAFETERA", "Algo grande camina hacia aquí. Cobra por paso.");
            En(172, () => jefe.Entrar()); Dice(177, "VÍBORA", "Ese es El Cobrador. Si lo rompes, el cielo queda libre.");
        }
        void GuionSelva()
        {
            En(.6f, () => ui.Titulo("SELVA BOCANUBE", "Misión 3: La reina que no quería picar"));
            Dice(2.2f, "REMEDIOS", "Le puse dos ventiladores de techo. Ahora flota. Más o menos."); Dice(7, "CAFETERA", "Ramas bajas: súbete. Ramas altas: agáchate. Las lianas no cuentan.");
            En(10, () => { capsulas.fija = 6; capsulas.Soltar(new Vector3(0, 13, 130), 0); }); Dice(12, "CAFETERA", "Escupe Semillas: la semilla rebota de un enemigo a otro. Como un chisme.");
            En(14, () => enemigos.Formacion(4, 0, 15, 0)); Dice(21, "LUCERO", "...la selva respira... aquí canté por última vez...");
            En(25, () => { enemigos.Torreta(-15); enemigos.Torreta(15, 360); }); Dice(27, "CAFETERA", "Flores que escupen. Las plantó el Dominio para cuidar su madera.");
            En(31, () => enemigos.Formacion(5, -6, 14, 1)); Dice(35, "CAFETERA", "Drones de fumigación. Matan flores. Nosotros no.");
            En(40, () => enemigos.Toro(8)); En(45, () => enemigos.CampoMinas(5)); Dice(46, "CAFETERA", "Globos espía. Revientan si te les acercas.");
            En(54, () => { mapa.zona = 1; ui.Titulo("CAÑÓN DE CASCADAS", "Aquí el agua se cae para arriba"); }); Dice(57, "REMEDIOS", "Si una cascada te levanta, déjate. El agua sabe adónde va.");
            En(62, () => enemigos.Formacion(6, 0, 20, 2)); En(70, () => enemigos.Cazador()); En(78, () => { enemigos.Torreta(-16); enemigos.Formacion(4, 6, 16, 0); });
            En(86, () => capsulas.Soltar(new Vector3(-6, 18, 130), 1)); En(90, () => { enemigos.Gusano(1); }); Dice(92, "CAFETERA", "Un gusano del valle. También se perdió.");
            En(102, () => { mapa.zona = 2; ui.Titulo("LA COLMENA", "La cera cuelga: pasa por abajo"); }); Dice(105, "CAFETERA", "Huele a miel y a miedo. Las avispas no son malas: las controlan.");
            En(110, () => enemigos.Mantas()); Dice(112, "CAFETERA", "Polillas luna. Se posan en el vidrio. No les dispares, se van solas.");
            En(120, () => enemigos.Formacion(5, 0, 8, 1)); En(128, () => enemigos.Cazador()); En(133, () => enemigos.Toro(-6)); En(138, () => { enemigos.Formacion(6, 0, 9, 2); capsulas.Soltar(new Vector3(4, 8, 130), 2); });
            En(146, () => { mapa.zona = 3; ui.Titulo("CLARO DE LA REINA", "La Abuela Ceiba duerme"); }); Dice(150, "ABUELA CEIBA", "Shhh... niña de lata... no la mates. Le atornillaron cuernos de fierro.");
            En(156, () => { enemigos.Formacion(5, 0, 14, 0); enemigos.Torreta(16); }); En(164, () => capsulas.Soltar(new Vector3(-5, 13, 130), 0)); Dice(166, "CAFETERA", "Detecto un zumbido del tamaño de un autobús.");
            En(172, () => jefe.Entrar()); Dice(178, "VÍBORA", "Aquí Valcárcel. La reina es propiedad del Dominio. Igual que tú.");
        }
        void Cielos()
        {
            if (mapa == mapas[0]) { Ambiente.Poner(Ambiente.Tarde); return; }
            if (mapa == mapas[4]) { Ambiente.Poner(mapa.zona == 1 ? Ambiente.OjoTormenta : mapa.zona == 2 ? Ambiente.Chorros : mapa.zona == 3 ? Ambiente.Duendes : Ambiente.Tormenta); return; }
            if (mapa == mapas[3]) { Ambiente.Poner(mapa.zona == 1 ? Ambiente.Metro : mapa.zona == 2 ? Ambiente.Cristal : mapa.zona == 3 ? Ambiente.Peaje : Ambiente.CiudadNoche); return; }
            if (mapa == mapas[2]) { if (mapa.zona == 2) Ambiente.Poner(Ambiente.Colmena); else if (mapa.zona == 3) Ambiente.Poner(Ambiente.SelvaLluvia, Ambiente.SelvaClaro, Mathf.SmoothStep(0, 1, (tiempo - 146) / 14)); else Ambiente.Poner(Ambiente.SelvaAlba, Ambiente.SelvaLluvia, Mathf.SmoothStep(0, 1, (tiempo - 52) / 18)); return; } if (mapa.zona == 4) { Ambiente.Poner(Ambiente.Bodega); return; }
            if (tiempo < 95) Ambiente.Poner(Ambiente.MarNoche, Ambiente.MarMadrugada, Mathf.SmoothStep(0, 1, (tiempo - 45) / 50)); else Ambiente.Poner(Ambiente.MarMadrugada, Ambiente.MarAlba, Mathf.SmoothStep(0, 1, (tiempo - 125) / 45));
        }

        // ================================================================ estados
        static bool Afuera(Estado e) { return e == Estado.Portada || e == Estado.Mapa || e == Estado.Taller || e == Estado.Listo; }
        public void Ir(Estado e)
        {
            var antes = estado; estado = e; bool afuera = Afuera(e) || (e == Estado.Ajustes && Afuera(antes));
            if (afuera && enVuelo) { enVuelo = false; Escena(0); Limpio(); nave.velocidad = 0; }
            if (e == Estado.Portada) mision = 0; if (afuera) Vestir(Garaje.tema, Garaje.traje);
            porFuera.go.SetActive(afuera); cabina.Ver(!afuera); ui.Mostrar(e); Sonidos.Pausa(e == Estado.Pausa || e == Estado.Ajustes);
        }
        void Limpio() { nave.Reiniciar(); armas.Reiniciar(); enemigos.Reiniciar(); jefe.Reiniciar(); capsulas.Reiniciar(); mapa.Reiniciar(); Efectos.Reiniciar(); ui.Reiniciar(); tiempo = 0; sigEv = 0; tuercas = formaciones = respetadas = xpVuelo = 0; gano = false; }
        public void Despegar() { Escena(mision); Limpio(); Vestir(Garaje.tema, Garaje.traje); enVuelo = true; entrada.Reiniciar(); Ir(Estado.Volando); Sonidos.Toca("tos", 1); }

        public void Tick(float dt)
        {
            if (!listo) return; reloj += dt; Shader.SetGlobalFloat("_Reloj", reloj); Efectos.Comenzar();
            if (estado == Estado.Volando) Volar(dt * op.ritmo * (nave.respiro > 0 ? .55f : 1));
            else if (porFuera.go.activeSelf) Portada(dt);
            else Efectos.Tick(estado == Estado.Fin ? dt : 0, 0);
            Boveda.Seguir(); if (ultimo) Efectos.Subir(); ui.Tick(this, dt); Sonidos.Tick(entrada.gas, nave.velocidad, estado == Estado.Volando, nave.ahogo > 0);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Escape)) { if (estado == Estado.Volando) Ir(Estado.Pausa); else if (estado == Estado.Portada) Application.Quit(); else if (estado == Estado.Mapa || estado == Estado.Taller || estado == Estado.Listo) Ir(Estado.Portada); else if (estado == Estado.Pausa) Ir(Estado.Volando); }
#endif
        }
        void Volar(float dt)
        {
            tiempo += dt; if (primero) { Cielos(); entrada.Tick(dt); } else entrada.SoloMantener(); if (entrada.pausa) { Ir(Estado.Pausa); return; }
            while (sigEv < guion.Count && tiempo >= guion[sigEv].t) guion[sigEv++].f();
            nave.Tick(entrada, dt); mapa.Tick(nave, dt); cabina.Tick(nave, armas, cam, dt, reloj);
            enemigos.Tick(nave, dt, reloj); jefe.Tick(nave, dt);
            blancos.Clear(); foreach (var e in enemigos.todos) if (e.vivo) blancos.Add(e); if (jefe.activo) blancos.AddRange(jefe.Blancos());
            armas.Tick(entrada, nave, dt); capsulas.Tick(nave, dt, reloj); Efectos.Tick(dt, nave.velocidad);
        }
        void Portada(float dt)
        {
            bool taller = estado == Estado.Taller; Ambiente.Poner(taller || estado == Estado.Mapa ? Ambiente.NocheTaller : Ambiente.Tarde);
            float tos = Mathf.Repeat(reloj, 5); porFuera.tr.position = new Vector3(1, .1f, 8); porFuera.tr.rotation = Quaternion.Euler(-6, 205, 0); porFuera.Girar(reloj * (tos > 4.2f ? 90 : 620), reloj);
            if (taller)
            {   // gira sola; con el dedo la giras tú
                if (Input.touchCount == 1) { var q = Input.GetTouch(0); float x = q.position.x / Pantalla.W; if (x > .32f && x < .68f) { vueltaTaller += q.deltaPosition.x / Pantalla.U * .8f; gira = 2; } } gira -= dt; if (gira <= 0) vueltaTaller += dt * 14;
                ui.mirarPiloto -= dt; float k = ui.mirarPiloto > 0 ? 1 : 0; acerca = Mathf.Lerp(acerca, k, 1 - Mathf.Exp(-dt * 3.5f)); porFuera.tr.position = new Vector3(0, .1f, 8); porFuera.tr.rotation = Quaternion.Euler(-6 * (1 - acerca), 205 + vueltaTaller * (1 - acerca) + acerca * (12 + Mathf.Sin(reloj * .8f) * 12), 0);
                Vector3 mira = Vector3.Lerp(new Vector3(0, 2.0f, 8), porFuera.tr.TransformPoint(new Vector3(0, 2.15f, -.3f)), acerca); cam.transform.position = mira + Vector3.Lerp(new Vector3(0, .7f, -14.5f), new Vector3(0, .1f, -4.6f), acerca); cam.transform.rotation = Quaternion.LookRotation(mira + Vector3.up * Mathf.Lerp(1.5f, 0, acerca) - cam.transform.position); cam.fieldOfView = 46;
                Vector3 fa = new Vector3(-9, 5.2f, 15); Efectos.Punto(fa, 2.6f, new Color(1, .72f, .35f, .5f)); Efectos.Punto(new Vector3(10, 4.4f, 17), 2.0f, new Color(1, .62f, .30f, .4f));
            }
            else { float a = Mathf.Sin(reloj * .13f) * .35f; Vector3 c = new Vector3(0, 2.0f, 8); cam.transform.position = c + new Vector3(Mathf.Sin(a) * 10.5f + 1, .9f, -Mathf.Cos(a) * 10.5f); cam.transform.rotation = Quaternion.LookRotation(c + Vector3.up * .5f - cam.transform.position); cam.fieldOfView = 50; }
            Vector3 esc = porFuera.tr.TransformPoint(new Vector3(.8f, 1.7f, 1.6f)); if (Random.value < dt * 9) Efectos.Humo(esc, new Vector3(.4f, 1.1f, .3f), .16f, Garaje.Humo(new Color(.12f, .1f, .09f, .5f)), 1.6f, false);
            if (tos > 4.2f && Random.value < dt * 16) Efectos.Humo(esc, new Vector3(1, 2, .5f), .3f, Garaje.Humo(new Color(.08f, .06f, .06f, .7f)), 1.4f, false);
            mapa.Tick(nave, 0); Efectos.Tick(dt, 0);
        }
        float acerca;
        public void Mejorado(int k) { Vestir(ui.verTema, ui.verTraje); ui.mirarPiloto = 0; Fiesta(new Color(1, .72f, .3f)); }
        public void Estreno() { Vestir(ui.verTema, ui.verTraje); Fiesta(new Color(.5f, .95f, .9f)); }
        void Fiesta(Color c) { Sonidos.Toca("mejora", 1); Vibrar.Ms(120, 180); for (int i = 0; i < 7; i++) Efectos.Chispas(porFuera.tr.TransformPoint(new Vector3(Random.Range(-4f, 3.4f), Random.Range(.8f, 2f), Random.Range(-3f, 2.4f))), 12, c, 5); }

        // ================================================================ sucesos
        public void Ganar(int n, Vector3 p) { tuercas += n; if (n > 0) Efectos.Chispas(p, 6, new Color(1, .85f, .35f), 12); }
        public void Respetar() { respetadas++; ui.Aviso("CRIATURA RESPETADA  +XP"); ui.Radio("CAFETERA", "Nos dejó pasar. Creo que oyó la tos.", true); Sonidos.Toca("capsula", .6f, .7f); }
        public void Pulso()
        {
            enemigos.Limpiar(); Sonidos.Toca("pulso", 1); Vibrar.Ms(220, 200); nave.sacudida = .4f; nave.invul = Mathf.Max(nave.invul, .6f); ui.Destello(new Color(.7f, .95f, 1)); Vector3 p = nave.pos + Vector3.forward * 14;
            for (int i = 1; i < 5; i++) Efectos.Aro(p, i * 5, .5f, new Color(.5f, .9f, 1, 1), 28); foreach (var e in new List<Enemigo>(enemigos.todos)) if (e.vivo && (e.tipo == Tipo.Lavadora || e.tipo == Tipo.Mina)) { if (e.tipo == Tipo.Mina) nave.invul = .6f; enemigos.Matar(e); }
        }
        public void Perder()
        {
            if (estado != Estado.Volando) return; int gx = xpVuelo; Guardar(gx); Sonidos.Toca("tos", 1, .6f); Sonidos.Toca("explosion", .8f, .7f);
            ui.Final(mision == 4 ? "EL PARARRAYOS SE QUEDÓ SIN CHISPA" : mision == 3 ? "LA NAVAJA SE QUEDÓ SIN PEAJE" : mision == 2 ? "EL COLIBRÍ SE ENREDÓ EN LAS LIANAS" : mision == 1 ? "LA GAVIOTA SE SENTÓ EN EL AGUA" : "LA TOSFERINA SE ACOSTÓ", "REMEDIOS: \"Nada está roto del todo. Ven, la arreglamos.\"\n\nXP +" + gx + "     Tuercas rescatadas: " + tuercas + "\nDerribados: " + enemigos.derribados); Ir(Estado.Fin);
        }
        public void Ganaste()
        {
            if (estado != Estado.Volando) return; gano = true; bool limpio = nave.golpes == 0; int oleadas = 7; float extra = (limpio ? .2f : 0) + (formaciones >= oleadas ? .1f : 0) + (respetadas > 0 ? .1f : 0); int gana = Mathf.RoundToInt(Costo(mision + 1) * (1 + extra)) + xpVuelo; tuercas += 250 + 50 * mision; Garaje.ganadas |= 1 << mision; int antes = nivel; Guardar(gana); Sonidos.Toca("capsula", 1);
            ui.Final("¡MISIÓN CUMPLIDA!", (mision == 4 ? "REMEDIOS: \"Arriba de la tormenta ya no hay cielo. Hay estrellas. Y chatarra.\"" : mision == 3 ? "VÍBORA: \"Tu madre no está en la ciudad. Está en la tormenta, arriba de todo.\"" : mision == 2 ? "ABUELA CEIBA: \"La que cantaba se fue hacia arriba, donde no hay ramas. Sigue la nana.\"" : mision == 1 ? "CAFETERA: \"Amanece. La señal de tu madre ahora viene de la selva.\"" : "REMEDIOS: \"Baja ya, que se enfría la cena.\"") + "\n\nXP +" + gana + (nivel > antes ? "     ¡SUBES AL NIVEL " + nivel + "!" : "") + "\nTuercas +" + tuercas + "     Formaciones " + formaciones + "     Criaturas respetadas " + respetadas + (limpio ? "\n¡SIN UN RASGUÑO!" : "\nImpactos recibidos: " + nave.golpes)); Ir(Estado.Fin);
        }
        void Guardar(int ganaXp)
        {
            banco += tuercas; xp += ganaXp; Garaje.xp += ganaXp; while (nivel < 41 && xp >= Costo(nivel)) { xp -= Costo(nivel); nivel++; }
            if (entrada.piloto != null) return; PlayerPrefs.SetInt("banco", banco); PlayerPrefs.SetInt("nivel", nivel); PlayerPrefs.SetInt("xp", xp); Garaje.Guardar();
        }
        public static int Costo(int n) { return Mathf.RoundToInt(100 * Mathf.Pow(n, 1.5f)); }
    }
}
