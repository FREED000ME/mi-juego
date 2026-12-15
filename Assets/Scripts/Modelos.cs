using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>Atuendo del ciclista.</summary>
    public struct Atuendo
    {
        public Color casco, playera, pantalon, tenis, mochila, piel;
        public string formaCasco;
    }

    public class BiciVisual
    {
        public Transform raiz, ruedaDel, ruedaTras, manubrio, bielas, faro;
        public Vector3 asiento, manubrioPos, eje; // en coordenadas de la bici
        public float radio;
    }

    public class CiclistaVisual
    {
        public Transform raiz, torso, musloI, musloD, espinillaI, espinillaD;
        public Vector3 cadera;
    }

    public class VehiculoVisual
    {
        public Transform raiz;
        public readonly List<Transform> ruedas = new List<Transform>();
        public readonly List<GameObject> sirenaA = new List<GameObject>(), sirenaB = new List<GameObject>();
        public float largo, ancho, alto, radioRueda;
    }

    public class PersonaVisual
    {
        public Transform raiz, piernaI, piernaD, brazoI, brazoD;
    }

    public class PerroVisual
    {
        public Transform raiz, cola, cabeza;
        public readonly Transform[] patas = new Transform[4];
    }

    /// <summary>Modelos 3D hechos por código (bici, ciclista, autos 2027, peatones, perros, tren).</summary>
    public static class Modelos
    {
        static Material Mat => Mundo.matCiudad;

        static GameObject Pieza(Malla m, string nombre, Transform padre, Vector3 pos)
        {
            var go = m.Objeto(nombre, padre, Mat);
            go.transform.localPosition = pos;
            return go;
        }

        // ------------------------------------------------------------------ bici

        public static BiciVisual Bici(Articulo tipo, Color color, Transform padre)
        {
            var v = new BiciVisual();
            var raiz = new GameObject("Bici").transform;
            raiz.SetParent(padre, false);
            v.raiz = raiz;
            string f = tipo != null ? tipo.forma : "urbana";
            float r = f == "bmx" ? .27f : (f == "montana" || f == "fat" ? .36f : .34f);
            float ancho = f == "fat" ? .12f : (f == "montana" ? .07f : (f == "carreras" || f == "fixie" ? .035f : .05f));
            float dist = f == "bmx" ? .48f : .53f;
            v.radio = r;
            Color goma = new Color(.08f, .08f, .09f), metal = new Color(.7f, .72f, .75f), negro = new Color(.12f, .12f, .13f);
            Vector3 tras = new Vector3(0, r, -dist), del = new Vector3(0, r, dist);
            Vector3 eje = new Vector3(0, r * .85f + .05f, -.04f);
            float altoAsiento = f == "bmx" ? .78f : (f == "carreras" ? 1.0f : .95f);
            Vector3 asiento = new Vector3(0, altoAsiento, -.24f);
            Vector3 cabeza = new Vector3(0, f == "bmx" ? .85f : .95f, dist - .14f);
            Vector3 cabezaBaja = new Vector3(0, cabeza.y - .2f, cabeza.z + .04f);
            v.asiento = asiento; v.eje = eje;

            var m = new Malla();
            m.Tubo(eje, asiento, .028f, color);
            m.Tubo(eje, cabezaBaja, .032f, color);
            m.Tubo(asiento + new Vector3(0, -.06f, .02f), cabeza, .026f, color);
            m.Tubo(cabezaBaja, cabeza, .034f, color);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 o = new Vector3(.055f * lado, 0, 0);
                m.Tubo(eje + o, tras + o, .016f, color);
                m.Tubo(asiento + new Vector3(0, -.08f, 0) + o, tras + o, .015f, color);
            }
            if (f == "electrica")
                m.Caja(Matrix4x4.TRS(Vector3.Lerp(eje, cabezaBaja, .45f), Quaternion.LookRotation(cabezaBaja - eje) , new Vector3(.1f, .1f, .38f)), negro);
            if (f == "montana" || f == "fat")
                m.Caja(Matrix4x4.TRS(Vector3.Lerp(asiento, eje, .5f) + new Vector3(0, 0, -.12f), Quaternion.identity, new Vector3(.06f, .14f, .06f)), new Color(1f, .5f, .1f));
            // asiento y tija
            m.Tubo(asiento, asiento + new Vector3(0, .08f, 0), .015f, metal);
            m.Caja(Matrix4x4.TRS(asiento + new Vector3(0, .1f, .02f), Quaternion.identity, new Vector3(.14f, .05f, .26f)), negro);
            // portabotella con botella
            m.Cilindro(Matrix4x4.TRS(Vector3.Lerp(eje, cabezaBaja, .4f) + new Vector3(0, .07f, 0), Quaternion.LookRotation(cabezaBaja - eje) * Quaternion.Euler(90, 0, 0), new Vector3(.07f, .2f, .07f)), 6, new Color(.3f, .7f, 1f));
            Pieza(m, "Cuadro", raiz, Vector3.zero);

            v.ruedaTras = Rueda(raiz, tras, r, ancho, goma, metal, "RuedaTras");
            // horquilla + rueda delantera + manubrio giran juntos
            var man = new GameObject("Direccion").transform;
            man.SetParent(raiz, false);
            man.localPosition = cabeza;
            v.manubrio = man;
            var mm = new Malla();
            Vector3 dl = del - cabeza;
            for (int lado = -1; lado <= 1; lado += 2) mm.Tubo(new Vector3(.05f * lado, -.18f, .02f), dl + new Vector3(.05f * lado, 0, 0), .017f, color);
            float anchoMan = f == "carreras" ? .42f : (f == "bmx" ? .7f : .6f);
            mm.Tubo(Vector3.zero, new Vector3(0, .12f, -.02f), .02f, metal);
            if (f == "bmx")
            {
                mm.Tubo(new Vector3(-anchoMan * .5f, .25f, -.05f), new Vector3(anchoMan * .5f, .25f, -.05f), .016f, metal);
                mm.Tubo(new Vector3(-.12f, .12f, -.02f), new Vector3(-.2f, .25f, -.05f), .014f, metal);
                mm.Tubo(new Vector3(.12f, .12f, -.02f), new Vector3(.2f, .25f, -.05f), .014f, metal);
                mm.Tubo(new Vector3(-.12f, .12f, -.02f), new Vector3(.12f, .12f, -.02f), .014f, metal);
            }
            else mm.Tubo(new Vector3(-anchoMan * .5f, .13f, -.04f), new Vector3(anchoMan * .5f, .13f, -.04f), .016f, metal);
            mm.Caja(Matrix4x4.TRS(new Vector3(0, .06f, .1f), Quaternion.identity, new Vector3(.08f, .05f, .06f)), new Color(1f, 1f, .95f), Tipo.Lampara);
            Pieza(mm, "Manubrio", man, Vector3.zero);
            v.manubrioPos = cabeza + new Vector3(0, f == "bmx" ? .25f : .13f, -.04f);
            v.ruedaDel = Rueda(man, dl, r, ancho, goma, metal, "RuedaDel");
            var faro = new GameObject("Faro").transform;
            faro.SetParent(man, false);
            faro.localPosition = new Vector3(0, .06f, .14f);
            v.faro = faro;

            // bielas y pedales
            var bie = new GameObject("Bielas").transform;
            bie.SetParent(raiz, false);
            bie.localPosition = eje;
            v.bielas = bie;
            var mb = new Malla();
            mb.Cilindro(Matrix4x4.TRS(new Vector3(.07f, 0, 0), Quaternion.Euler(0, 0, 90), new Vector3(.2f, .015f, .2f)), 10, metal);
            mb.Caja(Matrix4x4.TRS(new Vector3(.09f, -.085f, 0), Quaternion.identity, new Vector3(.02f, .17f, .03f)), metal);
            mb.Caja(Matrix4x4.TRS(new Vector3(-.09f, .085f, 0), Quaternion.identity, new Vector3(.02f, .17f, .03f)), metal);
            mb.Caja(Matrix4x4.TRS(new Vector3(.14f, -.17f, 0), Quaternion.identity, new Vector3(.09f, .02f, .1f)), negro);
            mb.Caja(Matrix4x4.TRS(new Vector3(-.14f, .17f, 0), Quaternion.identity, new Vector3(.09f, .02f, .1f)), negro);
            Pieza(mb, "Pedales", bie, Vector3.zero);
            return v;
        }

        static Transform Rueda(Transform padre, Vector3 pos, float r, float ancho, Color goma, Color metal, string nombre)
        {
            var m = new Malla();
            Quaternion eje = Quaternion.Euler(0, 0, 90);
            m.Cilindro(Matrix4x4.TRS(Vector3.zero, eje, new Vector3(r * 2, ancho, r * 2)), 14, goma);
            m.Cilindro(Matrix4x4.TRS(Vector3.zero, eje, new Vector3(r * 1.72f, ancho + .012f, r * 1.72f)), 14, metal * .9f, Tipo.Liso, new Color(.35f, .36f, .38f));
            m.Cilindro(Matrix4x4.TRS(Vector3.zero, eje, new Vector3(.06f, .11f, .06f)), 6, metal);
            for (int i = 0; i < 3; i++) // rayos visibles al girar
                m.Caja(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(i * 60, 0, 0), new Vector3(ancho + .02f, r * 1.7f, .015f)), metal);
            var go = Pieza(m, nombre, padre, pos);
            return go.transform;
        }

        // ------------------------------------------------------------------ ciclista

        public static CiclistaVisual Ciclista(Atuendo a, BiciVisual bici, Transform padre)
        {
            var c = new CiclistaVisual();
            var raiz = new GameObject("Ciclista").transform;
            raiz.SetParent(padre, false);
            c.raiz = raiz;
            Vector3 cadera = bici.asiento + new Vector3(0, .12f, 0);
            c.cadera = cadera;
            Vector3 hombros = Vector3.Lerp(cadera, bici.manubrioPos, .55f) + new Vector3(0, .42f, -.05f);

            // torso (con cabeza, casco y mochila) en un pivote en la cadera
            var torso = new GameObject("Torso").transform;
            torso.SetParent(raiz, false);
            torso.localPosition = cadera;
            Vector3 eje = hombros - cadera;
            torso.localRotation = Quaternion.FromToRotation(Vector3.up, eje.normalized);
            c.torso = torso;
            float largo = eje.magnitude;
            var mt = new Malla();
            mt.Caja(Matrix4x4.TRS(new Vector3(0, largo * .5f, 0), Quaternion.identity, new Vector3(.36f, largo + .08f, .22f)), a.playera);
            mt.Caja(Matrix4x4.TRS(new Vector3(0, .04f, 0), Quaternion.identity, new Vector3(.34f, .16f, .22f)), a.pantalon);
            Vector3 cab = new Vector3(0, largo + .2f, .06f);
            mt.Esfera(Matrix4x4.TRS(cab, Quaternion.identity, new Vector3(.23f, .26f, .24f)), a.piel, 8);
            mt.Tubo(new Vector3(0, largo, 0), cab, .05f, a.piel, 5);
            switch (a.formaCasco)
            {
                case "gorra":
                    mt.Esfera(Matrix4x4.TRS(cab + new Vector3(0, .07f, -.01f), Quaternion.identity, new Vector3(.25f, .16f, .26f)), a.casco, 8);
                    mt.Caja(Matrix4x4.TRS(cab + new Vector3(0, .06f, -.16f), Quaternion.identity, new Vector3(.2f, .02f, .12f)), a.casco);
                    break;
                case "integral":
                    mt.Esfera(Matrix4x4.TRS(cab + new Vector3(0, .02f, -.01f), Quaternion.identity, new Vector3(.31f, .33f, .32f)), a.casco, 8);
                    mt.Caja(Matrix4x4.TRS(cab + new Vector3(0, -.02f, .14f), Quaternion.identity, new Vector3(.22f, .1f, .06f)), new Color(.1f, .1f, .12f));
                    break;
                case "aero":
                    mt.Esfera(Matrix4x4.TRS(cab + new Vector3(0, .07f, -.06f), Quaternion.Euler(-15, 0, 0), new Vector3(.27f, .2f, .42f)), a.casco, 8);
                    break;
                default:
                    mt.Esfera(Matrix4x4.TRS(cab + new Vector3(0, .07f, -.01f), Quaternion.identity, new Vector3(.28f, .2f, .32f)), a.casco, 8);
                    break;
            }
            // mochila térmica de reparto
            mt.Caja(Matrix4x4.TRS(new Vector3(0, largo * .62f, -.28f), Quaternion.identity, new Vector3(.44f, .44f, .34f)), a.mochila);
            mt.Caja(Matrix4x4.TRS(new Vector3(0, largo * .62f, -.452f), Quaternion.identity, new Vector3(.3f, .1f, .01f)), Color.white, Tipo.Neon);
            Pieza(mt, "TorsoMalla", torso, Vector3.zero);

            // brazos: de los hombros al manubrio (fijos respecto a la bici)
            var mbz = new Malla();
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 h = hombros + new Vector3(.19f * lado, -.03f, 0);
                Vector3 mano = bici.manubrioPos + new Vector3((bici.manubrioPos.y < .95f ? .3f : .25f) * lado, 0, 0);
                Vector3 codo = Vector3.Lerp(h, mano, .5f) + new Vector3(.06f * lado, -.04f, -.02f);
                mbz.Tubo(h, codo, .05f, a.playera, 6);
                mbz.Tubo(codo, mano, .042f, a.piel, 6);
                mbz.Esfera(Matrix4x4.TRS(mano, Quaternion.identity, Vector3.one * .08f), a.piel, 6);
            }
            Pieza(mbz, "Brazos", raiz, Vector3.zero);

            // piernas: muslo y espinilla con pivote (se orientan cada cuadro hacia los pedales)
            for (int lado = -1; lado <= 1; lado += 2)
            {
                var muslo = Segmento(raiz, cadera + new Vector3(.1f * lado, 0, 0), .44f, .075f, a.pantalon, null);
                var espinilla = Segmento(raiz, Vector3.zero, .44f, .058f, a.piel, a.tenis);
                if (lado < 0) { c.musloI = muslo; c.espinillaI = espinilla; }
                else { c.musloD = muslo; c.espinillaD = espinilla; }
            }
            return c;
        }

        /// <summary>Segmento de extremidad con el pivote arriba que cuelga hacia -Y.</summary>
        static Transform Segmento(Transform padre, Vector3 pos, float largo, float grosor, Color col, Color? pie)
        {
            var m = new Malla();
            m.Caja(Matrix4x4.TRS(new Vector3(0, -largo * .5f, 0), Quaternion.identity, new Vector3(grosor * 2, largo, grosor * 2)), col);
            if (pie.HasValue) m.Caja(Matrix4x4.TRS(new Vector3(0, -largo - .02f, .05f), Quaternion.identity, new Vector3(.1f, .07f, .24f)), pie.Value);
            var go = Pieza(m, "Segmento", padre, pos);
            return go.transform;
        }

        /// <summary>Coloca una pierna (IK de dos huesos) para que el pie quede en el pedal.</summary>
        public static void Pierna(Transform muslo, Transform espinilla, Vector3 cadera, Vector3 pie, float l1 = .44f, float l2 = .44f)
        {
            Vector3 d = pie - cadera;
            float dist = Mathf.Clamp(d.magnitude, .05f, l1 + l2 - .001f);
            Vector3 dir = d.normalized;
            float a = (l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist);
            float ang = Mathf.Acos(Mathf.Clamp(a, -1, 1));
            Vector3 lateral = Vector3.right;
            Vector3 adelante = Vector3.Cross(lateral, dir).normalized; // perpendicular a dir en el plano YZ
            if (adelante.z < 0) adelante = -adelante;
            Vector3 rodilla = cadera + (dir * Mathf.Cos(ang) + adelante * Mathf.Sin(ang)) * l1;
            muslo.localPosition = cadera;
            muslo.localRotation = Quaternion.FromToRotation(Vector3.down, (rodilla - cadera).normalized);
            espinilla.localPosition = rodilla;
            espinilla.localRotation = Quaternion.FromToRotation(Vector3.down, (pie - rodilla).normalized);
        }

        // ------------------------------------------------------------------ vehículos 2027

        public static VehiculoVisual Vehiculo(string tipo, Color color, Transform padre)
        {
            var v = new VehiculoVisual();
            var raiz = new GameObject("Vehiculo_" + tipo).transform;
            raiz.SetParent(padre, false);
            v.raiz = raiz;
            var m = new Malla();
            Color vidrio = new Color(.12f, .16f, .22f);
            Color negro = new Color(.1f, .1f, .11f);
            float L, Wd, hb, H, capo, cajuela, rr = .36f;
            switch (tipo)
            {
                case "suv": L = 4.9f; Wd = 2f; hb = 1.05f; H = 1.75f; capo = 1.15f; cajuela = .35f; rr = .4f; break;
                case "compacto": L = 4.1f; Wd = 1.82f; hb = .95f; H = 1.56f; capo = .85f; cajuela = .45f; break;
                case "deportivo": L = 4.6f; Wd = 1.96f; hb = .78f; H = 1.22f; capo = 1.55f; cajuela = .85f; break;
                case "pickup": L = 5.7f; Wd = 2.06f; hb = 1.12f; H = 1.92f; capo = 1.3f; cajuela = 2.1f; rr = .42f; break;
                case "ambulancia": L = 6.3f; Wd = 2.2f; hb = 1.05f; H = 2.75f; capo = 1.1f; cajuela = 0f; rr = .4f; break;
                case "bomberos": L = 9.2f; Wd = 2.5f; hb = 1.3f; H = 3.2f; capo = .3f; cajuela = 0f; rr = .52f; break;
                case "escolar": L = 11f; Wd = 2.5f; hb = 1.2f; H = 3.1f; capo = 1.4f; cajuela = 0f; rr = .5f; break;
                case "mezcladora": L = 8.5f; Wd = 2.5f; hb = 1.3f; H = 3.1f; capo = .3f; cajuela = 0f; rr = .52f; break;
                default: L = 4.8f; Wd = 1.9f; hb = .9f; H = 1.46f; capo = 1.3f; cajuela = .95f; break; // sedan, taxi, policia
            }
            v.largo = L; v.ancho = Wd; v.alto = H; v.radioRueda = rr;
            float z0 = -L * .5f, z1 = L * .5f, w = Wd * .5f, piso = rr * .75f;

            // modelo de Meshy (uno por familia, reescalado y pintado)
            string meshy = ModeloVehiculo(tipo);
            if (meshy != null && ModelosForja.Tiene(meshy))
            {
                Color tinte = tipo == "taxi" ? new Color(1f, .82f, .15f) : (tipo == "policia" || tipo == "ambulancia" || tipo == "bomberos" || tipo == "escolar" ? Color.white : color);
                var go = ModelosForja.Objeto(meshy, raiz, L, false, tinte, true, true);
                if (go != null)
                {
                    go.transform.localPosition = new Vector3(0, 0, 0);
                    if (tipo == "deportivo") go.transform.localScale = new Vector3(1.02f, .82f, 1f);
                    Sirenas(v, tipo, H, z1, capo, raiz);
                    return v;
                }
            }

            // carrocería baja con frente afilado
            m.Hexaedro(new[]
            {
                new Vector3(-w, piso, z0), new Vector3(w, piso, z0), new Vector3(w, piso, z1 - .1f), new Vector3(-w, piso, z1 - .1f),
                new Vector3(-w + .04f, hb, z0 + .12f), new Vector3(w - .04f, hb, z0 + .12f), new Vector3(w - .04f, hb, z1 - .32f), new Vector3(-w + .04f, hb, z1 - .32f),
            }, color);

            bool caja = tipo == "ambulancia" || tipo == "bomberos" || tipo == "escolar" || tipo == "mezcladora";
            if (!caja)
            {
                float cz0 = z0 + cajuela, cz1 = z1 - capo;
                if (tipo == "pickup") cz0 = cz1 - 1.9f;
                m.Hexaedro(new[]
                {
                    new Vector3(-w + .07f, hb, cz0), new Vector3(w - .07f, hb, cz0), new Vector3(w - .07f, hb, cz1), new Vector3(-w + .07f, hb, cz1),
                    new Vector3(-w + .22f, H, cz0 + .55f), new Vector3(w - .22f, H, cz0 + .55f), new Vector3(w - .22f, H, cz1 - .75f), new Vector3(-w + .22f, H, cz1 - .75f),
                }, vidrio, Tipo.Liso, 0, tipo == "policia" ? Color.white : color * .85f);
                // pilares
                m.Caja(new Vector3(-w + .12f, (hb + H) * .5f, (cz0 + cz1) * .5f + .05f), new Vector3(.06f, H - hb, .12f), color * .8f);
                m.Caja(new Vector3(w - .12f, (hb + H) * .5f, (cz0 + cz1) * .5f + .05f), new Vector3(.06f, H - hb, .12f), color * .8f);
                if (tipo == "pickup")
                {
                    float bz0 = z0 + .1f, bz1 = cz0 - .1f;
                    m.Caja(new Vector3(-w + .06f, hb + .28f, (bz0 + bz1) * .5f), new Vector3(.1f, .55f, bz1 - bz0), color);
                    m.Caja(new Vector3(w - .06f, hb + .28f, (bz0 + bz1) * .5f), new Vector3(.1f, .55f, bz1 - bz0), color);
                    m.Caja(new Vector3(0, hb + .28f, bz0), new Vector3(Wd - .1f, .55f, .1f), color);
                }
            }
            else
            {
                float cabina = tipo == "escolar" ? 0f : 2.0f;
                if (tipo == "escolar")
                {
                    m.Caja(new Vector3(0, (hb + H) * .5f, -.4f), new Vector3(Wd - .06f, H - hb, L - 2.2f), color);
                    for (float z = z0 + .8f; z < z1 - 2.4f; z += 1.25f)
                        for (int lado = -1; lado <= 1; lado += 2)
                            m.Caja(new Vector3((w - .02f) * lado, H - .65f, z), new Vector3(.04f, .75f, 1f), vidrio);
                    m.Caja(new Vector3(0, H - .55f, z1 - 2.15f), new Vector3(Wd - .3f, .9f, .05f), vidrio);
                    for (int lado = -1; lado <= 1; lado += 2)
                        m.Caja(new Vector3((w + .005f) * lado, hb + .35f, -.4f), new Vector3(.02f, .12f, L - 2.4f), negro);
                    m.Caja(new Vector3(-w - .25f, hb + .6f, z1 - 2.7f), new Vector3(.4f, .4f, .04f), new Color(.9f, .1f, .1f), Tipo.Neon);
                }
                else
                {
                    // cabina delantera + caja/cuerpo trasero
                    m.Hexaedro(new[]
                    {
                        new Vector3(-w + .05f, hb, z1 - cabina - capo), new Vector3(w - .05f, hb, z1 - cabina - capo), new Vector3(w - .05f, hb, z1 - capo), new Vector3(-w + .05f, hb, z1 - capo),
                        new Vector3(-w + .1f, H - .4f, z1 - cabina - capo), new Vector3(w - .1f, H - .4f, z1 - cabina - capo), new Vector3(w - .1f, H - .4f, z1 - capo - .5f), new Vector3(-w + .1f, H - .4f, z1 - capo - .5f),
                    }, vidrio, Tipo.Liso, 0, color);
                    float cz1 = z1 - cabina - capo - .1f;
                    if (tipo == "mezcladora")
                    {
                        m.Caja(new Vector3(0, hb + .1f, (z0 + cz1) * .5f), new Vector3(Wd - .3f, .3f, cz1 - z0), negro);
                        m.Cilindro(Matrix4x4.TRS(new Vector3(0, hb + 1.2f, (z0 + cz1) * .5f), Quaternion.Euler(78, 0, 0), new Vector3(2.1f, cz1 - z0 - .4f, 2.1f)), 10, new Color(.85f, .85f, .82f));
                    }
                    else
                    {
                        m.Caja(new Vector3(0, (hb + H) * .5f, (z0 + cz1) * .5f), new Vector3(Wd, H - hb, cz1 - z0), tipo == "ambulancia" ? Color.white : color);
                        if (tipo == "ambulancia")
                        {
                            for (int lado = -1; lado <= 1; lado += 2)
                            {
                                m.Caja(new Vector3((w + .01f) * lado, hb + .55f, (z0 + cz1) * .5f), new Vector3(.02f, .25f, cz1 - z0), new Color(.9f, .15f, .15f));
                                m.Caja(new Vector3((w + .01f) * lado, hb + .85f, (z0 + cz1) * .5f), new Vector3(.02f, .12f, cz1 - z0), new Color(1f, .6f, .1f));
                            }
                            m.Caja(new Vector3(0, H + .01f, (z0 + cz1) * .5f), new Vector3(.4f, .02f, 1.4f), new Color(.9f, .15f, .15f));
                            m.Caja(new Vector3(0, H + .01f, (z0 + cz1) * .5f), new Vector3(1.4f, .02f, .4f), new Color(.9f, .15f, .15f));
                        }
                        if (tipo == "bomberos")
                        {
                            for (int lado = -1; lado <= 1; lado += 2)
                                m.Caja(new Vector3((w + .01f) * lado, hb + .45f, (z0 + cz1) * .5f), new Vector3(.02f, .12f, cz1 - z0), new Color(.95f, .9f, .3f));
                            for (int lado = -1; lado <= 1; lado += 2)
                                m.Caja(new Vector3(.45f * lado, H + .25f, (z0 + cz1) * .5f + .3f), new Vector3(.08f, .08f, cz1 - z0 + 1.5f), new Color(.8f, .82f, .85f));
                            for (float z = z0 + .4f; z < cz1 + 1f; z += .5f)
                                m.Caja(new Vector3(0, H + .25f, z), new Vector3(.9f, .05f, .05f), new Color(.8f, .82f, .85f));
                        }
                    }
                }
            }

            // barras de luz LED de lado a lado (estilo 2027)
            m.Caja(new Vector3(0, hb - .12f, z1 - .1f), new Vector3(Wd - .25f, .07f, .05f), new Color(1f, .97f, .9f), Tipo.Lampara);
            m.Caja(new Vector3(0, hb - .1f, z0 - .005f), new Vector3(Wd - .2f, .07f, .03f), new Color(1f, .1f, .08f), Tipo.Neon);
            m.Caja(new Vector3(0, piso + .1f, z1 - .06f), new Vector3(Wd - .5f, .16f, .05f), negro);
            // manijas al ras y espejos
            for (int lado = -1; lado <= 1; lado += 2)
            {
                m.Caja(new Vector3((w + .02f) * lado, hb + .1f, z1 - capo - .2f), new Vector3(.12f, .08f, .16f), negro);
                m.Caja(new Vector3((w - .01f) * lado, hb - .2f, 0), new Vector3(.03f, .03f, .3f), color * .7f);
            }
            if (tipo == "policia")
            {
                for (int lado = -1; lado <= 1; lado += 2)
                    m.Caja(new Vector3((w + .005f) * lado, (piso + hb) * .5f + .05f, .1f), new Vector3(.02f, hb - piso - .15f, 1.9f), new Color(.08f, .08f, .1f));
            }
            if (tipo == "taxi")
                m.Caja(new Vector3(0, H + .12f, -.1f), new Vector3(.55f, .2f, .25f), new Color(1f, .95f, .7f), Tipo.Lampara);

            Pieza(m, "Carroceria", raiz, Vector3.zero);

            // ruedas
            float ejeDel = z1 - Mathf.Max(capo * .55f, .9f), ejeTras = z0 + Mathf.Max(.9f, L * .18f);
            if (tipo == "escolar") ejeDel = z1 - 1.0f;
            foreach (float z in new[] { ejeDel, ejeTras })
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    var mr = new Malla();
                    mr.Cilindro(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, 90), new Vector3(rr * 2, .26f, rr * 2)), 12, negro);
                    mr.Cilindro(Matrix4x4.TRS(new Vector3(.01f * lado, 0, 0), Quaternion.Euler(0, 0, 90), new Vector3(rr * 1.3f, .27f, rr * 1.3f)), 8, new Color(.6f, .62f, .66f));
                    v.ruedas.Add(Pieza(mr, "Rueda", raiz, new Vector3((w - .18f) * lado, rr, z)).transform);
                }

            Sirenas(v, tipo, H, z1, capo, raiz);
            return v;
        }

        static string ModeloVehiculo(string tipo)
        {
            switch (tipo)
            {
                case "sedan": case "taxi": case "deportivo": case "compacto": return "auto-sedan";
                case "suv": return "auto-suv";
                case "pickup": return "auto-pickup";
                case "policia": return "patrulla";
                case "ambulancia": return "ambulancia";
                case "bomberos": return "bomberos";
                case "escolar": return "autobus-escolar";
                default: return null;
            }
        }

        static void Sirenas(VehiculoVisual v, string tipo, float H, float z1, float capo, Transform raiz)
        {
            bool caja = tipo == "ambulancia" || tipo == "bomberos";
            if (tipo == "policia" || tipo == "ambulancia" || tipo == "bomberos")
            {
                float yS = (caja ? H : H) + .12f;
                float zS = caja ? z1 - capo - 1.2f : -.1f;
                Color ca = tipo == "policia" ? new Color(.2f, .4f, 1f) : new Color(1f, .15f, .1f);
                Color cb = tipo == "policia" ? new Color(1f, .1f, .1f) : (tipo == "ambulancia" ? Color.white : new Color(1f, .15f, .1f));
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    var ms = new Malla();
                    ms.Caja(Vector3.zero, new Vector3(.5f, .14f, .22f), lado < 0 ? ca : cb);
                    ms.Caja(Vector3.zero, new Vector3(1.4f, .5f, 1.1f), (lado < 0 ? ca : cb) * .18f);
                    var go = ms.Objeto("Sirena", raiz, Mundo.matBrillo);
                    go.transform.localPosition = new Vector3(.32f * lado, yS, zS);
                    (lado < 0 ? v.sirenaA : v.sirenaB).Add(go);
                    var mbase = new Malla();
                    mbase.Caja(Vector3.zero, new Vector3(.55f, .1f, .25f), new Color(.15f, .15f, .17f));
                    Pieza(mbase, "BaseSirena", raiz, new Vector3(.32f * lado, yS - .1f, zS));
                }
            }
        }

        // ------------------------------------------------------------------ peatones

        public static PersonaVisual Persona(Color ropa, Color pantalon, Color piel, Color pelo, float escala, Transform padre)
        {
            var p = new PersonaVisual();
            var raiz = new GameObject("Persona").transform;
            raiz.SetParent(padre, false);
            raiz.localScale = Vector3.one * escala;
            p.raiz = raiz;
            var m = new Malla();
            m.Caja(new Vector3(0, 1.22f, 0), new Vector3(.42f, .62f, .24f), ropa);
            m.Esfera(Matrix4x4.TRS(new Vector3(0, 1.68f, 0), Quaternion.identity, new Vector3(.24f, .28f, .25f)), piel, 8);
            m.Esfera(Matrix4x4.TRS(new Vector3(0, 1.75f, -.02f), Quaternion.identity, new Vector3(.26f, .2f, .27f)), pelo, 8);
            m.Tubo(new Vector3(0, 1.52f, 0), new Vector3(0, 1.6f, 0), .05f, piel, 5);
            Pieza(m, "Cuerpo", raiz, Vector3.zero);
            p.piernaI = Segmento(raiz, new Vector3(-.11f, .92f, 0), .9f, .075f, pantalon, new Color(.15f, .15f, .15f));
            p.piernaD = Segmento(raiz, new Vector3(.11f, .92f, 0), .9f, .075f, pantalon, new Color(.15f, .15f, .15f));
            p.brazoI = Segmento(raiz, new Vector3(-.26f, 1.5f, 0), .62f, .055f, ropa, null);
            p.brazoD = Segmento(raiz, new Vector3(.26f, 1.5f, 0), .62f, .055f, ropa, null);
            return p;
        }

        public static PerroVisual Perro(Color pelaje, float escala, Transform padre)
        {
            var d = new PerroVisual();
            var raiz = new GameObject("Perro").transform;
            raiz.SetParent(padre, false);
            raiz.localScale = Vector3.one * escala;
            d.raiz = raiz;
            var m = new Malla();
            m.Caja(new Vector3(0, .55f, 0), new Vector3(.34f, .32f, .8f), pelaje);
            Pieza(m, "Cuerpo", raiz, Vector3.zero);
            var cab = new GameObject("Cabeza").transform;
            cab.SetParent(raiz, false);
            cab.localPosition = new Vector3(0, .72f, .42f);
            d.cabeza = cab;
            var mc = new Malla();
            mc.Caja(new Vector3(0, .05f, .06f), new Vector3(.28f, .26f, .28f), pelaje);
            mc.Caja(new Vector3(0, -.02f, .25f), new Vector3(.16f, .14f, .18f), pelaje * .85f);
            mc.Caja(new Vector3(0, .03f, .345f), new Vector3(.07f, .05f, .03f), new Color(.05f, .05f, .05f));
            mc.Caja(new Vector3(-.12f, .14f, .02f), new Vector3(.06f, .16f, .1f), pelaje * .7f);
            mc.Caja(new Vector3(.12f, .14f, .02f), new Vector3(.06f, .16f, .1f), pelaje * .7f);
            mc.Caja(new Vector3(-.07f, .1f, .2f), new Vector3(.04f, .04f, .02f), new Color(.05f, .05f, .05f));
            mc.Caja(new Vector3(.07f, .1f, .2f), new Vector3(.04f, .04f, .02f), new Color(.05f, .05f, .05f));
            Pieza(mc, "CabezaMalla", cab, Vector3.zero);
            Vector3[] patas = { new Vector3(-.12f, .42f, .3f), new Vector3(.12f, .42f, .3f), new Vector3(-.12f, .42f, -.3f), new Vector3(.12f, .42f, -.3f) };
            for (int i = 0; i < 4; i++) d.patas[i] = Segmento(raiz, patas[i], .42f, .05f, pelaje, null);
            d.cola = Segmento(raiz, new Vector3(0, .66f, -.4f), .3f, .035f, pelaje, null);
            d.cola.localRotation = Quaternion.Euler(-140, 0, 0);
            return d;
        }

        // ------------------------------------------------------------------ tren

        public static Transform Vagon(bool locomotora, Transform padre)
        {
            var m = new Malla();
            float L = locomotora ? 18f : 16f, W = 3f, H = 4.1f;
            Color blanco = new Color(.92f, .93f, .95f), franja = new Color(.85f, .15f, .2f), vidrio = new Color(.12f, .15f, .2f);
            if (locomotora)
            {
                m.Caja(new Vector3(0, .5f + (H - .5f) * .5f, -2f), new Vector3(W, H - .5f, L - 4f), blanco);
                m.Hexaedro(new[]
                {
                    new Vector3(-W * .5f, .5f, L * .5f - 4f), new Vector3(W * .5f, .5f, L * .5f - 4f), new Vector3(W * .5f - .3f, .5f, L * .5f), new Vector3(-W * .5f + .3f, .5f, L * .5f),
                    new Vector3(-W * .5f, H, L * .5f - 4f), new Vector3(W * .5f, H, L * .5f - 4f), new Vector3(W * .5f - .5f, 2.2f, L * .5f - .3f), new Vector3(-W * .5f + .5f, 2.2f, L * .5f - .3f),
                }, blanco);
                m.Caja(new Vector3(0, 1.05f, L * .5f - .05f), new Vector3(W - .9f, .14f, .1f), new Color(1f, .97f, .85f), Tipo.Lampara);
                m.Caja(new Vector3(0, 3.1f, L * .5f - 2.6f), new Vector3(W - .5f, .7f, 1.8f), vidrio);
            }
            else m.Caja(new Vector3(0, .5f + (H - .5f) * .5f, 0), new Vector3(W, H - .5f, L), blanco);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                m.Caja(new Vector3((W * .5f + .01f) * lado, 1.3f, locomotora ? -2f : 0), new Vector3(.02f, .3f, L - (locomotora ? 4.2f : .2f)), franja);
                for (float z = -L * .5f + 1.5f; z < L * .5f - (locomotora ? 5f : 1.5f); z += 2.4f)
                    m.Caja(new Vector3((W * .5f + .01f) * lado, 2.7f, z), new Vector3(.02f, 1f, 1.6f), vidrio);
            }
            m.Caja(new Vector3(0, .35f, -L * .3f), new Vector3(W - .6f, .7f, 2.4f), new Color(.15f, .15f, .17f));
            m.Caja(new Vector3(0, .35f, L * .3f), new Vector3(W - .6f, .7f, 2.4f), new Color(.15f, .15f, .17f));
            var go = m.Objeto(locomotora ? "Locomotora" : "Vagon", padre, Mundo.matCiudad);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, H * .5f + .2f, 0);
            bc.size = new Vector3(W, H - .4f, L);
            return go.transform;
        }
    }
}
