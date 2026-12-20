using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Lluvia: empieza al azar (más o menos una vez cada media hora real), dura de 1,5 a 3 horas de juego.
    /// Dibuja gotas alrededor de la cámara (una sola malla, sin partículas), oscurece el cielo, sube la niebla,
    /// suena, y el piso resbala: se gira menos cerrado y se frena peor. Las entregas con lluvia pagan +25 %.
    /// </summary>
    public class Clima : MonoBehaviour
    {
        public static float Lluvia;               // 0 = seco, 1 = aguacero
        public static float Agarre => 1f - .3f * Lluvia;
        public static bool Lloviendo => Lluvia > .3f;

        public Tiempo tiempo;
        float objetivo, horaFin = -1, ultimaHoraRevisada = -1;
        Mesh gotas;
        Material mat;
        MaterialPropertyBlock bloque;
        const float Alto = 26f, Ancho = 46f;
        bool avisado;
        float horasJuego = 5f;

        void Start()
        {
            mat = Mundo.matBrillo;
            bloque = new MaterialPropertyBlock();
            gotas = CrearGotas(900);
        }

        static Mesh CrearGotas(int n)
        {
            var r = new System.Random(11);
            var v = new Vector3[n * 4];
            var c = new Color[n * 4];
            var t = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                Vector3 p = new Vector3((float)(r.NextDouble() - .5) * Ancho, (float)r.NextDouble() * Alto, (float)(r.NextDouble() - .5) * Ancho);
                // la gota mira hacia el centro (donde está la cámara)
                Vector3 lado = Vector3.Cross(Vector3.up, new Vector3(p.x, 0, p.z).normalized);
                if (lado.sqrMagnitude < .01f) lado = Vector3.right;
                lado *= .018f;
                float largo = .55f + (float)r.NextDouble() * .4f;
                Vector3 caida = new Vector3(.06f, -largo, .03f);
                v[i * 4] = p - lado; v[i * 4 + 1] = p + lado; v[i * 4 + 2] = p + lado + caida; v[i * 4 + 3] = p - lado + caida;
                Color col = new Color(.55f, .65f, .8f) * (.5f + (float)r.NextDouble() * .5f);
                Color cola = col * .15f;
                c[i * 4] = c[i * 4 + 1] = cola; c[i * 4 + 2] = c[i * 4 + 3] = col;
                t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 1; t[i * 6 + 2] = i * 4 + 2;
                t[i * 6 + 3] = i * 4; t[i * 6 + 4] = i * 4 + 2; t[i * 6 + 5] = i * 4 + 3;
            }
            var m = new Mesh { name = "Lluvia", vertices = v, colors = c, triangles = t };
            m.bounds = new Bounds(new Vector3(0, Alto * .5f, 0), new Vector3(Ancho, Alto * 2f, Ancho));
            return m;
        }

        void Update()
        {
            if (tiempo == null) return;
            // una tirada por hora de juego
            int h = Mathf.FloorToInt(tiempo.hora);
            if (h != ultimaHoraRevisada)
            {
                ultimaHoraRevisada = h;
                if (horaFin < 0 && Random.value < .07f)
                {
                    objetivo = Random.Range(.55f, 1f);
                    horaFin = (tiempo.hora + Random.Range(1.5f, 3f)) % 24f;
                    avisado = false;
                }
            }
            if (horaFin >= 0 && Mathf.Abs(Mathf.DeltaAngle(tiempo.hora * 15f, horaFin * 15f)) < 3f) { horaFin = -1; objetivo = 0; }
            Lluvia = Mathf.MoveTowards(Lluvia, objetivo, Time.deltaTime / 25f);

            if (!avisado && Lluvia > .3f && Juego.Instancia != null)
            {
                avisado = true;
                Juego.Instancia.Notificar("Empieza a llover: el piso resbala, pero las entregas pagan +25 %", new Color(.55f, .75f, 1f));
            }
            Sonidos.Lluvia(Lluvia);
            // nubes que cambian a lo largo del día (sin lluvia también hay días nublados y despejados)
            horasJuego += Time.deltaTime / 60f;
            float nubes = Mathf.Clamp01(Mathf.PerlinNoise(horasJuego * .18f, 3.7f) * 1.25f - .35f) * .55f;
            Shader.SetGlobalFloat("_Nubosidad", Mathf.Max(Lluvia, nubes));
            Shader.SetGlobalFloat("_Mojado", Lluvia);
        }

        /// <summary>Para probar o para una misión: fuerza lluvia (1) o cielo seco (0).</summary>
        public void Forzar(float intensidad, float horas)
        {
            objetivo = Mathf.Clamp01(intensidad);
            horaFin = intensidad > 0 && tiempo != null ? (tiempo.hora + horas) % 24f : -1;
            avisado = false;
        }

        void LateUpdate()
        {
            if (Lluvia <= .01f) return;
            // después de Tiempo.Aplicar: cielo gris, más niebla, menos sol
            RenderSettings.fogDensity *= 1f + 1.7f * Lluvia;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(.32f, .34f, .38f) * (1f - .7f * (tiempo != null ? tiempo.Noche : 0)), .6f * Lluvia);
            if (tiempo != null && tiempo.sol != null) tiempo.sol.intensity *= 1f - .45f * Lluvia;

            var cam = Camera.main;
            if (cam == null || gotas == null || mat == null) return;
            float caida = (Time.time * 17f) % Alto;
            Vector3 b = cam.transform.position + new Vector3(0, -Alto * .5f, 0);
            bloque.SetFloat("_Fuerza", .55f * Lluvia);
            Graphics.DrawMesh(gotas, Matrix4x4.Translate(b + Vector3.down * caida), mat, 0, cam, 0, bloque);
            Graphics.DrawMesh(gotas, Matrix4x4.Translate(b + Vector3.up * (Alto - caida)), mat, 0, cam, 0, bloque);
        }

        void OnDisable() { Lluvia = 0; }
    }
}
