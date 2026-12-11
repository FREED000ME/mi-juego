using System.Collections.Generic;
using UnityEngine;

namespace Cromacorre
{
    /// <summary>
    /// Monito slime hecho por código: cuerpo de gomita de cristal con líquido de color dentro,
    /// orejas de mono, carita, ojos grandes que parpadean, mejillas, mechón, bracitos y cola en espiral.
    /// Se anima solo: rebote al correr, orejas y cola con muelles, parpadeo y gelatina al girar.
    /// </summary>
    public class Slime : MonoBehaviour
    {
        public float velocidad = 2.5f;     // pasos por segundo (marca el ritmo del rebote)
        public bool corriendo;
        public bool arcoiris;

        Transform cuerpo, orejaI, orejaD, colaRaiz, brazoI, brazoD, mechon;
        readonly List<Transform> ojos = new List<Transform>();
        readonly List<Transform> cola = new List<Transform>();
        Material liquido, liquidoClaro, vidrio;
        Renderer[] renderers;
        float fase, siguienteParpadeo = 2f, parpadeo;
        float muelle, muelleVel;           // gelatina del cuerpo
        float orejaAng, orejaVel;
        Quaternion rotAnterior;
        Color colorBase = Color.white;

        public static Slime Crear(Transform padre, Recursos rec)
        {
            var go = new GameObject("MonitoSlime");
            go.transform.SetParent(padre, false);
            var s = go.AddComponent<Slime>();
            s.Construir(rec);
            return s;
        }

        static Mesh mallaGomita;

        /// <summary>Esfera deformada en forma de gomita: base plana y más ancha, copa redonda.</summary>
        static Mesh Gomita()
        {
            if (mallaGomita != null) return mallaGomita;
            var m = Formas.Esfera(14);
            var v = m.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                var p = v[i] * 2f;                 // radio 1
                float y = p.y;
                float ancho = 1f + 0.18f * Mathf.Clamp01(-y + 0.2f);
                if (y < -0.55f) y = -0.55f - (y + 0.55f) * 0.25f;   // base aplastada
                v[i] = new Vector3(p.x * ancho, y, p.z * ancho) * 0.5f;
            }
            m.vertices = v;
            Formas.Arreglar(m, true);
            m.name = "Gomita";
            mallaGomita = m;
            return m;
        }

        GameObject Pieza(string nombre, Transform padre, Mesh malla, Material mat, Vector3 pos, Vector3 escala)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        static Material Mat(Material baseM, Color c, float brillo = 0f, float bordes = 0f)
        {
            var m = new Material(baseM);
            m.SetColor("_Color", c);
            if (m.HasProperty("_Brillo")) m.SetFloat("_Brillo", brillo);
            if (m.HasProperty("_Bordes")) m.SetFloat("_Bordes", bordes);
            return m;
        }

