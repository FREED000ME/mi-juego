using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Auto del tráfico. Circula por su carril (un carril por sentido), dobla en los cruces con curvas
    /// suaves, frena ante autos y ante la bici. Los de emergencia llevan sirena; algunos se enojan y
    /// te persiguen; la patrulla te persigue si te buscan.
    /// </summary>
    public class Vehiculo : MonoBehaviour
    {
        public string tipo;
        public VehiculoVisual vis;
        public bool emergencia, Persiguiendo, retirar;
        public float crucero = 11f;
        public float Velocidad => velocidad;
        public float tiempoPersecucion;

        Rigidbody rb;
        CiudadDatos d;
        Arista arista; int desde;
        bool curva;
        Vector3 p0, p1, ctrl;
        float s, largo, velocidad;
        Arista siguiente; int siguienteDesde;
        float tiempoDetenido, fantasma, sirenaT, claxonT;
        Vector3 rumbo;
        Jugador objetivo;

        public void Iniciar(CiudadDatos datos, Arista e, int nodoDesde, float fraccion)
        {
            d = datos;
            rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, vis.alto * .5f + .1f, 0);
            bc.size = new Vector3(vis.ancho, vis.alto - .1f, vis.largo);
            arista = e; desde = nodoDesde;
            Recta(out p0, out p1);
            curva = false;
            largo = Vector3.Distance(p0, p1);
            s = largo * fraccion;
            velocidad = crucero * .6f;
            ElegirSiguiente();
            Colocar(true);
        }

        float Off(Arista e) => e.ancho * .22f;

        void Recta(out Vector3 a, out Vector3 b)
        {
            Vector3 pa = d.nodos[desde].pos, pb = d.nodos[d.Otro(arista, desde)].pos;
            Vector3 dir = (pb - pa).normalized;
            Vector3 der = Vector3.Cross(Vector3.up, dir);
            float margen = Mathf.Min(arista.ancho * .5f + 2f, arista.largo * .3f);
            a = pa + dir * margen + der * Off(arista);
            b = pb - dir * margen + der * Off(arista);
        }

        void ElegirSiguiente()
        {
            int nodo = d.Otro(arista, desde);
            var lista = d.nodos[nodo].aristas;
            siguiente = arista;
            if (lista.Count > 1)
            {
                for (int k = 0; k < 6; k++)
                {
                    var e = d.aristas[lista[Random.Range(0, lista.Count)]];
                    if (e != arista && e.ancho >= 6f) { siguiente = e; break; }
                }
            }
            siguienteDesde = nodo;
        }

        void Avanzar()
        {
            if (!curva)
            {
                // de la recta a la curva del cruce
                int nodo = d.Otro(arista, desde);
                Vector3 pn = d.nodos[nodo].pos;
                Vector3 dir1 = (pn - d.nodos[desde].pos).normalized;
                Vector3 der1 = Vector3.Cross(Vector3.up, dir1);
                Vector3 dir2 = (d.nodos[d.Otro(siguiente, nodo)].pos - pn).normalized;
                if (siguiente == arista) dir2 = -dir1;
                Vector3 der2 = Vector3.Cross(Vector3.up, dir2);
                float off = (Off(arista) + Off(siguiente)) * .5f;
                float dot = Vector3.Dot(der1, der2);
                ctrl = dot < -.9f ? pn + der1 * off + dir1 * off * 2f : pn + (der1 + der2) * off / (1f + dot);
                Vector3 inicio = p1;
                arista = siguiente; desde = siguienteDesde;
                Recta(out Vector3 a, out Vector3 b);
                p0 = inicio; p1 = a;
                curva = true;
                largo = 0;
                Vector3 prev = p0;
                for (int i = 1; i <= 6; i++) { Vector3 q = Bez(i / 6f); largo += Vector3.Distance(prev, q); prev = q; }
                largo = Mathf.Max(largo, .5f);
            }
            else
            {
                curva = false;
                Recta(out p0, out p1);
                largo = Mathf.Max(Vector3.Distance(p0, p1), .5f);
                ElegirSiguiente();
            }
        }

        Vector3 Bez(float t) { float u = 1 - t; return u * u * p0 + 2 * u * t * ctrl + t * t * p1; }

        void Colocar(bool inmediato = false)
        {
            float t = Mathf.Clamp01(s / largo);
            Vector3 pos, tan;
            if (curva) { pos = Bez(t); tan = 2 * (1 - t) * (ctrl - p0) + 2 * t * (p1 - ctrl); }
            else { pos = Vector3.Lerp(p0, p1, t); tan = p1 - p0; }
            tan.y = 0;
            if (tan.sqrMagnitude < 1e-4f) tan = transform.forward;
            rumbo = tan.normalized;
            if (inmediato)
            {
                transform.SetPositionAndRotation(pos, Quaternion.LookRotation(rumbo));
                rb.position = pos; rb.rotation = transform.rotation;
                return;
            }
            rb.MovePosition(pos);
            rb.MoveRotation(Quaternion.LookRotation(rumbo));
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (Persiguiendo) { PasoPersecucion(dt); return; }

            float objetivoV = curva ? 6.5f : crucero;
            if (!curva && largo - s < 14f) objetivoV = Mathf.Min(objetivoV, 8f);
            if (fantasma > 0) fantasma -= dt;
            else objetivoV = Mathf.Min(objetivoV, Libre());
            velocidad = Mathf.MoveTowards(velocidad, objetivoV, (objetivoV < velocidad ? 9f : 3f) * dt);
            if (velocidad < .3f) { tiempoDetenido += dt; if (tiempoDetenido > 6f) { fantasma = 2.5f; tiempoDetenido = 0; } }
            else tiempoDetenido = 0;
            s += velocidad * dt;
            int guardia = 0;
            while (s >= largo && guardia++ < 4) { s -= largo; Avanzar(); }
            Colocar();
        }

        /// <summary>Velocidad máxima segura según lo que hay delante.</summary>
        float Libre()
        {
            float lim = 99f;
            Vector3 pos = rb.position;
            Vector3 der = Vector3.Cross(Vector3.up, rumbo);
            foreach (var o in Trafico.Autos)
            {
                if (o == this || o == null) continue;
                Vector3 rel = o.transform.position - pos;
                float adel = Vector3.Dot(rel, rumbo);
                if (adel <= 0 || adel > 18f) continue;
                if (Mathf.Abs(Vector3.Dot(rel, der)) > 2.3f) continue;
                lim = Mathf.Min(lim, Mathf.Max(0, (adel - (vis.largo + o.vis.largo) * .5f - 2f) * 1.3f));
            }
            var j = Juego.Instancia != null ? Juego.Instancia.jugador : null;
            if (j != null)
            {
                Vector3 rel = j.transform.position - pos;
                float adel = Vector3.Dot(rel, rumbo);
                float alcance = Juego.Instancia.Visibilidad;
                if (adel > 0 && adel < alcance && Mathf.Abs(Vector3.Dot(rel, der)) < 2.4f)
                {
                    lim = Mathf.Min(lim, Mathf.Max(0, (adel - vis.largo * .5f - 2.5f) * 1.1f));
                    if (adel < 9f && claxonT <= 0 && velocidad > 3f) { claxonT = 4f; Sonidos.Reproducir3D("claxon", transform.position, .7f); }
                }
            }
            claxonT -= Time.fixedDeltaTime;
            return lim;
        }

        // ---------------------------------------------------------- persecución

        public void Perseguir(Jugador j)
        {
            Persiguiendo = true;
            objetivo = j;
            tiempoPersecucion = 0;
            crucero = tipo == "policia" ? 16.5f : 14.5f;
        }

        void PasoPersecucion(float dt)
        {
            tiempoPersecucion += dt;
            if (objetivo == null) { Persiguiendo = false; retirar = true; return; }
            Vector3 pos = rb.position;
            Vector3 hacia = objetivo.transform.position - pos; hacia.y = 0;
            float dist = hacia.magnitude;
            Vector3 deseado = dist > .1f ? hacia / dist : rumbo;

            // evitar edificios
            Vector3 frente = pos + Vector3.up * 1f + rumbo * (vis.largo * .5f + .3f);
            bool bloqueado = Physics.Raycast(frente, rumbo, out RaycastHit h, 9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                             && h.collider.GetComponentInParent<Jugador>() == null && h.collider.GetComponentInParent<Vehiculo>() == null;
            if (bloqueado)
            {
                Vector3 izq = Quaternion.Euler(0, -40, 0) * rumbo, der = Quaternion.Euler(0, 40, 0) * rumbo;
                float li = Physics.Raycast(frente, izq, out RaycastHit hi, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hi.distance : 14f;
                float ld = Physics.Raycast(frente, der, out RaycastHit hd, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hd.distance : 14f;
                deseado = li > ld ? izq : der;
            }
            float giro = Vector3.SignedAngle(rumbo, deseado, Vector3.up);
            rumbo = Quaternion.Euler(0, Mathf.Clamp(giro, -95f * dt, 95f * dt), 0) * rumbo;
            float v = bloqueado && h.distance < 3f ? 2f : crucero;
            if (Mathf.Abs(giro) > 60) v = Mathf.Min(v, 7f);
            velocidad = Mathf.MoveTowards(velocidad, v, 6f * dt);
            Vector3 nueva = pos + rumbo * velocidad * dt;
            nueva.y = 0;
            rb.MovePosition(nueva);
            rb.MoveRotation(Quaternion.LookRotation(rumbo));
            if (tiempoPersecucion > 35f || dist > 140f)
            {
                Persiguiendo = false; retirar = true;
                Juego.Instancia?.FinPersecucion(this, true);
            }
        }

        public void Golpeado(Jugador j)
        {
            if (Persiguiendo) { Persiguiendo = false; retirar = true; Juego.Instancia?.FinPersecucion(this, false); return; }
            Juego.Instancia?.ChoqueConAuto(this);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float giroRueda = velocidad / Mathf.Max(.2f, vis.radioRueda) * Mathf.Rad2Deg * dt;
            foreach (var r in vis.ruedas) r.Rotate(giroRueda, 0, 0, Space.Self);
            if (vis.sirenaA.Count > 0 && (emergencia || Persiguiendo))
            {
                sirenaT += dt;
                bool a = (sirenaT * 4f) % 2f < 1f;
                foreach (var g in vis.sirenaA) g.SetActive(a);
                foreach (var g in vis.sirenaB) g.SetActive(!a);
            }
            else if (vis.sirenaA.Count > 0)
            {
                foreach (var g in vis.sirenaA) g.SetActive(false);
                foreach (var g in vis.sirenaB) g.SetActive(false);
            }
        }
    }

    /// <summary>Administra los autos alrededor del jugador: aparecen, desaparecen, emergencias y persecuciones.</summary>
    public class Trafico : MonoBehaviour
    {
        public static readonly List<Vehiculo> Autos = new List<Vehiculo>();
        public int maximo = 18;
        CiudadDatos d;
        float timerAparecer, timerEmergencia = 25f, timerEscolar = 3f;

        static readonly string[] Tipos = { "sedan", "sedan", "suv", "suv", "compacto", "compacto", "pickup", "deportivo", "taxi" };
        static readonly Color[] Colores =
        {
            new Color(.93f, .93f, .9f), new Color(.22f, .23f, .25f), new Color(.35f, .45f, .38f), new Color(.75f, .68f, .55f),
            new Color(.12f, .18f, .35f), new Color(.7f, .1f, .12f), new Color(.68f, .7f, .72f), new Color(.1f, .5f, .55f),
            new Color(.9f, .45f, .15f), new Color(.05f, .05f, .06f),
        };

        public void Iniciar(CiudadDatos datos) { d = datos; Autos.Clear(); }

        Vector3 Jug => Juego.Instancia.jugador.transform.position;

        void Update()
        {
            if (d == null || Juego.Instancia == null || Juego.Instancia.jugador == null) return;
            Vector3 j = Jug;
            for (int i = Autos.Count - 1; i >= 0; i--)
            {
                var a = Autos[i];
                if (a == null) { Autos.RemoveAt(i); continue; }
                float dist = (a.transform.position - j).magnitude;
                if ((!a.Persiguiendo && dist > 270f) || (a.retirar && dist > 70f) || dist > 400f)
                {
                    Destroy(a.gameObject);
                    Autos.RemoveAt(i);
                }
            }
            timerAparecer -= Time.deltaTime;
            if (timerAparecer <= 0 && Autos.Count < maximo)
            {
                timerAparecer = .35f;
                Aparecer(Tipos[Random.Range(0, Tipos.Length)], Colores[Random.Range(0, Colores.Length)], 60f, 230f, false);
            }
            timerEmergencia -= Time.deltaTime;
            if (timerEmergencia <= 0)
            {
                timerEmergencia = Random.Range(35f, 75f) * (Juego.Instancia.HoraPico ? .5f : 1f);
                string t = new[] { "ambulancia", "bomberos", "policia" }[Random.Range(0, 3)];
                Color c = t == "bomberos" ? new Color(.8f, .1f, .08f) : (t == "policia" ? new Color(.95f, .95f, .97f) : Color.white);
                var v = Aparecer(t, c, 90f, 200f, true);
                if (v != null) { v.emergencia = true; v.crucero = 16f; }
            }
            timerEscolar -= Time.deltaTime;
            if (timerEscolar <= 0)
            {
                timerEscolar = 20f;
                bool hay = false;
                foreach (var a in Autos) if (a != null && a.tipo == "escolar") hay = true;
                if (!hay) { var v = Aparecer("escolar", new Color(1f, .78f, .05f), 70f, 200f, true); if (v != null) v.crucero = 8.5f; }
            }
            // patrulla si te buscan
            if (Juego.Instancia.Buscado > 0)
            {
                bool hayPatrulla = false;
                foreach (var a in Autos) if (a != null && a.Persiguiendo && a.tipo == "policia") hayPatrulla = true;
                if (!hayPatrulla && Random.value < Time.deltaTime * .5f)
                {
                    var v = Aparecer("policia", new Color(.95f, .95f, .97f), 70f, 130f, true);
                    if (v != null) { v.Perseguir(Juego.Instancia.jugador); Juego.Instancia.EmpezoPersecucion(v); }
                }
            }
        }

        public Vehiculo Aparecer(string tipo, Color color, float min, float max, bool forzar)
        {
            Vector3 j = Jug;
            for (int intento = 0; intento < (forzar ? 40 : 8); intento++)
            {
                var e = d.aristas[Random.Range(0, d.aristas.Count)];
                if (e.ancho < 9f || e.largo < 20f) continue;
                float f = Random.Range(.2f, .8f);
                Vector3 p = Vector3.Lerp(d.PosA(e), d.PosB(e), f);
                float dist = (p - j).magnitude;
                if (dist < min || dist > max) continue;
                bool ocupado = false;
                foreach (var a in Autos) if (a != null && (a.transform.position - p).sqrMagnitude < 20f * 20f) { ocupado = true; break; }
                if (ocupado) continue;
                var go = new GameObject("Auto_" + tipo);
                go.transform.SetParent(transform, false);
                var v = go.AddComponent<Vehiculo>();
                v.tipo = tipo;
                v.vis = Modelos.Vehiculo(tipo, color, go.transform);
                Sombras.Agregar(go);
                v.crucero = Random.Range(9.5f, 13.5f);
                v.Iniciar(d, e, Random.value < .5f ? e.a : e.b, f);
                Autos.Add(v);
                return v;
            }
            return null;
        }

        /// <summary>Hace que el auto más cercano detrás del jugador (o uno nuevo) lo persiga.</summary>
        public Vehiculo PersecucionForzada(string tipo)
        {
            var v = Aparecer(tipo, new Color(.12f, .12f, .14f), 45f, 110f, true);
            if (v != null) { v.Perseguir(Juego.Instancia.jugador); Juego.Instancia.EmpezoPersecucion(v); }
            return v;
        }
    }
}
