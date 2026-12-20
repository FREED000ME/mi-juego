using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Ciclo de día y noche: un día de juego dura 24 minutos reales (1 hora = 1 minuto).
    /// Mueve el sol y la luna, cambia los colores del cielo, la niebla y la luz ambiente, y
    /// enciende faroles, ventanas y faros (variable global _Noche de los shaders).
    /// </summary>
    public class Tiempo : MonoBehaviour
    {
        public float hora = 9f;
        public float minutosPorDia = 24f;
        public Light sol;
        public float Noche { get; private set; }
        public bool EsDeNoche => Noche > .5f;

        static readonly int idNoche = Shader.PropertyToID("_Noche");
        static readonly int idAmbCielo = Shader.PropertyToID("_AmbCielo");
        static readonly int idAmbSuelo = Shader.PropertyToID("_AmbSuelo");
        static readonly int idCenit = Shader.PropertyToID("_CieloCenit");
        static readonly int idHorizonte = Shader.PropertyToID("_CieloHorizonte");
        static readonly int idDirSol = Shader.PropertyToID("_DirSol");
        static readonly int idLuzSombra = Shader.PropertyToID("_LuzSombra");
        static readonly int idFuerzaSombra = Shader.PropertyToID("_FuerzaSombra");

        public string Reloj
        {
            get
            {
                int h = Mathf.FloorToInt(hora) % 24, m = Mathf.FloorToInt((hora - Mathf.Floor(hora)) * 60f);
                return h.ToString("00") + ":" + m.ToString("00");
            }
        }

        void Update()
        {
            hora += Time.deltaTime * 24f / (minutosPorDia * 60f);
            if (hora >= 24f) hora -= 24f;
            Aplicar();
        }

        public void Aplicar()
        {
            // noche: 0 de día, 1 de noche, transiciones 18-20 h y 5-7 h
            float n;
            if (hora >= 7f && hora <= 18f) n = 0;
            else if (hora > 18f && hora < 20f) n = (hora - 18f) / 2f;
            else if (hora > 5f && hora < 7f) n = 1f - (hora - 5f) / 2f;
            else n = 1;
            Noche = Mathf.SmoothStep(0, 1, n);

            // sol: sale a las 6, se pone a las 19
            float t = (hora - 6f) / 13f;
            float elev = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            float az = Mathf.Lerp(-80f, 260f, Mathf.Clamp01(t));
            Vector3 dirSol = Quaternion.Euler(0, az, 0) * new Vector3(0, 0, 1);
            dirSol = (dirSol * Mathf.Cos(elev * 1.2f) + Vector3.up * Mathf.Sin(elev * 1.2f)).normalized;
            if (t < 0 || t > 1) dirSol = new Vector3(dirSol.x, -.3f, dirSol.z).normalized;

            Color cenitDia = new Color(.28f, .52f, .9f), horizDia = new Color(.72f, .84f, .95f);
            Color cenitAtard = new Color(.32f, .3f, .55f), horizAtard = new Color(1f, .55f, .3f);
            Color cenitNoche = new Color(.02f, .03f, .09f), horizNoche = new Color(.08f, .1f, .2f);
            float atard = Mathf.Clamp01(1f - Mathf.Abs(hora - 18.8f) / 1.6f) + Mathf.Clamp01(1f - Mathf.Abs(hora - 6.2f) / 1.3f);
            Color cenit = Color.Lerp(Color.Lerp(cenitDia, cenitAtard, atard), cenitNoche, Noche);
            Color horiz = Color.Lerp(Color.Lerp(horizDia, horizAtard, atard), horizNoche, Noche);

            Shader.SetGlobalFloat(idNoche, Noche);
            Shader.SetGlobalColor(idCenit, cenit);
            Shader.SetGlobalColor(idHorizonte, horiz);
            Shader.SetGlobalVector(idDirSol, dirSol);
            Shader.SetGlobalFloat("_GiroCielo", hora / 24f * Mathf.PI * 2f);
            Shader.SetGlobalColor(idAmbCielo, Color.Lerp(new Color(.5f, .55f, .62f), new Color(.1f, .12f, .22f), Noche));
            Shader.SetGlobalColor(idAmbSuelo, Color.Lerp(new Color(.36f, .34f, .3f), new Color(.06f, .06f, .1f), Noche));

            if (sol != null)
            {
                bool dia = Noche < .5f;
                Vector3 d = dia ? dirSol : -new Vector3(dirSol.x, -.7f, dirSol.z).normalized * -1f;
                if (!dia) d = new Vector3(-dirSol.x, .6f, -dirSol.z).normalized; // luna
                sol.transform.rotation = Quaternion.LookRotation(-d);
                sol.color = dia ? Color.Lerp(new Color(1f, .96f, .88f), new Color(1f, .65f, .4f), atard) : new Color(.55f, .62f, .85f);
                sol.intensity = dia ? Mathf.Lerp(.25f, 1.05f, Mathf.Clamp01(elev * 2f)) : Mathf.Lerp(.05f, .22f, Noche);
            }
            // sombras planas: siguen al sol (de día) o a la luna (de noche, más tenues)
            bool deDia = Noche < .5f;
            Vector3 luz = deDia ? dirSol : new Vector3(-dirSol.x, .6f, -dirSol.z).normalized;
            float fuerza = deDia ? .42f * Mathf.Clamp01(elev * 4f) * (1f - Noche * 2f) : .14f * Noche;
            fuerza *= 1f - .75f * Clima.Lluvia;
            Shader.SetGlobalVector(idLuzSombra, luz);
            Shader.SetGlobalFloat(idFuerzaSombra, Mathf.Max(0, fuerza));
            RenderSettings.fogColor = Color.Lerp(horiz, cenit, .25f);
            RenderSettings.fogDensity = Mathf.Lerp(.0035f, .0055f, Noche);
        }
    }
}
