using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// GPS: calcula la ruta más corta por las calles hasta el objetivo (Dijkstra sobre la red de calles),
    /// la recalcula si te sales, la pinta en el suelo como flechas brillantes y da la siguiente indicación
    /// ("Gira a la derecha en 80 m"). El minimapa dibuja la misma ruta.
    /// </summary>
    public class Ruta : MonoBehaviour
    {
        public readonly List<Vector3> puntos = new List<Vector3>();
        public string indicacion = "";
        public float distanciaTotal;
        public int giro; // -1 izquierda, 1 derecha, 0 recto
        CiudadDatos d;
        Vector3? objetivo;
        float timer;
        GameObject cinta;
        Mesh mallaCinta;

        public void Iniciar(CiudadDatos datos)
        {
            d = datos;
            cinta = new GameObject("RutaGPS");
            mallaCinta = new Mesh { name = "RutaGPS" };
            mallaCinta.MarkDynamic();
            cinta.AddComponent<MeshFilter>().sharedMesh = mallaCinta;
            var r = cinta.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mundo.matBrillo;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Fijar(Vector3? destino)
        {
            bool cambio = destino.HasValue != objetivo.HasValue || (destino.HasValue && (destino.Value - objetivo.Value).sqrMagnitude > 1f);
            objetivo = destino;
            if (cambio) { timer = 0; Calcular(); }
        }

        void Update()
        {
            if (Juego.Instancia == null || d == null) return;
            if (!objetivo.HasValue) { if (puntos.Count > 0) { puntos.Clear(); mallaCinta.Clear(); indicacion = ""; } return; }
            timer -= Time.deltaTime;
            Vector3 j = Juego.Instancia.jugador.transform.position;
            if (timer <= 0 || (puntos.Count > 1 && DistanciaARuta(j) > 22f)) { Calcular(); timer = 2f; }
            else Recortar(j);
            Indicacion(j);
            ConstruirCinta();
        }

        float DistanciaARuta(Vector3 p)
        {
            float mejor = float.MaxValue;
            for (int i = 1; i < puntos.Count; i++)
            {
                Vector3 q = Geometria.CercanoSegmento(new Vector3(p.x, 0, p.z), Plano(puntos[i - 1]), Plano(puntos[i]), out _);
                mejor = Mathf.Min(mejor, (q - new Vector3(p.x, 0, p.z)).magnitude);
            }
            return mejor;
        }

        static Vector3 Plano(Vector3 v) => new Vector3(v.x, 0, v.z);

        /// <summary>Quita de la ruta lo que ya recorriste.</summary>
        void Recortar(Vector3 j)
        {
            if (puntos.Count < 3) { if (puntos.Count > 0) puntos[0] = j; return; }
            Vector3 a = Plano(puntos[1]);
            if ((a - Plano(j)).magnitude < 9f) puntos.RemoveAt(1);
            puntos[0] = j;
        }

        void Calcular()
        {
            puntos.Clear();
            if (!objetivo.HasValue || Juego.Instancia == null) return;
            Vector3 j = Juego.Instancia.jugador.transform.position;
            Vector3 meta = objetivo.Value;
            var ini = d.NodoCercano(j);
            var fin = d.NodoCercano(meta);
            puntos.Add(j);
            if (ini != null && fin != null && ini != fin && (meta - j).magnitude > 40f)
            {
                var camino = Dijkstra(ini.id, fin.id);
                if (camino != null)
                {
                    // si el primer nodo queda atrás, sáltalo
                    if (camino.Count > 1)
                    {
                        Vector3 n0 = d.nodos[camino[0]].pos, n1 = d.nodos[camino[1]].pos;
                        if (Vector3.Dot(n0 - j, n1 - j) < 0) camino.RemoveAt(0);
                    }
                    if (camino.Count > 1)
                    {
                        Vector3 u0 = d.nodos[camino[camino.Count - 2]].pos, u1 = d.nodos[camino[camino.Count - 1]].pos;
                        if (Vector3.Dot(u1 - meta, u0 - meta) < 0) camino.RemoveAt(camino.Count - 1);
                    }
                    foreach (int n in camino) puntos.Add(d.nodos[n].pos);
                }
            }
            puntos.Add(meta);
            distanciaTotal = 0;
            for (int i = 1; i < puntos.Count; i++) distanciaTotal += Vector3.Distance(Plano(puntos[i - 1]), Plano(puntos[i]));
        }

        List<int> Dijkstra(int desde, int hasta)
        {
            int n = d.nodos.Count;
            var dist = new float[n];
            var prev = new int[n];
            var cerrado = new bool[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            dist[desde] = 0;
            // cola de prioridad simple (montículo binario)
            var monton = new List<KeyValuePair<float, int>> { new KeyValuePair<float, int>(0, desde) };
            while (monton.Count > 0)
            {
                var top = monton[0];
                int ult = monton.Count - 1;
                monton[0] = monton[ult]; monton.RemoveAt(ult);
                Bajar(monton, 0);
                int u = top.Value;
                if (cerrado[u]) continue;
                cerrado[u] = true;
                if (u == hasta) break;
                foreach (int ei in d.nodos[u].aristas)
                {
                    var e = d.aristas[ei];
                    int v = d.Otro(e, u);
                    float costo = e.largo * (e.ancho < 7f ? 1.3f : 1f);
                    float nd = dist[u] + costo;
                    if (nd < dist[v]) { dist[v] = nd; prev[v] = u; monton.Add(new KeyValuePair<float, int>(nd, v)); Subir(monton, monton.Count - 1); }
                }
            }
            if (prev[hasta] < 0 && desde != hasta) return null;
            var camino = new List<int>();
            for (int x = hasta; x >= 0; x = prev[x]) { camino.Add(x); if (x == desde) break; }
            camino.Reverse();
            return camino;
        }

        static void Subir(List<KeyValuePair<float, int>> h, int i)
        {
            while (i > 0) { int p = (i - 1) / 2; if (h[p].Key <= h[i].Key) break; var t = h[p]; h[p] = h[i]; h[i] = t; i = p; }
        }

        static void Bajar(List<KeyValuePair<float, int>> h, int i)
        {
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < h.Count && h[l].Key < h[m].Key) m = l;
                if (r < h.Count && h[r].Key < h[m].Key) m = r;
                if (m == i) break;
                var t = h[m]; h[m] = h[i]; h[i] = t; i = m;
            }
        }

        void Indicacion(Vector3 j)
        {
            indicacion = ""; giro = 0;
            if (puntos.Count < 2) return;
            float acum = Vector3.Distance(Plano(j), Plano(puntos[1]));
            for (int i = 1; i < puntos.Count - 1; i++)
            {
                Vector3 a = Plano(puntos[i] - puntos[i - 1]).normalized, b = Plano(puntos[i + 1] - puntos[i]).normalized;
                float ang = Vector3.SignedAngle(a, b, Vector3.up);
                if (Mathf.Abs(ang) > 35f)
                {
                    giro = ang > 0 ? 1 : -1;
                    indicacion = (giro > 0 ? "Gira a la derecha" : "Gira a la izquierda") + (acum < 15 ? " ahora" : $" en {Mathf.RoundToInt(acum / 10f) * 10} m");
                    return;
                }
                acum += Vector3.Distance(Plano(puntos[i]), Plano(puntos[i + 1]));
            }
            indicacion = $"Sigue derecho {Mathf.RoundToInt(acum / 10f) * 10} m";
        }

        /// <summary>Flechas brillantes en el suelo para los próximos ~160 m.</summary>
        void ConstruirCinta()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>();
            float recorrido = 0, fase = Time.time * 6f % 6f;
            Color col = new Color(.15f, .85f, 1f) * .75f;
            for (int i = 1; i < puntos.Count && recorrido < 160f; i++)
            {
                Vector3 a = Plano(puntos[i - 1]), b = Plano(puntos[i]);
                float largo = Vector3.Distance(a, b);
                if (largo < .1f) continue;
                Vector3 dir = (b - a) / largo, der = Vector3.Cross(Vector3.up, dir);
                for (float s = (6f - fase) % 6f; s < largo && recorrido + s < 160f; s += 6f)
                {
                    Vector3 p = a + dir * s + Vector3.up * .12f;
                    float alfa = 1f - (recorrido + s) / 160f;
                    int k = v.Count;
                    // chevrón (dos cuadros en V)
                    v.Add(p - der * 1.1f); v.Add(p - der * .9f + dir * .25f); v.Add(p + dir * 1.1f + Vector3.up * .01f); v.Add(p + dir * .8f);
                    v.Add(p + der * 1.1f); v.Add(p + der * .9f + dir * .25f);
                    for (int q = 0; q < 6; q++) { c.Add(col * alfa); uv.Add(Vector2.zero); }
                    t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3);
                    t.Add(k + 4); t.Add(k + 3); t.Add(k + 2); t.Add(k + 4); t.Add(k + 2); t.Add(k + 5);
                }
                recorrido += largo;
            }
            mallaCinta.Clear();
            mallaCinta.SetVertices(v); mallaCinta.SetColors(c); mallaCinta.SetUVs(0, uv); mallaCinta.SetTriangles(t, 0);
            mallaCinta.RecalculateBounds();
        }
    }
}
