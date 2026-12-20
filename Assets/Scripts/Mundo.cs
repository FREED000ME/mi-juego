using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>Barandal, borde o banca por donde se puede hacer grind.</summary>
    public class Riel
    {
        public Vector3 a, b;
        public Vector3 Dir => (b - a).normalized;
        public float Largo => Vector3.Distance(a, b);
    }

    /// <summary>Hueco famoso entre dos rampas o azoteas: pasarlo en el aire da puntos y medalla.</summary>
    public class Brecha
    {
        public string id, nombre;
        public Vector3 centro, tam;
        public Quaternion rot = Quaternion.identity;
        public int puntos = 500;
        public bool Contiene(Vector3 p)
        {
            Vector3 l = Quaternion.Inverse(rot) * (p - centro);
            return Mathf.Abs(l.x) < tam.x * .5f && Mathf.Abs(l.y) < tam.y * .5f && Mathf.Abs(l.z) < tam.z * .5f;
        }
    }

    /// <summary>Cruce de tren con plumas y luces.</summary>
    public class Cruce
    {
        public Vector3 pos;
        public readonly List<Transform> plumas = new List<Transform>();
        public readonly List<Renderer> luces = new List<Renderer>();
        public float bajada; // 0 arriba, 1 abajo
    }

    /// <summary>Registro global de lo que se construyó y de los materiales compartidos.</summary>
    public static class Mundo
    {
        public static CiudadDatos datos;
        public static Transform raiz;
        public static Material matCiudad, matBrillo, matBrilloNoche, matCielo, matSombra;
        public static readonly List<Riel> rieles = new List<Riel>();
        public static readonly List<Brecha> brechas = new List<Brecha>();
        public static readonly List<Cruce> cruces = new List<Cruce>();
        public static readonly List<Vector3> lamparas = new List<Vector3>();

        public static void Limpiar()
        {
            rieles.Clear(); brechas.Clear(); cruces.Clear(); lamparas.Clear();
        }

        /// <summary>Altura del suelo/techo bajo un punto (para colocar cosas).</summary>
        public static float Suelo(Vector3 p, float desde = 200f)
        {
            if (Physics.Raycast(new Vector3(p.x, desde, p.z), Vector3.down, out RaycastHit h, desde + 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return h.point.y;
            return 0f;
        }

        public static float DistanciaVia(Vector3 p, out Vector3 punto, out Vector3 dir)
        {
            punto = p; dir = Vector3.right;
            if (datos == null || datos.via.Count < 2) return float.MaxValue;
            float mejor = float.MaxValue;
            for (int i = 1; i < datos.via.Count; i++)
            {
                Vector3 q = Geometria.CercanoSegmento(new Vector3(p.x, 0, p.z), datos.via[i - 1], datos.via[i], out _);
                float d = Vector3.Distance(q, new Vector3(p.x, 0, p.z));
                if (d < mejor) { mejor = d; punto = q; dir = (datos.via[i] - datos.via[i - 1]).normalized; }
            }
            return mejor;
        }
    }
}
