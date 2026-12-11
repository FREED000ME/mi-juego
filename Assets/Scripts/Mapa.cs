using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cromacorre
{
    [Serializable] public class CapaNivel { public string[] filas; }

    /// <summary>Bloque que cambia con el número de paso (igual que Dinamico en tools/simulador.py).</summary>
    [Serializable]
    public class DatosDinamico
    {
        public string simbolo = "i";
        public string tipo = "intermitente";   // intermitente | ciclo | movil
        public int color;
        public int[] colores;
        public int periodo = 2;
        public int encendido = 1;
        public int desfase;
        public string eje = "x";
        public int amplitud = 1;
    }

    /// <summary>Formato de nivel (JSON). Una capa = una altura (capa 0 abajo). En cada capa la primera fila es el norte.</summary>
    [Serializable]
    public class DatosNivel
    {
        public string titulo = "Nivel";
        public string pista = "";
        public string efecto = "";
        public float velocidad = 2.5f;
        public string direccion = "N";
        public string forma = "cubo";
        public int cielo;
        public DatosDinamico[] dinamicos;
        public CapaNivel[] capas;
    }

    public enum TipoBloque { Normal, Neutro, Puerta, Cerrojo }

    public class Bloque
    {
        public TipoBloque tipo;
        public int color;
        public GameObject objeto;
        public Dinamico dinamico;   // null = estático
    }

    /// <summary>Estado de un bloque dinámico en el paso k.</summary>
    public class Dinamico
    {
        public DatosDinamico d;
        public Vector3Int baseP;
        public Bloque bloque;
        public bool presente;
        public Vector3Int pos;

        public int Ciclo
        {
            get
            {
                int p = Mathf.Max(1, d.periodo);
                if (d.tipo == "intermitente") return p;
                if (d.tipo == "ciclo") return p * Mathf.Max(1, d.colores != null ? d.colores.Length : 1);
                return p * 2 * Mathf.Max(1, d.amplitud);
            }
        }

        static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }

        public void En(int k, out bool esta, out Vector3Int p, out int color)
        {
            int per = Mathf.Max(1, d.periodo);
            int kk = k + d.desfase;
            esta = true; p = baseP; color = d.color;
            if (d.tipo == "intermitente")
            {
                esta = Mod(kk, per) < d.encendido;
            }
            else if (d.tipo == "ciclo")
            {
                var cs = d.colores != null && d.colores.Length > 0 ? d.colores : new[] { d.color };
                color = cs[Mod(kk / per, cs.Length)];
            }
            else
            {
                int a = Mathf.Max(1, d.amplitud);
                int s = Mod(kk / per, 2 * a);
                int o = s <= a ? s : 2 * a - s;
                Vector3Int eje = d.eje == "y" ? Vector3Int.up : d.eje == "z" ? Vector3Int.forward : Vector3Int.right;
                p = baseP + eje * o;
            }
        }
    }

    public enum TipoCelda { Ninguna, Meta, Tinta, Limpiador, Llave, Control, Picos, Mancha, Estrella, Secreto, Portal, InvColor, InvControl }

    public class Celda
    {
        public TipoCelda tipo;
        public int color;          // tintas
        public char simbolo;       // portales: o O q Q
        public int indice;         // estrellas: 0..2
        public bool conDestino;    // portales del modo infinito: destino directo
        public Vector3Int destino;
        public GameObject objeto;
        public bool usada;
    }

    /// <summary>Mapa de bloques y celdas en una rejilla de 1 m. Símbolos en README.md.</summary>
    public class Mapa
    {
        public readonly Dictionary<Vector3Int, Bloque> bloques = new Dictionary<Vector3Int, Bloque>();
        public readonly Dictionary<Vector3Int, Celda> celdas = new Dictionary<Vector3Int, Celda>();
        public readonly List<Dinamico> dinamicos = new List<Dinamico>();
        public readonly List<Vector3Int> manchas = new List<Vector3Int>();
        public readonly Dictionary<char, Vector3Int> portales = new Dictionary<char, Vector3Int>();
        public Vector3Int inicio;
        public Vector3Int direccionInicial = Vector3Int.forward;
        public int llavesTotales, estrellasTotales;
        public Vector3Int min, max;
        public DatosNivel datos;

        public Mapa()
        {
            min = new Vector3Int(int.MaxValue, int.MaxValue, int.MaxValue);
            max = new Vector3Int(int.MinValue, int.MinValue, int.MinValue);
            datos = new DatosNivel();
        }

        public static Mapa Leer(string json)
        {
            var d = JsonUtility.FromJson<DatosNivel>(json);
            if (d == null || d.capas == null || d.capas.Length == 0) throw new Exception("Nivel sin capas");
            var m = new Mapa { datos = d };
            var leyenda = new Dictionary<char, DatosDinamico>();
            if (d.dinamicos != null)
                foreach (var x in d.dinamicos)
                    if (!string.IsNullOrEmpty(x.simbolo)) leyenda[x.simbolo[0]] = x;

            bool hayInicio = false;
            var estrellas = new List<Vector3Int>();
            for (int y = 0; y < d.capas.Length; y++)
            {
                var filas = d.capas[y].filas ?? new string[0];
                for (int i = 0; i < filas.Length; i++)
                {
                    int z = filas.Length - 1 - i;
                    string fila = filas[i] ?? "";
                    for (int x = 0; x < fila.Length; x++)
                    {
                        char ch = fila[x];
                        var p = new Vector3Int(x, y, z);
                        if (leyenda.TryGetValue(ch, out var dd))
                        {
                            var dyn = new Dinamico { d = dd, baseP = p };
                            dyn.bloque = new Bloque { tipo = TipoBloque.Normal, color = dd.color, dinamico = dyn };
                            m.dinamicos.Add(dyn);
                            m.Ampliar(p);
                            continue;
                        }
                        var b = BloqueDe(ch);
                        if (b != null) { m.bloques[p] = b; m.Ampliar(p); continue; }
                        if (ch == 'P') { m.inicio = p; hayInicio = true; m.Ampliar(p); continue; }
                        var c = CeldaDe(ch);
                        if (c == null) continue;
                        m.Ampliar(p);
                        if (c.tipo == TipoCelda.Mancha) { m.manchas.Add(p); continue; }
                        m.celdas[p] = c;
                        if (c.tipo == TipoCelda.Llave) m.llavesTotales++;
                        if (c.tipo == TipoCelda.Estrella) estrellas.Add(p);
                        if (c.tipo == TipoCelda.Portal) m.portales[ch] = p;
                    }
                }
            }
            if (!hayInicio) throw new Exception("El nivel no tiene P (inicio)");
            // Índices de estrella en el mismo orden que el simulador (ordenadas por x, y, z)
            estrellas.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y != b.y ? a.y.CompareTo(b.y) : a.z.CompareTo(b.z));
            for (int i = 0; i < estrellas.Count; i++) m.celdas[estrellas[i]].indice = i;
            m.estrellasTotales = estrellas.Count;
            m.direccionInicial = Direccion(d.direccion);
            m.AplicarPaso(0);
            return m;
        }

        public static Vector3Int Direccion(string s)
        {
            switch ((s ?? "N").ToUpperInvariant())
            {
                case "S": return Vector3Int.back;
                case "E": return Vector3Int.right;
                case "O": case "W": return Vector3Int.left;
                default: return Vector3Int.forward;
            }
        }

        public void Ampliar(Vector3Int p) { min = Vector3Int.Min(min, p); max = Vector3Int.Max(max, p); }

        /// <summary>Coloca los bloques dinámicos como están en el paso k.</summary>
        public void AplicarPaso(int k)
        {
            foreach (var dy in dinamicos)
                if (dy.presente && bloques.TryGetValue(dy.pos, out var b) && b == dy.bloque) bloques.Remove(dy.pos);
            foreach (var dy in dinamicos)
            {
                dy.En(k, out bool esta, out Vector3Int p, out int color);
                dy.presente = esta;
                dy.pos = p;
                dy.bloque.color = color;
                if (esta) bloques[p] = dy.bloque;
            }
        }

        public static Bloque BloqueDe(char ch)
        {
            switch (ch)
            {
                case '#': return new Bloque { tipo = TipoBloque.Neutro, color = Colores.Neutro };
                case '=': return new Bloque { tipo = TipoBloque.Normal, color = Colores.Cristal };
                case 'R': return new Bloque { tipo = TipoBloque.Normal, color = Colores.Rojo };
                case 'Y': return new Bloque { tipo = TipoBloque.Normal, color = Colores.Amarillo };
                case 'A': return new Bloque { tipo = TipoBloque.Normal, color = Colores.Azul };
                case 'N': return new Bloque { tipo = TipoBloque.Normal, color = Colores.Naranja };
                case 'V': return new Bloque { tipo = TipoBloque.Normal, color = Colores.Verde };
                case 'L': return new Bloque { tipo = TipoBloque.Normal, color = Colores.Morado };
                case 'X': return new Bloque { tipo = TipoBloque.Cerrojo, color = Colores.Neutro };
            }
            if (ch >= '1' && ch <= '7') return new Bloque { tipo = TipoBloque.Puerta, color = ch - '0' };
            return null;
        }

        public static Celda CeldaDe(char ch)
        {
            switch (ch)
            {
                case 'M': return new Celda { tipo = TipoCelda.Meta };
                case 'r': return new Celda { tipo = TipoCelda.Tinta, color = Colores.Rojo };
                case 'y': return new Celda { tipo = TipoCelda.Tinta, color = Colores.Amarillo };
                case 'a': return new Celda { tipo = TipoCelda.Tinta, color = Colores.Azul };
                case '~': return new Celda { tipo = TipoCelda.Limpiador };
                case 'k': return new Celda { tipo = TipoCelda.Llave };
                case 'c': return new Celda { tipo = TipoCelda.Control };
                case '^': return new Celda { tipo = TipoCelda.Picos };
                case 'e': return new Celda { tipo = TipoCelda.Mancha };
                case '*': return new Celda { tipo = TipoCelda.Estrella };
                case 'S': return new Celda { tipo = TipoCelda.Secreto };
                case '!': return new Celda { tipo = TipoCelda.InvColor };
                case '?': return new Celda { tipo = TipoCelda.InvControl };
                case 'o': case 'O': case 'q': case 'Q': return new Celda { tipo = TipoCelda.Portal, simbolo = ch };
            }
            return null;
        }

        public static char Pareja(char c)
        {
            switch (c) { case 'o': return 'O'; case 'O': return 'o'; case 'q': return 'Q'; case 'Q': return 'q'; }
            return c;
        }

        public Bloque BloqueEn(Vector3Int p) => bloques.TryGetValue(p, out var b) ? b : null;
        public bool HayBloque(Vector3Int p) => bloques.ContainsKey(p);
        public Celda CeldaEn(Vector3Int p) => celdas.TryGetValue(p, out var c) ? c : null;

        public bool Pisable(Vector3Int p, int color, bool comodin = false)
        {
            var b = BloqueEn(p);
            return b != null && b.tipo == TipoBloque.Normal && (comodin || b.color == color);
        }

        /// <summary>Mismo orden que arriba_de() del simulador.</summary>
        public static readonly Vector3Int[] Ejes =
            { Vector3Int.down, Vector3Int.up, Vector3Int.left, Vector3Int.right, Vector3Int.back, Vector3Int.forward };

        public Vector3Int ArribaDe(Vector3Int p)
        {
            foreach (var d in Ejes) if (HayBloque(p + d)) return d * -1;
            return Vector3Int.up;
        }

        public static int Dot(Vector3Int a, Vector3Int b) => a.x * b.x + a.y * b.y + a.z * b.z;
    }
}