        void Construir(Recursos rec)
        {
            var esfera = Formas.EsferaComun;
            var gomita = Gomita();
            liquido = Mat(rec.Solido, Color.white, 0.3f);
            liquido.SetFloat("_FuerzaPatron", 0.25f);
            liquidoClaro = Mat(rec.Solido, Color.white, 0.45f);
            vidrio = new Material(rec.Vidrio);
            vidrio.SetColor("_Color", new Color(0.85f, 0.95f, 1f, 0.14f));
            var cara = Mat(rec.Solido, new Color(1f, 0.9f, 0.78f), 0.25f);
            var blanco = Mat(rec.Solido, Color.white, 0.6f);
            var negro = Mat(rec.Solido, new Color(0.06f, 0.06f, 0.12f), 0f);
            var rosa = Mat(rec.Brillo, new Color(1f, 0.45f, 0.6f, 0.55f));

            cuerpo = new GameObject("Cuerpo").transform;
            cuerpo.SetParent(transform, false);
            cuerpo.localPosition = new Vector3(0, -0.02f, 0);

            // gomita: vidrio por fuera, líquido por dentro
            Pieza("Liquido", cuerpo, gomita, liquido, new Vector3(0, -0.02f, 0), new Vector3(0.46f, 0.42f, 0.44f));
            Pieza("Vidrio", cuerpo, gomita, vidrio, Vector3.zero, new Vector3(0.56f, 0.52f, 0.54f));
            mechon = Pieza("Mechon", cuerpo, esfera, liquido, new Vector3(0.02f, 0.27f, 0.02f), new Vector3(0.09f, 0.12f, 0.09f)).transform;
            mechon.localRotation = Quaternion.Euler(0, 0, -25f);

            // orejas de mono
            orejaI = new GameObject("OrejaI").transform; orejaI.SetParent(cuerpo, false); orejaI.localPosition = new Vector3(-0.27f, 0.1f, 0f);
            orejaD = new GameObject("OrejaD").transform; orejaD.SetParent(cuerpo, false); orejaD.localPosition = new Vector3(0.27f, 0.1f, 0f);
            foreach (var o in new[] { orejaI, orejaD })
            {
                float s = o == orejaI ? -1f : 1f;
                Pieza("Oreja", o, esfera, liquido, new Vector3(0.05f * s, 0, 0), new Vector3(0.15f, 0.15f, 0.07f));
                Pieza("Dentro", o, esfera, liquidoClaro, new Vector3(0.05f * s, 0, 0.03f), new Vector3(0.09f, 0.09f, 0.03f));
            }

            // carita de mono (zona clara), ojos, boca y mejillas
            Pieza("Cara", cuerpo, esfera, cara, new Vector3(0, -0.02f, 0.2f), new Vector3(0.32f, 0.24f, 0.1f));
            foreach (float x in new[] { -0.075f, 0.075f })
            {
                var ojo = new GameObject("Ojo").transform;
                ojo.SetParent(cuerpo, false);
                ojo.localPosition = new Vector3(x, 0.05f, 0.235f);
                Pieza("Blanco", ojo, esfera, blanco, Vector3.zero, new Vector3(0.085f, 0.1f, 0.04f));
                Pieza("Pupila", ojo, esfera, negro, new Vector3(0, -0.006f, 0.015f), new Vector3(0.055f, 0.07f, 0.03f));
                Pieza("Brillo", ojo, esfera, blanco, new Vector3(0.012f, 0.018f, 0.03f), new Vector3(0.018f, 0.018f, 0.01f));
                ojos.Add(ojo);
                Pieza("Mejilla", cuerpo, esfera, rosa, new Vector3(x * 1.75f, -0.05f, 0.215f), new Vector3(0.06f, 0.035f, 0.02f));
            }
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Lerp(-0.9f, 0.9f, i / 4f);
                Pieza("Boca", cuerpo, esfera, negro, new Vector3(Mathf.Sin(a) * 0.035f, -0.065f - Mathf.Cos(a) * 0.018f + 0.018f, 0.245f), new Vector3(0.014f, 0.014f, 0.01f));
            }

            // bracitos
            brazoI = Pieza("BrazoI", cuerpo, esfera, liquido, new Vector3(-0.25f, -0.1f, 0.03f), new Vector3(0.08f, 0.11f, 0.08f)).transform;
            brazoD = Pieza("BrazoD", cuerpo, esfera, liquido, new Vector3(0.25f, -0.1f, 0.03f), new Vector3(0.08f, 0.11f, 0.08f)).transform;

