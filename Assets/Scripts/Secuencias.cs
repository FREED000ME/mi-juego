using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Escenas animadas a pie: estacionar la bici, entrar al restaurante, salir con el pedido, revisarlo en el
    /// celular, guardarlo en la mochila, entregarlo a la persona, rellenar la botella, la comida que se cae,
    /// curarse en el hospital y comerse el pedido. Se pueden saltar tocando la pantalla.
    /// </summary>
    public class Secuencias : MonoBehaviour
    {
        public bool Activa { get; private set; }
        public string texto = "";
        public string telefono;       // texto que muestra el celular en pantalla (o null)
        public float fundido;         // 0..1 pantalla en negro
        bool saltar;
        Juego juego;
        readonly List<GameObject> temporales = new List<GameObject>();

        static readonly string[] Clientes = { "clienta", "senor-mayor", "oficinista", "maestra" };
        static readonly Color[] RopaProc = { new Color(.2f, .6f, .6f), new Color(.75f, .65f, .45f), new Color(.5f, .65f, .9f), new Color(.95f, .75f, .2f) };

        public void Iniciar(Juego j) { juego = j; }
        public void Saltar() { if (Activa) saltar = true; }

        // ------------------------------------------------------------------ utilidades

        IEnumerator Esperar(float s)
        {
            float t = 0;
            while (t < s && !saltar) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator Caminar(Actor a, Vector3 destino, float vel = 1.6f, string accion = "caminar")
        {
            if (a == null) yield break;
            a.Hacer(accion);
            destino.y = a.transform.position.y;
            while (!saltar)
            {
                Vector3 d = destino - a.transform.position; d.y = 0;
                if (d.magnitude < .2f) break;
                a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(d), 8f * Time.deltaTime);
                a.transform.position += d.normalized * Mathf.Min(d.magnitude, vel * Time.deltaTime);
                yield return null;
            }
            if (saltar) a.transform.position = destino;
            a.Hacer("quieto");
        }

        void Mirar(Actor a, Vector3 hacia)
        {
            Vector3 d = hacia - a.transform.position; d.y = 0;
            if (d.sqrMagnitude > .01f) a.transform.rotation = Quaternion.LookRotation(d);
        }

        IEnumerator Mover(Transform t, Vector3 destino, float dur, float escalaFinal = -1f)
        {
            if (t == null) yield break;
            Vector3 ini = t.position; Vector3 escIni = t.localScale;
            float k = 0;
            while (k < 1f && !saltar)
            {
                k += Time.deltaTime / dur;
                t.position = Vector3.Lerp(ini, destino, Mathf.SmoothStep(0, 1, k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .15f;
                if (escalaFinal >= 0) t.localScale = Vector3.Lerp(escIni, escIni * escalaFinal, k);
                yield return null;
            }
            t.position = destino;
        }

        Actor Repartidor()
        {
            var a = Actor.Crear("repartidor", null, 1.75f, Color.white, juego.AtuendoActual().playera);
            if (a.esMeshy) Jinete.AplicarAtuendo(a.gameObject, juego.AtuendoActual());
            temporales.Add(a.gameObject);
            return a;
        }

        Actor Cliente(Lugar l)
        {
            int i = Mathf.Abs((l.id ?? "x").GetHashCode()) % Clientes.Length;
            if (l.tipo == "escuela") i = 3;
            else if (l.nombre != null && (l.nombre.Contains("Oficina") || l.nombre.Contains("Edificio"))) i = 2;
            var a = Actor.Crear(Clientes[i], null, i == 1 ? 1.68f : 1.7f, Color.white, RopaProc[i]);
            if (a.esMeshy) ModelosForja.VariarAlAzar(a.gameObject);
            temporales.Add(a.gameObject);
            return a;
        }

        GameObject Objeto(string modelo, float medida, Color procColor, Vector3 procTam)
        {
            var go = ModelosForja.Objeto(modelo, null, medida, false, Color.white);
            if (go == null)
            {
                var m = new Malla();
                m.Caja(new Vector3(0, procTam.y * .5f, 0), procTam, procColor);
                go = m.Objeto(modelo, null, Mundo.matCiudad);
            }
            temporales.Add(go);
            return go;
        }

        GameObject Bolsa() => Objeto("bolsa-comida", .38f, new Color(.62f, .45f, .28f), new Vector3(.3f, .36f, .18f));
        GameObject Celular() => Objeto("celular", .16f, new Color(.05f, .05f, .06f), new Vector3(.08f, .16f, .01f));
        GameObject Botella() => Objeto("botella", .24f, new Color(.4f, .75f, 1f), new Vector3(.08f, .24f, .08f));

        Vector3 LadoBici(float lado = 1f)
        {
            var j = juego.jugador.transform;
            return j.position + j.right * (.9f * lado) + j.forward * .2f;
        }

        void Empezar(Vector3 foco)
        {
            Activa = true; saltar = false; texto = ""; telefono = null; fundido = 0;
            juego.jugador.Estacionar(true);
            juego.camara.Cine(foco);
        }

        void Terminar()
        {
            foreach (var g in temporales) if (g != null) Destroy(g);
            temporales.Clear();
            juego.jugador.Estacionar(false);
            juego.camara.cine = false;
            texto = ""; telefono = null; fundido = 0;
            Activa = false; saltar = false;
        }

        Vector3 Suelo(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out RaycastHit h, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return h.point;
            return p;
        }

        // ------------------------------------------------------------------ recoger el pedido

        public void Recoger(Lugar l, System.Action fin) => StartCoroutine(CRecoger(l, fin));

        IEnumerator CRecoger(Lugar l, System.Action fin)
        {
            Empezar(l.pos + Vector3.up);
            var rep = Repartidor();
            rep.transform.position = Suelo(LadoBici());
            Mirar(rep, l.pos);
            texto = "Estacionas la bici…";
            yield return Esperar(.6f);
            Vector3 puerta = Suelo(l.pos - l.frente * .3f);
            texto = "Entras a " + l.nombre;
            yield return Caminar(rep, puerta);
            yield return Caminar(rep, puerta - l.frente * 1.6f, 1.2f);
            rep.gameObject.SetActive(false);
            texto = "Esperando el pedido…";
            yield return Esperar(1.6f);
            rep.gameObject.SetActive(true);
            rep.transform.position = puerta - l.frente * .8f;
            var bolsa = Bolsa();
            rep.Sostener(bolsa.transform);
            texto = "¡Listo! Sales con el pedido";
            yield return Caminar(rep, puerta + l.frente * 1.2f);
            Mirar(rep, Camera.main.transform.position);
            var cel = Celular();
            rep.Sostener(cel.transform, true);
            rep.Hacer("celular");
            texto = "Verificando el pedido en el celular…";
            telefono = "Pedido #" + Random.Range(1000, 9999) + "\n" + l.nombre + "\n\n✓ Productos completos\n✓ Bien cerrado";
            yield return Esperar(2f);
            telefono = null;
            cel.SetActive(false);
            texto = "Lo guardas en la mochila térmica";
            rep.Hacer("dar");
            bolsa.transform.SetParent(null, true);
            yield return Mover(bolsa.transform, rep.espalda.position - rep.transform.forward * .25f, .7f, .2f);
            bolsa.SetActive(false);
            Sonidos.Reproducir("click", .8f);
            yield return Caminar(rep, LadoBici());
            texto = "";
            Terminar();
            fin?.Invoke();
        }

        // ------------------------------------------------------------------ entregar

        public void Entregar(Lugar l, System.Action fin) => StartCoroutine(CEntregar(l, fin));

        IEnumerator CEntregar(Lugar l, System.Action fin)
        {
            Vector3 punto = l.PuntoEntrega;
            Empezar(punto + Vector3.up);
            var rep = Repartidor();
            rep.transform.position = Suelo(LadoBici());
            var cli = Cliente(l);
            Vector3 dentro = l.tieneEntrega ? -(Camera.main.transform.position - punto).normalized : -l.frente;
            dentro.y = 0; dentro.Normalize();
            cli.transform.position = Suelo(punto + dentro * 1.2f);
            Mirar(cli, rep.transform.position);
            cli.Hacer("quieto");
            texto = "Llegaste con " + (l.nombre ?? "el cliente");
            yield return Caminar(rep, cli.transform.position - dentro * 1.1f);
            Mirar(rep, cli.transform.position);
            cli.Hacer("saludar");
            texto = "Sacas el pedido de la mochila…";
            var bolsa = Bolsa();
            bolsa.transform.position = rep.espalda.position - rep.transform.forward * .25f;
            bolsa.transform.localScale *= .2f;
            yield return Mover(bolsa.transform, rep.manoDer.position, .6f, 5f);
            rep.Sostener(bolsa.transform);
            rep.Hacer("dar");
            texto = "Entregas el pedido";
            yield return Esperar(.5f);
            bolsa.transform.SetParent(null, true);
            yield return Mover(bolsa.transform, cli.manoDer.position, .5f);
            cli.Sostener(bolsa.transform);
            cli.Hacer("aplaudir");
            rep.Hacer("saludar");
            texto = "«¡Muchas gracias!»";
            Sonidos.Reproducir("moneda", .8f);
            yield return Esperar(1.4f);
            yield return Caminar(rep, LadoBici());
            Terminar();
            fin?.Invoke();
        }

        // ------------------------------------------------------------------ rellenar agua

        public void Agua(Lugar l, System.Action fin) => StartCoroutine(CAgua(l, fin));

        IEnumerator CAgua(Lugar l, System.Action fin)
        {
            Empezar(l.pos + Vector3.up);
            var rep = Repartidor();
            rep.transform.position = Suelo(LadoBici());
            var bot = Botella();
            rep.Sostener(bot.transform);
            texto = "Vas a la estación de agua";
            yield return Caminar(rep, Suelo(l.pos + l.frente * .9f));
            Mirar(rep, l.pos);
            rep.Hacer("dar");
            texto = "Rellenando la botella…";
            // chorro de agua
            var chorro = new Malla();
            chorro.Caja(Vector3.zero, new Vector3(.04f, .35f, .04f), new Color(.3f, .7f, 1f));
            var goCh = chorro.Objeto("Chorro", null, Mundo.matBrillo);
            temporales.Add(goCh);
            goCh.transform.position = l.pos + l.frente * .45f + Vector3.up * 1.25f;
            float t = 0, inicio = juego.agua;
            while (t < 2.4f && !saltar)
            {
                t += Time.deltaTime;
                juego.agua = Mathf.Lerp(inicio, juego.capacidad, t / 2.4f);
                goCh.transform.localScale = new Vector3(1, 1 + Mathf.Sin(t * 30f) * .1f, 1);
                if (Mathf.Repeat(t, .45f) < Time.deltaTime) Sonidos.Reproducir("agua", .5f);
                yield return null;
            }
            juego.agua = juego.capacidad;
            goCh.SetActive(false);
            rep.Hacer("beber");
            texto = "Un trago y a seguir";
            yield return Esperar(1.1f);
            yield return Caminar(rep, LadoBici());
            Terminar();
            fin?.Invoke();
        }

        // ------------------------------------------------------------------ hospital

        public void Hospital(Lugar l, int costo, System.Action fin) => StartCoroutine(CHospital(l, costo, fin));

        IEnumerator CHospital(Lugar l, int costo, System.Action fin)
        {
            Empezar(l.PuntoEntrega + Vector3.up);
            var rep = Repartidor();
            rep.transform.position = Suelo(LadoBici());
            texto = "Entras a urgencias…";
            Vector3 puerta = Suelo(l.PuntoEntrega - l.frente * 1.5f);
            yield return Caminar(rep, puerta, 1.1f);
            rep.gameObject.SetActive(false);
            for (float f = 0; f < 1f; f += Time.deltaTime * 2f) { fundido = f; yield return null; }
            texto = $"Te curan las heridas (-${costo})";
            juego.tiempo.hora = (juego.tiempo.hora + 1f) % 24f;
            juego.salud = 100f;
            yield return Esperar(1.5f);
            for (float f = 1; f > 0f; f -= Time.deltaTime * 2f) { fundido = f; yield return null; }
            fundido = 0;
            rep.gameObject.SetActive(true);
            rep.Hacer("saludar");
            texto = "¡Como nuevo!";
            yield return Esperar(1f);
            yield return Caminar(rep, LadoBici());
            Terminar();
            fin?.Invoke();
        }

        // ------------------------------------------------------------------ comerse el pedido

        public void Comer(bool esPedido, System.Action fin) => StartCoroutine(CComer(esPedido, fin));

        IEnumerator CComer(bool esPedido, System.Action fin)
        {
            Empezar(juego.jugador.transform.position + Vector3.up);
            var rep = Repartidor();
            rep.transform.position = Suelo(LadoBici());
            Mirar(rep, Camera.main.transform.position);
            texto = esPedido ? "Abres la mochila… huele demasiado bien" : "Sacas una barrita energética";
            var comida = esPedido ? Bolsa() : Objeto("botiquin", .18f, new Color(.95f, .8f, .2f), new Vector3(.14f, .03f, .05f));
            comida.transform.position = rep.espalda.position - rep.transform.forward * .25f;
            yield return Mover(comida.transform, rep.manoDer.position, .5f);
            rep.Sostener(comida.transform);
            rep.Hacer("comer");
            texto = esPedido ? "Te comes el pedido… (no te lo van a pagar)" : "¡Energía recuperada!";
            yield return Esperar(esPedido ? 3f : 1.5f);
            comida.SetActive(false);
            Terminar();
            fin?.Invoke();
        }

        // ------------------------------------------------------------------ la comida se cae (sin bajar de la bici)

        public void ComidaCaida(Vector3 donde, Vector3 impulso)
        {
            var bolsa = Bolsa();
            bolsa.transform.position = donde + Vector3.up * 1.3f;
            var rb = bolsa.AddComponent<Rigidbody>();
            bolsa.AddComponent<BoxCollider>().size = new Vector3(.3f, .36f, .18f);
            rb.linearVelocity = impulso + Vector3.up * 4f;
            rb.angularVelocity = Random.insideUnitSphere * 8f;
            Color[] colores = { new Color(.9f, .7f, .3f), new Color(.8f, .2f, .15f), new Color(.3f, .7f, .25f), new Color(.95f, .9f, .75f), new Color(.6f, .35f, .2f) };
            for (int i = 0; i < 12; i++)
            {
                var m = new Malla();
                m.Caja(Vector3.zero, Vector3.one * Random.Range(.05f, .12f), colores[i % colores.Length]);
                var go = m.Objeto("Comida", null, Mundo.matCiudad);
                go.transform.position = donde + Vector3.up * 1.3f + Random.insideUnitSphere * .2f;
                var r = go.AddComponent<Rigidbody>();
                go.AddComponent<BoxCollider>();
                r.mass = .1f;
                r.linearVelocity = impulso * .7f + Random.insideUnitSphere * 3f + Vector3.up * 3f;
                Destroy(go, 8f);
            }
            Destroy(bolsa, 8f);
        }
    }
}
