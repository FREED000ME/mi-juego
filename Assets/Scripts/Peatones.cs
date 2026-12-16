using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>Peatón que camina por la banqueta, esquiva la bici (más si tocas el timbre) y se cae si lo atropellas.</summary>
    public class Peaton : MonoBehaviour
    {
        public PersonaVisual vis;
        public Actor actor;   // modelo de Meshy (si existe)
        CiudadDatos d;
        Arista arista; int desde; float s, lado, velocidad;
        float esquive, esquiveObjetivo, caido, fase;
        public bool Caido => caido > 0;

        public void Iniciar(CiudadDatos datos, Arista e, int nodoDesde, float fraccion, float ladoBanqueta)
        {
            d = datos; arista = e; desde = nodoDesde; lado = ladoBanqueta;
            s = e.largo * fraccion;
            velocidad = Random.Range(1.1f, 1.6f);
            fase = Random.value * 10f;
            Colocar(0);
        }

        public void Esquivar(Vector3 desdePos)
        {
            if (caido > 0) return;
            Vector3 der = Derecha();
            esquiveObjetivo = Vector3.Dot(transform.position - desdePos, der) >= 0 ? 1.4f : -1.4f;
        }

        public void Atropellar()
        {
            if (caido > 0) return;
            caido = 3.5f;
            Sonidos.Reproducir3D("ay", transform.position, 1f);
        }

        Vector3 Derecha()
        {
            Vector3 a = d.nodos[desde].pos, b = d.nodos[d.Otro(arista, desde)].pos;
            return Vector3.Cross(Vector3.up, (b - a).normalized);
        }

        void Colocar(float dt)
        {
            Vector3 a = d.nodos[desde].pos, b = d.nodos[d.Otro(arista, desde)].pos;
            Vector3 dir = (b - a).normalized;
            Vector3 der = Vector3.Cross(Vector3.up, dir);
            esquive = Mathf.MoveTowards(esquive, esquiveObjetivo, 4f * dt);
            Vector3 p = a + dir * s + der * (lado * (arista.ancho * .5f + 1.7f) + esquive) + Vector3.up * .13f;
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (caido > 0)
            {
                caido -= dt;
                Transform cuerpo = actor != null ? actor.transform : vis.raiz;
                cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, caido > .8f ? Quaternion.Euler(-85, 0, 0) : Quaternion.identity, 8f * dt);
                return;
            }
            esquiveObjetivo = Mathf.MoveTowards(esquiveObjetivo, 0, .5f * dt);
            s += velocidad * dt;
            if (s > arista.largo)
            {
                int nodo = d.Otro(arista, desde);
                var lista = d.nodos[nodo].aristas;
                Arista sig = arista;
                for (int k = 0; k < 5 && lista.Count > 1; k++)
                {
                    var e = d.aristas[lista[Random.Range(0, lista.Count)]];
                    if (e != arista) { sig = e; break; }
                }
                if (sig == arista) { desde = nodo; s = 0; lado = -lado; }
                else { arista = sig; desde = nodo; s = 0; }
            }
            Colocar(dt);
            if (actor != null) { actor.Hacer("caminar"); return; }
            fase += dt * velocidad * 3.2f;
            float a = Mathf.Sin(fase) * 28f;
            vis.piernaI.localRotation = Quaternion.Euler(a, 0, 0);
            vis.piernaD.localRotation = Quaternion.Euler(-a, 0, 0);
            vis.brazoI.localRotation = Quaternion.Euler(-a * .8f, 0, 0);
            vis.brazoD.localRotation = Quaternion.Euler(a * .8f, 0, 0);
        }
    }

    /// <summary>Perro guardián de un patio: si pasas cerca, te persigue. ¡Escápate!</summary>
    public class Perro : MonoBehaviour
    {
        public enum Modo { Guardia, Persigue, Regresa }
        public Modo modo = Modo.Guardia;
        public PerroVisual vis;
        public Actor actor;
        public Vector3 casa;
        public float tiempo;
        float espera, fase, ladrido, velocidad;
        Jugador j;

        void Update()
        {
            float dt = Time.deltaTime;
            if (Juego.Instancia == null) return;
            j = Juego.Instancia.jugador;
            if (espera > 0) espera -= dt;
            Vector3 p = transform.position;
            Vector3 jp = j.transform.position;
            float dist = Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(jp.x, 0, jp.z));
            switch (modo)
            {
                case Modo.Guardia:
                    velocidad = 0;
                    fase += dt * 2f;
                    if (actor != null) actor.Hacer("cola");
                    else vis.cola.localRotation = Quaternion.Euler(-140, Mathf.Sin(fase * 4f) * 30f, 0);
                    if (dist < 12f && j.Velocidad > 1.5f && espera <= 0 && j.estado != Jugador.Estado.Caido && jp.y < 2f)
                    {
                        modo = Modo.Persigue; tiempo = 0;
                        Juego.Instancia.EmpezoHuidaPerro(this);
                        Sonidos.Reproducir3D("ladrido", p, 1f);
                    }
                    else MirarHacia(jp, dt * 2f);
                    break;

                case Modo.Persigue:
                    tiempo += dt;
                    velocidad = Mathf.MoveTowards(velocidad, 10.3f, 9f * dt);
                    MoverHacia(jp, dt);
                    ladrido -= dt;
                    if (ladrido <= 0) { ladrido = Random.Range(.6f, 1.2f); Sonidos.Reproducir3D("ladrido", p, 1f); }
                    if (dist < 1.4f && j.estado != Jugador.Estado.Caido)
                    {
                        j.Frenar(.35f);
                        Juego.Instancia.FinHuidaPerro(this, false);
                        modo = Modo.Regresa; espera = 25f;
                    }
                    else if (dist > 32f || tiempo > 25f || jp.y > 2.5f)
                    {
                        Juego.Instancia.FinHuidaPerro(this, true);
                        modo = Modo.Regresa; espera = 25f;
                    }
                    break;

                case Modo.Regresa:
                    velocidad = 4f;
                    MoverHacia(casa, dt);
                    if (Vector3.Distance(transform.position, casa) < .6f) modo = Modo.Guardia;
                    break;
            }
            if (actor != null)
            {
                if (modo == Modo.Persigue) actor.Hacer("galopar");
                else if (modo == Modo.Regresa) actor.Hacer("trotar");
                return;
            }
            // patas
            fase += dt * velocidad * 2.2f;
            float a = velocidad > .1f ? Mathf.Sin(fase) * 40f : 0;
            vis.patas[0].localRotation = Quaternion.Euler(a, 0, 0);
            vis.patas[3].localRotation = Quaternion.Euler(a, 0, 0);
            vis.patas[1].localRotation = Quaternion.Euler(-a, 0, 0);
            vis.patas[2].localRotation = Quaternion.Euler(-a, 0, 0);
        }

        void MirarHacia(Vector3 obj, float k)
        {
            Vector3 d = obj - transform.position; d.y = 0;
            if (d.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), k);
        }

        void MoverHacia(Vector3 obj, float dt)
        {
            Vector3 d = obj - transform.position; d.y = 0;
            if (d.sqrMagnitude < .0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 8f * dt);
            Vector3 p = transform.position + transform.forward * velocidad * dt;
            p.y = .13f;
            transform.position = p;
        }
    }

    /// <summary>Administra peatones y perros cerca del jugador.</summary>
    public class Peatones : MonoBehaviour
    {
        public int maximo = 24;
        public static readonly List<Peaton> Lista = new List<Peaton>();
        readonly Dictionary<Lugar, Perro> perros = new Dictionary<Lugar, Perro>();
        CiudadDatos d;
        float timer;
        Lugar escuela;

        static readonly Color[] Ropa =
        {
            new Color(.85f, .2f, .2f), new Color(.2f, .4f, .85f), new Color(.95f, .8f, .2f), new Color(.25f, .7f, .4f), new Color(.9f, .9f, .9f),
            new Color(.15f, .15f, .17f), new Color(.6f, .3f, .7f), new Color(1f, .5f, .3f), new Color(.4f, .75f, .85f),
        };
        static readonly Color[] Pelaje = { new Color(.55f, .35f, .18f), new Color(.12f, .1f, .09f), new Color(.85f, .75f, .55f), new Color(.6f, .6f, .6f), new Color(.92f, .88f, .8f) };

        public void Iniciar(CiudadDatos datos)
        {
            d = datos;
            Lista.Clear();
            escuela = d.Primero("escuela");
        }

        void Update()
        {
            if (d == null || Juego.Instancia == null || Juego.Instancia.jugador == null) return;
            var jug = Juego.Instancia.jugador;
            Vector3 j = jug.transform.position;
            for (int i = Lista.Count - 1; i >= 0; i--)
            {
                var p = Lista[i];
                if (p == null) { Lista.RemoveAt(i); continue; }
                Vector3 rel = p.transform.position - j;
                float dist = rel.magnitude;
                if (dist > 170f) { Destroy(p.gameObject); Lista.RemoveAt(i); continue; }
                // interacción con la bici
                if (!p.Caido && jug.estado != Jugador.Estado.Caido)
                {
                    float v = Mathf.Abs(jug.Velocidad);
                    if (dist < 1.1f && v > 5f && Mathf.Abs(rel.y) < 1.5f)
                    {
                        p.Atropellar();
                        jug.Frenar(.5f);
                        Juego.Instancia.Atropello();
                    }
                    else if (dist < 6f && v > 3f && Vector3.Dot(rel, jug.AdelantePlano) > 0) p.Esquivar(j);
                }
            }
            timer -= Time.deltaTime;
            if (timer <= 0 && Lista.Count < maximo)
            {
                timer = .4f;
                AparecerPeaton(j);
            }

            // perros de los patios cercanos
            foreach (var l in d.lugares)
            {
                if (l.tipo != "patio") continue;
                float dist = (l.pos - j).magnitude;
                perros.TryGetValue(l, out Perro pr);
                if (pr == null && dist < 140f)
                {
                    var go = new GameObject("Perro");
                    go.transform.SetParent(transform, false);
                    go.transform.position = l.pos + Vector3.up * .13f;
                    pr = go.AddComponent<Perro>();
                    float esc = Random.Range(.8f, 1.25f);
                    if (ModelosForja.Tiene("perro-calle"))
                        pr.actor = Actor.Crear("perro-calle", go.transform, .55f * esc, Color.HSVToRGB(Random.Range(.05f, .12f), Random.Range(0f, .4f), Random.Range(.7f, 1f)), Color.white, true);
                    else pr.vis = Modelos.Perro(Pelaje[Mathf.Abs(l.id.GetHashCode()) % Pelaje.Length], esc, go.transform);
                    pr.casa = go.transform.position;
                    perros[l] = pr;
                }
                else if (pr != null && dist > 200f && pr.modo != Perro.Modo.Persigue)
                {
                    Destroy(pr.gameObject);
                    perros[l] = null;
                }
            }
        }

        void AparecerPeaton(Vector3 j)
        {
            for (int intento = 0; intento < 6; intento++)
            {
                var e = d.aristas[Random.Range(0, d.aristas.Count)];
                if (e.ancho < 9f) continue;
                float f = Random.Range(.15f, .85f);
                Vector3 p = Vector3.Lerp(d.PosA(e), d.PosB(e), f);
                float dist = (p - j).magnitude;
                if (dist < 30f || dist > 140f) continue;
                var go = new GameObject("Peaton");
                go.transform.SetParent(transform, false);
                var pe = go.AddComponent<Peaton>();
                string[] humanos = { "clienta", "senor-mayor", "oficinista", "maestra" };
                string h = humanos[Random.Range(0, humanos.Length)];
                // solo personas de Meshy si hay alguna: la misma persona con otra ropa y otra piel
                if (!ModelosForja.Tiene(h)) foreach (var alt in humanos) if (ModelosForja.Tiene(alt)) { h = alt; break; }
                if (ModelosForja.Tiene(h))
                {
                    pe.actor = Actor.Crear(h, go.transform, Random.Range(1.6f, 1.82f), Color.white, Color.white);
                    if (pe.actor.esMeshy) ModelosForja.VariarAlAzar(pe.actor.gameObject);
                    pe.Iniciar(d, e, Random.value < .5f ? e.a : e.b, f, Random.value < .5f ? -1f : 1f);
                    Lista.Add(pe);
                    return;
                }
                bool nino = escuela != null && (escuela.pos - p).magnitude < 120f && Random.value < .5f;
                pe.vis = Modelos.Persona(Ropa[Random.Range(0, Ropa.Length)], Ropa[Random.Range(0, Ropa.Length)] * .6f,
                    Catalogo.TonosPiel[Random.Range(0, Catalogo.TonosPiel.Length)], new Color(.1f, .07f, .05f) * Random.Range(1f, 4f),
                    nino ? .68f : Random.Range(.92f, 1.08f), go.transform);
                pe.Iniciar(d, e, Random.value < .5f ? e.a : e.b, f, Random.value < .5f ? -1f : 1f);
                Lista.Add(pe);
                return;
            }
        }

        public void Timbre(Vector3 desde, Vector3 adelante)
        {
            foreach (var p in Lista)
            {
                if (p == null) continue;
                Vector3 rel = p.transform.position - desde;
                if (rel.magnitude < 16f && Vector3.Dot(rel, adelante) > 0) p.Esquivar(desde);
            }
        }
    }
}