            // cola en espiral
            colaRaiz = new GameObject("Cola").transform;
            colaRaiz.SetParent(cuerpo, false);
            colaRaiz.localPosition = new Vector3(0, -0.12f, -0.24f);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float ang = t * Mathf.PI * 1.6f;
                var pos = new Vector3(0.05f * Mathf.Sin(ang * 1.4f), 0.16f * t + 0.06f * Mathf.Sin(ang), -0.1f * t - 0.04f * Mathf.Cos(ang) + 0.04f);
                float r = Mathf.Lerp(0.055f, 0.03f, t);
                var pieza = Pieza("Cola" + i, colaRaiz, esfera, liquido, pos, Vector3.one * r);
                cola.Add(pieza.transform);
            }

            renderers = GetComponentsInChildren<Renderer>(true);
            rotAnterior = transform.rotation;
        }

        public void PonerColor(Color c, int patron, bool cristal)
        {
            colorBase = c;
            liquido.SetColor("_Color", c);
            liquido.SetFloat("_Patron", Mathf.Max(0, patron));
            liquido.SetFloat("_Brillo", cristal ? 0.08f : 0.3f);
            liquidoClaro.SetColor("_Color", Color.Lerp(c, Color.white, 0.55f));
        }

        public void Visible(bool v)
        {
            if (renderers == null) return;
            foreach (var r in renderers) if (r != null) r.enabled = v;
        }

        /// <summary>Golpe de gelatina (al cambiar de color, girar o caer).</summary>
        public void Impulso(float fuerza) { muelleVel += fuerza; orejaVel += fuerza * 30f; }

        void Update()
        {
            float dt = Time.deltaTime;
            float tt = Time.time;

            // Ritmo de carrera
            fase += dt * (corriendo ? velocidad * Mathf.PI * 2f : 3f);
            float bote = corriendo ? Mathf.Abs(Mathf.Sin(fase * 0.5f)) : 0.3f + 0.3f * Mathf.Sin(fase * 0.5f);

            // Gelatina: muelle amortiguado
            muelleVel += (-muelle * 160f - muelleVel * 9f) * dt;
            muelle += muelleVel * dt;
            float aplastar = (corriendo ? 0.08f * Mathf.Cos(fase) : 0.03f * Mathf.Sin(fase * 0.5f)) + muelle;
            cuerpo.localScale = new Vector3(1f + aplastar * 0.6f, 1f - aplastar, 1f + aplastar * 0.6f);
            cuerpo.localPosition = new Vector3(0, -0.02f + (corriendo ? 0.05f * bote : 0.01f * bote), 0);
            cuerpo.localRotation = Quaternion.Euler(corriendo ? 8f : 0f, 0, 0);

            // Giro → orejas y gelatina reaccionan
            float giro = Quaternion.Angle(rotAnterior, transform.rotation);
            rotAnterior = transform.rotation;
            if (giro > 2f) { orejaVel += giro * 1.2f; muelleVel += giro * 0.004f; }
            orejaVel += (-orejaAng * 120f - orejaVel * 8f) * dt;
            orejaAng += orejaVel * dt;
            float aleteo = (corriendo ? 8f * Mathf.Sin(fase) : 3f * Mathf.Sin(tt * 2f)) + orejaAng;
            orejaI.localRotation = Quaternion.Euler(0, 0, aleteo);
            orejaD.localRotation = Quaternion.Euler(0, 0, -aleteo);

            // Bracitos al correr
            float brazo = corriendo ? 40f * Mathf.Sin(fase) : 8f * Mathf.Sin(tt * 2f);
            brazoI.localRotation = Quaternion.Euler(brazo, 0, 15f);
            brazoD.localRotation = Quaternion.Euler(-brazo, 0, -15f);

            // Cola y mechón
            colaRaiz.localRotation = Quaternion.Euler(10f * Mathf.Sin(fase * 0.5f), 25f * Mathf.Sin(fase * 0.5f + 1f), 0);
            mechon.localRotation = Quaternion.Euler(0, 0, -25f + 12f * Mathf.Sin(fase * 0.5f + 0.5f) + orejaAng * 0.5f);

            // Parpadeo
            siguienteParpadeo -= dt;
            if (siguienteParpadeo <= 0f) { parpadeo = 0.14f; siguienteParpadeo = Random.Range(2f, 4.5f); }
            float abierto = 1f;
            if (parpadeo > 0f) { parpadeo -= dt; abierto = Mathf.Abs(parpadeo / 0.07f - 1f); }
            foreach (var o in ojos) o.localScale = new Vector3(1f, Mathf.Max(0.1f, abierto), 1f);

            // Esfera arcoíris: el líquido cambia de tono
            if (arcoiris) liquido.SetColor("_Color", Colores.Arcoiris(tt * 0.8f));
            else if (liquido.GetColor("_Color") != colorBase) liquido.SetColor("_Color", colorBase);
        }
    }
}
