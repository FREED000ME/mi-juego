using UnityEngine;

namespace Cromacorre
{
    /// <summary>Posición lógica del corredor: celda vacía que ocupa, normal de la superficie que pisa y dirección de avance.</summary>
    public struct Pose
    {
        public Vector3Int p, n, f;
        public Pose(Vector3Int p, Vector3Int n, Vector3Int f) { this.p = p; this.n = n; this.f = f; }
        public Quaternion Rotacion => Quaternion.LookRotation((Vector3)f, (Vector3)n);
        public Vector3Int Derecha => Vector3Int.RoundToInt(Vector3.Cross((Vector3)n, (Vector3)f));
    }

    public enum TipoMovimiento { Plano, Concavo, Convexo, LateralConcavo, LateralConvexo, Abajo, Choque, ColorEquivocado }

    public enum Entrada { Ninguna = 0, Izquierda = -1, Derecha = 1, Abajo = 2 }

    public struct Movimiento
    {
        public TipoMovimiento tipo;
        public Pose desde, hasta;
        public bool entradaUsada;    // la orden pendiente se aplicó (si no, rebota)
        public bool abrir;           // hay que abrir una puerta o cerrojo
        public Vector3Int abrirEn;
        public bool Muerte => tipo == TipoMovimiento.Choque || tipo == TipoMovimiento.ColorEquivocado;
    }

    /// <summary>
    /// Reglas de movimiento sobre la rejilla. Es la misma lógica que tools/simulador.py
    /// (que comprueba que cada nivel tenga solución): si cambias una, cambia la otra.
    /// </summary>
    public static class Motor
    {
        public static Movimiento Paso(Mapa m, Pose s, int color, int llaves, Entrada e, bool comodin = false)
        {
            var mov = new Movimiento { desde = s };
            Vector3Int p = s.p, n = s.n, f = s.f;

            if (e == Entrada.Izquierda || e == Entrada.Derecha)
            {
                Vector3Int d = s.Derecha * (int)e;
                Vector3Int lado = p + d;
                bool bloqueLado = m.HayBloque(lado);
                if (!bloqueLado && m.Pisable(lado - n, color, comodin))
                {
                    f = d; // gira en el suelo y sigue con el paso normal
                    mov.entradaUsada = true;
                }
                else if (bloqueLado && m.Pisable(lado, color, comodin))
                {
                    mov.tipo = TipoMovimiento.LateralConcavo; mov.entradaUsada = true;
                    mov.hasta = new Pose(p, d * -1, f);
                    return mov;
                }
                else if (!bloqueLado && !m.HayBloque(lado - n) && m.Pisable(p - n, color, comodin))
                {
                    mov.tipo = TipoMovimiento.LateralConvexo; mov.entradaUsada = true;
                    mov.hasta = new Pose(lado - n, d, f);
                    return mov;
                }
            }
            else if (e == Entrada.Abajo)
            {
                Vector3Int q = p - n * 2;
                if (!m.HayBloque(q) && m.Pisable(p - n, color, comodin))
                {
                    mov.tipo = TipoMovimiento.Abajo; mov.entradaUsada = true;
                    mov.hasta = new Pose(q, n * -1, f);
                    return mov;
                }
            }

            Vector3Int a = p + f;
            var ba = m.BloqueEn(a);
            if (ba != null)
            {
                bool abre = (ba.tipo == TipoBloque.Puerta && (comodin || ba.color == color)) ||
                            (ba.tipo == TipoBloque.Cerrojo && llaves >= m.llavesTotales);
                if (abre) { mov.abrir = true; mov.abrirEn = a; }
                else if (m.Pisable(a, color, comodin))
                {
                    mov.tipo = TipoMovimiento.Concavo;
                    mov.hasta = new Pose(p, f * -1, n);
                    return mov;
                }
                else
                {
                    mov.tipo = TipoMovimiento.Choque;
                    mov.hasta = new Pose(p, n, f);
                    return mov;
                }
            }

            Vector3Int bajo = a - n;
            if (m.HayBloque(bajo))
            {
                if (m.Pisable(bajo, color, comodin))
                {
                    mov.tipo = TipoMovimiento.Plano;
                    mov.hasta = new Pose(a, n, f);
                }
                else
                {
                    mov.tipo = TipoMovimiento.ColorEquivocado;
                    mov.hasta = new Pose(a, n, f);
                }
                return mov;
            }
            mov.tipo = TipoMovimiento.Convexo;
            mov.hasta = new Pose(a - n, f, n * -1);
            return mov;
        }

        /// <summary>Punto del cuerpo del corredor (a 'altura' de la superficie que pisa).</summary>
        public static Vector3 Punto(Pose s, float altura) => (Vector3)s.p - (Vector3)s.n * (0.5f - altura);

        /// <summary>Punto de control de la curva de Bézier que sigue el cuerpo en cada tipo de movimiento.</summary>
        public static Vector3 Control(Movimiento mv, float altura)
        {
            Vector3 a = Punto(mv.desde, altura), b = Punto(mv.hasta, altura);
            Vector3 n0 = mv.desde.n, n1 = mv.hasta.n;
            switch (mv.tipo)
            {
                case TipoMovimiento.Convexo:
                case TipoMovimiento.LateralConvexo:
                case TipoMovimiento.Concavo:
                case TipoMovimiento.LateralConcavo:
                {
                    // Arista compartida por las dos caras + el cuerpo apartado en la bisectriz
                    Vector3 cara0 = (Vector3)mv.desde.p - n0 * 0.5f;
                    Vector3 cara1 = (Vector3)mv.hasta.p - n1 * 0.5f;
                    bool convexo = mv.tipo == TipoMovimiento.Convexo || mv.tipo == TipoMovimiento.LateralConvexo;
                    // Arista convexa: caras del mismo bloque (centro = p - n). Rincón cóncavo: alrededor de la celda p.
                    Vector3 referencia = convexo ? (Vector3)(mv.desde.p - mv.desde.n) : (Vector3)mv.desde.p;
                    Vector3 arista = cara0 + cara1 - referencia;
                    Vector3 bis = (n0 + n1).normalized;
                    // En la arista convexa el cuerpo pasa por fuera; en la cóncava, por dentro.
                    return arista + bis * altura * (convexo ? 1.6f : 0.9f);
                }
                case TipoMovimiento.Abajo:
                {
                    // Rodea el bloque por un lado: punto de control a un lado del bloque
                    Vector3 centro = (Vector3)(mv.desde.p - mv.desde.n);
                    Vector3 lado = mv.desde.Derecha;
                    return centro + lado * (1.2f + altura);
                }
                default:
                    return (a + b) * 0.5f;
            }
        }
    }
}
