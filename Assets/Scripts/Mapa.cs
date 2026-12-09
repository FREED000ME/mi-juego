using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cromacorre
{
    [Serializable] public class CapaNivel { public string[] filas; }

    /// <summary>Formato de nivel (JSON). Una capa = una altura (capa 0 abajo). En cada capa la primera fila es el norte.</summary>
    [Serializable]
    public class DatosNivel
    {
        public string titulo = "Nivel";
        public string pista = "";
        public float velocidad = 2.5f;
        public string direccion = "N";
        public CapaNivel[] capas;
    }

    public enum TipoBloque { Normal, Neutro, Puerta, Cerrojo }

    public class Bloque
    {
        public TipoBloque tipo;
        public int color;
        public GameObject objeto;
    }

    public enum TipoCelda { Ninguna, Meta, Tinta, Limpiador, Llave, Control, Picos, Mancha }

    public class Celda
    {
        public TipoCelda tipo;
        public int color;          // tintas
        public GameObject objeto;
        public bool usada;         // llaves recogidas
    }

    /// <summary>Mapa de bloques y celdas en una rejilla de 1 m. Símbolos en README.md.</summary>
    public class Mapa
    {
        public readonly Dictionary<Vector3Int, Bloque> bloques = new Dictionary<Vector3Int, Bloque>();
        public readonly Dictionary<Vector3Int, Celda> celdas = new Dictionary<Vector3Int, Celda>();
        public readonly List<Vector3Int> manchas = new List<Vector3Int>();
        public Vector3Int inicio;
        public Vector3Int direccionInicial = Vector3Int.forward;
        public int llavesTotales;
        public Vector3Int min, max;
        public DatosNivel datos;

        public static Mapa Leer(string json)
        {
            var d = JsonUtility.FromJson<DatosNivel>(json);
            if (d == null || d.capas == null || d.capas.Length == 0) throw new Exception("Nivel sin capas");
            var m = new Mapa { datos = d };
            bool hayInicio = false;
            m.min = new Vector3Int(int.MaxValue, int.MaxValue, int.MaxValue);
            m.max = new Vector3Int(int.MinValue, int.MinValue, int.MinValue);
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
                        var b = BloqueDe(ch);
                        if (b != null) { m.bloques[p] = b; m.Ampliar(p); continue; }
                        var c = CeldaDe(ch);
                        if (ch == 'P') { m.inicio = p; hayInicio = true; m.Ampliar(p); continue; }
                        if (c != null)
                        {
                            if (c.tipo == TipoCelda.Mancha) m.manchas.Add(p);
                            else m.celdas[p] = c;
                            if (c.tipo == TipoCelda.Llave) m.llavesTotales++;
                            m.Ampliar(p);
                        }
                    }
                }
            }
            if (!hayInicio) throw new Exception("El nivel no tiene P (inicio)");
            switch ((d.direccion ?? "N").ToUpperInvariant())
            {
                case "S": m.direccionInicial = Vector3Int.back; break;
                case "E": m.direccionInicial = Vector3Int.right; break;
                case "O": case "W": m.direccionInicial = Vector3Int.left; break;
                default: m.direccionInicial = Vector3Int.forward; break;
            }
            return m;
        }

        void Ampliar(Vector3Int p) { min = Vector3Int.Min(min, p); max = Vector3Int.Max(max, p); }

        static Bloque BloqueDe(char ch)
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

        static Celda CeldaDe(char ch)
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
            }
            return null;
        }

        public Bloque BloqueEn(Vector3Int p) => bloques.TryGetValue(p, out var b) ? b : null;
        public bool HayBloque(Vector3Int p) => bloques.ContainsKey(p);
        public Celda CeldaEn(Vector3Int p) => celdas.TryGetValue(p, out var c) ? c : null;
        public bool Pisable(Vector3Int p, int color)
        {
            var b = BloqueEn(p);
            return b != null && b.tipo == TipoBloque.Normal && b.color == color;
        }
    }
}
