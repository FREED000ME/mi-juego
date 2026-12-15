using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    public enum TipoDesafio { Puntos, Contrarreloj, Brecha, HuidaPerro, HuidaAuto, CarreraTren, Entrega }

    public class Desafio
    {
        public string id, nombre, desc, unidad = "";
        public TipoDesafio tipo;
        public Lugar lugar;
        public Vector3 inicio;
        public float[] umbral = new float[4]; // bronce, plata, oro, diamante
        public bool mayorEsMejor = true;
        public float duracion = 60f;
        public List<Vector3> ruta;
        public bool conMarcador = true;

        public Medalla Evaluar(float marca)
        {
            for (int i = 3; i >= 0; i--)
                if (mayorEsMejor ? marca >= umbral[i] : marca <= umbral[i]) return (Medalla)(i + 1);
            return Medalla.Ninguna;
        }

        public string Umbrales()
        {
            string s = "";
            string[] n = { "Bronce", "Plata", "Oro", "Diamante" };
            for (int i = 0; i < 4; i++) s += n[i] + ": " + (mayorEsMejor ? "≥ " : "≤ ") + Formato(umbral[i]) + (i < 3 ? "   " : "");
            return s;
        }

        public string Formato(float v) => unidad == "s" ? v.ToString("0.0") + " s" : (unidad == "pts" ? Mathf.RoundToInt(v).ToString("N0") + " pts" : v.ToString("0.##"));
    }

    public class MisionDef
    {
        public string nombre, intro, final;
        public int paga = 100;
        public float factor = 1.3f;
        public bool fragil, noche, horaPico, persecucion, tren;
        public int paradas = 1;
        public System.Func<CiudadDatos, Lugar> origen;
        public System.Func<CiudadDatos, Lugar, List<Lugar>> destinos;
    }

    public class Entrega
    {
        public string titulo, id;
        public Lugar origen;
        public List<Lugar> destinos = new List<Lugar>();
        public int idx;
        public bool recogido, fragil, noche, tren, persecucion;
        public float limite, restante, condicion = 100f;
        public int paga, mision = -1;
        public Lugar Destino => idx < destinos.Count ? destinos[idx] : null;
        public Vector3 Objetivo => recogido ? Destino.PuntoEntrega : origen.PuntoEntrega;
    }

    public class Oferta
    {
        public string titulo, texto, si = "Aceptar", no = "Ahora no";
        public System.Action aceptar, rechazar;
        public Color color = new Color(1f, .55f, .15f);
    }

    public class Resultado
    {
        public string titulo;
        public List<string> lineas = new List<string>();
        public Medalla medalla;
        public bool exito;
        public int dinero;
    }

    /// <summary>
    /// Historia (12 misiones), pedidos libres del teléfono, desafíos con medallas (puntos en zona,
    /// contrarreloj, brechas, huidas de perro/auto, carrera contra el tren) y sus marcadores.
    /// </summary>
    public class Actividades
    {
        readonly Juego juego;
        readonly CiudadDatos d;
        public readonly List<MisionDef> historia = new List<MisionDef>();
        public readonly List<Desafio> desafios = new List<Desafio>();
        public Entrega entrega;
        public Desafio activo;
        public float tiempoDesafio, puntosDesafio;
        public int checkpoint;
        public Perro perroHuida;
        public float tiempoPerro;
        public Vehiculo autoHuida;
        public float tiempoAuto;
        public bool carrera;
        public float carreraMeta, carreraSentido;
        Desafio carreraDesafio;
        readonly System.Random rnd = new System.Random(11);
        readonly Dictionary<Desafio, GameObject> marcadores = new Dictionary<Desafio, GameObject>();
        GameObject marcaObjetivo, marcaMision, marcaCheckpoint;
        object zonaOferta;
        public List<Entrega> ofertasTelefono = new List<Entrega>();

        public Actividades(Juego j, CiudadDatos datos)
        {
            juego = j; d = datos;
            DefinirHistoria();
            DefinirDesafios();
            marcaObjetivo = Marcador(new Color(.2f, 1f, .4f), 2.2f);
            marcaMision = Marcador(new Color(1f, .8f, .15f), 2.6f);
            marcaCheckpoint = Marcador(new Color(.3f, .7f, 1f), 6f);
            foreach (var de in desafios)
                if (de.conMarcador) { marcadores[de] = Marcador(new Color(.85f, .35f, 1f), 3f); marcadores[de].transform.position = de.inicio; }
        }

        // ------------------------------------------------------------------ utilidades de lugares

        Lugar Elegir(string tipo, Vector3 cerca, float min, float max, Lugar evitar = null)
        {
            var lista = d.DeTipo(tipo);
            var buenos = new List<Lugar>();
            foreach (var l in lista)
            {
                if (l == evitar) continue;
                float dist = (l.pos - cerca).magnitude;
                if (dist >= min && dist <= max) buenos.Add(l);
            }
            if (buenos.Count == 0)
            {
                Lugar mejor = null; float md = float.MaxValue;
                float meta = (min + max) * .5f;
                foreach (var l in lista)
                {
                    if (l == evitar) continue;
                    float e = Mathf.Abs((l.pos - cerca).magnitude - meta);
                    if (e < md) { md = e; mejor = l; }
                }
                return mejor;
            }
            return buenos[rnd.Next(buenos.Count)];
        }

        Lugar Cercano(string tipo, Vector3 p)
        {
            Lugar mejor = null; float md = float.MaxValue;
            foreach (var l in d.lugares)
            {
                if (l.tipo != tipo) continue;
                float dd = (l.pos - p).sqrMagnitude;
                if (dd < md) { md = dd; mejor = l; }
            }
            return mejor;
        }

        Lugar Restaurante(string parteNombre, Vector3 cerca)
        {
            foreach (var l in d.lugares) if (l.tipo == "restaurante" && l.nombre.Contains(parteNombre)) return l;
            return Elegir("restaurante", cerca, 0, 500);
        }

        Vector3 Casa => (d.Primero("casa") ?? d.lugares[0]).pos;

        // ------------------------------------------------------------------ historia

        void DefinirHistoria()
        {
            historia.Add(new MisionDef
            {
                nombre = "1. Primer turno", paga = 60, factor = 2f,
                intro = "¡Bienvenido a Pedal Express! Doña Rosa, la despachadora, te asigna tu primer pedido. Ya lo tienes en la mochila: llévalo a la dirección marcada antes de que se enfríe. Palanca izquierda: girar (abajo frena). Mantén SALTO para cargar y suelta para brincar.",
                final = "¡Primer pedido entregado! Ahora puedes aceptar pedidos libres desde el teléfono.",
                origen = c => Cercano("restaurante", Casa),
                destinos = (c, o) => new List<Lugar> { Elegir("cliente", o.pos, 150, 350) },
            });
            historia.Add(new MisionDef
            {
                nombre = "2. Café para llevar", paga = 80, factor = 1.25f,
                intro = "Unas oficinas pidieron café. Se enfría rápido: el tiempo es justo. Corta camino por donde puedas.",
                final = "Café calientito. Te dejaron propina.",
                origen = c => Restaurante("Café", Casa),
                destinos = (c, o) => new List<Lugar> { Elegir("cliente", o.pos, 300, 600) },
            });
            historia.Add(new MisionDef
            {
                nombre = "3. Pastel de tres pisos", paga = 120, factor = 1.6f, fragil = true,
                intro = "Pedido FRÁGIL: un pastel de bodas. Cada caída o aterrizaje duro lo daña. Nada de mortales… a menos que estés muy seguro.",
                final = "¡El pastel llegó entero! (más o menos)",
                origen = c => Restaurante("Panader", Casa),
                destinos = (c, o) => new List<Lugar> { Elegir("cliente", o.pos, 300, 600) },
            });
            historia.Add(new MisionDef
            {
                nombre = "4. Atajo por la obra", paga = 140, factor = .95f,
                intro = "El cliente está al otro lado de la obra en construcción. Por la calle no llegas a tiempo: ¡usa las rampas y los montículos de tierra para cruzar!",
                final = "Cruzaste la obra como profesional.",
                origen = c => { var ob = c.Primero("construccion"); return ob == null ? Elegir("restaurante", Casa, 0, 600) : Elegir("restaurante", ob.pos, 150, 400); },
                destinos = (c, o) =>
                {
                    var ob = c.Primero("construccion");
                    Vector3 meta = ob == null ? o.pos + Vector3.forward * 300 : ob.pos + (ob.pos - o.pos).normalized * 110f;
                    return new List<Lugar> { Cercano("cliente", meta) };
                },
            });
            historia.Add(new MisionDef
            {
                nombre = "5. Cuidado con el perro", paga = 150, factor = 1.4f,
                intro = "El cliente vive junto a una casa con un perro muy territorial. Si te persigue, ¡pedalea con todo y no dejes que te alcance!",
                final = "Entregado sin mordidas.",
                origen = c => Elegir("restaurante", Casa, 100, 600),
                destinos = (c, o) => { var pat = Elegir("patio", o.pos, 200, 700); return new List<Lugar> { pat == null ? Elegir("cliente", o.pos, 300, 600) : Cercano("cliente", pat.pos) }; },
            });
            historia.Add(new MisionDef
            {
                nombre = "6. Hora pico", paga = 200, factor = 1.15f, horaPico = true,
                intro = "Hora pico: calles llenas, ambulancias y bomberos por todos lados. Pedido grande al otro lado de la ciudad.",
                final = "Sobreviviste a la hora pico.",
                origen = c => Elegir("restaurante", Casa, 0, 400),
                destinos = (c, o) => new List<Lugar> { Elegir("cliente", o.pos, 650, 1000) },
            });
            historia.Add(new MisionDef
            {
                nombre = "7. Más rápido que el tren", paga = 250, factor = 3f, tren = true,
                intro = "Un paquete urgente debe llegar a la Estación Oriente ANTES que el tren. Sigue el camino de grava junto a la vía. ¡Ya viene!",
                final = "¡Le ganaste al tren!",
                origen = c => c.Primero("estacion"),
                destinos = (c, o) => { var e = c.DeTipo("estacion"); return new List<Lugar> { e.Count > 1 ? e[1] : Elegir("cliente", o.pos, 400, 700) }; },
            });
            historia.Add(new MisionDef
            {
                nombre = "8. Turno de noche", paga = 300, factor = 1.35f, noche = true,
                intro = "Pedido nocturno. Las calles se ven distintas de noche: el faro ayuda, y la chaqueta reflectante hace que los autos te vean.",
                final = "Repartidor nocturno certificado.",
                origen = c => Elegir("restaurante", Casa, 200, 700),
                destinos = (c, o) => new List<Lugar> { Elegir("cliente", o.pos, 550, 900) },
            });
            historia.Add(new MisionDef
            {
                nombre = "9. Recreo", paga = 280, factor = 1.5f,
                intro = "La directora pidió tacos para los maestros… ¡en la azotea de la escuela! Sube por la rampa larga del ala oeste.",
                final = "Entrega en la azotea. Los maestros aplauden.",
                origen = c => { var es = c.Primero("escuela"); return Elegir("restaurante", es != null ? es.pos : Casa, 200, 500); },
                destinos = (c, o) => { var es = c.Primero("escuela"); return new List<Lugar> { es ?? Elegir("cliente", o.pos, 300, 600) }; },
            });
            historia.Add(new MisionDef
            {
                nombre = "10. Medicinas urgentes", paga = 320, factor = 1.05f,
                intro = "La farmacia necesita llevar medicinas al hospital YA. No hay tiempo que perder.",
                final = "Las medicinas llegaron a tiempo. ¡Héroe!",
                origen = c => c.Primero("farmacia") ?? Elegir("restaurante", Casa, 0, 600),
                destinos = (c, o) => new List<Lugar> { c.Primero("hospital") ?? Elegir("cliente", o.pos, 400, 700) },
            });
            historia.Add(new MisionDef
            {
                nombre = "11. Conductor furioso", paga = 350, factor = 1.3f, persecucion = true,
                intro = "Al salir del restaurante le rayaste el auto a alguien… y viene por ti. Entrega el pedido sin que te alcance.",
                final = "Lo perdiste de vista. Pedido entregado.",
                origen = c => Elegir("restaurante", Casa, 300, 800),
                destinos = (c, o) => new List<Lugar> { Elegir("cliente", o.pos, 500, 800) },
            });
            historia.Add(new MisionDef
            {
                nombre = "12. La gran ruta", paga = 600, factor = 1.25f, paradas = 3,
                intro = "El pedido más grande del día: tres paradas por toda la ciudad. Administra tu agua.",
                final = "¡Turno completo! Eres la leyenda de Pedal Express.",
                origen = c => Elegir("restaurante", Casa, 0, 500),
                destinos = (c, o) =>
                {
                    var a = Elegir("cliente", o.pos, 400, 700);
                    var b = Elegir("cliente", a.pos, 400, 700, a);
                    var e = Elegir("cliente", b.pos, 400, 700, b);
                    return new List<Lugar> { a, b, e };
                },
            });
        }

        public MisionDef SiguienteMision => Progreso.D.mision < historia.Count ? historia[Progreso.D.mision] : null;
        Lugar origenMision;
        int origenDeMision = -1;

        public Lugar OrigenMision()
        {
            var m = SiguienteMision;
            if (m == null) return null;
            if (origenDeMision != Progreso.D.mision || origenMision == null)
            {
                origenMision = m.origen(d);
                origenDeMision = Progreso.D.mision;
            }
            return origenMision;
        }

        // ------------------------------------------------------------------ desafíos

        void DefinirDesafios()
        {
            void Zona(string tipo, string id, string nombre, float[] u)
            {
                var l = d.Primero(tipo);
                if (l == null) return;
                desafios.Add(new Desafio
                {
                    id = id, nombre = nombre, tipo = TipoDesafio.Puntos, lugar = l, unidad = "pts", umbral = u,
                    desc = "Haz todos los puntos que puedas en 60 segundos dentro de " + l.nombre + ". Solo cuentan los combos que cierras dentro de la zona.",
                    inicio = l.pos + l.frente * (l.radio * .85f) + Vector3.up * .1f,
                });
            }
            Zona("skatepark", "skate_puntos", "Sesión en el skatepark", new[] { 2000f, 6000f, 14000f, 30000f });
            Zona("escuela", "escuela_puntos", "Recreo extremo", new[] { 1500f, 5000f, 11000f, 24000f });
            Zona("hospital", "hospital_puntos", "Rampas del hospital", new[] { 1500f, 5000f, 11000f, 24000f });
            Zona("construccion", "obra_puntos", "Obra negra", new[] { 1500f, 5000f, 11000f, 24000f });

            // contrarreloj
            Ruta("contrarreloj_centro", "Contrarreloj del centro", d.Primero("plaza") ?? d.Primero("skatepark"), 1000f, 7);
            Ruta("contrarreloj_vuelta", "Vuelta a la ciudad", d.Primero("casa"), 2100f, 10);

            // brechas
            foreach (var b in Mundo.brechas)
                desafios.Add(new Desafio
                {
                    id = b.id, nombre = b.nombre, tipo = TipoDesafio.Brecha, unidad = "pts", conMarcador = false,
                    umbral = new[] { 1f, 1500f, 4000f, 9000f },
                    desc = "Pasa la brecha en el aire. La medalla depende de los puntos del combo al aterrizar.",
                });
            desafios.Add(new Desafio { id = "huida_perro", nombre = "Huye del perro", tipo = TipoDesafio.HuidaPerro, unidad = "s", mayorEsMejor = false, conMarcador = false,
                umbral = new[] { 25f, 14f, 9f, 6f }, desc = "Cuando un perro te persiga, aléjate lo más rápido posible." });
            desafios.Add(new Desafio { id = "huida_auto", nombre = "Fuga sobre ruedas", tipo = TipoDesafio.HuidaAuto, unidad = "s", mayorEsMejor = false, conMarcador = false,
                umbral = new[] { 36f, 26f, 18f, 12f }, desc = "Escapa de un auto que te persigue: atajos, rampas y callejones." });
            var est = d.DeTipo("estacion");
            if (est.Count >= 2 && d.via.Count >= 2)
                desafios.Add(new Desafio { id = "carrera_tren", nombre = "Carrera contra el tren", tipo = TipoDesafio.CarreraTren, unidad = "s", lugar = est[0],
                    inicio = est[0].pos + Vector3.up * .1f, umbral = new[] { .01f, 3f, 6f, 9f },
                    desc = "Llega a " + est[1].nombre + " antes que el tren. La medalla depende de la ventaja en segundos." });
        }

        void Ruta(string id, string nombre, Lugar desde, float largoMeta, int puntos)
        {
            if (desde == null || d.aristas.Count == 0) return;
            var r = new System.Random(id.GetHashCode());
            var nodo = d.NodoCercano(desde.pos);
            var ruta = new List<Vector3>();
            float largo = 0;
            Vector3 prev = nodo.pos;
            int anterior = -1;
            int guardia = 0;
            var visitados = new HashSet<int>();
            while (largo < largoMeta && guardia++ < 200)
            {
                var opciones = new List<int>();
                foreach (int ei in nodo.aristas)
                {
                    var e = d.aristas[ei];
                    int o = d.Otro(e, nodo.id);
                    if (o == anterior || e.ancho < 6) continue;
                    if (!visitados.Contains(o)) opciones.Add(ei);
                }
                if (opciones.Count == 0) foreach (int ei in nodo.aristas) if (d.Otro(d.aristas[ei], nodo.id) != anterior) opciones.Add(ei);
                if (opciones.Count == 0) break;
                var ar = d.aristas[opciones[r.Next(opciones.Count)]];
                anterior = nodo.id;
                visitados.Add(nodo.id);
                nodo = d.nodos[d.Otro(ar, nodo.id)];
                largo += Vector3.Distance(prev, nodo.pos);
                prev = nodo.pos;
                ruta.Add(nodo.pos);
            }
            if (ruta.Count < 3) return;
            // reducir a "puntos" checkpoints repartidos
            var cps = new List<Vector3>();
            for (int i = 1; i <= puntos; i++) cps.Add(ruta[Mathf.Clamp(Mathf.RoundToInt(i * (ruta.Count - 1) / (float)puntos), 0, ruta.Count - 1)] + Vector3.up * .1f);
            float total = 0; Vector3 p0 = d.NodoCercano(desde.pos).pos;
            foreach (var c in cps) { total += Vector3.Distance(p0, c) * 1.15f; p0 = c; }
            desafios.Add(new Desafio
            {
                id = id, nombre = nombre, tipo = TipoDesafio.Contrarreloj, unidad = "s", mayorEsMejor = false, ruta = cps,
                umbral = new[] { total / 7f, total / 9f, total / 11f, total / 12.8f },
                desc = $"Pasa por los {cps.Count} puntos azules lo más rápido posible ({total / 1000f:0.0} km).",
                inicio = d.NodoCercano(desde.pos).pos + Vector3.up * .1f,
            });
        }

        // ------------------------------------------------------------------ marcadores

        GameObject Marcador(Color col, float radio)
        {
            var m = new Malla();
            int seg = 24;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 c0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), c1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                m.QuadN(c0 * radio + Vector3.up * .15f, c1 * radio + Vector3.up * .15f, c1 * radio * .85f + Vector3.up * .15f, c0 * radio * .85f + Vector3.up * .15f, Vector3.up, col);
                m.QuadN(c0 * radio * .5f, c1 * radio * .5f, c1 * radio * .5f + Vector3.up * 40f, c0 * radio * .5f + Vector3.up * 40f, c0 + c1, col * .35f);
            }
            var go = m.Objeto("Marcador", null, Mundo.matBrillo);
            go.SetActive(false);
            return go;
        }

        // ------------------------------------------------------------------ ciclo

        public bool Ocupado => entrega != null || activo != null || carrera;

        public void Actualizar(float dt)
        {
            var j = juego.jugador;
            Vector3 jp = j.transform.position;
            float v = Mathf.Abs(j.Velocidad);

            // marcadores
            var om = OrigenMision();
            bool mostrarMision = entrega == null && activo == null && !carrera && om != null;
            marcaMision.SetActive(mostrarMision);
            if (mostrarMision) marcaMision.transform.position = om.PuntoEntrega;
            marcaObjetivo.SetActive(entrega != null);
            if (entrega != null) marcaObjetivo.transform.position = entrega.Objetivo;
            foreach (var kv in marcadores) kv.Value.SetActive(!Ocupado && (kv.Key.inicio - jp).magnitude < 400f);
            marcaCheckpoint.SetActive(activo != null && activo.tipo == TipoDesafio.Contrarreloj);
            if (marcaCheckpoint.activeSelf) marcaCheckpoint.transform.position = activo.ruta[checkpoint];
            float pulso = 1f + Mathf.Sin(Time.time * 4f) * .06f;
            marcaMision.transform.localScale = marcaObjetivo.transform.localScale = Vector3.one * pulso;

            // ofertas al llegar a un marcador (una vez por visita)
            if (!Ocupado && !juego.PanelAbierto)
            {
                object zona = null;
                Desafio desafioZona = null;
                if (mostrarMision && (om.PuntoEntrega - jp).magnitude < 4.5f) zona = om;
                else
                    foreach (var kv in marcadores)
                        if ((kv.Key.inicio - jp).magnitude < 3.5f) { zona = kv.Key; desafioZona = kv.Key; break; }
                if (zona != null && zona != zonaOferta && v < 7f)
                {
                    zonaOferta = zona;
                    if (desafioZona != null) OfrecerDesafio(desafioZona); else OfrecerMision();
                }
                else if (zona == null) zonaOferta = null;
            }

            if (entrega != null) ActualizarEntrega(dt, jp, v);
            if (activo != null) ActualizarDesafio(dt, jp);
            if (carrera) ActualizarCarrera(jp);
            if (perroHuida != null) tiempoPerro += dt;
            if (autoHuida != null) tiempoAuto += dt;
        }

        // ------------------------------------------------------------------ entregas

        void OfrecerMision()
        {
            var m = SiguienteMision;
            if (m == null) return;
            var o = new Oferta { titulo = m.nombre, texto = m.intro + $"\n\nPaga: ${m.paga}" + (m.fragil ? "   ·   FRÁGIL" : "") + (m.noche ? "   ·   NOCTURNO" : "") };
            if (m.noche && !juego.tiempo.EsDeNoche)
            {
                o.texto += "\n\nEste pedido es de noche. Si aceptas, pasa el tiempo hasta las 21:00.";
            }
            o.aceptar = () => EmpezarMision(Progreso.D.mision);
            juego.Ofrecer(o);
        }

        public void EmpezarMision(int i)
        {
            var m = historia[i];
            var ori = OrigenMision();
            if (ori == null) return;
            var ds = m.destinos(d, ori);
            ds.RemoveAll(x => x == null);
            if (ds.Count == 0) { juego.Notificar("No encontré destino para esta misión", Color.red); Progreso.D.mision++; return; }
            if (m.tren && (d.via.Count < 2 || juego.tren == null || !juego.tren.enabled))
            {
                juego.Notificar("Este mapa no tiene tren: misión saltada", new Color(1f, .8f, .3f));
                Progreso.D.mision++; Progreso.Guardar(); return;
            }
            if (m.noche && !juego.tiempo.EsDeNoche) { juego.tiempo.hora = 21f; juego.tiempo.Aplicar(); }
            var e = new Entrega
            {
                titulo = m.nombre, id = "mision_" + i, origen = ori, destinos = ds, recogido = false, mision = i,
                fragil = m.fragil, noche = m.noche, tren = m.tren, persecucion = m.persecucion, paga = m.paga,
            };
            e.limite = e.restante = CalcularTiempo(ori.pos, ds, m.factor);
            entrega = e;
            juego.HoraPico = m.horaPico;
            Sonidos.Reproducir("moneda", .6f);
            // el tren y la persecución arrancan al recoger el pedido (AlRecoger)
        }

        float CalcularTiempo(Vector3 desde, List<Lugar> ds, float factor)
        {
            float dist = 0; Vector3 p = desde;
            foreach (var l in ds) { dist += Vector3.Distance(p, l.pos) * 1.35f; p = l.pos; }
            float extra = 1f + juego.TiempoExtra;
            return (12f + dist / 8.5f) * factor * extra;
        }

        public void GenerarOfertas()
        {
            ofertasTelefono.Clear();
            Vector3 jp = juego.jugador.transform.position;
            for (int k = 0; k < 3; k++)
            {
                var o = Elegir("restaurante", jp, 50, 500 + k * 150);
                if (o == null) break;
                var de = Elegir("cliente", o.pos, 250 + k * 150, 600 + k * 250, o);
                if (de == null) break;
                float dist = Vector3.Distance(o.pos, de.pos);
                var e = new Entrega { titulo = o.nombre + " → " + de.nombre, id = "libre", origen = o, destinos = new List<Lugar> { de }, recogido = false, paga = Mathf.RoundToInt(25 + dist * .09f) };
                e.limite = e.restante = CalcularTiempo(o.pos, e.destinos, 1.3f);
                e.fragil = rnd.NextDouble() < .2;
                if (e.fragil) { e.paga = Mathf.RoundToInt(e.paga * 1.4f); e.titulo += " (frágil)"; }
                ofertasTelefono.Add(e);
            }
        }

        public void AceptarOferta(Entrega e)
        {
            entrega = e;
            juego.Notificar("Pedido aceptado: ve a " + e.origen.nombre, new Color(.3f, 1f, .5f));
        }

        public void CancelarEntrega()
        {
            if (entrega == null) return;
            if (carrera) TerminarCarrera(false, 0);
            entrega = null;
            juego.HoraPico = false;
            juego.Notificar("Pedido cancelado", new Color(1f, .5f, .3f));
        }

        bool enEscena;

        void ActualizarEntrega(float dt, Vector3 jp, float v)
        {
            var e = entrega;
            var sec = juego.secuencias;
            if (enEscena || sec.Activa) return;
            if (!e.recogido)
            {
                if ((e.origen.PuntoEntrega - jp).magnitude < 4.5f && v < 8f && juego.jugador.EnSuelo && juego.jugador.estado == Jugador.Estado.Normal)
                {
                    enEscena = true;
                    sec.Recoger(e.origen, () => { enEscena = false; AlRecoger(e); });
                }
                return;
            }
            if (!carrera) e.restante -= dt;
            Vector3 obj = e.Destino.PuntoEntrega;
            bool llego = (new Vector2(obj.x - jp.x, obj.z - jp.z)).magnitude < 4.5f && Mathf.Abs(obj.y - jp.y) < 2.5f && v < 9f
                         && juego.jugador.estado == Jugador.Estado.Normal && juego.jugador.EnSuelo;
            if (llego)
            {
                float ventaja = carrera ? (carreraMeta - juego.tren.CabezaS) * carreraSentido / Mathf.Max(1f, juego.tren.velocidad) : 0;
                if (carrera) TerminarCarrera(true, ventaja);
                enEscena = true;
                var destino = e.Destino;
                sec.Entregar(destino, () =>
                {
                    enEscena = false;
                    if (entrega != e) return;
                    e.idx++;
                    if (e.idx < e.destinos.Count) { juego.Notificar($"Parada {e.idx} de {e.destinos.Count} lista. ¡Siguiente!", new Color(.3f, 1f, .5f)); return; }
                    Completar(true, "");
                });
                return;
            }
            if (e.restante <= 0) Completar(false, "Se acabó el tiempo.");
            else if (e.condicion <= 0) Completar(false, "Se cayó la comida. No te lo van a pagar.");
        }

        void AlRecoger(Entrega e)
        {
            if (entrega != e) return;
            e.recogido = true;
            e.restante = e.limite;
            Sonidos.Reproducir("moneda", .7f);
            juego.Notificar("¡Pedido en la mochila! Sigue la ruta del GPS hasta " + e.Destino.nombre, new Color(.3f, 1f, .5f));
            if (e.tren) EmpezarCarrera(e.origen, e.destinos[0], null);
            if (e.persecucion) juego.trafico.PersecucionForzada("deportivo");
        }

        bool comidaTirada;

        /// <summary>Tras una caída: si el pedido quedó destrozado, la comida sale volando de la mochila.</summary>
        public void RevisarComidaCaida(Vector3 pos, Vector3 impulso)
        {
            if (entrega == null || !entrega.recogido || entrega.condicion > 0 || comidaTirada) return;
            comidaTirada = true;
            juego.secuencias.ComidaCaida(pos, impulso);
            juego.Notificar("¡Se cayó toda la comida!", new Color(1f, .35f, .3f));
            Completar(false, "Se cayó la comida. No te lo van a pagar.");
        }

        public void FallarEntrega(string motivo) { if (entrega != null) Completar(false, motivo); }

        /// <summary>A dónde apunta el GPS ahora mismo.</summary>
        public Vector3? ObjetivoGPS()
        {
            if (entrega != null) return entrega.Objetivo;
            if (activo != null)
            {
                if (activo.tipo == TipoDesafio.Contrarreloj) return activo.ruta[checkpoint];
                if (activo.tipo == TipoDesafio.Puntos) return activo.lugar.pos;
            }
            if (carrera && carreraDestino != null) return carreraDestino.pos;
            var om = OrigenMision();
            return om != null ? om.PuntoEntrega : (Vector3?)null;
        }

        public void DanarPaquete(float cuanto)
        {
            if (entrega == null || !entrega.recogido) return;
            entrega.condicion = Mathf.Max(0, entrega.condicion - cuanto * (entrega.fragil ? 1.7f : 1f));
        }

        void Completar(bool exito, string motivo)
        {
            var e = entrega;
            entrega = null;
            comidaTirada = false;
            if (e == null) return;
            juego.HoraPico = false;
            var r = new Resultado { exito = exito };
            if (!exito)
            {
                r.titulo = "Pedido fallido";
                r.lineas.Add(motivo);
                if (e.mision >= 0) r.lineas.Add("Regresa al marcador amarillo para reintentarlo.");
                juego.MostrarResultado(r);
                Sonidos.Reproducir("error", 1f);
                return;
            }
            float f = Mathf.Clamp01(e.restante / Mathf.Max(1f, e.limite));
            float puntaje = f * .6f + e.condicion / 100f * .4f;
            Medalla m = puntaje >= .82f && e.condicion >= 95f ? Medalla.Diamante : (puntaje >= .65f ? Medalla.Oro : (puntaje >= .45f ? Medalla.Plata : Medalla.Bronce));
            float[] propina = { 0, 0, .1f, .25f, .5f };
            int pago = Mathf.RoundToInt(e.paga * (.6f + .4f * e.condicion / 100f) * (1 + propina[(int)m]));
            bool conLluvia = Clima.Lloviendo;
            if (conLluvia) { pago = Mathf.RoundToInt(pago * 1.25f); Progreso.D.lluviaEntregas++; }
            r.titulo = e.mision >= 0 ? historia[e.mision].nombre : "¡Pedido entregado!";
            r.medalla = m;
            r.lineas.Add($"Tiempo restante: {e.restante:0} s de {e.limite:0} s");
            r.lineas.Add($"Estado del pedido: {e.condicion:0} %");
            if (propina[(int)m] > 0) r.lineas.Add($"Propina: {propina[(int)m] * 100:0} %");
            if (conLluvia) r.lineas.Add("Bono por lluvia: +25 %");
            r.dinero = pago;
            if (e.mision >= 0)
            {
                r.lineas.Add(historia[e.mision].final);
                var antes = Progreso.PonerMedalla(e.id, m, puntaje, true);
                r.dinero += juego.PremioMedalla(antes, m);
                if (e.mision == Progreso.D.mision) Progreso.D.mision++;
                if (Progreso.D.mision >= historia.Count) juego.DesbloquearLogro("historia");
            }
            Progreso.D.entregas++;
            if (juego.tiempo.EsDeNoche) { Progreso.D.entregasNoche++; juego.DesbloquearLogro("noche"); }
            juego.DesbloquearLogro("primera_entrega");
            if (Progreso.D.entregas >= 10) juego.DesbloquearLogro("entregas_10");
            if (Progreso.D.entregas >= 50) juego.DesbloquearLogro("entregas_50");
            if (m == Medalla.Oro || m == Medalla.Diamante) juego.DesbloquearLogro("oro");
            if (m == Medalla.Diamante) juego.DesbloquearLogro("diamante");
            juego.Pagar(r.dinero);
            juego.MostrarResultado(r);
            Sonidos.Reproducir("medalla", 1f);
            Progreso.Guardar();
        }

        // ------------------------------------------------------------------ desafíos

        void OfrecerDesafio(Desafio de)
        {
            var med = Progreso.MedallaDe(de.id);
            string mejor = med == Medalla.Ninguna ? "Sin medalla todavía" : "Tu mejor: " + Progreso.NombreMedalla(med) + " (" + de.Formato(Progreso.MejorDe(de.id, 0)) + ")";
            juego.Ofrecer(new Oferta
            {
                titulo = de.nombre, texto = de.desc + "\n\n" + de.Umbrales() + "\n\n" + mejor, si = "¡Empezar!", color = new Color(.85f, .35f, 1f),
                aceptar = () => EmpezarDesafio(de),
            });
        }

        void EmpezarDesafio(Desafio de)
        {
            if (de.tipo == TipoDesafio.CarreraTren)
            {
                var est = d.DeTipo("estacion");
                EmpezarCarrera(est[0], est[1], de);
                juego.Notificar("¡Ya viene el tren! Corre a " + est[1].nombre, new Color(1f, .6f, .2f));
                return;
            }
            activo = de;
            tiempoDesafio = 0; puntosDesafio = 0; checkpoint = 0;
            juego.Notificar(de.nombre + ": ¡ya!", new Color(.85f, .45f, 1f));
            Sonidos.Reproducir("campana", 1f);
        }

        public void CancelarDesafio()
        {
            if (activo != null) { activo = null; juego.Notificar("Desafío cancelado", new Color(1f, .5f, .3f)); }
            if (carrera && entrega == null) TerminarCarrera(false, 0);
        }

        void ActualizarDesafio(float dt, Vector3 jp)
        {
            tiempoDesafio += dt;
            if (activo.tipo == TipoDesafio.Puntos)
            {
                if (tiempoDesafio >= activo.duracion) TerminarDesafio(puntosDesafio);
            }
            else if (activo.tipo == TipoDesafio.Contrarreloj)
            {
                if ((activo.ruta[checkpoint] - jp).magnitude < 7f)
                {
                    checkpoint++;
                    Sonidos.Reproducir("campana", .9f);
                    if (checkpoint >= activo.ruta.Count) { TerminarDesafio(tiempoDesafio); return; }
                }
                if (tiempoDesafio > activo.umbral[0] * 1.6f) { juego.Notificar("Demasiado lento: desafío terminado", new Color(1f, .4f, .3f)); activo = null; }
            }
        }

        public void PuntosBancados(int puntos, Vector3 donde)
        {
            if (activo == null || activo.tipo != TipoDesafio.Puntos) return;
            if ((activo.lugar.pos - donde).magnitude < activo.lugar.radio + 8f) puntosDesafio += puntos;
        }

        public void TerminarDesafio(float marca) => Registrar(activo, marca, true);

        /// <summary>Asigna medalla para un desafío y muestra el resultado.</summary>
        public void Registrar(Desafio de, float marca, bool mostrar)
        {
            if (de == null) return;
            if (de == activo) activo = null;
            var m = de.Evaluar(marca);
            var r = new Resultado { titulo = de.nombre, medalla = m, exito = m != Medalla.Ninguna };
            r.lineas.Add("Resultado: " + de.Formato(marca));
            if (m == Medalla.Ninguna) r.lineas.Add("Sin medalla. Bronce: " + de.Formato(de.umbral[0]));
            else
            {
                var antes = Progreso.PonerMedalla(de.id, m, marca, de.mayorEsMejor);
                int premio = juego.PremioMedalla(antes, m);
                if (premio > 0) { r.dinero = premio; juego.Pagar(premio); r.lineas.Add("¡Nueva medalla!"); }
                else r.lineas.Add("Tu mejor medalla: " + Progreso.NombreMedalla(Progreso.MedallaDe(de.id)));
                if (m >= Medalla.Oro) juego.DesbloquearLogro("oro");
                if (m == Medalla.Diamante) juego.DesbloquearLogro("diamante");
                Progreso.Guardar();
            }
            if (mostrar) { juego.MostrarResultado(r); Sonidos.Reproducir(m != Medalla.Ninguna ? "medalla" : "error", 1f); }
            else if (m != Medalla.Ninguna) { juego.Notificar(de.nombre + ": " + Progreso.NombreMedalla(m), Progreso.ColorMedalla(m)); Sonidos.Reproducir("medalla", .8f); }
        }

        public Desafio Buscar(string id)
        {
            foreach (var de in desafios) if (de.id == id) return de;
            return null;
        }

        // ------------------------------------------------------------------ carrera contra el tren

        void EmpezarCarrera(Lugar desde, Lugar hasta, Desafio de)
        {
            var t = juego.tren;
            if (t == null || !t.enabled) return;
            float s0 = t.S(desde.pos), s1 = t.S(hasta.pos);
            carreraSentido = s1 >= s0 ? 1f : -1f;
            carreraMeta = s1;
            carrera = true;
            carreraDesafio = de;
            carreraDestino = hasta;
            t.IniciarCarrera(s0, carreraSentido);
        }

        Lugar carreraDestino;

        void ActualizarCarrera(Vector3 jp)
        {
            var t = juego.tren;
            float ventaja = (carreraMeta - t.CabezaS) * carreraSentido / Mathf.Max(1f, t.velocidad);
            if (carreraDesafio != null && (carreraDestino.pos - jp).magnitude < 7f) { TerminarCarrera(true, ventaja); return; }
            if (ventaja < 0)
            {
                TerminarCarrera(false, 0);
                if (entrega != null && entrega.tren) Completar(false, "El tren llegó primero.");
                else juego.MostrarResultado(new Resultado { titulo = "Carrera contra el tren", lineas = { "El tren llegó primero. ¡Inténtalo otra vez!" } });
            }
        }

        public float VentajaCarrera => carrera ? (carreraMeta - juego.tren.CabezaS) * carreraSentido / Mathf.Max(1f, juego.tren.velocidad) : 0;

        void TerminarCarrera(bool gano, float ventaja)
        {
            carrera = false;
            var de = carreraDesafio ?? Buscar("carrera_tren");
            carreraDesafio = null;
            if (gano)
            {
                juego.DesbloquearLogro("tren");
                Registrar(de, ventaja, entrega == null);
            }
        }

        // ------------------------------------------------------------------ huidas

        public void EmpezoHuidaPerro(Perro p) { if (perroHuida == null) { perroHuida = p; tiempoPerro = 0; juego.Notificar("¡Un perro te persigue! ¡Pedalea!", new Color(1f, .55f, .2f)); } }

        public void FinHuidaPerro(Perro p, bool escapo)
        {
            if (p != perroHuida) return;
            perroHuida = null;
            if (escapo)
            {
                Progreso.D.huidasPerro++;
                juego.DesbloquearLogro("perro");
                if (Progreso.D.huidasPerro >= 5) juego.DesbloquearLogro("perro_5");
                Registrar(Buscar("huida_perro"), tiempoPerro, false);
            }
            else { juego.Notificar("¡Te mordió! El pedido se dañó", new Color(1f, .3f, .2f)); juego.DanarPaquete(10f, true); }
        }

        public void EmpezoPersecucion(Vehiculo v)
        {
            if (autoHuida == null) { autoHuida = v; tiempoAuto = 0; }
            juego.Notificar(v.tipo == "policia" ? "¡La policía te persigue!" : "¡Un conductor furioso te persigue!", new Color(1f, .35f, .25f));
        }

        public void FinPersecucion(Vehiculo v, bool escapado)
        {
            if (v != autoHuida) return;
            autoHuida = null;
            if (escapado)
            {
                juego.DesbloquearLogro(v.tipo == "policia" ? "policia" : "persecucion");
                Progreso.D.huidasAuto++;
                Registrar(Buscar("huida_auto"), tiempoAuto, false);
            }
        }
    }
}
