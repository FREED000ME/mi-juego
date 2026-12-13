using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Tren que cruza la ciudad por su vía en ambos sentidos. Baja las plumas y hace sonar la campana
    /// en los cruces. También corre la "Carrera contra el tren" entre las dos estaciones.
    /// </summary>
    public class Tren : MonoBehaviour
    {
        public float velocidad = 24f;
        public bool Activo => activo;
        public float CabezaS => cabeza;
        public float Sentido => sentido;
        public bool EnCarrera;

        readonly List<Transform> vagones = new List<Transform>();
        readonly List<Rigidbody> cuerpos = new List<Rigidbody>();
        readonly List<float> sCruce = new List<float>();
        readonly List<Quaternion[]> basePlumas = new List<Quaternion[]>();
        List<Vector3> via;
        float total, cabeza, sentido = 1f, espera = 20f, campana, aviso, parpadeo;
        bool activo;
        const float LargoVagon = 18.5f;
        bool cercaAnunciado;

        public void Iniciar(CiudadDatos d)
        {
            via = d.via;
            if (via == null || via.Count < 2) { enabled = false; return; }
            for (int i = 1; i < via.Count; i++) total += Vector3.Distance(via[i - 1], via[i]);
            for (int k = 0; k < 4; k++)
            {
                var v = Modelos.Vagon(k == 0, transform);
                vagones.Add(v);
                cuerpos.Add(v.GetComponent<Rigidbody>());
                v.gameObject.SetActive(false);
            }
            foreach (var c in Mundo.cruces)
            {
                sCruce.Add(S(c.pos));
                var b = new Quaternion[c.plumas.Count];
                for (int i = 0; i < b.Length; i++) b[i] = c.plumas[i].rotation;
                basePlumas.Add(b);
                Plumas(c, b, 0);
            }
        }

        /// <summary>Distancia a lo largo de la vía del punto de vía más cercano.</summary>
        public float S(Vector3 p)
        {
            float acum = 0, mejor = float.MaxValue, res = 0;
            for (int i = 1; i < via.Count; i++)
            {
                float l = Vector3.Distance(via[i - 1], via[i]);
                Vector3 q = Geometria.CercanoSegmento(new Vector3(p.x, 0, p.z), via[i - 1], via[i], out float t);
                float d = (q - new Vector3(p.x, 0, p.z)).sqrMagnitude;
                if (d < mejor) { mejor = d; res = acum + t * l; }
                acum += l;
            }
            return res;
        }

        public Vector3 Punto(float s, out Vector3 dir)
        {
            dir = (via[1] - via[0]).normalized;
            if (s <= 0) return via[0] + dir * s;
            for (int i = 1; i < via.Count; i++)
            {
                float l = Vector3.Distance(via[i - 1], via[i]);
                dir = (via[i] - via[i - 1]).normalized;
                if (s <= l) return via[i - 1] + dir * s;
                s -= l;
            }
            return via[via.Count - 1] + dir * s;
        }

        public void Salir(float desdeS, float dir, float vel)
        {
            cabeza = desdeS; sentido = dir; velocidad = vel; activo = true;
            foreach (var v in vagones) v.gameObject.SetActive(true);
            Colocar(true);
        }

        public void IniciarCarrera(float sSalida, float dir)
        {
            EnCarrera = true;
            Salir(sSalida - dir * 320f, dir, 16.5f);
        }

        void Colocar(bool inmediato)
        {
            for (int k = 0; k < vagones.Count; k++)
            {
                float s = cabeza - sentido * (k * LargoVagon + (k == 0 ? 0 : 1f) + LargoVagon * .5f);
                Vector3 p = Punto(s, out Vector3 dir);
                Quaternion r = Quaternion.LookRotation(dir * sentido);
                if (inmediato) { vagones[k].SetPositionAndRotation(p, r); cuerpos[k].position = p; cuerpos[k].rotation = r; }
                else { cuerpos[k].MovePosition(p); cuerpos[k].MoveRotation(r); }
            }
        }

        void FixedUpdate()
        {
            if (!activo)
            {
                espera -= Time.fixedDeltaTime;
                if (espera <= 0)
                {
                    sentido = -sentido;
                    Salir(sentido > 0 ? -150f : total + 150f, sentido, 24f);
                }
                return;
            }
            cabeza += sentido * velocidad * Time.fixedDeltaTime;
            Colocar(false);
            float cola = cabeza - sentido * LargoVagon * vagones.Count;
            if ((sentido > 0 && cola > total + 200f) || (sentido < 0 && cola < -200f))
            {
                activo = false; EnCarrera = false;
                espera = Random.Range(35f, 70f);
                foreach (var v in vagones) v.gameObject.SetActive(false);
            }
        }

        void Plumas(Cruce c, Quaternion[] b, float bajada)
        {
            for (int i = 0; i < c.plumas.Count; i++)
                c.plumas[i].rotation = b[i] * Quaternion.Euler(-82f * (1f - bajada), 0, 0);
        }

        void Update()
        {
            if (via == null || Juego.Instancia == null) return;
            float dt = Time.deltaTime;
            parpadeo += dt;
            Vector3 jp = Juego.Instancia.jugador.transform.position;
            float cola = cabeza - sentido * LargoVagon * vagones.Count;
            int masCercano = -1; float distCercano = float.MaxValue;
            for (int i = 0; i < Mundo.cruces.Count; i++)
            {
                var c = Mundo.cruces[i];
                float sc = sCruce[i];
                bool peligro = activo && (sc - cabeza) * sentido < 170f && (sc - cola) * sentido > -25f;
                c.bajada = Mathf.MoveTowards(c.bajada, peligro ? 1f : 0f, dt * .8f);
                Plumas(c, basePlumas[i], c.bajada);
                bool luz = peligro && (parpadeo * 2.5f) % 2f < 1f;
                if (c.luces.Count >= 4)
                {
                    c.luces[0].gameObject.SetActive(luz); c.luces[1].gameObject.SetActive(peligro && !luz);
                    c.luces[2].gameObject.SetActive(luz); c.luces[3].gameObject.SetActive(peligro && !luz);
                }
                if (peligro)
                {
                    float dd = (c.pos - jp).magnitude;
                    if (dd < distCercano) { distCercano = dd; masCercano = i; }
                }
            }
            campana -= dt;
            if (masCercano >= 0 && campana <= 0 && distCercano < 120f)
            {
                campana = .5f;
                Sonidos.Reproducir3D("campana", Mundo.cruces[masCercano].pos, .8f);
            }

            // aviso si estás sobre la vía con el tren encima
            if (!activo) { cercaAnunciado = false; return; }
            float dv = Mundo.DistanciaVia(jp, out _, out _);
            float sj = S(jp);
            float delante = (sj - cabeza) * sentido;
            if (dv < 3.5f && delante > 0 && delante < 140f && jp.y < 2f)
            {
                aviso -= dt;
                if (aviso <= 0) { aviso = 2.5f; Sonidos.Reproducir("bocina_tren", 1f); Juego.Instancia.Notificar("¡TREN! ¡Sal de la vía!", new Color(1f, .3f, .2f)); }
                cercaAnunciado = true;
            }
            else if (cercaAnunciado && delante < -5f && dv < 14f && Juego.Instancia.jugador.estado != Jugador.Estado.Caido)
            {
                cercaAnunciado = false;
                Juego.Instancia.PorUnPelo();
            }
        }
    }
}
