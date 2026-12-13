using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Ciudad procedural en cuadrícula (9x9 manzanas, ~850 m de lado). Cada manzana tiene un barrio
    /// según el plano: centro, oficinas, residencial, parque, skatepark, escuela, hospital, bomberos,
    /// policía, tiendas, plaza de restaurantes, obra en construcción, zona industrial y vía del tren.
    /// </summary>
    public static class GeneradorCiudad
    {
        public const int N = 9;            // manzanas por lado
        public const float Manzana = 80f;  // lado de la manzana
        public const float Calle = 14f;    // ancho de la calle
        public const float Paso = Manzana + Calle;

        // Fila de arriba = norte (z = 8). Leyenda en el README.
        static readonly string[] Plano =
        {
            "RRPOCCORR",
            "REOOCCOXR",
            "VVVVVVVVV",
            "RXOMKCOLR",
            "ROSSSMOOR",
            "JROCCCHOR",
            "RROCCCOBR",
            "RPOXOMFFR",
            "RRRRRRFFR",
        };

        static readonly string[] Restaurantes =
        {
            "Taquería El Güero", "Café Pedal", "Pizza Nube", "Panadería Luna", "Sushi Rollo",
            "Burgers 2027", "Pollos La Brasa", "Paletería Polar", "Tortas Ahogadas Don Chuy", "Ramen Rayo",
            "Elotes Doña Mary", "Mariscos La Ola",
        };

        static readonly string[] Calles =
        {
            "Av. Reforma Ciclista", "Calle Rayos", "Calle Cadena", "Av. Manubrio", "Calle Pedal",
            "Calle Rin", "Av. Piñón", "Calle Freno", "Calle Llanta", "Av. Horquilla",
        };

        static System.Random rnd;
        static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static int RI(int a, int b) => rnd.Next(a, b);

        static int restIdx;
        static int contador;

        public static CiudadDatos Generar(int semilla = 2027)
        {
            rnd = new System.Random(semilla);
            restIdx = 0; contador = 0;
            var d = new CiudadDatos { fuente = "procedural", nombreCiudad = "Ciudad Pedal" };

            // Red de calles
            var ids = new int[N + 1, N + 1];
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                    ids[i, j] = d.AgregarNodo(new Vector3(i * Paso, 0, j * Paso));
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    if (i < N) d.Unir(ids[i, j], ids[i + 1, j], Calle, Calles[j % Calles.Length]);
                    if (j < N) d.Unir(ids[i, j], ids[i, j + 1], Calle, Calles[(i + 5) % Calles.Length]);
                }

            // Manzanas
            for (int bz = 0; bz < N; bz++)
                for (int bx = 0; bx < N; bx++)
                {
                    char tipo = Plano[N - 1 - bz][bx];
                    float x0 = bx * Paso + Calle * .5f, z0 = bz * Paso + Calle * .5f;
                    Manzana_(d, tipo, bx, bz, x0, z0);
                }

            // Fuentes de agua en esquinas
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    if ((i + 2 * j) % 3 != 0) continue;
                    Vector3 p = new Vector3(i * Paso, 0, j * Paso) + new Vector3(Calle * .5f + 1.6f, 0, Calle * .5f + 1.6f);
                    if (p.x > N * Paso || p.z > N * Paso) p -= new Vector3(Calle + 3.2f, 0, Calle + 3.2f);
                    Agregar(d, "agua", "Estación de agua", p, new Vector3(-1, 0, -1).normalized, 3f);
                }

            // Vía del tren: cruza la ciudad de oeste a este por el centro de la fila 6
            float zt = 6 * Paso + Paso * .5f;
            d.via.Add(new Vector3(-260, 0, zt));
            d.via.Add(new Vector3(N * Paso + 260, 0, zt));

            d.CalcularLimites();
            Debug.Log($"[Forja3D] Ciudad procedural: {d.nodos.Count} nodos, {d.aristas.Count} calles, {d.edificios.Count} edificios, {d.lugares.Count} lugares.");
            return d;
        }

        static Lugar Agregar(CiudadDatos d, string tipo, string nombre, Vector3 pos, Vector3 frente, float radio = 4f)
        {
            var l = new Lugar { id = tipo + "_" + (contador++), tipo = tipo, nombre = nombre, pos = pos, frente = frente.normalized, radio = radio };
            d.lugares.Add(l);
            return l;
        }

        static void AgregarEdificio(CiudadDatos d, float cx, float cz, float w, float p, float alto, string tipo, Color col)
        {
            var e = new Edificio { alto = alto, tipo = tipo, color = col };
            e.planta.Add(new Vector2(cx - w * .5f, cz - p * .5f));
            e.planta.Add(new Vector2(cx + w * .5f, cz - p * .5f));
            e.planta.Add(new Vector2(cx + w * .5f, cz + p * .5f));
            e.planta.Add(new Vector2(cx - w * .5f, cz + p * .5f));
            d.edificios.Add(e);
        }

        static Color Pastel() => Color.HSVToRGB(R(0, 1), R(.18f, .38f), R(.75f, .95f));
        static Color Concreto() => Color.HSVToRGB(R(.05f, .15f), R(.02f, .12f), R(.55f, .85f));
        static Color Vidrio() => Color.HSVToRGB(R(.52f, .62f), R(.15f, .35f), R(.45f, .7f));

        static string SiguienteRestaurante() => Restaurantes[restIdx++ % Restaurantes.Length];

        static void Manzana_(CiudadDatos d, char tipo, int bx, int bz, float x0, float z0)
        {
            float M = Manzana, cx = x0 + M * .5f, cz = z0 + M * .5f;
            Vector3 sur = Vector3.back, norte = Vector3.forward;
            switch (tipo)
            {
                case 'C': // centro: 4 torres
                    for (int k = 0; k < 4; k++)
                    {
                        float ox = (k % 2 == 0 ? -1 : 1) * 19f, oz = (k < 2 ? -1 : 1) * 19f;
                        AgregarEdificio(d, cx + ox, cz + oz, R(26, 32), R(26, 32), R(38, 95), "torre", k % 2 == 0 ? Vidrio() : Concreto());
                        Vector3 frente = oz < 0 ? sur : norte;
                        Vector3 puerta = new Vector3(cx + ox, 0, oz < 0 ? z0 + 2f : z0 + M - 2f);
                        if (k == 1 && restIdx < Restaurantes.Length) Agregar(d, "restaurante", SiguienteRestaurante(), puerta, frente);
                        else Agregar(d, "cliente", "Oficinas", puerta, frente);
                    }
                    break;

                case 'O': // oficinas medianas
                    {
                        int n = RI(2, 4);
                        float w = (M - 8) / n;
                        for (int k = 0; k < n; k++)
                        {
                            float bxk = x0 + 4 + w * (k + .5f);
                            AgregarEdificio(d, bxk, cz, w - 5, R(40, 60), R(14, 36), "oficina", Concreto());
                            bool alSur = k % 2 == 0;
                            var l = Agregar(d, "cliente", "Oficina", new Vector3(bxk, 0, alSur ? z0 + 2 : z0 + M - 2), alSur ? sur : norte);
                            if (bx == 7 && bz == 3 && k == 0) { l.tipo = "farmacia"; l.nombre = "Farmacia del Pueblo"; }
                        }
                        break;
                    }

                case 'R':
                case 'J': // residencial: casas con patio
                    for (int fila = 0; fila < 2; fila++)
                        for (int k = 0; k < 3; k++)
                        {
                            float hx = x0 + 14 + k * 26;
                            bool alSur = fila == 0;
                            float hz = alSur ? z0 + 16 : z0 + M - 16;
                            bool esCasa = tipo == 'J' && fila == 0 && k == 1;
                            if (esCasa)
                            {
                                var casa = Agregar(d, "casa", "Tu casa", new Vector3(hx, 0, z0 + 3), sur, 5f);
                                casa.escala = 1f;
                                continue; // el constructor hace la casa del jugador
                            }
                            AgregarEdificio(d, hx, hz, R(13, 17), R(11, 14), R(5.5f, 8.5f), "casa", Pastel());
                            Agregar(d, "cliente", "Casa", new Vector3(hx, 0, alSur ? z0 + 2 : z0 + M - 2), alSur ? sur : norte);
                            if (rnd.NextDouble() < .38)
                                Agregar(d, "patio", "Patio con perro", new Vector3(hx + 9, 0, alSur ? z0 + 26 : z0 + M - 26), alSur ? sur : norte, 6f);
                        }
                    break;

                case 'P': // parque
                    Agregar(d, "parque", "Parque", new Vector3(cx, 0, cz), sur, 30f);
                    Agregar(d, "agua", "Bebedero del parque", new Vector3(cx + 6, 0, cz + 6), sur, 3f);
                    break;

                case 'K':
                    Agregar(d, "skatepark", "Skatepark Las Rampas", new Vector3(cx, 0, cz), sur, 34f);
                    break;
                case 'E':
                    Agregar(d, "escuela", "Escuela Secundaria Bicentenario", new Vector3(cx, 0, cz), sur, 36f);
                    break;
                case 'H':
                    Agregar(d, "hospital", "Hospital General", new Vector3(cx, 0, cz), sur, 36f);
                    break;
                case 'B':
                    Agregar(d, "bomberos", "Estación de Bomberos", new Vector3(cx, 0, cz), sur, 30f);
                    break;
                case 'L':
                    Agregar(d, "policia", "Comandancia de Policía", new Vector3(cx, 0, cz), sur, 30f);
                    break;

                case 'S': // tiendas
                    {
                        string[] tiendas = { "tienda_ropa", "tienda_bicis", "tienda_accesorios" };
                        string[] nombres = { "Moda Rodada (ropa)", "Bicis Vértigo", "Taller Rueda Libre (accesorios)" };
                        int k = Mathf.Clamp(bx - 2, 0, 2);
                        Agregar(d, tiendas[k], nombres[k], new Vector3(cx, 0, z0 + 3), sur, 5f);
                        AgregarEdificio(d, cx, z0 + M - 20, M - 10, 28, R(12, 22), "oficina", Concreto());
                        Agregar(d, "cliente", "Departamentos", new Vector3(cx, 0, z0 + M - 2), norte);
                        break;
                    }

                case 'M': // plaza de restaurantes
                    {
                        Agregar(d, "plaza", "Plaza de comida", new Vector3(cx, 0, cz), sur, 20f);
                        for (int k = 0; k < 3; k++)
                        {
                            float hx = x0 + 14 + k * 26;
                            AgregarEdificio(d, hx, z0 + M - 14, 20, 16, R(6, 9), "local", Pastel());
                            if (k == 1 && !Existe(d, "mercado"))
                                Agregar(d, "mercado", "Súper Mercadito (bebidas)", new Vector3(hx, 0, z0 + M - 2), norte, 5f);
                            else
                                Agregar(d, "restaurante", SiguienteRestaurante(), new Vector3(hx, 0, z0 + M - 2), norte);
                        }
                        Agregar(d, "restaurante", SiguienteRestaurante(), new Vector3(cx - 20, 0, z0 + 3), sur);
                        Agregar(d, "agua", "Fuente de la plaza", new Vector3(cx, 0, cz - 6), sur, 3f);
                        break;
                    }

                case 'X':
                    Agregar(d, "construccion", "Obra en construcción", new Vector3(cx, 0, cz), sur, 34f);
                    break;

                case 'F': // industrial
                    {
                        AgregarEdificio(d, cx, cz + 10, M - 14, 40, R(9, 14), "bodega", Concreto());
                        Agregar(d, "muelle", "Andén de carga", new Vector3(cx, 0, z0 + 12), sur, 12f);
                        Agregar(d, "cliente", "Bodega", new Vector3(cx + 20, 0, z0 + 2), sur);
                        break;
                    }

                case 'V': // vía del tren: bodegas delgadas a los lados del corredor
                    {
                        AgregarEdificio(d, cx, z0 + 12, M - 16, 16, R(7, 11), "bodega", Concreto());
                        AgregarEdificio(d, cx, z0 + M - 12, M - 16, 16, R(7, 11), "bodega", Concreto());
                        if (bx == 1) Agregar(d, "estacion", "Estación Poniente", new Vector3(cx, 0, z0 + M * .5f - 7), Vector3.right, 6f);
                        if (bx == 7) Agregar(d, "estacion", "Estación Oriente", new Vector3(cx, 0, z0 + M * .5f - 7), Vector3.left, 6f);
                        break;
                    }
            }
        }

        static bool Existe(CiudadDatos d, string tipo)
        {
            foreach (var l in d.lugares) if (l.tipo == tipo) return true;
            return false;
        }
    }
}
