using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>Cruce o punto de la red de calles.</summary>
    public class Nodo
    {
        public int id;
        public Vector3 pos;
        public readonly List<int> aristas = new List<int>();
    }

    /// <summary>Tramo de calle entre dos nodos (doble sentido, un carril por sentido).</summary>
    public class Arista
    {
        public int id, a, b;
        public float ancho = 14f;
        public string nombre = "";
        public float largo;
    }

    /// <summary>Edificio: planta (polígono en XZ) y altura.</summary>
    public class Edificio
    {
        public List<Vector2> planta = new List<Vector2>();
        public float alto = 10f;
        public string tipo = "generico";
        public Color color = Color.gray;
        public bool quitado;
    }

    /// <summary>
    /// Lugar con significado para el juego: casa, tiendas, restaurantes, clientes, fuentes de agua,
    /// escuela, hospital, obras, skatepark, patios con perro, estaciones del tren...
    /// "frente" apunta del lugar hacia la calle.
    /// </summary>
    public class Lugar
    {
        public string id, tipo, nombre;
        public Vector3 pos;
        public Vector3 frente = Vector3.forward;
        public float radio = 4f;
        public float escala = 1f;
        public Vector3 entrega; // punto exacto de entrega (si difiere de pos)
        public bool tieneEntrega;
        public Vector3 PuntoEntrega => tieneEntrega ? entrega : pos;
    }

    /// <summary>Todo lo que describe una ciudad, venga del generador procedural o de OpenStreetMap.</summary>
    public class CiudadDatos
    {
        public readonly List<Nodo> nodos = new List<Nodo>();
        public readonly List<Arista> aristas = new List<Arista>();
        public readonly List<Edificio> edificios = new List<Edificio>();
        public readonly List<Lugar> lugares = new List<Lugar>();
        public readonly List<Vector3> via = new List<Vector3>(); // vía del tren (polilínea)
        public Bounds limites;
        public string fuente = "procedural";
        public string nombreCiudad = "Ciudad Pedal";
        public string credito = "";

        public int AgregarNodo(Vector3 p)
        {
            var n = new Nodo { id = nodos.Count, pos = p };
            nodos.Add(n);
            return n.id;
        }

        public Arista Unir(int a, int b, float ancho, string nombre = "")
        {
            if (a == b) return null;
            foreach (int ei in nodos[a].aristas)
            {
                var e = aristas[ei];
                if ((e.a == a && e.b == b) || (e.a == b && e.b == a)) return e;
            }
            var ar = new Arista { id = aristas.Count, a = a, b = b, ancho = ancho, nombre = nombre };
            ar.largo = Vector3.Distance(nodos[a].pos, nodos[b].pos);
            aristas.Add(ar);
            nodos[a].aristas.Add(ar.id);
            nodos[b].aristas.Add(ar.id);
            return ar;
        }

        public int Otro(Arista e, int nodo) => e.a == nodo ? e.b : e.a;
        public Vector3 PosA(Arista e) => nodos[e.a].pos;
        public Vector3 PosB(Arista e) => nodos[e.b].pos;

        public Lugar Lugar(string id)
        {
            foreach (var l in lugares) if (l.id == id) return l;
            return null;
        }

        public List<Lugar> DeTipo(string tipo)
        {
            var r = new List<Lugar>();
            foreach (var l in lugares) if (l.tipo == tipo) r.Add(l);
            return r;
        }

        public Lugar Primero(string tipo)
        {
            foreach (var l in lugares) if (l.tipo == tipo) return l;
            return null;
        }

        /// <summary>Punto de calle más cercano (sobre el eje de la arista).</summary>
        public bool PuntoCercano(Vector3 p, out Vector3 punto, out Arista arista, out float t)
        {
            punto = p; arista = null; t = 0;
            float mejor = float.MaxValue;
            foreach (var e in aristas)
            {
                float tt;
                Vector3 q = Geometria.CercanoSegmento(p, PosA(e), PosB(e), out tt);
                float d = (q - p).sqrMagnitude;
                if (d < mejor) { mejor = d; punto = q; arista = e; t = tt; }
            }
            return arista != null;
        }

        public Nodo NodoCercano(Vector3 p)
        {
            Nodo mejor = null; float md = float.MaxValue;
            foreach (var n in nodos)
            {
                float d = (n.pos - p).sqrMagnitude;
                if (d < md && n.aristas.Count > 0) { md = d; mejor = n; }
            }
            return mejor;
        }

        /// <summary>Quita nodos sin aristas del cálculo de límites y calcula los límites.</summary>
        public void CalcularLimites()
        {
            bool primero = true;
            foreach (var n in nodos)
            {
                if (n.aristas.Count == 0) continue;
                if (primero) { limites = new Bounds(n.pos, Vector3.zero); primero = false; }
                else limites.Encapsulate(n.pos);
            }
            foreach (var e in edificios)
                foreach (var p in e.planta) limites.Encapsulate(new Vector3(p.x, 0, p.y));
            limites.Expand(new Vector3(60, 0, 60));
        }
    }
}
