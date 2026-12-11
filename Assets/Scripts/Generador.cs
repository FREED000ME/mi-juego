using System.Collections.Generic;
using UnityEngine;

namespace Cromacorre
{
    /// <summary>
    /// Modo infinito: va creando camino delante del slime (siempre hacia el norte, +Z) con tramos
    /// que respetan las reglas de Motor, y borra lo que queda atrás. Cada tramo empieza y termina
    /// con el slime de pie (normal hacia arriba) mirando al norte.
    /// </summary>
    public class Generador
    {
        readonly Mapa m;
        readonly System.Random rnd;
        Vector3Int p;
        int color;
        int portales;
        readonly HashSet<Vector3Int> camino = new HashSet<Vector3Int>();
        public readonly List<Vector3Int> nuevosBloques = new List<Vector3Int>();
        public readonly List<Vector3Int> nuevasCeldas = new List<Vector3Int>();

        static readonly Vector3Int F = Vector3Int.forward, U = Vector3Int.up;

        public Generador(Mapa mapa, int semilla)
        {
            m = mapa;
            rnd = new System.Random(semilla);
            p = Vector3Int.zero;
            m.inicio = p;
            m.direccionInicial = F;
            color = Colores.Cristal;
            Poner(p - U);
            camino.Add(p);
            for (int i = 0; i < 4; i++) Avanzar(F);
            int primario = new[] { Colores.Rojo, Colores.Amarillo, Colores.Azul }[rnd.Next(3)];
            Celda(Avanzar(F), new Celda { tipo = TipoCelda.Tinta, color = primario });
            color = primario;
            Recto(4);
        }

        public int ZFrente => p.z;

        // ------------------------------------------------------------ básicos
        void Poner(Vector3Int q, Bloque b = null)
        {
            if (m.bloques.ContainsKey(q)) return;
            m.bloques[q] = b ?? new Bloque { tipo = TipoBloque.Normal, color = color };
            m.Ampliar(q);
            nuevosBloques.Add(q);
        }

        void Muro(Vector3Int q)
        {
            if (camino.Contains(q) || m.celdas.ContainsKey(q)) return;
            Poner(q, new Bloque { tipo = TipoBloque.Neutro, color = Colores.Neutro });
        }

        void Celda(Vector3Int q, Celda c)
        {
            if (m.bloques.ContainsKey(q)) return;
            m.celdas[q] = c;
            nuevasCeldas.Add(q);
        }

        Vector3Int Avanzar(Vector3Int f)
        {
            p += f;
            camino.Add(p);
            Poner(p - U);
            return p;
        }

        void Recto(int k) { for (int i = 0; i < k; i++) Avanzar(F); }

        // ------------------------------------------------------------ tramos
        void Zigzag()
        {
            int lado = rnd.Next(2) == 0 ? 1 : -1;
            Vector3Int lat = Vector3Int.right * lado;
            Muro(p + F);
            int a = 2 + rnd.Next(2);
            for (int i = 0; i < a; i++) Avanzar(lat);
            Muro(p + lat);
            Recto(2 + rnd.Next(2));
        }

        void CambioDeColor()
        {
            bool primario = color == Colores.Rojo || color == Colores.Amarillo || color == Colores.Azul;
            if (primario && rnd.Next(2) == 0)
            {
                int otro;
                do otro = new[] { Colores.Rojo, Colores.Amarillo, Colores.Azul }[rnd.Next(3)]; while (otro == color);
                Celda(Avanzar(F), new Celda { tipo = TipoCelda.Tinta, color = otro });
                color = Colores.Mezclar(color, otro);
            }
            else if (color >= 1 && color <= 6 && rnd.Next(3) == 0)
            {
                Celda(Avanzar(F), new Celda { tipo = TipoCelda.InvColor });
                color = Colores.Invertir(color);
            }
            else
            {
                Celda(Avanzar(F), new Celda { tipo = TipoCelda.Limpiador });
                color = Colores.Cristal;
                Avanzar(F);
                int nuevo = new[] { Colores.Rojo, Colores.Amarillo, Colores.Azul }[rnd.Next(3)];
                Celda(Avanzar(F), new Celda { tipo = TipoCelda.Tinta, color = nuevo });
                color = nuevo;
            }
            Recto(2);
        }

