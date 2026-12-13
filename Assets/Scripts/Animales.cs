using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Fauna urbana: palomas en plazas, parques y banquetas (vuelan cuando pasas cerca) y gatos que pasean
    /// y huyen de la bici. Usan los modelos de Meshy si existen («paloma», «gato»).
    /// </summary>
    public class Animales : MonoBehaviour
    {
        class Paloma { public Transform t; public Actor actor; public Vector3 casa; public bool volando; public Vector3 vel; public float picoteo; }
        class Gato { public Transform t; public Actor actor; public Vector3 destino; public float espera; public bool huyendo; }

        readonly List<Paloma> palomas = new List<Paloma>();
        readonly List<Gato> gatos = new List<Gato>();
        CiudadDatos d;
        float timer;

        public void Iniciar(CiudadDatos datos) { d = datos; }

        void Update()
        {
            if (d == null || Juego.Instancia == null) return;
            var j = Juego.Instancia.jugador;
            Vector3 jp = j.transform.position;
            float dt = Time.deltaTime;
            timer -= dt;
            if (timer <= 0)
            {
                timer = 1.5f;
                if (palomas.Count < 18) Bandada(jp);
                if (gatos.Count < 4) NuevoGato(jp);
            }

            for (int i = palomas.Count - 1; i >= 0; i--)
            {
                var p = palomas[i];
                if (p.t == null) { palomas.RemoveAt(i); continue; }
                float dist = (p.t.position - jp).magnitude;
                if (dist > 160f) { Destroy(p.t.gameObject); palomas.RemoveAt(i); continue; }
                if (!p.volando && dist < 7f && Mathf.Abs(j.Velocidad) > 1f)
                {
                    p.volando = true;
                    Vector3 lejos = (p.t.position - jp); lejos.y = 0;
                    p.vel = lejos.normalized * Random.Range(4f, 7f) + Vector3.up * Random.Range(3f, 5f);
                    p.actor?.Hacer("volar");
                }
                if (p.volando)
                {
                    p.vel += Vector3.up * .5f * dt;
                    p.t.position += p.vel * dt;
                    p.t.rotation = Quaternion.LookRotation(new Vector3(p.vel.x, 0, p.vel.z) + Vector3.forward * .001f);
                    if (p.t.position.y > 40f) { Destroy(p.t.gameObject); palomas.RemoveAt(i); }
                }
                else
                {
                    p.picoteo -= dt;
                    if (p.picoteo <= 0)
                    {
                        p.picoteo = Random.Range(.6f, 2f);
                        Vector3 dst = p.casa + new Vector3(Random.Range(-1.5f, 1.5f), 0, Random.Range(-1.5f, 1.5f));
                        Vector3 dd = dst - p.t.position; dd.y = 0;
                        if (dd.sqrMagnitude > .01f) p.t.rotation = Quaternion.LookRotation(dd);
                    }
                    p.t.position += p.t.forward * .25f * dt;
                    // cabeceo al picotear si es la paloma hecha por código
                    if (p.actor == null) p.t.GetChild(0).localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(Time.time * 7f + i)) * 35f, 0, 0);
                }
            }

            for (int i = gatos.Count - 1; i >= 0; i--)
            {
                var g = gatos[i];
                if (g.t == null) { gatos.RemoveAt(i); continue; }
                Vector3 rel = g.t.position - jp;
                if (rel.magnitude > 170f) { Destroy(g.t.gameObject); gatos.RemoveAt(i); continue; }
                if (!g.huyendo && rel.magnitude < 9f && Mathf.Abs(j.Velocidad) > 2f)
                {
                    g.huyendo = true; rel.y = 0;
                    g.destino = g.t.position + rel.normalized * 18f;
                    g.actor?.Hacer("galopar");
                }
                Vector3 dd = g.destino - g.t.position; dd.y = 0;
                float vel = g.huyendo ? 7.5f : 1.1f;
                if (dd.magnitude < .5f)
                {
                    g.huyendo = false;
                    g.espera -= dt;
                    g.actor?.Hacer("sentado");
                    if (g.espera <= 0) { g.espera = Random.Range(2f, 6f); g.destino = g.t.position + new Vector3(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f)); g.actor?.Hacer("caminar"); }
                }
                else
                {
                    g.t.rotation = Quaternion.Slerp(g.t.rotation, Quaternion.LookRotation(dd), 8f * dt);
                    g.t.position += g.t.forward * vel * dt;
                }
            }
        }

        Vector3? PuntoCerca(Vector3 jp, float min, float max)
        {
            for (int k = 0; k < 8; k++)
            {
                var l = d.lugares[Random.Range(0, d.lugares.Count)];
                bool bueno = l.tipo == "plaza" || l.tipo == "parque" || l.tipo == "restaurante" || l.tipo == "agua" || l.tipo == "cliente";
                if (!bueno) continue;
                float dist = (l.pos - jp).magnitude;
                if (dist > min && dist < max) return l.pos + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f));
            }
            return null;
        }

        void Bandada(Vector3 jp)
        {
            var c = PuntoCerca(jp, 35f, 120f);
            if (!c.HasValue) return;
            int n = Random.Range(3, 7);
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Paloma");
                go.transform.SetParent(transform, false);
                go.transform.position = c.Value + new Vector3(Random.Range(-2f, 2f), .13f, Random.Range(-2f, 2f));
                go.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
                Actor actor = null;
                if (ModelosForja.Tiene("paloma")) { actor = Actor.Crear("paloma", go.transform, .3f, Color.white, Color.gray); actor.Hacer("quieto"); }
                else
                {
                    var m = new Malla();
                    Color gris = new Color(.55f, .57f, .62f);
                    m.Esfera(Matrix4x4.TRS(new Vector3(0, .14f, 0), Quaternion.identity, new Vector3(.16f, .15f, .26f)), gris, 6);
                    m.Esfera(Matrix4x4.TRS(new Vector3(0, .25f, .1f), Quaternion.identity, new Vector3(.09f, .09f, .1f)), new Color(.35f, .45f, .45f), 6);
                    m.Caja(new Vector3(0, .24f, .16f), new Vector3(.02f, .02f, .04f), new Color(.2f, .2f, .2f));
                    var cuerpo = new GameObject("Cuerpo").transform;
                    cuerpo.SetParent(go.transform, false);
                    m.Objeto("Malla", cuerpo, Mundo.matCiudad);
                }
                palomas.Add(new Paloma { t = go.transform, actor = actor, casa = go.transform.position, picoteo = Random.value });
            }
        }

        void NuevoGato(Vector3 jp)
        {
            var c = PuntoCerca(jp, 40f, 130f);
            if (!c.HasValue) return;
            var go = new GameObject("Gato");
            go.transform.SetParent(transform, false);
            go.transform.position = c.Value + Vector3.up * .13f;
            Actor actor;
            Color pelo = Random.value < .5f ? new Color(.85f, .5f, .2f) : new Color(.15f, .15f, .15f);
            if (ModelosForja.Tiene("gato")) actor = Actor.Crear("gato", go.transform, .3f, Color.white, pelo, true);
            else actor = Actor.Crear(null, go.transform, .45f, Color.white, pelo, true);
            actor.Hacer("caminar");
            gatos.Add(new Gato { t = go.transform, actor = actor, destino = go.transform.position + new Vector3(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f)) });
        }
    }
}
