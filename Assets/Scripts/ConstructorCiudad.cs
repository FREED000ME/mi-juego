using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Convierte CiudadDatos en geometría: calles, banquetas, edificios, mobiliario urbano (faroles,
    /// árboles, bancas, hidrantes, rampas) y los sitios especiales con aspecto de skatepark:
    /// escuela, hospital, obras, estación de bomberos, policía, tiendas, casa del jugador, vía del tren.
    /// Todo se junta en mallas por sector de 120 m para que el teléfono lo dibuje rápido.
    /// </summary>
    public static class ConstructorCiudad
    {
        const float Sector = 120f;

        class Trozo { public Malla opaco = new Malla(), brillo = new Malla(), brilloNoche = new Malla(), colision = new Malla(); }

        static Dictionary<long, Trozo> trozos;
        static Transform raiz, colisiones;
        static Mesh mallaCuarto;
        static System.Random rnd;
        static CiudadDatos datos;
        static List<Lugar> sitiosGrandes;

        // Marco del sitio que se está construyendo
        static Vector3 mPos;
        static Quaternion mRot;
        static float mEsc = 1f;

        static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static bool P(double p) => rnd.NextDouble() < p;

        // Paleta
        static readonly Color Asfalto = new Color(.20f, .21f, .23f);
        static readonly Color Banqueta = new Color(.62f, .61f, .58f);
        static readonly Color Pasto = new Color(.33f, .52f, .26f);
        static readonly Color Concreto = new Color(.68f, .67f, .64f);
        static readonly Color ConcretoOsc = new Color(.48f, .47f, .45f);
        static readonly Color Madera = new Color(.55f, .38f, .22f);
        static readonly Color Metal = new Color(.55f, .58f, .62f);
        static readonly Color Amarillo = new Color(.98f, .78f, .12f);
        static readonly Color Blanco = new Color(.93f, .93f, .9f);
        static readonly Color Rojo = new Color(.82f, .16f, .14f);
        static readonly Color Rampa = new Color(.72f, .62f, .45f);
        static readonly Color Tierra = new Color(.55f, .42f, .28f);

        public static void Construir(CiudadDatos d, Transform padre)
        {
            datos = d;
            rnd = new System.Random(77);
            trozos = new Dictionary<long, Trozo>();
            raiz = padre;
            colisiones = new GameObject("Colisiones").transform;
            colisiones.SetParent(raiz, false);
            Mundo.Limpiar();
            Mundo.datos = d;

            var cu = new Malla();
            cu.Cuna(Matrix4x4.identity, Color.white);
            cunaMesh = cu.Crear("CunaColision");
            var q = new Malla();
            q.CuartoTubo(Matrix4x4.identity, 8, Color.white, Color.white);
            mallaCuarto = q.Crear("CuartoColision");

            sitiosGrandes = new List<Lugar>();
            foreach (var l in d.lugares) if (l.radio > 15f) sitiosGrandes.Add(l);

            Suelo();
            Calles();
            Edificios();
            Via();
            Mobiliario();
            foreach (var l in d.lugares) ConstruirLugar(l);
            Publicar();
        }

        static Mesh cunaMesh;

        // ------------------------------------------------------------------ sectores

        static Trozo T(Vector3 p)
        {
            long kx = Mathf.FloorToInt(p.x / Sector), kz = Mathf.FloorToInt(p.z / Sector);
            long k = (kx + 10000) * 100000 + (kz + 10000);
            if (!trozos.TryGetValue(k, out var t)) trozos[k] = t = new Trozo();
            return t;
        }

        static void Publicar()
        {
            int i = 0, verts = 0;
            foreach (var kv in trozos)
            {
                var t = kv.Value;
                if (t.opaco.Vertices > 0) { t.opaco.Objeto("Sector" + i, raiz, Mundo.matCiudad).isStatic = true; verts += t.opaco.Vertices; }
                if (t.brillo.Vertices > 0) t.brillo.Objeto("Brillo" + i, raiz, Mundo.matBrillo);
                if (t.brilloNoche.Vertices > 0) t.brilloNoche.Objeto("BrilloNoche" + i, raiz, Mundo.matBrilloNoche);
                if (t.colision.Vertices > 0)
                {
                    var go = new GameObject("ColEdificios" + i);
                    go.transform.SetParent(colisiones, false);
                    go.AddComponent<MeshCollider>().sharedMesh = t.colision.Crear("ColEdificios" + i);
                    go.isStatic = true;
                }
                i++;
            }
            Debug.Log($"[Forja3D] Ciudad construida: {i} sectores, {verts} vértices, {colisiones.childCount} colisionadores, {Mundo.rieles.Count} rieles, {Mundo.brechas.Count} brechas, {Mundo.cruces.Count} cruces de tren.");
        }

        // ------------------------------------------------------------------ piezas en coordenadas de mundo

        static void CajaMundo(Vector3 c, Vector3 tam, Quaternion rot, Color col, bool colision, Tipo tipo = Tipo.Liso, float semilla = 0)
        {
            T(c).opaco.Caja(Matrix4x4.TRS(c, rot, tam), col, tipo, semilla);
            if (colision) Colisionador(c, tam, rot);
        }

        static void Colisionador(Vector3 c, Vector3 tam, Quaternion rot)
        {
            var go = new GameObject("c");
            go.transform.SetParent(colisiones, false);
            go.transform.SetPositionAndRotation(c, rot);
            go.AddComponent<BoxCollider>().size = tam;
            go.isStatic = true;
        }

        /// <summary>Destello aditivo (charco de luz, luz de neón) en un cuadrilátero con UV.</summary>
        static void Destello(Malla m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
        {
            int i = m.v.Count;
            m.v.Add(a); m.v.Add(b); m.v.Add(c); m.v.Add(d);
            Vector3 nor = Vector3.Cross(b - a, c - a).normalized;
            for (int k = 0; k < 4; k++) { m.n.Add(nor); m.c.Add(col); }
            m.uv.Add(new Vector2(0, 0)); m.uv.Add(new Vector2(1, 0)); m.uv.Add(new Vector2(1, 1)); m.uv.Add(new Vector2(0, 1));
            m.t.Add(i); m.t.Add(i + 1); m.t.Add(i + 2); m.t.Add(i); m.t.Add(i + 2); m.t.Add(i + 3);
        }

        static void CharcoLuz(Vector3 centro, float radio, Color col)
        {
            var m = T(centro).brilloNoche;
            float y = centro.y + .06f;
            Destello(m, new Vector3(centro.x - radio, y, centro.z - radio), new Vector3(centro.x - radio, y, centro.z + radio),
                        new Vector3(centro.x + radio, y, centro.z + radio), new Vector3(centro.x + radio, y, centro.z - radio), col);
        }

        // ------------------------------------------------------------------ piezas en el marco de un sitio

        static void Marco(Lugar l)
        {
            mPos = new Vector3(l.pos.x, 0, l.pos.z);
            Vector3 dentro = -l.frente; dentro.y = 0;
            if (dentro.sqrMagnitude < .01f) dentro = Vector3.forward;
            mRot = Quaternion.LookRotation(dentro.normalized, Vector3.up);
            mEsc = l.escala;
        }

        static Vector3 W(Vector3 local) => mPos + mRot * (local * mEsc);
        static Quaternion WR(float rotY) => mRot * Quaternion.Euler(0, rotY, 0);

        static void B(Vector3 c, Vector3 tam, Color col, bool colision = true, Tipo tipo = Tipo.Liso, float rotY = 0, float semilla = 0)
        {
            CajaMundo(W(c), tam * mEsc, WR(rotY), col, colision, tipo, semilla);
        }

        /// <summary>Edificio del sitio: caja con ventanas y colisión.</summary>
        static void Ed(Vector3 c, Vector3 tam, Color col, float rotY = 0)
        {
            B(c, tam, col, true, Tipo.Fachada, rotY, R(0, 50));
            // remate del techo
            B(c + new Vector3(0, tam.y * .5f + .25f, 0), new Vector3(tam.x + .4f, .5f, tam.z + .4f), col * .8f, false, Tipo.Liso, rotY);
        }

        /// <summary>Rampa (cuña) con base centrada en "baseCentro", sube hacia +z local girada rotY.</summary>
        static void Rampa_(Vector3 baseCentro, float ancho, float largo, float alto, float rotY, Color? col = null)
        {
            Vector3 p = W(baseCentro);
            Quaternion r = WR(rotY);
            Vector3 esc = new Vector3(ancho, alto, largo) * mEsc;
            T(p).opaco.Cuna(Matrix4x4.TRS(p, r, esc), ConcretoOsc, col ?? Rampa);
            var go = new GameObject("rampa");
            go.transform.SetParent(colisiones, false);
            go.transform.SetPositionAndRotation(p, r);
            go.transform.localScale = esc;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = cunaMesh;
            mc.convex = true;
            go.isStatic = true;
        }

        /// <summary>Cuarto de tubo: la curva empieza en "base" y sube hacia +z local girada rotY.</summary>
        static void Cuarto(Vector3 baseP, float ancho, float radio, float rotY, bool plataforma = true)
        {
            Vector3 p = W(baseP);
            Quaternion r = WR(rotY);
            Vector3 esc = new Vector3(ancho, radio, radio) * mEsc;
            T(p).opaco.CuartoTubo(Matrix4x4.TRS(p, r, esc), 8, ConcretoOsc, Concreto);
            var go = new GameObject("cuarto");
            go.transform.SetParent(colisiones, false);
            go.transform.SetPositionAndRotation(p, r);
            go.transform.localScale = esc;
            go.AddComponent<MeshCollider>().sharedMesh = mallaCuarto;
            go.isStatic = true;
            if (plataforma)
            {
                Vector3 atras = Quaternion.Euler(0, rotY, 0) * new Vector3(0, radio * .5f, radio + 1.2f);
                B(baseP + atras, new Vector3(ancho, radio, 2.4f), ConcretoOsc, true, Tipo.Liso, rotY);
                // borde metálico (coping) para grind
                Vector3 izq = Quaternion.Euler(0, rotY, 0) * new Vector3(-ancho * .5f, radio + .05f, radio);
                Vector3 der = Quaternion.Euler(0, rotY, 0) * new Vector3(ancho * .5f, radio + .05f, radio);
                RielL(baseP + izq, baseP + der, false);
            }
        }

        /// <summary>Riel o barandal entre dos puntos locales (con postes opcionales).</summary>
        static void RielL(Vector3 a, Vector3 b, bool postes = true)
        {
            Vector3 wa = W(a), wb = W(b);
            RielMundo(wa, wb, postes);
        }

        static void RielMundo(Vector3 wa, Vector3 wb, bool postes, Color? color = null)
        {
            T((wa + wb) * .5f).opaco.Tubo(wa, wb, .06f, color ?? Metal, 6);
            if (postes)
            {
                float largo = Vector3.Distance(wa, wb);
                int n = Mathf.Max(2, Mathf.CeilToInt(largo / 2.5f) + 1);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = Vector3.Lerp(wa, wb, i / (float)(n - 1));
                    float suelo = Mathf.Min(wa.y, wb.y) - 1.2f;
                    T(p).opaco.Tubo(p, new Vector3(p.x, Mathf.Max(0, p.y - Mathf.Max(.4f, p.y - suelo)), p.z), .045f, Metal * .8f, 5);
                }
            }
            Mundo.rieles.Add(new Riel { a = wa, b = wb });
        }

        static void BrechaL(string id, string nombre, Vector3 centro, Vector3 tam, int puntos)
        {
            Mundo.brechas.Add(new Brecha { id = id, nombre = nombre, centro = W(centro), tam = tam * mEsc, rot = mRot, puntos = puntos });
        }

        static void Letrero(Vector3 c, Vector3 tam, Color col, float rotY = 0)
        {
            Vector3 p = W(c);
            T(p).opaco.Caja(Matrix4x4.TRS(p, WR(rotY), tam * mEsc), col, Tipo.Neon);
        }

        static bool M(string n) => Instanciador.Inst != null && Instanciador.Disponible(n);

        static void Arbol(Vector3 p, float esc = 1f)
        {
            if (M("arbol"))
            {
                Color hojaM = Color.HSVToRGB(R(.18f, .32f), R(.0f, .35f), R(.85f, 1.1f));
                Instanciador.Inst.AgregarProporcional("arbol", p, Quaternion.Euler(0, R(0, 360), 0), R(4.5f, 7.5f) * esc, true, hojaM);
                Colisionador(p + Vector3.up * 1.5f, new Vector3(.4f, 3f, .4f) * esc, Quaternion.identity);
                return;
            }
            var t = T(p).opaco;
            float alto = R(3.2f, 4.5f) * esc;
            t.Cilindro(Matrix4x4.TRS(p + Vector3.up * alto * .35f, Quaternion.identity, new Vector3(.35f, alto * .7f, .35f) * esc), 6, new Color(.38f, .26f, .17f));
            Color hoja = Color.HSVToRGB(R(.22f, .33f), R(.45f, .7f), R(.35f, .6f));
            t.Esfera(Matrix4x4.TRS(p + Vector3.up * alto, Quaternion.Euler(0, R(0, 90), 0), new Vector3(3.2f, 2.6f, 3.2f) * esc), hoja, 6);
            t.Esfera(Matrix4x4.TRS(p + Vector3.up * (alto + 1.1f * esc) + new Vector3(.4f, 0, -.3f), Quaternion.identity, new Vector3(2.2f, 1.8f, 2.2f) * esc), hoja * 1.1f, 6);
            Colisionador(p + Vector3.up * 1.5f, new Vector3(.4f, 3f, .4f) * esc, Quaternion.identity);
        }

        static void Banca(Vector3 p, Quaternion rot)
        {
            var t = T(p).opaco;
            Vector3 F(Vector3 l) => p + rot * l;
            if (M("banca"))
            {
                Color[] tonos = { Color.white, new Color(.75f, .55f, .35f), new Color(.45f, .7f, .5f), new Color(.5f, .65f, .9f), new Color(.95f, .6f, .4f) };
                Instanciador.Inst.AgregarProporcional("banca", p, rot, 2.2f, false, tonos[rnd.Next(tonos.Length)], true);
                Colisionador(F(new Vector3(0, .25f, 0)), new Vector3(2.2f, .5f, .6f), rot);
                RielMundo(F(new Vector3(-1.1f, .52f, -.28f)), F(new Vector3(1.1f, .52f, -.28f)), false);
                return;
            }
            t.Caja(Matrix4x4.TRS(F(new Vector3(0, .45f, 0)), rot, new Vector3(2.2f, .12f, .6f)), Madera);
            t.Caja(Matrix4x4.TRS(F(new Vector3(0, .8f, .28f)), rot, new Vector3(2.2f, .5f, .08f)), Madera);
            t.Caja(Matrix4x4.TRS(F(new Vector3(-.95f, .22f, 0)), rot, new Vector3(.1f, .45f, .55f)), Metal);
            t.Caja(Matrix4x4.TRS(F(new Vector3(.95f, .22f, 0)), rot, new Vector3(.1f, .45f, .55f)), Metal);
            Colisionador(F(new Vector3(0, .25f, 0)), new Vector3(2.2f, .5f, .6f), rot);
            RielMundo(F(new Vector3(-1.1f, .52f, -.28f)), F(new Vector3(1.1f, .52f, -.28f)), false);
        }

        static void Farol(Vector3 p, Vector3 haciaCalle)
        {
            var t = T(p).opaco;
            Vector3 cab = p + Vector3.up * 6.2f + haciaCalle * 1.6f;
            if (M("farol"))
            {
                Instanciador.Inst.AgregarProporcional("farol", p, Quaternion.LookRotation(haciaCalle), 6.4f, true, Color.white);
                t.Caja(Matrix4x4.TRS(cab - Vector3.up * .12f, Quaternion.LookRotation(haciaCalle), new Vector3(.3f, .06f, .6f)), new Color(1f, .9f, .7f), Tipo.Lampara);
                CharcoLuz(new Vector3(cab.x, 0, cab.z), 5.5f, new Color(1f, .78f, .45f, 1f) * .55f);
                Colisionador(p + Vector3.up * 1.5f, new Vector3(.25f, 3f, .25f), Quaternion.identity);
                Mundo.lamparas.Add(cab);
                return;
            }
            t.Tubo(p, p + Vector3.up * 6.4f, .09f, new Color(.25f, .27f, .3f), 6);
            t.Tubo(p + Vector3.up * 6.3f, cab, .06f, new Color(.25f, .27f, .3f), 5);
            t.Caja(Matrix4x4.TRS(cab - Vector3.up * .12f, Quaternion.LookRotation(haciaCalle), new Vector3(.4f, .15f, .9f)), new Color(1f, .9f, .7f), Tipo.Lampara);
            CharcoLuz(new Vector3(cab.x, 0, cab.z), 5.5f, new Color(1f, .78f, .45f, 1f) * .55f);
            Colisionador(p + Vector3.up * 1.5f, new Vector3(.25f, 3f, .25f), Quaternion.identity);
            Mundo.lamparas.Add(cab);
        }

        // ------------------------------------------------------------------ suelo, calles y edificios

        static void Suelo()
        {
            var b = datos.limites;
            float ext = 400f;
            Vector3 min = b.min - new Vector3(ext, 0, ext), max = b.max + new Vector3(ext, 0, ext);
            // césped en mallas por sector (para que se recorte bien)
            for (float x = min.x; x < max.x; x += Sector)
                for (float z = min.z; z < max.z; z += Sector)
                {
                    float x1 = Mathf.Min(x + Sector, max.x), z1 = Mathf.Min(z + Sector, max.z);
                    T(new Vector3(x + 1, 0, z + 1)).opaco.Plano(new Vector3(x, 0, z), new Vector3(x, 0, z1), new Vector3(x1, 0, z1), new Vector3(x1, 0, z), Pasto, Tipo.Pasto);
                }
            var go = new GameObject("Suelo");
            go.transform.SetParent(colisiones, false);
            go.transform.position = new Vector3(b.center.x, -1f, b.center.z);
            go.AddComponent<BoxCollider>().size = new Vector3(max.x - min.x, 2f, max.z - min.z);
            go.isStatic = true;

            // Muros invisibles en el borde del mapa
            float alto = 60f;
            Vector3 c = b.center; Vector3 s = b.size + new Vector3(80, 0, 80);
            Colisionador(new Vector3(c.x, alto * .5f, c.z - s.z * .5f), new Vector3(s.x, alto, 2), Quaternion.identity);
            Colisionador(new Vector3(c.x, alto * .5f, c.z + s.z * .5f), new Vector3(s.x, alto, 2), Quaternion.identity);
            Colisionador(new Vector3(c.x - s.x * .5f, alto * .5f, c.z), new Vector3(2, alto, s.z), Quaternion.identity);
            Colisionador(new Vector3(c.x + s.x * .5f, alto * .5f, c.z), new Vector3(2, alto, s.z), Quaternion.identity);
        }

        static void Calles()
        {
            foreach (var e in datos.aristas)
            {
                Vector3 a = datos.PosA(e), b = datos.PosB(e);
                Vector3 dir = b - a; dir.y = 0;
                float largo = dir.magnitude;
                if (largo < .5f) continue;
                dir /= largo;
                Vector3 der = Vector3.Cross(Vector3.up, dir);
                float h = e.ancho * .5f;
                var t = T((a + b) * .5f).opaco;
                Vector3 y = Vector3.up * .03f;
                t.Plano(a - der * h + y, a + der * h + y, b + der * h + y, b - der * h + y, Asfalto, Tipo.Asfalto);

                // banquetas
                float bq = e.ancho >= 9 ? 3.2f : 1.6f;
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    Vector3 o1 = der * lado * h, o2 = der * lado * (h + bq);
                    float acorte = Mathf.Min(h + bq, largo * .5f);
                    Vector3 a2 = a + dir * acorte, b2 = b - dir * acorte;
                    if ((b2 - a2).magnitude < .5f || Vector3.Dot(b2 - a2, dir) <= 0) continue;
                    Vector3 yb = Vector3.up * .13f;
                    t.Plano(a2 + o1 + yb, a2 + o2 + yb, b2 + o2 + yb, b2 + o1 + yb, Banqueta);
                    t.QuadN(a2 + o1, b2 + o1, b2 + o1 + yb, a2 + o1 + yb, -der * lado, Banqueta * .85f);
                }

                // raya central discontinua
                if (e.ancho >= 9)
                {
                    float margen = Mathf.Min(h + 3f, largo * .5f);
                    for (float s = margen; s + 3f < largo - margen; s += 7f)
                    {
                        Vector3 p0 = a + dir * s + Vector3.up * .045f, p1 = a + dir * (s + 3f) + Vector3.up * .045f;
                        Vector3 w = der * .12f;
                        t.Plano(p0 - w, p0 + w, p1 + w, p1 - w, Amarillo);
                    }
                }
            }

            // cruces: parche octagonal y pasos peatonales
            foreach (var n in datos.nodos)
            {
                if (n.aristas.Count == 0) continue;
                float maxAncho = 0;
                foreach (int ei in n.aristas) maxAncho = Mathf.Max(maxAncho, datos.aristas[ei].ancho);
                float r = maxAncho * .5f * 1.08f;
                var t = T(n.pos).opaco;
                Vector3 c = n.pos + Vector3.up * .035f;
                for (int i = 0; i < 8; i++)
                {
                    float a0 = (i + .5f) * Mathf.PI / 4, a1 = (i + 1.5f) * Mathf.PI / 4;
                    t.TriN(c, c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r / Mathf.Cos(Mathf.PI / 8), c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r / Mathf.Cos(Mathf.PI / 8), Vector3.up, Asfalto, Tipo.Asfalto);
                }
                if (n.aristas.Count < 3) continue;
                foreach (int ei in n.aristas)
                {
                    var e = datos.aristas[ei];
                    if (e.ancho < 9 || e.largo < 25) continue;
                    Vector3 dir = (datos.nodos[datos.Otro(e, n.id)].pos - n.pos).normalized;
                    Vector3 der = Vector3.Cross(Vector3.up, dir);
                    Vector3 c0 = n.pos + dir * (r + 2.2f) + Vector3.up * .05f;
                    for (float s = -e.ancho * .5f + .8f; s < e.ancho * .5f - .5f; s += 1.3f)
                    {
                        Vector3 p = c0 + der * s;
                        t.Plano(p - dir * 1.6f, p - dir * 1.6f + der * .6f, p + dir * 1.6f + der * .6f, p + dir * 1.6f, Blanco);
                    }
                }
            }
        }

        static void Edificios()
        {
            foreach (var e in datos.edificios)
            {
                if (e.quitado) continue;
                Vector2 c2 = Geometria.Centroide(e.planta);
                Vector3 c = new Vector3(c2.x, 0, c2.y);
                var t = T(c);
                float semilla = R(0, 100);
                Color techo = Color.Lerp(e.color, new Color(.3f, .3f, .32f), .5f);
                string modelo = ModeloEdificio(e);
                if (modelo != null && e.planta.Count == 4)
                {
                    // modelo de Meshy reescalado a la planta y pintado con el color del edificio
                    Vector2 a0 = e.planta[0], a1 = e.planta[1], a3 = e.planta[3];
                    float ancho = (a1 - a0).magnitude, fondo = (a3 - a0).magnitude;
                    Vector3 eje = new Vector3(a1.x - a0.x, 0, a1.y - a0.y).normalized;
                    Quaternion rot = Quaternion.LookRotation(Vector3.Cross(eje, Vector3.up));
                    if (datos.PuntoCercano(c, out Vector3 calle, out _, out _))
                    {
                        Vector3 haciaCalle = calle - c; haciaCalle.y = 0;
                        // de las 4 orientaciones posibles, la que más mira a la calle
                        Quaternion mejor = rot; float md = -2;
                        for (int k = 0; k < 4; k++)
                        {
                            Quaternion q = rot * Quaternion.Euler(0, 90 * k, 0);
                            float dd = Vector3.Dot(q * Vector3.forward, haciaCalle.normalized);
                            if (dd > md) { md = dd; mejor = q; }
                        }
                        if (Mathf.Abs(Vector3.Dot(mejor * Vector3.forward, eje)) > .5f) { float x = ancho; ancho = fondo; fondo = x; }
                        rot = mejor;
                    }
                    Instanciador.Inst.Agregar(modelo, c, rot, new Vector3(ancho, e.alto, fondo), Color.Lerp(e.color, Color.white, .25f));
                    t.colision.Extruir(e.planta, 0, e.alto, Color.white, Color.white, Tipo.Liso, 0);
                    continue;
                }
                t.opaco.Extruir(e.planta, 0, e.alto, e.color, techo, e.alto > 4 ? Tipo.Fachada : Tipo.Liso, semilla);
                t.colision.Extruir(e.planta, 0, e.alto, Color.white, Color.white, Tipo.Liso, 0);
                // planta baja más oscura (zócalo)
                t.opaco.Extruir(Inflar(e.planta, .12f), 0, .9f, e.color * .7f, e.color * .7f, Tipo.Liso, 0);
                // detalles en azotea
                if (e.alto > 12 && P(.7))
                {
                    t.opaco.Caja(new Vector3(c.x + R(-3, 3), e.alto + .8f, c.z + R(-3, 3)), new Vector3(R(2, 4), 1.6f, R(2, 4)), Metal);
                    if (P(.5)) t.opaco.Cilindro(Matrix4x4.TRS(new Vector3(c.x + R(-4, 4), e.alto + 1.6f, c.z + R(-4, 4)), Quaternion.identity, new Vector3(2.2f, 3.2f, 2.2f)), 8, new Color(.4f, .35f, .3f));
                }
                if (e.alto > 45) // luz de aviso roja en torres
                    T(c).brillo.Caja(new Vector3(c.x, e.alto + 1.5f, c.z), new Vector3(.5f, .5f, .5f), new Color(1f, .1f, .1f));
            }
        }

        static string ModeloEdificio(Edificio e)
        {
            if (e.tipo == "casa" || e.tipo == "house" || e.tipo == "detached") return M("casa") ? "casa" : null;
            if (e.tipo == "local" || e.tipo == "retail") return M("local") ? "local" : null;
            if ((e.tipo == "oficina" || e.tipo == "apartments" || e.tipo == "commercial") && e.alto <= 40f) return M("edificio") ? "edificio" : null;
            return null;
        }

        static List<Vector2> Inflar(List<Vector2> p, float d)
        {
            var c = Geometria.Centroide(p);
            var r = new List<Vector2>(p.Count);
            foreach (var q in p) r.Add(q + (q - c).normalized * d);
            return r;
        }

        // ------------------------------------------------------------------ vía del tren y cruces

        static void Via()
        {
            var via = datos.via;
            if (via.Count < 2) return;
            Color grava = new Color(.45f, .42f, .4f), durmiente = new Color(.35f, .27f, .2f), riel = new Color(.6f, .6f, .62f);
            for (int i = 1; i < via.Count; i++)
            {
                Vector3 a = via[i - 1], b = via[i];
                Vector3 dir = (b - a); dir.y = 0;
                float largo = dir.magnitude;
                if (largo < .1f) continue;
                dir /= largo;
                Vector3 der = Vector3.Cross(Vector3.up, dir);
                Quaternion rot = Quaternion.LookRotation(dir);
                for (float s = 0; s < largo; s += 20f)
                {
                    float s1 = Mathf.Min(s + 20f, largo);
                    Vector3 p0 = a + dir * s, p1 = a + dir * s1;
                    var t = T((p0 + p1) * .5f).opaco;
                    Vector3 y = Vector3.up * .06f;
                    t.Plano(p0 - der * 2.6f + y, p0 + der * 2.6f + y, p1 + der * 2.6f + y, p1 - der * 2.6f + y, grava);
                    // camino de grava junto a la vía (para la carrera contra el tren)
                    Vector3 yc = Vector3.up * .05f;
                    t.Plano(p0 - der * 9f + yc, p0 - der * 5.5f + yc, p1 - der * 5.5f + yc, p1 - der * 9f + yc, new Color(.6f, .55f, .45f));
                    for (float k = s; k < s1; k += 1.4f)
                    {
                        Vector3 p = a + dir * k + Vector3.up * .12f;
                        t.Caja(Matrix4x4.TRS(p, rot, new Vector3(2.6f, .12f, .28f)), durmiente);
                    }
                    for (int lado = -1; lado <= 1; lado += 2)
                    {
                        Vector3 o = der * (.75f * lado) + Vector3.up * .25f;
                        t.Caja(Matrix4x4.TRS((p0 + p1) * .5f + o, rot, new Vector3(.08f, .14f, s1 - s)), riel);
                    }
                }
            }

            // Cruces con calles
            for (int i = 1; i < via.Count; i++)
            {
                Vector3 a = via[i - 1], b = via[i];
                foreach (var e in datos.aristas)
                {
                    if (e.ancho < 6) continue;
                    Vector3 c = datos.PosA(e), d = datos.PosB(e);
                    if (!Interseccion(a, b, c, d, out Vector3 p)) continue;
                    CruceTren(p, (b - a).normalized, (d - c).normalized, e.ancho);
                }
            }
        }

        static bool Interseccion(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out Vector3 p)
        {
            p = Vector3.zero;
            float x1 = a.x, y1 = a.z, x2 = b.x, y2 = b.z, x3 = c.x, y3 = c.z, x4 = d.x, y4 = d.z;
            float den = (x1 - x2) * (y3 - y4) - (y1 - y2) * (x3 - x4);
            if (Mathf.Abs(den) < 1e-6f) return false;
            float t = ((x1 - x3) * (y3 - y4) - (y1 - y3) * (x3 - x4)) / den;
            float u = -((x1 - x2) * (y1 - y3) - (y1 - y2) * (x1 - x3)) / den;
            if (t < 0 || t > 1 || u < 0 || u > 1) return false;
            p = new Vector3(x1 + t * (x2 - x1), 0, y1 + t * (y2 - y1));
            return true;
        }

        static void CruceTren(Vector3 p, Vector3 dirVia, Vector3 dirCalle, float ancho)
        {
            var cruce = new Cruce { pos = p };
            Vector3 derCalle = Vector3.Cross(Vector3.up, dirCalle);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                // poste del lado derecho de cada sentido, a 5 m de la vía
                Vector3 sentido = dirCalle * lado;
                Vector3 derS = Vector3.Cross(Vector3.up, sentido);
                Vector3 poste = p - sentido * 5.5f + derS * (ancho * .5f + .6f);
                var t = T(poste).opaco;
                t.Tubo(poste, poste + Vector3.up * 3.2f, .1f, Blanco, 6);
                t.Caja(Matrix4x4.TRS(poste + Vector3.up * 3.4f, Quaternion.LookRotation(sentido), new Vector3(1.3f, .25f, .08f)), Blanco);
                t.Caja(Matrix4x4.TRS(poste + Vector3.up * 3.4f, Quaternion.LookRotation(sentido) * Quaternion.Euler(0, 0, 90), new Vector3(1.3f, .25f, .08f)), Blanco);
                Colisionador(poste + Vector3.up * 1.6f, new Vector3(.3f, 3.2f, .3f), Quaternion.identity);

                // pluma (pivote en el poste)
                var piv = new GameObject("Pluma").transform;
                piv.SetParent(raiz, false);
                piv.position = poste + Vector3.up * 1.1f;
                piv.rotation = Quaternion.LookRotation(-derS, Vector3.up);
                var mp = new Malla();
                for (int k = 0; k < 6; k++)
                    mp.Caja(new Vector3(0, 0, .3f + k * (ancho * .5f) / 6f + ancho / 24f), new Vector3(.12f, .12f, ancho * .5f / 6f), k % 2 == 0 ? Rojo : Blanco);
                mp.Objeto("BrazoPluma", piv, Mundo.matCiudad);
                cruce.plumas.Add(piv);

                // luces rojas
                for (int k = -1; k <= 1; k += 2)
                {
                    var luz = new Malla();
                    Vector3 lp = poste + Vector3.up * 2.5f + derS * (.35f * k) - sentido * .15f;
                    Vector3 u = Vector3.up * .25f, r = derS * .25f;
                    Destello(luz, lp - u - r, lp + u - r, lp + u + r, lp - u + r, new Color(1f, .12f, .08f));
                    Destello(luz, lp - u + r, lp + u + r, lp + u - r, lp - u - r, new Color(1f, .12f, .08f));
                    var go = luz.Objeto("LuzCruce", raiz, Mundo.matBrillo);
                    go.SetActive(false);
                    cruce.luces.Add(go.GetComponent<Renderer>());
                }
            }
            Mundo.cruces.Add(cruce);
        }

        // ------------------------------------------------------------------ mobiliario a lo largo de las calles

        static bool LibreDeSitios(Vector3 p, float margen)
        {
            foreach (var s in sitiosGrandes)
                if ((s.pos - p).sqrMagnitude < (s.radio + margen) * (s.radio + margen) && s.tipo != "parque" && s.tipo != "plaza") return false;
            foreach (var l in datos.lugares)
                if (l.radio <= 15f && (l.pos - p).sqrMagnitude < 9f) return false;
            if (Mundo.DistanciaVia(p, out _, out _) < 10f) return false;
            return true;
        }

        static void Mobiliario()
        {
            foreach (var e in datos.aristas)
            {
                if (e.ancho < 9) continue;
                Vector3 a = datos.PosA(e), b = datos.PosB(e);
                Vector3 dir = (b - a).normalized;
                Vector3 der = Vector3.Cross(Vector3.up, dir);
                float h = e.ancho * .5f;
                float margen = h + 6f;
                if (e.largo < margen * 2 + 4) continue;
                int i = 0;
                for (float s = margen; s < e.largo - margen; s += 14f, i++)
                {
                    for (int lado = -1; lado <= 1; lado += 2)
                    {
                        Vector3 baseP = a + dir * s + Vector3.up * .13f;
                        Vector3 borde = baseP + der * lado * (h + .6f);
                        Vector3 medio = baseP + der * lado * (h + 2.2f);
                        if (!LibreDeSitios(medio, 3f)) continue;
                        bool farol = (i + (lado > 0 ? 0 : 1)) % 2 == 0 && i % 2 == 0;
                        if (farol) { Farol(borde, -der * lado); continue; }
                        double r = rnd.NextDouble();
                        Quaternion mirarCalle = Quaternion.LookRotation(der * lado);
                        if (r < .42) Arbol(medio, R(.85f, 1.15f));
                        else if (r < .52) Banca(medio, mirarCalle);
                        else if (r < .57) Hidrante(borde);
                        else if (r < .62) Basurero(medio + dir * 1.5f);
                        else if (r < .68)
                        {
                            // rampa de banqueta (kicker) en dirección de la calle
                            Vector3 p = medio;
                            Quaternion q = Quaternion.LookRotation(P(.5) ? dir : -dir);
                            if (M("rampa"))
                            {
                                var cr = ModelosForja.Combinada("rampa");
                                Instanciador.Inst.Agregar("rampa", p, q * ModelosForja.OrientarRampa(cr), OrdenRampa(cr, new Vector3(1.8f, .7f, 2.2f)), Color.HSVToRGB(R(0, 1), R(0, .3f), 1f));
                            }
                            else T(p).opaco.Cuna(Matrix4x4.TRS(p, q, new Vector3(1.8f, .7f, 2.2f)), ConcretoOsc, Rampa);
                            var go = new GameObject("kicker");
                            go.transform.SetParent(colisiones, false);
                            go.transform.SetPositionAndRotation(p, q);
                            go.transform.localScale = new Vector3(1.8f, .7f, 2.2f);
                            var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = cunaMesh; mc.convex = true;
                        }
                        else if (r < .73)
                        {
                            // jardinera con borde para grind
                            Vector3 p = medio;
                            Quaternion q = Quaternion.LookRotation(dir);
                            CajaMundo(p + Vector3.up * .3f, new Vector3(1.4f, .6f, 4f), q, ConcretoOsc, true);
                            T(p).opaco.Caja(Matrix4x4.TRS(p + Vector3.up * .62f, q, new Vector3(1.1f, .06f, 3.7f)), Pasto);
                            RielMundo(p + q * new Vector3(-.7f, .62f, -2f), p + q * new Vector3(-.7f, .62f, 2f), false);
                            RielMundo(p + q * new Vector3(.7f, .62f, -2f), p + q * new Vector3(.7f, .62f, 2f), false);
                        }
                        else if (r < .75 && e.ancho >= 12) Parada(medio, mirarCalle);
                    }
                }
            }
        }

        /// <summary>Tamaño por eje para una rampa de Meshy ya girada (su largo original puede estar en X).</summary>
        static Vector3 OrdenRampa(ModelosForja.Malla3D c, Vector3 tam) => c.tam.x > c.tam.z ? new Vector3(tam.z, tam.y, tam.x) : tam;

        static void Hidrante(Vector3 p)
        {
            var t = T(p).opaco;
            t.Cilindro(Matrix4x4.TRS(p + Vector3.up * .4f, Quaternion.identity, new Vector3(.3f, .8f, .3f)), 6, Rojo);
            t.Esfera(Matrix4x4.TRS(p + Vector3.up * .82f, Quaternion.identity, new Vector3(.3f, .25f, .3f)), Rojo, 6);
            Colisionador(p + Vector3.up * .4f, new Vector3(.35f, .8f, .35f), Quaternion.identity);
        }

        static void Basurero(Vector3 p)
        {
            T(p).opaco.Cilindro(Matrix4x4.TRS(p + Vector3.up * .5f, Quaternion.identity, new Vector3(.6f, 1f, .6f)), 7, new Color(.2f, .45f, .3f));
            Colisionador(p + Vector3.up * .5f, new Vector3(.6f, 1f, .6f), Quaternion.identity);
        }

        static void Parada(Vector3 p, Quaternion rot)
        {
            var t = T(p).opaco;
            Vector3 F(Vector3 l) => p + rot * l;
            t.Caja(Matrix4x4.TRS(F(new Vector3(0, 2.5f, .2f)), rot, new Vector3(4f, .12f, 1.8f)), new Color(.3f, .32f, .35f));
            t.Caja(Matrix4x4.TRS(F(new Vector3(0, 1.3f, 1f)), rot, new Vector3(4f, 2.4f, .06f)), new Color(.6f, .75f, .85f));
            t.Caja(Matrix4x4.TRS(F(new Vector3(1.9f, 1.3f, .2f)), rot, new Vector3(.1f, 2.4f, 1.6f)), new Color(.3f, .32f, .35f));
            t.Caja(Matrix4x4.TRS(F(new Vector3(-1.9f, 1.3f, .2f)), rot, new Vector3(.1f, 2.4f, 1.6f)), new Color(.3f, .32f, .35f));
            T(p).opaco.Caja(Matrix4x4.TRS(F(new Vector3(-1.95f, 1.6f, -.2f)), rot, new Vector3(.08f, 1.2f, .8f)), new Color(.3f, .7f, 1f), Tipo.Neon);
            Colisionador(F(new Vector3(0, 1.3f, 1f)), new Vector3(4f, 2.6f, .2f), rot);
            Colisionador(F(new Vector3(0, 2.5f, .2f)), new Vector3(4f, .15f, 1.8f), rot);
        }

        // ------------------------------------------------------------------ lugares

        static void ConstruirLugar(Lugar l)
        {
            Marco(l);
            switch (l.tipo)
            {
                case "skatepark": Skatepark(); break;
                case "escuela": Escuela(l); break;
                case "hospital": Hospital(l); break;
                case "construccion": Obra(l); break;
                case "bomberos": Estacion(l, new Color(.7f, .2f, .15f), "BOMBEROS", new Color(1f, .3f, .2f)); break;
                case "policia": Estacion(l, new Color(.3f, .38f, .5f), "POLICÍA", new Color(.2f, .5f, 1f)); break;
                case "parque": Parque(l); break;
                case "plaza": Plaza(); break;
                case "muelle": Muelle(); break;
                case "estacion": EstacionTren(); break;
                case "casa": Casa(l); break;
                case "patio": Patio(); break;
                case "agua": Agua(l); break;
                case "tienda_ropa": Tienda(l, new Color(1f, .35f, .75f)); break;
                case "tienda_bicis": Tienda(l, new Color(.2f, 1f, .5f)); break;
                case "tienda_accesorios": Tienda(l, new Color(1f, .65f, .15f)); break;
                case "mercado": Tienda(l, new Color(.35f, .8f, 1f)); break;
                case "farmacia": Tienda(l, new Color(.2f, 1f, .3f)); break;
                case "restaurante": Restaurante(l); break;
            }
        }

        static void Piso(float semi, Color col)
        {
            Vector3 a = W(new Vector3(-semi, .08f, -semi)), b = W(new Vector3(-semi, .08f, semi)), c = W(new Vector3(semi, .08f, semi)), d = W(new Vector3(semi, .08f, -semi));
            T(mPos).opaco.Plano(a, b, c, d, col);
        }

        static void Skatepark()
        {
            Piso(34, new Color(.6f, .6f, .62f));
            // cuartos de tubo alrededor
            Cuarto(new Vector3(0, 0, 25), 30, 3.2f, 0);
            Cuarto(new Vector3(-25, 0, 2), 26, 2.6f, -90);
            Cuarto(new Vector3(25, 0, 2), 26, 2.6f, 90);
            // half pipe pequeño al frente (dos cuartos encontrados)
            Cuarto(new Vector3(-12, 0, -22), 10, 2f, 0, false);
            Cuarto(new Vector3(-12, 0, -30), 10, 2f, 180, false);
            // funbox central con rampas en sus cuatro lados y rieles
            B(new Vector3(0, .6f, 4), new Vector3(8, 1.2f, 8), ConcretoOsc);
            Rampa_(new Vector3(0, 0, -2.5f), 8, 5, 1.2f, 0);
            Rampa_(new Vector3(0, 0, 10.5f), 8, 5, 1.2f, 180);
            Rampa_(new Vector3(-6.5f, 0, 4), 8, 5, 1.2f, 90);
            Rampa_(new Vector3(6.5f, 0, 4), 8, 5, 1.2f, -90);
            RielL(new Vector3(-4, 1.25f, 0), new Vector3(-4, 1.25f, 8), false);
            RielL(new Vector3(4, 1.25f, 0), new Vector3(4, 1.25f, 8), false);
            // salto con hueco (brecha)
            Rampa_(new Vector3(-10, 0, 15), 4, 4, 1.4f, 90);
            Rampa_(new Vector3(10, 0, 15), 4, 5, 1.4f, -90);
            BrechaL("brecha_skate", "Brecha del skatepark", new Vector3(0, 3, 15), new Vector3(12, 6, 5), 400);
            // rieles largos y escalera con barandal
            RielL(new Vector3(12, .6f, -16), new Vector3(12, .6f, -2));
            RielL(new Vector3(17, .9f, -16), new Vector3(17, .9f, -2));
            B(new Vector3(-26, .75f, -18), new Vector3(10, 1.5f, 8), ConcretoOsc);
            for (int k = 0; k < 4; k++) B(new Vector3(-19.5f + k * .9f, 1.5f - (k + 1) * .37f, -18), new Vector3(.9f, .37f, 8), Concreto, true, Tipo.Liso, 0);
            RielL(new Vector3(-21, 2.4f, -14.5f), new Vector3(-17, .9f, -14.5f));
            Rampa_(new Vector3(-26, 0, -25), 6, 6, 1.5f, 0);
            Letrero(new Vector3(0, 6, 28), new Vector3(14, 1.5f, .3f), new Color(1f, .2f, .9f));
            for (int k = -1; k <= 1; k += 2) { Vector3 fp = W(new Vector3(30 * k, 0, -30)); Farol(fp, (mPos - fp).normalized); }
        }

        static void Escuela(Lugar l)
        {
            Color muro = new Color(.85f, .7f, .5f);
            Piso(34, new Color(.55f, .55f, .55f));
            // ala trasera y ala izquierda (techo a 6 m, conectados)
            Ed(new Vector3(0, 3, 22), new Vector3(58, 6, 10), muro);
            Ed(new Vector3(-23, 3, 2.5f), new Vector3(10, 6, 29), muro);
            // gimnasio separado (techo a 5 m) con hueco de 9 m
            Ed(new Vector3(21, 2.5f, -2), new Vector3(14, 5, 20), new Color(.6f, .65f, .8f));
            // rampa larga al techo del ala izquierda
            Rampa_(new Vector3(-9, 0, 0), 4.5f, 18, 6, -90);
            RielL(new Vector3(-9, 1.2f + 0, 2.4f), new Vector3(-17.5f, 6.6f, 2.4f), false);
            // salto del techo al gimnasio
            Rampa_(new Vector3(21, 6, 19.5f), 6, 3, 1f, 180);
            BrechaL("brecha_escuela", "Vuelo escolar (techo → gimnasio)", new Vector3(21, 8, 12.5f), new Vector3(14, 10, 9), 1200);
            // bajada del gimnasio
            Rampa_(new Vector3(21, 0, -19), 6, 14, 5, 0);
            // patio con rampas
            Cuarto(new Vector3(0, 0, 13.5f), 16, 2.2f, 0, false);
            Rampa_(new Vector3(-4, 0, -6), 4, 4, 1f, 0);
            Rampa_(new Vector3(4, 0, -2), 4, 4, 1f, 180);
            Banca(W(new Vector3(-8, .1f, 8)), WR(90));
            Banca(W(new Vector3(8, .1f, 8)), WR(-90));
            // escalera de la entrada con barandales
            B(new Vector3(0, .6f, -26), new Vector3(14, 1.2f, 4), Concreto);
            for (int k = 0; k < 3; k++) B(new Vector3(0, .2f + k * .4f, -30.5f + k * 1.1f) - new Vector3(0, .2f, 0), new Vector3(14, .4f + k * .4f, 1.1f), Concreto);
            RielL(new Vector3(-4, 1.9f, -24.5f), new Vector3(-4, .8f, -31.5f));
            RielL(new Vector3(4, 1.9f, -24.5f), new Vector3(4, .8f, -31.5f));
            Letrero(new Vector3(0, 7.2f, 16.8f), new Vector3(16, 1.6f, .3f), new Color(.3f, .8f, 1f));
            l.entrega = W(new Vector3(0, 6.1f, 22));
            l.tieneEntrega = true;
        }

        static void Hospital(Lugar l)
        {
            Color blanco = new Color(.9f, .92f, .95f);
            Piso(34, new Color(.58f, .6f, .6f));
            Ed(new Vector3(-17, 12, 16), new Vector3(26, 24, 24), blanco);          // torre
            Ed(new Vector3(7, 3.5f, 11), new Vector3(10, 7, 26), blanco);           // ala baja
            Ed(new Vector3(25, 4, 6), new Vector3(14, 8, 32), ConcretoOsc);         // estacionamiento
            Rampa_(new Vector3(25, 0, -20), 7, 20, 8, 0);                          // rampa al techo del estacionamiento
            Rampa_(new Vector3(19.5f, 8, 10), 5, 3, 1f, -90);                     // salto hacia el ala baja
            BrechaL("brecha_hospital", "Brecha del hospital", new Vector3(15, 10, 10), new Vector3(6, 8, 14), 1000);
            Rampa_(new Vector3(7, 0, -9), 6, 14, 7, 0);                            // bajada del ala baja
            // rampa de acceso en zigzag con barandales
            B(new Vector3(-17, .6f, -1), new Vector3(16, 1.2f, 5), Concreto);
            Rampa_(new Vector3(-17, 0, -9), 4, 10, 1.2f, 0);
            RielL(new Vector3(-19.2f, 1.1f, -14), new Vector3(-19.2f, 2.1f, -4));
            RielL(new Vector3(-14.8f, 1.1f, -14), new Vector3(-14.8f, 2.1f, -4));
            // helipuerto y cruz roja
            B(new Vector3(-17, 24.1f, 16), new Vector3(12, .2f, 12), new Color(.3f, .3f, .32f), false);
            Letrero(new Vector3(-17, 18, 3.8f), new Vector3(1.2f, 4, .3f), new Color(1f, .15f, .15f));
            Letrero(new Vector3(-17, 18, 3.8f), new Vector3(4, 1.2f, .3f), new Color(1f, .15f, .15f));
            Letrero(new Vector3(-17, 9, 3.8f), new Vector3(12, 1.4f, .3f), new Color(.9f, .95f, 1f));
            l.entrega = W(new Vector3(-17, .1f, -6)); l.tieneEntrega = true;
        }

        static void Obra(Lugar l)
        {
            Piso(34, Tierra);
            // malla perimetral con huecos
            for (int lado = 0; lado < 4; lado++)
                for (int k = -3; k <= 3; k++)
                {
                    if (k == 0 || k == -2) continue; // entradas
                    Vector3 c = Quaternion.Euler(0, 90 * lado, 0) * new Vector3(k * 9, 1.1f, -33);
                    if (M("valla-obra"))
                    {
                        for (int q = -2; q <= 2; q++)
                        {
                            Vector3 cq = Quaternion.Euler(0, 90 * lado, 0) * new Vector3(k * 9 + q * 1.7f, 0, -33);
                            Instanciador.Inst.AgregarProporcional("valla-obra", W(cq), WR(90 * lado), 1.7f * mEsc, false, Color.white, false);
                        }
                        Colisionador(W(c), new Vector3(8.5f, 2.2f, .3f) * mEsc, WR(90 * lado));
                    }
                    // barra amarilla de agarre sobre la barda (para saltar y agarrarse)
                    Vector3 ba = Quaternion.Euler(0, 90 * lado, 0) * new Vector3(k * 9 - 4.1f, 2.28f, -33);
                    Vector3 bb = Quaternion.Euler(0, 90 * lado, 0) * new Vector3(k * 9 + 4.1f, 2.28f, -33);
                    RielMundo(W(ba), W(bb), false, new Color(1f, .82f, .1f));
                    else B(c, new Vector3(8.5f, 2.2f, .15f), new Color(.85f, .55f, .15f), true, Tipo.Liso, 90 * lado);
                }
            // montículos de tierra (rampa y bajada)
            Rampa_(new Vector3(-14, 0, -10), 6, 6, 2.2f, 0, Tierra * 1.1f);
            Rampa_(new Vector3(-14, 0, 0), 6, 8, 2.2f, 180, Tierra * 1.1f);
            BrechaL("brecha_obra", "Salto de la obra", new Vector3(-14, 4, -5), new Vector3(6, 6, 4), 600);
            // andamio: rampa a una plataforma de 4 m
            B(new Vector3(14, 2, 18), new Vector3(10, 4, 10), new Color(.5f, .5f, .55f));
            Rampa_(new Vector3(14, 0, 4), 4, 12, 4, 0, Madera);
            Rampa_(new Vector3(14, 4, 23.5f), 4, 2, .8f, 0, Madera);
            for (int k = 0; k < 4; k++) B(new Vector3(9 + (k % 2) * 10, 6, 13 + (k / 2) * 10), new Vector3(.2f, 4, .2f), Amarillo, false);
            // half pipe de tubos de concreto
            Cuarto(new Vector3(-12, 0, 20), 8, 2.5f, 0, false);
            Cuarto(new Vector3(-12, 0, 12), 8, 2.5f, 180, false);
            // vigas para grind
            for (int k = 0; k < 3; k++)
                RielL(new Vector3(0 + k * 2.5f, .45f, -22), new Vector3(0 + k * 2.5f, .45f, -10), false);
            for (int k = 0; k < 3; k++) B(new Vector3(2.5f, .2f, -22 + k * 6), new Vector3(7, .4f, .4f), Madera);
            // tablas como kickers y conos
            Rampa_(new Vector3(22, 0, -16), 3, 3, 1f, 90, Madera);
            Rampa_(new Vector3(28, 0, -6), 3, 3, 1f, 0, Madera);
            for (int k = 0; k < 6; k++)
            {
                Vector3 p = W(new Vector3(-28 + k * 3, 0, -26));
                T(p).opaco.Cilindro(Matrix4x4.TRS(p + Vector3.up * .35f, Quaternion.identity, new Vector3(.35f, .7f, .35f)), 6, new Color(1f, .45f, .1f));
            }
            // grúa
            B(new Vector3(26, 15, 26), new Vector3(2, 30, 2), Amarillo);
            B(new Vector3(14, 30, 26), new Vector3(26, 1.2f, 1.2f), Amarillo, false);
            Letrero(new Vector3(26, 30.8f, 26), new Vector3(.6f, .6f, .6f), new Color(1f, .2f, .1f));
        }

        static void Estacion(Lugar l, Color col, string texto, Color neon)
        {
            Piso(34, new Color(.5f, .5f, .52f));
            Ed(new Vector3(0, 4.5f, 12), new Vector3(40, 9, 20), col);
            for (int k = -1; k <= 1; k++) B(new Vector3(k * 11, 2.4f, 1.9f), new Vector3(8, 4.6f, .3f), new Color(.15f, .15f, .17f), false);
            Ed(new Vector3(-24, 8, 12), new Vector3(6, 16, 6), col * .9f);
            Letrero(new Vector3(0, 7.5f, 1.8f), new Vector3(16, 1.4f, .3f), neon);
            Rampa_(new Vector3(24, 0, -8), 5, 6, 1.4f, 0);
            B(new Vector3(24, .7f, -2.5f), new Vector3(5, 1.4f, 5), Concreto);
            RielL(new Vector3(21.3f, 1.4f, -5), new Vector3(21.3f, 1.4f, 0), false);
            l.entrega = W(new Vector3(0, .1f, -4)); l.tieneEntrega = true;
        }

        static void Parque(Lugar l)
        {
            float semi = Mathf.Min(34, l.radio);
            Piso(semi, Pasto * 1.08f);
            // caminos en cruz
            B(new Vector3(0, .1f, 0), new Vector3(4, .04f, semi * 2), new Color(.75f, .7f, .6f), false);
            B(new Vector3(0, .1f, 0), new Vector3(semi * 2, .04f, 4), new Color(.75f, .7f, .6f), false);
            // fuente central
            Vector3 c = W(Vector3.zero);
            if (M("fuente")) Instanciador.Inst.AgregarProporcional("fuente", c, Quaternion.identity, 7f, false, Color.white);
            else
            {
                T(c).opaco.Cilindro(Matrix4x4.TRS(c + Vector3.up * .35f, Quaternion.identity, new Vector3(7, .7f, 7)), 12, Concreto);
                T(c).brillo.Cilindro(Matrix4x4.TRS(c + Vector3.up * .72f, Quaternion.identity, new Vector3(6.2f, .04f, 6.2f)), 12, new Color(.1f, .35f, .6f));
            }
            Colisionador(c + Vector3.up * .35f, new Vector3(5, .7f, 5), mRot);
            RielMundo(c + new Vector3(-3.4f, .72f, 0), c + new Vector3(0, .72f, 3.4f), false);
            for (int k = 0; k < 18; k++)
            {
                Vector3 p = W(new Vector3(R(-semi + 3, semi - 3), 0, R(-semi + 3, semi - 3)));
                if (Mathf.Abs(Vector3.Dot(p - c, mRot * Vector3.right)) < 4 || Mathf.Abs(Vector3.Dot(p - c, mRot * Vector3.forward)) < 4) continue;
                if ((p - c).magnitude < 6) continue;
                Arbol(p, R(.9f, 1.3f));
            }
            for (int k = 0; k < 4; k++) Banca(W(new Vector3(k < 2 ? -3.5f : 3.5f, .1f, (k % 2 == 0 ? -1 : 1) * 14)), WR(k < 2 ? 90 : -90));
            // jardineras de flores en cada cuadrante y un anillo alrededor de la fuente
            float dj = Mathf.Min(10f, semi * .35f);
            Flores(new Vector3(dj, 0, -dj), 3.2f, 34);
            Flores(new Vector3(-dj, 0, dj), 3.2f, 34);
            Flores(new Vector3(dj * 1.6f, 0, dj * .5f), 2.4f, 22);
            Flores(new Vector3(-dj * 1.6f, 0, -dj * .5f), 2.4f, 22);
            AnilloFlores(5.2f, 6.4f, 48);
            Rampa_(new Vector3(-16, 0, -16), 5, 5, 1.2f, 45, Pasto * .9f);
            Rampa_(new Vector3(16, 0, 16), 5, 5, 1.2f, 225, Pasto * .9f);
        }

        static readonly Color[] ColoresFlor =
        {
            new Color(.95f, .15f, .2f), new Color(1f, .85f, .1f), new Color(.65f, .25f, .85f), new Color(.98f, .98f, .95f),
            new Color(1f, .45f, .7f), new Color(1f, .5f, .1f), new Color(.3f, .45f, .95f),
        };
        static readonly Color Tallo = new Color(.2f, .45f, .15f), TierraJardin = new Color(.32f, .22f, .14f);

        /// <summary>Una flor: tallo, hojas y corola (dos pétalos cruzados) con su centro.</summary>
        static void Flor(Malla m, Vector3 p, Color col)
        {
            float alto = R(.25f, .55f);
            float giro = R(0, 90);
            Quaternion q = Quaternion.Euler(R(-8, 8), giro, R(-8, 8));
            m.Caja(Matrix4x4.TRS(p + q * new Vector3(0, alto * .5f, 0), q, new Vector3(.025f, alto, .025f)), Tallo);
            m.Caja(Matrix4x4.TRS(p + q * new Vector3(.05f, alto * .3f, 0), q * Quaternion.Euler(0, 0, -35), new Vector3(.1f, .012f, .05f)), Tallo * 1.15f);
            float t = R(.1f, .18f);
            Vector3 cab = p + q * new Vector3(0, alto, 0);
            m.Caja(Matrix4x4.TRS(cab, q, new Vector3(t, .03f, t * .45f)), col);
            m.Caja(Matrix4x4.TRS(cab, q * Quaternion.Euler(0, 90, 0), new Vector3(t, .03f, t * .45f)), col * .92f);
            m.Caja(Matrix4x4.TRS(cab + Vector3.up * .02f, q, new Vector3(.045f, .03f, .045f)), new Color(1f, .8f, .15f));
        }

        /// <summary>Jardinera redonda de flores (posición local del lugar).</summary>
        static void Flores(Vector3 local, float radio, int n)
        {
            Vector3 c = W(local);
            var t = T(c).opaco;
            t.Cilindro(Matrix4x4.TRS(c + Vector3.up * .06f, Quaternion.identity, new Vector3(radio * 2f, .12f, radio * 2f) * mEsc), 10, TierraJardin);
            // borde de piedra
            t.Tubo(c + Vector3.up * .13f, c + Vector3.up * .14f, radio * mEsc + .05f, new Color(.6f, .58f, .55f), 10);
            int paleta = rnd.Next(ColoresFlor.Length);
            for (int k = 0; k < n; k++)
            {
                float a = R(0, Mathf.PI * 2), r = Mathf.Sqrt(R(0, 1)) * (radio - .25f) * mEsc;
                Vector3 p = c + new Vector3(Mathf.Cos(a) * r, .12f, Mathf.Sin(a) * r);
                // dos o tres colores por jardinera, como las plantadas a mano
                Color col = ColoresFlor[(paleta + (rnd.Next(3) == 0 ? 2 : 0) + (k % 2)) % ColoresFlor.Length];
                Flor(t, p, col * R(.85f, 1.1f));
            }
        }

        static void AnilloFlores(float r0, float r1, int n)
        {
            for (int k = 0; k < n; k++)
            {
                float a = R(0, Mathf.PI * 2), r = R(r0, r1);
                Vector3 l = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (Mathf.Abs(l.x) < 2.6f || Mathf.Abs(l.z) < 2.6f) continue;   // no sobre los caminos
                Vector3 p = W(l) + Vector3.up * .1f;
                Flor(T(p).opaco, p, ColoresFlor[rnd.Next(ColoresFlor.Length)]);
            }
        }

        static void Plaza()
        {
            Piso(22, new Color(.72f, .6f, .5f));
            for (int k = 0; k < 6; k++)
            {
                Vector3 p = new Vector3(-15 + k * 6, 0, 8 + (k % 2) * 4);
                B(p + Vector3.up * .4f, new Vector3(1.2f, .8f, 1.2f), Madera);
                B(p + Vector3.up * 2.4f, new Vector3(.1f, 3.2f, .1f), Metal, false);
                Vector3 w = W(p + Vector3.up * 4f);
                T(w).opaco.Cilindro(Matrix4x4.TRS(w, mRot, new Vector3(3.2f, .25f, 3.2f) * mEsc), 8, Color.HSVToRGB(k / 6f, .6f, .9f));
            }
            // jardineras con bordes
            for (int k = -1; k <= 1; k += 2)
            {
                B(new Vector3(k * 12, .35f, -6), new Vector3(8, .7f, 2), ConcretoOsc);
                RielL(new Vector3(k * 12 - 4, .72f, -6.9f), new Vector3(k * 12 + 4, .72f, -6.9f), false);
            }
            // escenario con rampas
            B(new Vector3(0, .5f, -14), new Vector3(10, 1, 5), Madera);
            Rampa_(new Vector3(-7.5f, 0, -14), 5, 5, 1, 90, Madera);
            Rampa_(new Vector3(7.5f, 0, -14), 5, 5, 1, -90, Madera);
        }

        static void Muelle()
        {
            B(new Vector3(0, .6f, 4), new Vector3(50, 1.2f, 5), ConcretoOsc);
            Rampa_(new Vector3(-28, 0, 4), 5, 6, 1.2f, 90);
            Rampa_(new Vector3(28, 0, 4), 5, 6, 1.2f, -90);
            RielL(new Vector3(-25, 1.25f, 1.5f), new Vector3(25, 1.25f, 1.5f), false);
            for (int k = 0; k < 4; k++) B(new Vector3(-18 + k * 12, 1.8f, 5), new Vector3(2.4f, 1.2f, 2.4f), Madera);
        }

        static void EstacionTren()
        {
            // andén paralelo a la vía (la vía queda a la izquierda del frente)
            B(new Vector3(0, .5f, 0), new Vector3(4, 1, 30), Concreto, true, Tipo.Liso, 0);
            Rampa_(new Vector3(0, 0, -18), 4, 6, 1, 0);
            Rampa_(new Vector3(0, 0, 18), 4, 6, 1, 180);
            for (int k = -1; k <= 1; k++) B(new Vector3(0, 2.5f, k * 10), new Vector3(.2f, 3, .2f), Metal, false);
            B(new Vector3(0, 4.1f, 0), new Vector3(5, .2f, 24), new Color(.3f, .35f, .4f), false);
            Letrero(new Vector3(0, 3.6f, 0), new Vector3(.2f, .7f, 5), new Color(1f, .8f, .2f));
            RielL(new Vector3(1.8f, 1.05f, -14), new Vector3(1.8f, 1.05f, 14), false);
        }

        static void Casa(Lugar l)
        {
            Color muro = new Color(.95f, .85f, .7f);
            Ed(new Vector3(-3, 3.5f, 14), new Vector3(14, 7, 12), muro);
            // techo a dos aguas
            Vector3 p = W(new Vector3(-3, 7, 14));
            T(p).opaco.Cuna(Matrix4x4.TRS(W(new Vector3(-3, 7, 11)), mRot, new Vector3(15, 2.5f, 6) * mEsc), new Color(.6f, .25f, .2f));
            T(p).opaco.Cuna(Matrix4x4.TRS(W(new Vector3(-3, 7, 17)), mRot * Quaternion.Euler(0, 180, 0), new Vector3(15, 2.5f, 6) * mEsc), new Color(.6f, .25f, .2f));
            // cochera (zona de garaje)
            Ed(new Vector3(8, 2, 14), new Vector3(8, 4, 12), muro * .95f);
            B(new Vector3(8, 1.7f, 7.9f), new Vector3(6, 3.4f, .2f), new Color(.85f, .85f, .88f), false);
            B(new Vector3(8, .06f, 4), new Vector3(6, .08f, 8), Concreto, false);
            Rampa_(new Vector3(-12, 0, 4), 3, 3, .8f, 90);
            // buzón y letrero
            B(new Vector3(3, .6f, 1.5f), new Vector3(.15f, 1.2f, .15f), Metal);
            B(new Vector3(3, 1.3f, 1.5f), new Vector3(.5f, .35f, .7f), new Color(.2f, .4f, .8f));
            Letrero(new Vector3(-3, 5.5f, 7.9f), new Vector3(4, .8f, .2f), new Color(1f, .85f, .3f));
            // cerca
            for (int k = -1; k <= 1; k += 2) B(new Vector3(k * 14, .5f, 14), new Vector3(.15f, 1, 22), Blanco);
        }

        static void Patio()
        {
            // casita de perro
            B(new Vector3(2.5f, .5f, 2.5f), new Vector3(1.2f, 1, 1.4f), new Color(.6f, .35f, .2f));
            Vector3 p = W(new Vector3(2.5f, 1f, 2.5f));
            T(p).opaco.Cuna(Matrix4x4.TRS(p, mRot, new Vector3(1.4f, .5f, .8f) * mEsc), new Color(.75f, .2f, .15f));
            B(new Vector3(1.5f, .05f, 2), new Vector3(.4f, .1f, .4f), new Color(.7f, .2f, .2f), false);
        }

        static void Agua(Lugar l)
        {
            if (M("estacion-agua"))
            {
                Instanciador.Inst.AgregarProporcional("estacion-agua", W(Vector3.zero), Quaternion.LookRotation(l.frente), 1.9f, true, Color.white);
                Colisionador(W(new Vector3(0, 1, 0)), new Vector3(1.1f, 2, .8f), mRot);
            }
            else
            {
                B(new Vector3(0, 1, 0), new Vector3(1.2f, 2, .8f), new Color(.15f, .45f, .85f));
                B(new Vector3(0, 1.4f, -.42f), new Vector3(.8f, .6f, .05f), new Color(.6f, .85f, 1f), false);
            }
            Letrero(new Vector3(0, 2.6f, 0), new Vector3(.5f, .7f, .5f), new Color(.2f, .7f, 1f));
            CharcoLuz(W(new Vector3(0, 0, -1)), 2.5f, new Color(.2f, .5f, 1f) * .5f);
        }

        static void Tienda(Lugar l, Color neon)
        {
            if (datos.fuente == "procedural")
                Ed(new Vector3(0, 4.5f, 15), new Vector3(30, 9, 20), Color.Lerp(neon, Color.white, .75f));
            // toldo, escaparate y letrero
            Vector3 p = W(new Vector3(0, 3.6f, 4.2f));
            T(p).opaco.Cuna(Matrix4x4.TRS(W(new Vector3(0, 3.2f, 3.6f)), mRot, new Vector3(12, .9f, 2.4f) * mEsc), neon * .6f);
            B(new Vector3(-8, 2, 4.95f), new Vector3(8, 3, .1f), neon * .35f + new Color(.2f, .2f, .25f), false, Tipo.Neon);
            Letrero(new Vector3(0, 5.6f, 4.9f), new Vector3(10, 1.4f, .3f), neon);
            Rampa_(new Vector3(0, 0, 3), 3, 2, .35f, 180);
        }

        static void Restaurante(Lugar l)
        {
            Color neon = Color.HSVToRGB((l.nombre.GetHashCode() & 0xffff) / 65535f, .8f, 1f);
            Vector3 p = W(new Vector3(0, 3, 3.6f));
            T(p).opaco.Cuna(Matrix4x4.TRS(W(new Vector3(0, 2.8f, 3.4f)), mRot, new Vector3(6, .7f, 2) * mEsc), neon * .6f);
            Letrero(new Vector3(0, 4.3f, 4.6f), new Vector3(5, 1f, .25f), neon);
            B(new Vector3(-2.5f, .4f, 1.4f), new Vector3(.9f, .8f, .9f), Madera);
        }
    }
}