        void Subir()
        {
            int h = 1 + rnd.Next(2);
            Vector3Int b = p + F;
            Poner(b - U);
            for (int j = 0; j < h; j++) Poner(b + U * j);
            p = b + U * h;
            camino.Add(p);
            Recto(2);
        }

        void Bajar()
        {
            int h = 1 + rnd.Next(2);
            Vector3Int apoyo = p - U;
            Vector3Int p1 = p - U + F;
            for (int j = 1; j <= h; j++) Poner(apoyo + Vector3Int.down * j);
            Poner(p1 + Vector3Int.down * (h + 1));
            p = p1 + Vector3Int.down * h;
            camino.Add(p);
            Recto(2);
        }

        void Slalom()
        {
            Vector3Int inicio = p;
            Recto(7);
            var muroArriba = inicio + F * 3;
            camino.Remove(muroArriba);
            Poner(muroArriba, new Bloque { tipo = TipoBloque.Neutro, color = Colores.Neutro });
            Poner(inicio + F * 6 - U * 2, new Bloque { tipo = TipoBloque.Neutro, color = Colores.Neutro });
            Recto(1);
        }

        void Portal()
        {
            var entrada = Avanzar(F);
            var destino = entrada + new Vector3Int(rnd.Next(-2, 3), 2 + rnd.Next(2), 4 + rnd.Next(3));
            Celda(entrada, new Celda { tipo = TipoCelda.Portal, simbolo = 'o', conDestino = true, destino = destino });
            Celda(destino, new Celda { tipo = TipoCelda.Portal, simbolo = 'O' });
            p = destino;
            camino.Add(p);
            Poner(p - U);
            portales++;
            Recto(2);
        }

        void Picos()
        {
            Vector3Int inicio = p;
            Recto(6);
            Celda(inicio + F * 4, new Celda { tipo = TipoCelda.Picos });
        }

        /// <summary>Genera camino hasta que el frente pase de 'zLimite'. Velocidad sube con la distancia.</summary>
        public void Extender(int zLimite, int distancia)
        {
            nuevosBloques.Clear();
            nuevasCeldas.Clear();
            while (p.z < zLimite)
            {
                int dificultad = Mathf.Clamp(distancia / 60, 0, 6);
                int r = rnd.Next(100);
                if (r < 22) Recto(3 + rnd.Next(4));
                else if (r < 42) Zigzag();
                else if (r < 58) CambioDeColor();
                else if (r < 68 && dificultad >= 1) Subir();
                else if (r < 76 && dificultad >= 2) Bajar();
                else if (r < 84 && dificultad >= 2) Slalom();
                else if (r < 92 && dificultad >= 3) Portal();
                else if (dificultad >= 4) Picos();
                else Recto(3);
            }
        }

        /// <summary>Quita lo que quedó muy atrás. Devuelve las posiciones borradas.</summary>
        public void Recortar(int zMin, List<Bloque> bloquesBorrados, List<Celda> celdasBorradas)
        {
            var quitar = new List<Vector3Int>();
            foreach (var kv in m.bloques) if (kv.Key.z < zMin) quitar.Add(kv.Key);
            foreach (var q in quitar) { bloquesBorrados.Add(m.bloques[q]); m.bloques.Remove(q); }
            quitar.Clear();
            foreach (var kv in m.celdas) if (kv.Key.z < zMin) quitar.Add(kv.Key);
            foreach (var q in quitar) { celdasBorradas.Add(m.celdas[q]); m.celdas.Remove(q); }
            camino.RemoveWhere(q => q.z < zMin);
        }
    }
}
