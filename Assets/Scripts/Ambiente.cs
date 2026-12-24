using UnityEngine;

namespace Chatarra
{
    /// <summary>Cielo, luz y niebla de un momento del viaje. Dos ambientes se pueden mezclar.</summary>
    public class Ambiente
    {
        public Vector3 luzDir, discoDir = new Vector3(0, -1, 0); public Color luz, ambCielo, ambSuelo, niebla, nieblaSol, alto, nubeClara, nubeOscura, disco = new Color(0, 0, 0, 0), marHondo, marClaro;
        public float dens, estrellas, nubes, cumulos, luna;

        static Color C(float r, float g, float b, float a = 1) { return new Color(r, g, b, a); }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z).normalized; }

        public static readonly Ambiente Tarde = new Ambiente
        {
            luzDir = V(-.50f, .34f, .80f), discoDir = V(-.50f, .34f, .80f), disco = C(1, .72f, .38f), luz = C(1.02f, .72f, .42f), ambCielo = C(.62f, .62f, .70f), ambSuelo = C(.52f, .36f, .26f),
            niebla = C(.93f, .70f, .47f), nieblaSol = C(1, .86f, .56f), alto = C(.30f, .52f, .62f), nubeClara = C(1, .92f, .74f), nubeOscura = C(.82f, .53f, .42f), dens = .0042f, nubes = 1, cumulos = .9f, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente NocheTaller = new Ambiente
        {
            luzDir = V(-.45f, .55f, -.70f), luz = C(.98f, .74f, .50f), ambCielo = C(.40f, .44f, .66f), ambSuelo = C(.44f, .30f, .24f), niebla = C(.20f, .19f, .34f), nieblaSol = C(.36f, .26f, .38f), alto = C(.025f, .035f, .11f),
            nubeClara = C(.34f, .34f, .52f), nubeOscura = C(.12f, .12f, .24f), dens = .0048f, nubes = .35f, cumulos = .35f, estrellas = 1, luna = 1, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente MarNoche = new Ambiente
        {
            luzDir = V(-.42f, .42f, .82f), luz = C(.62f, .76f, .98f), ambCielo = C(.36f, .44f, .62f), ambSuelo = C(.18f, .28f, .34f), niebla = C(.13f, .22f, .32f), nieblaSol = C(.26f, .40f, .52f), alto = C(.018f, .032f, .095f),
            nubeClara = C(.30f, .38f, .52f), nubeOscura = C(.08f, .12f, .20f), dens = .0042f, nubes = .25f, cumulos = .35f, estrellas = 1, luna = 1, marHondo = C(.015f, .07f, .11f), marClaro = C(.05f, .20f, .25f)
        };
        public static readonly Ambiente MarMadrugada = new Ambiente
        {
            luzDir = V(-.10f, .36f, .92f), luz = C(.92f, .62f, .68f), ambCielo = C(.50f, .46f, .66f), ambSuelo = C(.28f, .30f, .36f), niebla = C(.48f, .37f, .52f), nieblaSol = C(.98f, .56f, .46f), alto = C(.08f, .11f, .30f),
            nubeClara = C(.98f, .62f, .56f), nubeOscura = C(.28f, .22f, .40f), dens = .0042f, nubes = .7f, cumulos = .7f, estrellas = .6f, luna = .5f, discoDir = V(.25f, .02f, 1), disco = C(1, .45f, .35f, .5f), marHondo = C(.05f, .10f, .18f), marClaro = C(.16f, .28f, .36f)
        };
        public static readonly Ambiente MarAlba = new Ambiente
        {
            luzDir = V(.25f, .30f, .92f), luz = C(1.06f, .82f, .58f), ambCielo = C(.62f, .64f, .74f), ambSuelo = C(.34f, .42f, .44f), niebla = C(.95f, .74f, .62f), nieblaSol = C(1, .87f, .60f), alto = C(.33f, .55f, .76f),
            nubeClara = C(1, .95f, .86f), nubeOscura = C(.74f, .56f, .58f), dens = .0038f, nubes = .9f, cumulos = 1, discoDir = V(.25f, .13f, 1), disco = C(1, .74f, .42f), marHondo = C(.05f, .23f, .27f), marClaro = C(.18f, .50f, .50f)
        };
        public static readonly Ambiente Bodega = new Ambiente
        {
            luzDir = V(.1f, .8f, -.5f), luz = C(.92f, .58f, .34f), ambCielo = C(.44f, .36f, .34f), ambSuelo = C(.46f, .24f, .14f), niebla = C(.30f, .13f, .07f), nieblaSol = C(.55f, .24f, .10f), alto = C(.1f, .05f, .04f),
            nubeClara = C(.3f, .2f, .1f), nubeOscura = C(.1f, .05f, .03f), dens = .0065f, marHondo = C(.03f, .06f, .07f), marClaro = C(.08f, .14f, .14f)
        };

        // Selva Bocanube: niebla verde de mañana, lluvia en el cañón, ámbar dentro de la colmena y oro con esporas en el claro
        public static readonly Ambiente SelvaAlba = new Ambiente
        {
            luzDir = V(-.30f, .55f, .78f), discoDir = V(-.30f, .30f, .90f), disco = C(1, .92f, .70f, .7f), luz = C(1.0f, .94f, .74f), ambCielo = C(.56f, .70f, .62f), ambSuelo = C(.26f, .36f, .24f),
            niebla = C(.62f, .78f, .68f), nieblaSol = C(.92f, .96f, .78f), alto = C(.34f, .58f, .56f), nubeClara = C(.94f, 1, .93f), nubeOscura = C(.54f, .68f, .62f), dens = .0058f, nubes = .9f, cumulos = .8f, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente SelvaLluvia = new Ambiente
        {
            luzDir = V(.10f, .70f, .70f), luz = C(.62f, .74f, .70f), ambCielo = C(.46f, .56f, .56f), ambSuelo = C(.20f, .28f, .22f), niebla = C(.36f, .46f, .46f), nieblaSol = C(.50f, .60f, .58f), alto = C(.20f, .28f, .32f),
            nubeClara = C(.58f, .64f, .66f), nubeOscura = C(.24f, .30f, .32f), dens = .0068f, nubes = 1, cumulos = 1, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente Colmena = new Ambiente
        {
            luzDir = V(-.2f, .85f, .4f), luz = C(1.0f, .70f, .34f), ambCielo = C(.62f, .44f, .26f), ambSuelo = C(.46f, .26f, .10f), niebla = C(.46f, .27f, .08f), nieblaSol = C(.80f, .52f, .16f), alto = C(.22f, .12f, .04f),
            nubeClara = C(.5f, .32f, .1f), nubeOscura = C(.2f, .1f, .03f), dens = .0075f, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente SelvaClaro = new Ambiente
        {
            luzDir = V(.45f, .40f, .80f), discoDir = V(.45f, .22f, .87f), disco = C(1, .80f, .45f), luz = C(1.08f, .86f, .52f), ambCielo = C(.64f, .66f, .60f), ambSuelo = C(.32f, .38f, .22f),
            niebla = C(.86f, .80f, .56f), nieblaSol = C(1, .90f, .58f), alto = C(.36f, .58f, .64f), nubeClara = C(1, .94f, .80f), nubeOscura = C(.66f, .62f, .48f), dens = .0044f, nubes = .8f, cumulos = .9f, estrellas = .15f, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };

        // Ciudad Plomo y Neón: noche con lluvia, metro ámbar, torre de cristal fría y el puente del peaje en magenta
        public static readonly Ambiente CiudadNoche = new Ambiente
        {
            luzDir = V(.25f, .75f, .60f), discoDir = V(.35f, .45f, .82f), disco = C(.85f, .9f, 1, .6f), luz = C(.55f, .62f, .86f), ambCielo = C(.32f, .36f, .54f), ambSuelo = C(.22f, .16f, .30f),
            niebla = C(.12f, .13f, .24f), nieblaSol = C(.32f, .22f, .40f), alto = C(.03f, .04f, .10f), nubeClara = C(.34f, .26f, .44f), nubeOscura = C(.07f, .08f, .14f), dens = .0062f, nubes = 1, cumulos = .6f, estrellas = .1f, luna = 1, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente Metro = new Ambiente
        {
            luzDir = V(0, .9f, .3f), luz = C(.9f, .66f, .36f), ambCielo = C(.42f, .34f, .26f), ambSuelo = C(.20f, .14f, .10f), niebla = C(.09f, .07f, .05f), nieblaSol = C(.20f, .14f, .07f), alto = C(.04f, .03f, .02f),
            nubeClara = C(.1f, .08f, .05f), nubeOscura = C(.04f, .03f, .02f), dens = .0085f, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente Cristal = new Ambiente
        {
            luzDir = V(-.3f, .8f, .5f), luz = C(.92f, 1.0f, 1.05f), ambCielo = C(.62f, .74f, .80f), ambSuelo = C(.40f, .46f, .52f), niebla = C(.56f, .70f, .78f), nieblaSol = C(.80f, .92f, .98f), alto = C(.30f, .46f, .60f),
            nubeClara = C(.85f, .95f, 1), nubeOscura = C(.5f, .6f, .7f), dens = .0055f, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente Peaje = new Ambiente
        {
            luzDir = V(-.35f, .55f, .76f), discoDir = V(-.35f, .12f, .93f), disco = C(1, .5f, .7f, .7f), luz = C(.86f, .52f, .76f), ambCielo = C(.42f, .30f, .52f), ambSuelo = C(.24f, .14f, .26f),
            niebla = C(.36f, .14f, .34f), nieblaSol = C(.95f, .40f, .55f), alto = C(.06f, .05f, .16f), nubeClara = C(.80f, .40f, .62f), nubeOscura = C(.18f, .10f, .24f), dens = .0052f, nubes = .9f, cumulos = .8f, estrellas = .35f, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };

        // Techo de Tormentas: oscuridad con destellos, el ojo en calma con estrellas, chorros azules y duendes rojos
        public static readonly Ambiente Tormenta = new Ambiente
        {
            luzDir = V(.2f, .8f, .55f), luz = C(.58f, .64f, .92f), ambCielo = C(.34f, .38f, .58f), ambSuelo = C(.18f, .20f, .32f), niebla = C(.14f, .16f, .28f), nieblaSol = C(.30f, .34f, .56f), alto = C(.05f, .06f, .14f),
            nubeClara = C(.36f, .40f, .58f), nubeOscura = C(.08f, .09f, .16f), dens = .0070f, nubes = 1, cumulos = 1, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente OjoTormenta = new Ambiente
        {
            luzDir = V(-.2f, .6f, .77f), discoDir = V(-.2f, .5f, .84f), disco = C(.95f, .97f, 1, .8f), luz = C(.80f, .84f, 1.0f), ambCielo = C(.40f, .44f, .62f), ambSuelo = C(.24f, .26f, .40f),
            niebla = C(.22f, .25f, .42f), nieblaSol = C(.48f, .52f, .76f), alto = C(.01f, .01f, .05f), nubeClara = C(.55f, .60f, .80f), nubeOscura = C(.12f, .14f, .24f), dens = .0030f, nubes = .3f, cumulos = .2f, estrellas = 1, luna = 1, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente Chorros = new Ambiente
        {
            luzDir = V(0, .9f, .4f), luz = C(.48f, .62f, 1.1f), ambCielo = C(.26f, .34f, .70f), ambSuelo = C(.12f, .16f, .40f), niebla = C(.08f, .12f, .32f), nieblaSol = C(.20f, .34f, .80f), alto = C(.02f, .03f, .12f),
            nubeClara = C(.24f, .34f, .70f), nubeOscura = C(.05f, .07f, .18f), dens = .0060f, nubes = .8f, cumulos = .9f, estrellas = .3f, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };
        public static readonly Ambiente Duendes = new Ambiente
        {
            luzDir = V(.3f, .7f, .65f), luz = C(.92f, .52f, .58f), ambCielo = C(.46f, .28f, .40f), ambSuelo = C(.22f, .12f, .22f), niebla = C(.20f, .08f, .16f), nieblaSol = C(.70f, .22f, .26f), alto = C(.02f, .01f, .06f),
            nubeClara = C(.50f, .24f, .32f), nubeOscura = C(.10f, .05f, .12f), dens = .0048f, nubes = .6f, cumulos = .5f, estrellas = .8f, marHondo = C(.1f, .2f, .2f), marClaro = C(.2f, .4f, .4f)
        };

        public static void Poner(Ambiente a, Ambiente b = null, float k = 0)
        {
            if (b == null) { b = a; k = 0; } Boveda.Mezclar(a, b, k); Valores(a, b, k);
        }
        public static void Valores(Ambiente a, Ambiente b, float k)
        {
            Shader.SetGlobalVector("_SolDir", Vector3.Slerp(a.luzDir, b.luzDir, k).normalized); Shader.SetGlobalVector("_DiscoDir", Vector3.Slerp(a.discoDir, b.discoDir, k).normalized);
            Co("_SolColor", a.luz, b.luz, k); Co("_AmbCielo", a.ambCielo, b.ambCielo, k); Co("_AmbSuelo", a.ambSuelo, b.ambSuelo, k); Co("_NieblaColor", a.niebla, b.niebla, k); Co("_NieblaSol", a.nieblaSol, b.nieblaSol, k); Co("_CieloAlto", a.alto, b.alto, k);
            Co("_NubeClara", a.nubeClara, b.nubeClara, k); Co("_NubeOscura", a.nubeOscura, b.nubeOscura, k); Co("_DiscoColor", a.disco, b.disco, k); Co("_MarHondo", a.marHondo, b.marHondo, k); Co("_MarClaro", a.marClaro, b.marClaro, k);
            Fl("_NieblaDens", a.dens, b.dens, k); Fl("_Estrellas", a.estrellas, b.estrellas, k); Fl("_Nubes", a.nubes, b.nubes, k); Fl("_Cumulos", a.cumulos, b.cumulos, k); Fl("_Luna", a.luna, b.luna, k);
        }
        static void Co(string n, Color a, Color b, float k) { Shader.SetGlobalVector(n, Vector4.Lerp(a, b, k)); }
        static void Fl(string n, float a, float b, float k) { Shader.SetGlobalFloat(n, Mathf.Lerp(a, b, k)); }
    }
}
