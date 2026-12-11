using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Cromacorre
{
    /// <summary>Interfaz hecha en código (uGUI): menú del minimapa, panel previo, medallas, HUD y mensajes.</summary>
    public class Interfaz : MonoBehaviour
    {
        // Eventos para Juego
        public Action alJugar, alVolver, alMedallas, alCerrarMedallas, alVista, alInfinito, alMenu, alReiniciar, alArcoiris, alLogo;
        public Action<Item> alItem;

        Font fuente;
        RectTransform raiz;
        GameObject menu, previo, medallas, hud, panelMensaje, toast, divisorRV;
        Text vidaTexto, estrellasTexto, vistaTexto, infinitoTexto;
        readonly List<Image> corazones = new List<Image>(), corazonesHud = new List<Image>();
        // previo
        Text previoTitulo, previoEfecto, previoIntentos, previoAviso;
        readonly List<Image> previoEstrellas = new List<Image>();
        readonly Dictionary<Item, Text> itemTextos = new Dictionary<Item, Text>();
        readonly Dictionary<Item, Image> itemFondos = new Dictionary<Item, Image>();
        Button botonJugar;
        // medallas
        Transform listaMedallas;
        Text medallasContador;
        // hud
        Text hudTitulo, hudIntento, hudLlaves, hudColor, hudInvertido, hudDistancia;
        Image hudMuestra;
        readonly List<Image> hudEstrellas = new List<Image>();
        Button botonArcoiris;
        Text arcoirisTexto;
        // mensajes
        Text mensaje, submensaje, toastTexto;
        float toastHasta;
        // etiquetas del minimapa
        readonly List<GameObject> etiquetas = new List<GameObject>();

        static readonly Color Oscuro = new Color(0.07f, 0.08f, 0.15f, 0.86f);
        static readonly Color Oro = new Color(1f, 0.8f, 0.3f);
        static readonly Color Apagado = new Color(1f, 1f, 1f, 0.22f);

        public void Construir(Texture2D logoTex)
        {
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                var modulo = es.AddComponent<InputSystemUIInputModule>();
                modulo.AssignDefaultActions();
            }

            var canvasGO = new GameObject("Interfaz");
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var escala = canvasGO.AddComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1080, 1920);
            escala.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            raiz = (RectTransform)canvasGO.transform;

            ConstruirMenu(logoTex);
            ConstruirPrevio();
            ConstruirMedallas();
            ConstruirHud();

            // mensaje central
            panelMensaje = Panel(raiz, "Mensaje", new Vector2(0.04f, 0.4f), new Vector2(0.96f, 0.6f), Oscuro).gameObject;
            panelMensaje.GetComponent<Image>().raycastTarget = false;
            mensaje = Texto(panelMensaje.transform, "Grande", 70, FontStyle.Bold, new Vector2(0, 0.45f), new Vector2(1, 1));
            submensaje = Texto(panelMensaje.transform, "Pequeno", 38, FontStyle.Normal, new Vector2(0, 0), new Vector2(1, 0.48f));

            // aviso emergente (medallas, ítems)
            toast = Panel(raiz, "Aviso", new Vector2(0.1f, 0.8f), new Vector2(0.9f, 0.88f), new Color(0.25f, 0.18f, 0.05f, 0.92f)).gameObject;
            toast.GetComponent<Image>().raycastTarget = false;
            var icono = Imagen(toast.transform, Iconos.Medalla, Oro);
            Anclar(icono.rectTransform, new Vector2(0.02f, 0.1f), new Vector2(0.14f, 0.9f));
            icono.preserveAspect = true;
            toastTexto = Texto(toast.transform, "Texto", 34, FontStyle.Bold, new Vector2(0.15f, 0), new Vector2(0.98f, 1));
            toast.SetActive(false);

            // divisor de la vista RV
            divisorRV = new GameObject("DivisorRV");
            divisorRV.transform.SetParent(raiz, false);
            var lin = divisorRV.AddComponent<Image>();
            lin.color = Color.black;
            lin.raycastTarget = false;
            Anclar(lin.rectTransform, new Vector2(0.4985f, 0), new Vector2(0.5015f, 1));
            divisorRV.SetActive(false);

            Mensaje(null, null);
            Mostrar(Pantalla.Menu);
        }

        // ------------------------------------------------------------------ utilidades
        static void Anclar(RectTransform r, Vector2 min, Vector2 max)
        {
            r.anchorMin = min; r.anchorMax = max;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        Image Panel(Transform padre, string nombre, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var img = go.AddComponent<Image>();
            img.sprite = Iconos.Panel;
            img.type = Image.Type.Sliced;
            img.color = color;
            Anclar(img.rectTransform, min, max);
            return img;
        }

        Image Imagen(Transform padre, Sprite s, Color c)
        {
            var go = new GameObject("Imagen");
            go.transform.SetParent(padre, false);
            var img = go.AddComponent<Image>();
            img.sprite = s;
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        Text Texto(Transform padre, string nombre, int tam, FontStyle estilo, Vector2 min, Vector2 max, TextAnchor alin = TextAnchor.MiddleCenter)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var t = go.AddComponent<Text>();
            t.font = fuente;
            t.fontSize = tam;
            t.fontStyle = estilo;
            t.alignment = alin;
            t.color = Color.white;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sombra = go.AddComponent<Shadow>();
            sombra.effectColor = new Color(0, 0, 0, 0.6f);
            sombra.effectDistance = new Vector2(3, -3);
            Anclar(t.rectTransform, min, max);
            return t;
        }

        Button Boton(Transform padre, string texto, Vector2 min, Vector2 max, Color color, Action accion, int tam = 40)
        {
            var img = Panel(padre, "Boton " + texto, min, max, color);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var colores = b.colors;
            colores.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colores.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            b.colors = colores;
            b.onClick.AddListener(() => accion?.Invoke());
            var t = Texto(img.transform, "Texto", tam, FontStyle.Bold, Vector2.zero, Vector2.one);
            t.text = texto;
            return b;
        }

        static Text TextoDe(Button b) => b.transform.Find("Texto").GetComponent<Text>();

        List<Image> Fila(Transform padre, Sprite s, int n, Vector2 min, Vector2 max, Color c)
        {
            var l = new List<Image>();
            for (int i = 0; i < n; i++)
            {
                var img = Imagen(padre, s, c);
                img.name = "Icono" + i;
                float a = Mathf.Lerp(min.x, max.x, i / (float)n), b = Mathf.Lerp(min.x, max.x, (i + 1) / (float)n);
                Anclar(img.rectTransform, new Vector2(a, min.y), new Vector2(b, max.y));
                img.preserveAspect = true;
                l.Add(img);
            }
            return l;
        }

        // ------------------------------------------------------------------ menú (sobre el minimapa)
        void ConstruirMenu(Texture2D logoTex)
        {
            menu = new GameObject("Menu");
            menu.transform.SetParent(raiz, false);
            Anclar(menu.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);

            var barra = Panel(menu.transform, "Barra", new Vector2(0.02f, 0.905f), new Vector2(0.98f, 0.99f), Oscuro);
            var logo = new GameObject("Logo").AddComponent<RawImage>();
            logo.transform.SetParent(barra.transform, false);
            logo.texture = logoTex;
            Anclar(logo.rectTransform, new Vector2(0.01f, 0.06f), new Vector2(0.13f, 0.94f));
            var botonLogo = logo.gameObject.AddComponent<Button>();
            botonLogo.onClick.AddListener(() => alLogo?.Invoke());
            corazones.AddRange(Fila(barra.transform, Iconos.Corazon, Progreso.VidasMax, new Vector2(0.15f, 0.42f), new Vector2(0.52f, 0.92f), new Color(1f, 0.35f, 0.45f)));
            vidaTexto = Texto(barra.transform, "Vida", 28, FontStyle.Normal, new Vector2(0.15f, 0.04f), new Vector2(0.52f, 0.42f));
            var est = Imagen(barra.transform, Iconos.Estrella, Oro);
            Anclar(est.rectTransform, new Vector2(0.54f, 0.2f), new Vector2(0.62f, 0.8f));
            est.preserveAspect = true;
            estrellasTexto = Texto(barra.transform, "Estrellas", 40, FontStyle.Bold, new Vector2(0.62f, 0), new Vector2(0.8f, 1), TextAnchor.MiddleLeft);
            Boton(barra.transform, "Medallas", new Vector2(0.8f, 0.12f), new Vector2(0.99f, 0.88f), new Color(0.55f, 0.4f, 0.1f), () => alMedallas?.Invoke(), 30);

            var abajo = Panel(menu.transform, "Abajo", new Vector2(0.02f, 0.015f), new Vector2(0.98f, 0.12f), Oscuro);
            vistaTexto = TextoDe(Boton(abajo.transform, "Vista", new Vector2(0.02f, 0.12f), new Vector2(0.49f, 0.88f), new Color(0.2f, 0.35f, 0.7f), () => alVista?.Invoke(), 32));
            infinitoTexto = TextoDe(Boton(abajo.transform, "Infinito", new Vector2(0.51f, 0.12f), new Vector2(0.98f, 0.88f), new Color(0.6f, 0.2f, 0.55f), () => alInfinito?.Invoke(), 32));

            var ayuda = Texto(menu.transform, "Ayuda", 30, FontStyle.Italic, new Vector2(0.05f, 0.125f), new Vector2(0.95f, 0.17f));
            ayuda.text = "Desliza para recorrer el mapa · toca una torre para jugar";
        }

        public void ActualizarMenu(int estrellas, int estrellasMax, Vista vista)
        {
            int v = Progreso.Vidas;
            for (int i = 0; i < corazones.Count; i++) corazones[i].color = i < v ? new Color(1f, 0.35f, 0.45f) : Apagado;
            int s = Progreso.SegundosParaVida;
            vidaTexto.text = s > 0 ? $"+1 vida en {s / 60:00}:{s % 60:00}" : "Vidas llenas";
            estrellasTexto.text = $"{estrellas}/{estrellasMax}";
            vistaTexto.text = "Vista: " + Vistas.Nombre(vista);
            infinitoTexto.text = $"Infinito · récord {Progreso.RecordInfinito} m";
        }

        /// <summary>Etiquetas de cada torre sobre el minimapa (nombre, estrellas, candado).</summary>
        public void Etiquetas(Camera cam, List<Vector3> centros, List<Mapa> mapas)
        {
            while (etiquetas.Count < centros.Count)
            {
                var go = new GameObject("Etiqueta");
                go.transform.SetParent(menu.transform, false);
                var r = go.AddComponent<RectTransform>();
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.sizeDelta = new Vector2(420, 140);
                Texto(go.transform, "Nombre", 32, FontStyle.Bold, new Vector2(0, 0.5f), new Vector2(1, 1));
                var estrellas = new GameObject("Estrellas");
                estrellas.transform.SetParent(go.transform, false);
                Anclar(estrellas.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);
                Fila(estrellas.transform, Iconos.Estrella, 3, new Vector2(0.3f, 0.05f), new Vector2(0.7f, 0.48f), Oro);
                var candado = Imagen(go.transform, Iconos.Candado, Color.white);
                candado.name = "Candado";
                Anclar(candado.rectTransform, new Vector2(0.38f, 0f), new Vector2(0.62f, 0.5f));
                candado.preserveAspect = true;
                etiquetas.Add(go);
            }
            var canvasR = raiz.rect;
            for (int i = 0; i < etiquetas.Count; i++)
            {
                var go = etiquetas[i];
                if (i >= centros.Count) { go.SetActive(false); continue; }
                Vector3 sp = cam.WorldToScreenPoint(centros[i] + Vector3.up * 2.6f);
                bool visible = sp.z > 0 && sp.y > Screen.height * 0.13f && sp.y < Screen.height * 0.89f;
                go.SetActive(visible);
                if (!visible) continue;
                ((RectTransform)go.transform).anchoredPosition = new Vector2(sp.x / Screen.width * canvasR.width, sp.y / Screen.height * canvasR.height);
                bool abierto = Progreso.Disponible(i);
                var texto = go.transform.Find("Nombre").GetComponent<Text>();
                texto.text = mapas[i].datos.titulo;
                texto.color = abierto ? Color.white : new Color(1, 1, 1, 0.55f);
                int m = Progreso.Estrellas(i);
                var est = go.transform.Find("Estrellas");
                est.gameObject.SetActive(abierto);
                for (int k = 0; k < est.childCount; k++)
                    est.GetChild(k).GetComponent<Image>().color = ((m >> k) & 1) != 0 ? Oro : Apagado;
                go.transform.Find("Candado").gameObject.SetActive(!abierto);
            }
        }

        // ------------------------------------------------------------------ panel previo a la partida
        void ConstruirPrevio()
        {
            var p = Panel(raiz, "Previo", new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.88f), Oscuro);
            previo = p.gameObject;
            previoTitulo = Texto(p.transform, "Titulo", 60, FontStyle.Bold, new Vector2(0.04f, 0.89f), new Vector2(0.96f, 0.98f));
            previoEfecto = Texto(p.transform, "Efecto", 36, FontStyle.Italic, new Vector2(0.04f, 0.83f), new Vector2(0.96f, 0.89f));
            previoEstrellas.AddRange(Fila(p.transform, Iconos.Estrella, 3, new Vector2(0.3f, 0.74f), new Vector2(0.7f, 0.82f), Oro));
            previoIntentos = Texto(p.transform, "Intentos", 34, FontStyle.Normal, new Vector2(0.04f, 0.685f), new Vector2(0.96f, 0.74f));
            var t = Texto(p.transform, "Items", 36, FontStyle.Bold, new Vector2(0.04f, 0.63f), new Vector2(0.96f, 0.68f));
            t.text = "Ítems para esta partida (toca para equipar)";
            int fila = 0;
            foreach (Item it in Enum.GetValues(typeof(Item)))
            {
                var item = it;
                float y1 = 0.615f - fila * 0.11f, y0 = y1 - 0.1f;
                var b = Boton(p.transform, item.ToString(), new Vector2(0.05f, y0), new Vector2(0.95f, y1), new Color(0.2f, 0.22f, 0.35f), () => alItem?.Invoke(item), 34);
                var txt = TextoDe(b);
                txt.alignment = TextAnchor.MiddleLeft;
                Anclar(txt.rectTransform, new Vector2(0.05f, 0), new Vector2(0.98f, 1));
                itemTextos[item] = txt;
                itemFondos[item] = b.GetComponent<Image>();
                fila++;
            }
            previoAviso = Texto(p.transform, "Aviso", 32, FontStyle.Italic, new Vector2(0.04f, 0.13f), new Vector2(0.96f, 0.17f));
            botonJugar = Boton(p.transform, "JUGAR", new Vector2(0.52f, 0.02f), new Vector2(0.96f, 0.12f), new Color(0.15f, 0.6f, 0.3f), () => alJugar?.Invoke(), 52);
            Boton(p.transform, "Volver", new Vector2(0.04f, 0.02f), new Vector2(0.48f, 0.12f), new Color(0.35f, 0.35f, 0.4f), () => alVolver?.Invoke(), 44);
        }

        public void ActualizarPrevio(DatosNivel d, int nivel, HashSet<Item> equipados, bool infinito)
        {
            previoTitulo.text = infinito ? "Modo infinito" : d.titulo;
            previoEfecto.text = infinito ? $"Camino que nunca termina · récord {Progreso.RecordInfinito} m" : "Nuevo: " + d.efecto;
            int m = infinito ? 0 : Progreso.Estrellas(nivel);
            for (int i = 0; i < 3; i++) { previoEstrellas[i].enabled = !infinito; previoEstrellas[i].color = ((m >> i) & 1) != 0 ? Oro : Apagado; }
            previoIntentos.text = infinito ? "Cada 200 m ganas un ítem" : $"Intentos: {Progreso.Intentos(nivel)}" + (Progreso.Completado(nivel) ? " · completado" : "");
            ActualizarItems(equipados);
            int vidas = Progreso.Vidas;
            botonJugar.interactable = vidas > 0;
            int s = Progreso.SegundosParaVida;
            previoAviso.text = vidas > 0 ? $"Vidas: {vidas}/{Progreso.VidasMax} · cada caída cuesta una vida"
                                         : $"Sin vidas. La próxima llega en {s / 60:00}:{s % 60:00}";
        }

        public void ActualizarItems(HashSet<Item> equipados)
        {
            foreach (var kv in itemTextos)
            {
                int n = Progreso.CantidadItem(kv.Key);
                bool eq = equipados.Contains(kv.Key);
                kv.Value.text = $"{(eq ? "[EQUIPADO] " : "")}{Progreso.NombreItem(kv.Key)}  x{n}\n<size=24>{Progreso.DescripcionItem(kv.Key)}</size>";
                itemFondos[kv.Key].color = eq ? new Color(0.15f, 0.5f, 0.3f) : n > 0 ? new Color(0.2f, 0.22f, 0.35f) : new Color(0.15f, 0.15f, 0.18f);
            }
        }

        // ------------------------------------------------------------------ medallas
        void ConstruirMedallas()
        {
            var p = Panel(raiz, "Medallas", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.97f), new Color(0.07f, 0.08f, 0.15f, 0.96f));
            medallas = p.gameObject;
            var t = Texto(p.transform, "Titulo", 60, FontStyle.Bold, new Vector2(0, 0.93f), new Vector2(1, 0.99f));
            t.text = "Medallas";
            medallasContador = Texto(p.transform, "Contador", 32, FontStyle.Normal, new Vector2(0, 0.9f), new Vector2(1, 0.935f));
            listaMedallas = p.transform;
            int n = Medallas.Todas.Length;
            float alto = 0.8f / n;
            for (int i = 0; i < n; i++)
            {
                float y1 = 0.89f - i * alto, y0 = y1 - alto + 0.004f;
                var fila = Panel(p.transform, "M_" + Medallas.Todas[i].id, new Vector2(0.03f, y0), new Vector2(0.97f, y1), new Color(1, 1, 1, 0.06f));
                fila.raycastTarget = false;
                var ic = Imagen(fila.transform, Iconos.Medalla, Oro);
                ic.name = "Icono";
                Anclar(ic.rectTransform, new Vector2(0.01f, 0.08f), new Vector2(0.1f, 0.92f));
                ic.preserveAspect = true;
                Texto(fila.transform, "Texto", 26, FontStyle.Normal, new Vector2(0.12f, 0), new Vector2(0.99f, 1), TextAnchor.MiddleLeft);
            }
            Boton(p.transform, "Cerrar", new Vector2(0.3f, 0.01f), new Vector2(0.7f, 0.075f), new Color(0.35f, 0.35f, 0.4f), () => alCerrarMedallas?.Invoke(), 44);
            medallas.SetActive(false);
        }

        public void ActualizarMedallas()
        {
            medallasContador.text = $"{Progreso.MedallasObtenidas} de {Medallas.Todas.Length}";
            foreach (var m in Medallas.Todas)
            {
                var fila = listaMedallas.Find("M_" + m.id);
                if (fila == null) continue;
                bool tiene = Progreso.TieneMedalla(m.id);
                fila.Find("Icono").GetComponent<Image>().color = tiene ? Oro : Apagado;
                string desc = tiene || !m.secreta ? m.descripcion : "???  (huevo de pascua)";
                fila.Find("Texto").GetComponent<Text>().text = $"<b>{m.nombre}</b>\n<size=22>{desc}</size>";
                fila.GetComponent<Image>().color = tiene ? new Color(1f, 0.8f, 0.3f, 0.16f) : new Color(1, 1, 1, 0.05f);
            }
        }

        // ------------------------------------------------------------------ HUD
        void ConstruirHud()
        {
            hud = new GameObject("Hud");
            hud.transform.SetParent(raiz, false);
            Anclar(hud.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var arriba = Panel(hud.transform, "Arriba", new Vector2(0.02f, 0.9f), new Vector2(0.98f, 0.99f), new Color(0.07f, 0.08f, 0.15f, 0.55f));
            arriba.raycastTarget = false;
            Boton(arriba.transform, "Menú", new Vector2(0.01f, 0.12f), new Vector2(0.18f, 0.88f), new Color(0.35f, 0.35f, 0.45f), () => alMenu?.Invoke(), 32);
            Boton(arriba.transform, "Reiniciar", new Vector2(0.78f, 0.12f), new Vector2(0.99f, 0.88f), new Color(0.35f, 0.35f, 0.45f), () => alReiniciar?.Invoke(), 28);
            hudTitulo = Texto(arriba.transform, "Titulo", 36, FontStyle.Bold, new Vector2(0.19f, 0.5f), new Vector2(0.77f, 1f));
            hudIntento = Texto(arriba.transform, "Intento", 26, FontStyle.Normal, new Vector2(0.19f, 0.05f), new Vector2(0.45f, 0.5f));
            corazonesHud.AddRange(Fila(arriba.transform, Iconos.Corazon, Progreso.VidasMax, new Vector2(0.46f, 0.08f), new Vector2(0.77f, 0.48f), new Color(1f, 0.35f, 0.45f)));

            hudEstrellas.AddRange(Fila(hud.transform, Iconos.Estrella, 3, new Vector2(0.02f, 0.84f), new Vector2(0.26f, 0.89f), Apagado));
            hudLlaves = Texto(hud.transform, "Llaves", 34, FontStyle.Bold, new Vector2(0.62f, 0.84f), new Vector2(0.98f, 0.89f), TextAnchor.MiddleRight);
            hudDistancia = Texto(hud.transform, "Distancia", 64, FontStyle.Bold, new Vector2(0.2f, 0.8f), new Vector2(0.8f, 0.89f));
            hudInvertido = Texto(hud.transform, "Invertido", 34, FontStyle.Bold, new Vector2(0.1f, 0.76f), new Vector2(0.9f, 0.8f));
            hudInvertido.color = new Color(1f, 0.55f, 0.9f);
            hudInvertido.text = "<< Controles invertidos >>";

            hudMuestra = Panel(hud.transform, "Color", new Vector2(0.3f, 0.12f), new Vector2(0.7f, 0.17f), Color.white);
            hudMuestra.raycastTarget = false;
            hudColor = Texto(hudMuestra.transform, "Nombre", 40, FontStyle.Bold, Vector2.zero, Vector2.one);

            botonArcoiris = Boton(hud.transform, "Usar arcoíris", new Vector2(0.62f, 0.02f), new Vector2(0.98f, 0.1f), new Color(0.55f, 0.3f, 0.75f), () => alArcoiris?.Invoke(), 34);
            arcoirisTexto = TextoDe(botonArcoiris);
        }

        public void ActualizarHud(string titulo, int intento, int llaves, int llavesTotal, int estrellasRun, int estrellasTotal,
                                  bool invertido, int distancia, int record, bool infinito)
        {
            hudTitulo.text = titulo;
            hudIntento.text = infinito ? $"Récord {record} m" : $"Intento {intento}";
            int v = Progreso.Vidas;
            for (int i = 0; i < corazonesHud.Count; i++) corazonesHud[i].color = i < v ? new Color(1f, 0.35f, 0.45f) : Apagado;
            for (int i = 0; i < hudEstrellas.Count; i++)
            {
                hudEstrellas[i].enabled = !infinito && i < estrellasTotal;
                hudEstrellas[i].color = ((estrellasRun >> i) & 1) != 0 ? Oro : Apagado;
            }
            hudLlaves.enabled = llavesTotal > 0;
            hudLlaves.text = $"Llaves {llaves}/{llavesTotal}";
            hudInvertido.enabled = invertido;
            hudDistancia.enabled = infinito;
            hudDistancia.text = $"{distancia} m";
        }

        public void ColorActual(int color, bool arcoiris)
        {
            var c = arcoiris ? Colores.Arcoiris(Time.time * 0.8f) : Colores.Tono(color);
            hudMuestra.color = new Color(c.r, c.g, c.b, color == Colores.Cristal && !arcoiris ? 0.35f : 0.9f);
            hudColor.text = arcoiris ? "¡Arcoíris!" : Colores.Nombre(color);
            hudColor.color = !arcoiris && (color == Colores.Amarillo || color == Colores.Cristal) ? new Color(0.1f, 0.1f, 0.15f) : Color.white;
        }

        /// <summary>Botón del ítem arcoíris: visible si está equipado; muestra el tiempo que queda.</summary>
        public void Arcoiris(bool disponible, float restante)
        {
            botonArcoiris.gameObject.SetActive(disponible || restante > 0f);
            botonArcoiris.interactable = disponible && restante <= 0f;
            arcoirisTexto.text = restante > 0f ? $"Arcoíris {restante:0.0} s" : "Usar arcoíris";
        }

        // ------------------------------------------------------------------ pantallas y mensajes
        public enum Pantalla { Menu, Previo, Medallas, Juego, Nada }

        public void Mostrar(Pantalla p)
        {
            menu.SetActive(p == Pantalla.Menu || p == Pantalla.Previo);
            previo.SetActive(p == Pantalla.Previo);
            medallas.SetActive(p == Pantalla.Medallas);
            hud.SetActive(p == Pantalla.Juego);
            foreach (var e in etiquetas) if (p != Pantalla.Menu) e.SetActive(false);
        }

        public void ModoRV(bool rv)
        {
            divisorRV.SetActive(rv);
            if (rv) hud.SetActive(false);
        }

        public void Mensaje(string grande, string pequeno)
        {
            bool ver = !string.IsNullOrEmpty(grande);
            panelMensaje.SetActive(ver);
            mensaje.text = grande ?? "";
            submensaje.text = pequeno ?? "";
        }

        public void Aviso(string texto, float segundos = 2.8f)
        {
            toastTexto.text = texto;
            toast.SetActive(true);
            toastHasta = Time.unscaledTime + segundos;
        }

        void Update()
        {
            if (toast != null && toast.activeSelf && Time.unscaledTime > toastHasta) toast.SetActive(false);
        }

        /// <summary>¿El dedo está sobre un botón o panel de la interfaz?</summary>
        public static bool SobreInterfaz()
        {
            var es = EventSystem.current;
            if (es == null) return false;
            if (es.IsPointerOverGameObject()) return true;
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null && es.IsPointerOverGameObject(ts.primaryTouch.touchId.ReadValue())) return true;
            return false;
        }
    }
}
