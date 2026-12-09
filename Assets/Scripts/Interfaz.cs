using UnityEngine;
using UnityEngine.UI;

namespace Cromacorre
{
    /// <summary>Interfaz hecha en código (uGUI). Todo se maneja tocando la pantalla: no hace falta EventSystem.</summary>
    public class Interfaz : MonoBehaviour
    {
        Font fuente;
        Text titulo, llaves, colorTexto, pista, mensaje, submensaje, reiniciar;
        Image panel, muestraColor;
        RawImage logo;
        GameObject portada;

        public void Construir(Texture2D logoTex)
        {
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvasGO = new GameObject("Interfaz");
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var escala = canvasGO.AddComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1080, 1920);
            escala.matchWidthOrHeight = 0.5f;
            var raiz = canvasGO.transform;

            titulo = Texto(raiz, "Titulo", new Vector2(0.5f, 1f), new Vector2(0, -70), 54, TextAnchor.UpperCenter, FontStyle.Bold);
            llaves = Texto(raiz, "Llaves", new Vector2(0f, 1f), new Vector2(40, -150), 44, TextAnchor.UpperLeft, FontStyle.Bold);
            reiniciar = Texto(raiz, "Reiniciar", new Vector2(1f, 1f), new Vector2(-40, -150), 40, TextAnchor.UpperRight, FontStyle.Normal);
            reiniciar.text = "Reiniciar";

            muestraColor = new GameObject("MuestraColor").AddComponent<Image>();
            muestraColor.transform.SetParent(raiz, false);
            var mr = muestraColor.rectTransform;
            mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 0f);
            mr.sizeDelta = new Vector2(420, 90);
            mr.anchoredPosition = new Vector2(0, 260);
            colorTexto = Texto(muestraColor.transform, "Color", new Vector2(0.5f, 0.5f), Vector2.zero, 44, TextAnchor.MiddleCenter, FontStyle.Bold);

            pista = Texto(raiz, "Pista", new Vector2(0.5f, 0f), new Vector2(0, 120), 36, TextAnchor.LowerCenter, FontStyle.Italic);
            pista.rectTransform.sizeDelta = new Vector2(980, 200);

            panel = new GameObject("Panel").AddComponent<Image>();
            panel.transform.SetParent(raiz, false);
            panel.color = new Color(0.05f, 0.07f, 0.12f, 0.72f);
            var pr = panel.rectTransform;
            pr.anchorMin = new Vector2(0f, 0.38f); pr.anchorMax = new Vector2(1f, 0.62f);
            pr.offsetMin = pr.offsetMax = Vector2.zero;
            mensaje = Texto(panel.transform, "Mensaje", new Vector2(0.5f, 0.62f), Vector2.zero, 72, TextAnchor.MiddleCenter, FontStyle.Bold);
            submensaje = Texto(panel.transform, "Sub", new Vector2(0.5f, 0.28f), Vector2.zero, 40, TextAnchor.MiddleCenter, FontStyle.Normal);

            // Portada con el logotipo
            portada = new GameObject("Portada");
            portada.transform.SetParent(raiz, false);
            var prt = portada.AddComponent<RectTransform>();
            prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = prt.offsetMax = Vector2.zero;
            var fondo = portada.AddComponent<Image>();
            fondo.color = new Color(0.06f, 0.08f, 0.14f, 0.55f);
            logo = new GameObject("Logo").AddComponent<RawImage>();
            logo.transform.SetParent(portada.transform, false);
            logo.texture = logoTex;
            logo.enabled = logoTex != null;
            var lr = logo.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.62f);
            lr.sizeDelta = new Vector2(620, 620);
            var nombre = Texto(portada.transform, "Nombre", new Vector2(0.5f, 0.4f), Vector2.zero, 96, TextAnchor.MiddleCenter, FontStyle.Bold);
            nombre.text = "CROMACORRE";
            var tocar = Texto(portada.transform, "Tocar", new Vector2(0.5f, 0.3f), Vector2.zero, 44, TextAnchor.MiddleCenter, FontStyle.Normal);
            tocar.text = "Toca para jugar";

            MostrarMensaje(null, null);
        }

        Text Texto(Transform padre, string nombre, Vector2 ancla, Vector2 pos, int tam, TextAnchor alin, FontStyle estilo)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var t = go.AddComponent<Text>();
            t.font = fuente;
            t.fontSize = tam;
            t.fontStyle = estilo;
            t.alignment = alin;
            t.color = Color.white;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sombra = go.AddComponent<Shadow>();
            sombra.effectColor = new Color(0, 0, 0, 0.6f);
            sombra.effectDistance = new Vector2(3, -3);
            var r = t.rectTransform;
            r.anchorMin = r.anchorMax = ancla;
            r.pivot = new Vector2(alin == TextAnchor.UpperLeft ? 0f : alin == TextAnchor.UpperRight ? 1f : 0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(1000, 140);
            return t;
        }

        public void Portada(bool visible) { portada.SetActive(visible); }

        public void Nivel(string nombre, string textoPista)
        {
            titulo.text = nombre;
            pista.text = textoPista;
        }

        public void Llaves(int tengo, int total)
        {
            llaves.enabled = total > 0;
            llaves.text = $"Llaves {tengo}/{total}";
        }

        public void ColorActual(int color)
        {
            var c = Colores.Tono(color);
            muestraColor.color = new Color(c.r, c.g, c.b, color == Colores.Cristal ? 0.35f : 0.9f);
            colorTexto.text = Colores.Nombre(color);
            colorTexto.color = color == Colores.Amarillo || color == Colores.Cristal ? new Color(0.1f, 0.1f, 0.15f) : Color.white;
        }

        public void MostrarMensaje(string grande, string pequeno)
        {
            bool ver = !string.IsNullOrEmpty(grande);
            panel.gameObject.SetActive(ver);
            mensaje.text = grande ?? "";
            submensaje.text = pequeno ?? "";
        }

        public void Juego(bool visible)
        {
            titulo.enabled = visible;
            muestraColor.gameObject.SetActive(visible);
            pista.enabled = visible;
            reiniciar.enabled = visible;
            if (!visible) llaves.enabled = false;
        }

        public void OcultarPista() { pista.enabled = false; }

        /// <summary>¿El toque cae en el botón de reiniciar (esquina superior derecha)?</summary>
        public static bool EnReiniciar(Vector2 pantalla) =>
            pantalla.x > Screen.width * 0.68f && pantalla.y > Screen.height * 0.88f;
    }
}
