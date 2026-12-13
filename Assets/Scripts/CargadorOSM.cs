using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Convierte un archivo .osm (exportado de openstreetmap.org → Exportar) en una ciudad jugable:
    /// calles reales como red de tránsito, edificios extruidos con su altura y lugares del juego
    /// (escuelas, hospitales, restaurantes, tiendas...) tomados de sus etiquetas. Lo que falte
    /// (skatepark, obras, casa del jugador...) se coloca junto a calles reales.
    /// Datos © colaboradores de OpenStreetMap, licencia ODbL: el crédito sale en el juego.
    /// </summary>
    public static class CargadorOSM
    {
        const float RadioMax = 750f;
        const int EdificiosMax = 2600;

        class Via { public List<long> nodos = new List<long>(); public Dictionary<string, string> tags = new Dictionary<string, string>(); }

        static System.Random rnd;
        static int contador;

        public static CiudadDatos Cargar(string xml, string nombre)
        {
            rnd = new System.Random(2027);
            contador = 0;
            var coords = new Dictionary<long, Vector2d>();
            var tagsNodo = new Dictionary<long, Dictionary<string, string>>();
            var vias = new List<Via>();
            double minLat = 0, minLon = 0, maxLat = 0, maxLon = 0;
            bool hayBounds = false;

            using (var lector = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { IgnoreComments = true, IgnoreWhitespace = true }))
            {
                long nodoActual = -1;
                Via viaActual = null;
                while (lector.Read())
                {
                    if (lector.NodeType == XmlNodeType.EndElement)
                    {
                        if (lector.Name == "way") viaActual = null;
                        if (lector.Name == "node") nodoActual = -1;
                        continue;
                    }
                    if (lector.NodeType != XmlNodeType.Element) continue;
                    switch (lector.Name)
                    {
                        case "bounds":
                            minLat = D(lector, "minlat"); minLon = D(lector, "minlon");
                            maxLat = D(lector, "maxlat"); maxLon = D(lector, "maxlon");
                            hayBounds = true;
                            break;
                        case "node":
                            {
                                long id = L(lector, "id");
                                coords[id] = new Vector2d(D(lector, "lat"), D(lector, "lon"));
                                nodoActual = lector.IsEmptyElement ? -1 : id;
                                break;
                            }
                        case "way":
                            viaActual = new Via();
                            vias.Add(viaActual);
                            if (lector.IsEmptyElement) viaActual = null;
                            break;
                        case "nd":
                            if (viaActual != null) viaActual.nodos.Add(L(lector, "ref"));
                            break;
                        case "tag":
                            {
                                string k = lector.GetAttribute("k"), v = lector.GetAttribute("v");
                                if (k == null || v == null) break;
                                if (viaActual != null) viaActual.tags[k] = v;
                                else if (nodoActual >= 0)
                                {
                                    if (!tagsNodo.TryGetValue(nodoActual, out var t)) tagsNodo[nodoActual] = t = new Dictionary<string, string>();
                                    t[k] = v;
                                }
                                break;
                            }
                    }
                }
            }

            if (!hayBounds && coords.Count > 0)
            {
                minLat = minLon = double.MaxValue; maxLat = maxLon = double.MinValue;
                foreach (var c in coords.Values)
                {
                    minLat = System.Math.Min(minLat, c.lat); maxLat = System.Math.Max(maxLat, c.lat);
                    minLon = System.Math.Min(minLon, c.lon); maxLon = System.Math.Max(maxLon, c.lon);
                }
            }
            double lat0 = (minLat + maxLat) * .5, lon0 = (minLon + maxLon) * .5;
            double kx = System.Math.Cos(lat0 * System.Math.PI / 180.0) * 111320.0, kz = 110540.0;
            Vector3 Proy(Vector2d c) => new Vector3((float)((c.lon - lon0) * kx), 0, (float)((c.lat - lat0) * kz));

            var d = new CiudadDatos { fuente = "osm", nombreCiudad = nombre, credito = "Mapa © colaboradores de OpenStreetMap (ODbL)" };

            // ---------------------------------------------------------------- calles
            var mapa = new Dictionary<long, int>();
            foreach (var w in vias)
            {
                if (!w.tags.TryGetValue("highway", out string hw)) continue;
                float ancho = Ancho(hw);
                if (ancho <= 0) continue;
                w.tags.TryGetValue("name", out string nom);
                int previo = -1;
                foreach (long id in w.nodos)
                {
                    if (!coords.TryGetValue(id, out var c)) { previo = -1; continue; }
                    Vector3 p = Proy(c);
                    if (p.magnitude > RadioMax) { previo = -1; continue; }
                    if (!mapa.TryGetValue(id, out int g)) { g = d.AgregarNodo(p); mapa[id] = g; }
                    if (previo >= 0) d.Unir(previo, g, ancho, nom ?? "");
                    previo = g;
                }
            }

            // ---------------------------------------------------------------- vía del tren (la más larga)
            List<Vector3> mejorVia = null; float mejorLargo = 0;
            foreach (var w in vias)
            {
                if (!w.tags.TryGetValue("railway", out string rw) || (rw != "rail" && rw != "light_rail")) continue;
                var pts = new List<Vector3>();
                float largo = 0;
                foreach (long id in w.nodos)
                {
                    if (!coords.TryGetValue(id, out var c)) continue;
                    Vector3 p = Proy(c);
                    if (p.magnitude > RadioMax + 200) continue;
                    if (pts.Count > 0) largo += Vector3.Distance(pts[pts.Count - 1], p);
                    pts.Add(p);
                }
                if (pts.Count >= 2 && largo > mejorLargo) { mejorLargo = largo; mejorVia = pts; }
            }
            if (mejorVia != null && mejorLargo > 300) d.via.AddRange(mejorVia);

            // ---------------------------------------------------------------- edificios y lugares etiquetados
            var etiquetados = new List<KeyValuePair<string, Vector3>>(); // tipo → posición
            var nombres = new Dictionary<Vector3, string>();
            foreach (var w in vias)
            {
                bool esEdificio = w.tags.ContainsKey("building");
                string tipoLugar = TipoLugar(w.tags);
                if (!esEdificio && tipoLugar == null) continue;
                if (w.nodos.Count < 4 || w.nodos[0] != w.nodos[w.nodos.Count - 1]) continue;
                var planta = new List<Vector2>();
                bool fuera = false;
                for (int i = 0; i < w.nodos.Count - 1; i++)
                {
                    if (!coords.TryGetValue(w.nodos[i], out var c)) { fuera = true; break; }
                    Vector3 p = Proy(c);
                    if (p.magnitude > RadioMax) { fuera = true; break; }
                    planta.Add(new Vector2(p.x, p.z));
                }
                if (fuera || planta.Count < 3) continue;
                Vector2 cen = Geometria.Centroide(planta);
                if (tipoLugar != null)
                {
                    var pos = new Vector3(cen.x, 0, cen.y);
                    etiquetados.Add(new KeyValuePair<string, Vector3>(tipoLugar, pos));
                    if (w.tags.TryGetValue("name", out string n)) nombres[pos] = n;
                }
                if (!esEdificio || d.edificios.Count >= EdificiosMax) continue;
                float area = Mathf.Abs(Geometria.Area(planta));
                if (area < 12f) continue;
                var e = new Edificio { planta = planta, tipo = w.tags["building"] };
                e.alto = Altura(w.tags, area);
                e.color = ColorEdificio(e.tipo, e.alto);
                d.edificios.Add(e);
            }
            foreach (var kv in tagsNodo)
            {
                string tipo = TipoLugar(kv.Value);
                if (tipo == null || !coords.TryGetValue(kv.Key, out var c)) continue;
                Vector3 p = Proy(c);
                if (p.magnitude > RadioMax) continue;
                etiquetados.Add(new KeyValuePair<string, Vector3>(tipo, p));
                if (kv.Value.TryGetValue("name", out string n)) nombres[p] = n;
            }

            if (d.aristas.Count < 10)
            {
                Debug.LogWarning("[Forja3D] El mapa OSM casi no tiene calles: uso la ciudad procedural.");
                return null;
            }

            // ---------------------------------------------------------------- sitios grandes (necesitan espacio)
            string[] grandes = { "skatepark", "escuela", "hospital", "construccion", "construccion", "bomberos", "policia", "parque" };
            string[] nomGrandes = { "Skatepark Las Rampas", "Escuela", "Hospital", "Obra en construcción", "Obra en construcción", "Estación de Bomberos", "Comandancia de Policía", "Parque" };
            var sitios = new List<Vector3>();
            for (int i = 0; i < grandes.Length; i++)
            {
                Vector3? preferido = null;
                foreach (var kv in etiquetados)
                    if (kv.Key == grandes[i] && LejosDe(kv.Value, sitios, 110f)) { preferido = kv.Value; break; }
                Lugar l = SitioGrande(d, grandes[i], preferido, sitios);
                if (l == null) continue;
                if (preferido.HasValue && nombres.TryGetValue(preferido.Value, out string nn)) l.nombre = nn;
                else l.nombre = nomGrandes[i];
                sitios.Add(l.pos);
            }

            // ---------------------------------------------------------------- lugares pequeños frente a edificios
            int restaurantes = 0;
            foreach (var kv in etiquetados)
            {
                string t = kv.Key;
                if (System.Array.IndexOf(grandes, t) >= 0) continue;
                if (t == "restaurante" && restaurantes >= 14) continue;
                if (!LejosDe(kv.Value, sitios, 40f)) continue;
                var l = AlFrente(d, t, kv.Value);
                if (l == null) continue;
                l.nombre = nombres.TryGetValue(kv.Value, out string n) ? n : NombrePorDefecto(t);
                if (t == "restaurante") restaurantes++;
            }
            string[] necesarios = { "casa", "tienda_ropa", "tienda_bicis", "tienda_accesorios", "mercado", "farmacia" };
            foreach (string t in necesarios)
                if (d.Primero(t) == null)
                {
                    var l = AlFrente(d, t, EdificioAlAzar(d, sitios));
                    if (l != null) l.nombre = NombrePorDefecto(t);
                }
            while (restaurantes < 8)
            {
                var l = AlFrente(d, "restaurante", EdificioAlAzar(d, sitios));
                if (l == null) break;
                l.nombre = NombrePorDefecto("restaurante") + " " + (restaurantes + 1);
                restaurantes++;
            }

            // Clientes y patios con perro
            int clientes = 0;
            for (int i = 0; i < d.edificios.Count && clientes < 160; i += 1 + d.edificios.Count / 160)
            {
                var e = d.edificios[i];
                if (e.quitado) continue;
                Vector2 cc = Geometria.Centroide(e.planta);
                var p = new Vector3(cc.x, 0, cc.y);
                if (!LejosDe(p, sitios, 40f)) continue;
                bool casa = e.tipo == "house" || e.tipo == "detached" || e.tipo == "residential" || e.alto < 9;
                var l = AlFrente(d, "cliente", p);
                if (l == null) continue;
                l.nombre = casa ? "Casa" : "Edificio";
                clientes++;
                if (casa && rnd.NextDouble() < .25)
                {
                    var pat = new Lugar { id = "patio_" + (contador++), tipo = "patio", nombre = "Patio con perro", pos = l.pos + l.frente * 1.5f, frente = l.frente, radio = 6 };
                    d.lugares.Add(pat);
                }
            }

            // Agua: en cruces separados ~150 m
            var aguas = new List<Vector3>();
            foreach (var kv in etiquetados) if (kv.Key == "agua") aguas.Add(kv.Value);
            foreach (var nodo in d.nodos)
            {
                if (nodo.aristas.Count < 3 || !LejosDe(nodo.pos, aguas, 150f)) continue;
                float ancho = d.aristas[nodo.aristas[0]].ancho;
                Vector3 p = nodo.pos + new Vector3(1, 0, 1).normalized * (ancho * .5f + 3f);
                d.lugares.Add(new Lugar { id = "agua_" + (contador++), tipo = "agua", nombre = "Estación de agua", pos = p, frente = -new Vector3(1, 0, 1).normalized, radio = 3 });
                aguas.Add(nodo.pos);
            }

            // Estaciones del tren
            if (d.via.Count >= 2)
            {
                float total = 0;
                for (int i = 1; i < d.via.Count; i++) total += Vector3.Distance(d.via[i - 1], d.via[i]);
                for (int k = 0; k < 2; k++)
                {
                    Vector3 p = PuntoEnVia(d.via, total * (k == 0 ? .3f : .7f), out Vector3 dir);
                    Vector3 lado = Vector3.Cross(Vector3.up, dir).normalized;
                    d.lugares.Add(new Lugar { id = "estacion_" + (contador++), tipo = "estacion", nombre = k == 0 ? "Estación Poniente" : "Estación Oriente", pos = p - lado * 7f, frente = k == 0 ? dir : -dir, radio = 6 });
                }
            }

            d.CalcularLimites();
            Debug.Log($"[Forja3D] Ciudad OSM «{nombre}»: {d.nodos.Count} nodos, {d.aristas.Count} calles, {d.edificios.Count} edificios, {d.lugares.Count} lugares, vía {(d.via.Count > 0 ? "sí" : "no")}.");
            return d;
        }

        // ---------------------------------------------------------------- utilidades

        struct Vector2d { public double lat, lon; public Vector2d(double a, double b) { lat = a; lon = b; } }

        static double D(XmlReader r, string a) => double.Parse(r.GetAttribute(a) ?? "0", CultureInfo.InvariantCulture);
        static long L(XmlReader r, string a) => long.Parse(r.GetAttribute(a) ?? "0", CultureInfo.InvariantCulture);

        static float Ancho(string hw)
        {
            switch (hw)
            {
                case "motorway": case "trunk": case "primary": return 18f;
                case "secondary": return 16f;
                case "tertiary": return 14f;
                case "residential": case "unclassified": case "living_street": return 11f;
                case "service": return 7f;
                case "pedestrian": case "cycleway": return 6f;
                default: return 0f;
            }
        }

        static float Altura(Dictionary<string, string> tags, float area)
        {
            if (tags.TryGetValue("height", out string h))
            {
                string s = h.Replace("m", "").Trim();
                if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && v > 2) return Mathf.Min(v, 200);
            }
            if (tags.TryGetValue("building:levels", out string lv) && float.TryParse(lv, NumberStyles.Float, CultureInfo.InvariantCulture, out float n))
                return Mathf.Clamp(n * 3.2f, 3.2f, 200f);
            string t = tags["building"];
            if (t == "house" || t == "detached" || t == "garage" || t == "shed") return 6f + (float)rnd.NextDouble() * 2f;
            if (t == "apartments") return 14f + (float)rnd.NextDouble() * 12f;
            if (t == "commercial" || t == "office") return 12f + (float)rnd.NextDouble() * 20f;
            return area > 1500 ? 10f + (float)rnd.NextDouble() * 8f : 6f + (float)rnd.NextDouble() * 6f;
        }

        static Color ColorEdificio(string tipo, float alto)
        {
            float h = (float)rnd.NextDouble();
            if (alto > 25) return Color.HSVToRGB(.55f + h * .07f, .2f, .5f + h * .2f);
            if (tipo == "house" || tipo == "detached" || tipo == "residential") return Color.HSVToRGB(h, .25f, .85f);
            return Color.HSVToRGB(.08f + h * .06f, .08f, .6f + h * .25f);
        }

        static string TipoLugar(Dictionary<string, string> t)
        {
            if (t.TryGetValue("amenity", out string a))
            {
                switch (a)
                {
                    case "school": case "college": return "escuela";
                    case "hospital": case "clinic": return "hospital";
                    case "fire_station": return "bomberos";
                    case "police": return "policia";
                    case "restaurant": case "fast_food": case "cafe": case "ice_cream": case "food_court": return "restaurante";
                    case "pharmacy": return "farmacia";
                    case "drinking_water": return "agua";
                }
            }
            if (t.TryGetValue("shop", out string s))
            {
                switch (s)
                {
                    case "clothes": case "shoes": case "fashion": return "tienda_ropa";
                    case "bicycle": return "tienda_bicis";
                    case "hardware": case "doityourself": case "sports": return "tienda_accesorios";
                    case "supermarket": case "convenience": return "mercado";
                    case "bakery": return "restaurante";
                }
            }
            if (t.TryGetValue("leisure", out string l))
            {
                if (l == "park" || l == "garden") return "parque";
                if (l == "skatepark" || (l == "pitch" && t.TryGetValue("sport", out string sp) && sp == "skateboard")) return "skatepark";
            }
            if (t.TryGetValue("landuse", out string lu) && lu == "construction") return "construccion";
            return null;
        }

        static string NombrePorDefecto(string t)
        {
            switch (t)
            {
                case "casa": return "Tu casa";
                case "tienda_ropa": return "Moda Rodada (ropa)";
                case "tienda_bicis": return "Bicis Vértigo";
                case "tienda_accesorios": return "Taller Rueda Libre (accesorios)";
                case "mercado": return "Súper Mercadito (bebidas)";
                case "farmacia": return "Farmacia";
                case "restaurante": return "Fonda";
                case "agua": return "Bebedero";
                default: return t;
            }
        }

        static bool LejosDe(Vector3 p, List<Vector3> lista, float dist)
        {
            foreach (var q in lista) if ((q - p).sqrMagnitude < dist * dist) return false;
            return true;
        }

        static Vector3 EdificioAlAzar(CiudadDatos d, List<Vector3> evitar)
        {
            for (int intento = 0; intento < 200; intento++)
            {
                var e = d.edificios[rnd.Next(d.edificios.Count)];
                if (e.quitado) continue;
                Vector2 c = Geometria.Centroide(e.planta);
                var p = new Vector3(c.x, 0, c.y);
                if (p.magnitude < RadioMax * .8f && LejosDe(p, evitar, 50f)) return p;
            }
            var ar = d.aristas[rnd.Next(d.aristas.Count)];
            return (d.PosA(ar) + d.PosB(ar)) * .5f + Vector3.right * 15f;
        }

        /// <summary>Pone un lugar en la banqueta, frente al edificio, mirando a la calle más cercana.</summary>
        static Lugar AlFrente(CiudadDatos d, string tipo, Vector3 edificio)
        {
            if (!d.PuntoCercano(edificio, out Vector3 calle, out Arista ar, out _)) return null;
            Vector3 haciaEdif = edificio - calle; haciaEdif.y = 0;
            if (haciaEdif.sqrMagnitude < .01f) haciaEdif = Vector3.right;
            haciaEdif.Normalize();
            Vector3 pos = calle + haciaEdif * (ar.ancho * .5f + 2f);
            var l = new Lugar { id = tipo + "_" + (contador++), tipo = tipo, pos = pos, frente = -haciaEdif, radio = tipo == "casa" ? 5f : 4f };
            d.lugares.Add(l);
            return l;
        }

        /// <summary>Busca espacio junto a una calle para un sitio grande y quita los edificios que estorben.</summary>
        static Lugar SitioGrande(CiudadDatos d, string tipo, Vector3? preferido, List<Vector3> otros)
        {
            const float escala = .75f;
            float semi = 30f * escala;
            Vector3 pos = Vector3.zero, frente = Vector3.back;
            bool ok = false;
            if (preferido.HasValue && d.PuntoCercano(preferido.Value, out Vector3 c0, out Arista a0, out _))
            {
                Vector3 dir = preferido.Value - c0; dir.y = 0;
                if (dir.sqrMagnitude < 1) dir = Vector3.Cross(Vector3.up, (d.PosB(a0) - d.PosA(a0)).normalized);
                dir.Normalize();
                pos = c0 + dir * (a0.ancho * .5f + 3f + semi);
                frente = -dir;
                ok = true;
            }
            for (int intento = 0; intento < 300 && !ok; intento++)
            {
                var ar = d.aristas[rnd.Next(d.aristas.Count)];
                if (ar.largo < 40 || ar.ancho < 9) continue;
                Vector3 a = d.PosA(ar), b = d.PosB(ar);
                Vector3 medio = (a + b) * .5f;
                if (medio.magnitude > RadioMax * .75f) continue;
                Vector3 lado = Vector3.Cross(Vector3.up, (b - a).normalized) * (rnd.NextDouble() < .5 ? 1 : -1);
                Vector3 p = medio + lado * (ar.ancho * .5f + 3f + semi);
                if (!LejosDe(p, otros, 120f)) continue;
                // que ninguna otra calle pase por el sitio
                bool cruza = false;
                foreach (var e in d.aristas)
                {
                    Vector3 q = Geometria.CercanoSegmento(p, d.PosA(e), d.PosB(e), out _);
                    if ((q - p).magnitude < semi + e.ancho * .5f - 1f) { cruza = true; break; }
                }
                if (cruza) continue;
                pos = p; frente = -lado; ok = true;
            }
            if (!ok) return null;
            foreach (var e in d.edificios)
            {
                if (e.quitado) continue;
                foreach (var v in e.planta)
                    if (Mathf.Abs(v.x - pos.x) < semi + 4 && Mathf.Abs(v.y - pos.z) < semi + 4) { e.quitado = true; break; }
                if (!e.quitado)
                {
                    Vector2 c = Geometria.Centroide(e.planta);
                    if ((new Vector3(c.x, 0, c.y) - pos).magnitude < semi + 6) e.quitado = true;
                }
            }
            var l = new Lugar { id = tipo + "_" + (contador++), tipo = tipo, pos = pos, frente = frente.normalized, radio = 34f * escala, escala = escala };
            d.lugares.Add(l);
            return l;
        }

        static Vector3 PuntoEnVia(List<Vector3> via, float s, out Vector3 dir)
        {
            for (int i = 1; i < via.Count; i++)
            {
                float l = Vector3.Distance(via[i - 1], via[i]);
                if (s <= l || i == via.Count - 1)
                {
                    dir = (via[i] - via[i - 1]).normalized;
                    return Vector3.Lerp(via[i - 1], via[i], Mathf.Clamp01(s / Mathf.Max(l, .01f)));
                }
                s -= l;
            }
            dir = Vector3.right;
            return via[0];
        }
    }
}
