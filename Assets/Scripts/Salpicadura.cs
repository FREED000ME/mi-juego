using System.Collections;
using UnityEngine;

namespace Cromacorre
{
    /// <summary>
    /// Salpicadura de agua al morir: gotas con gravedad, chorros estirados, neblina y dos ondas
    /// que se abren sobre la superficie. Todo con el color del slime.
    /// </summary>
    public static class Salpicadura
    {
        static ParticleSystem Sistema(string nombre, Transform padre, Material mat)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        static Gradient Desvanecer(Color c)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.Lerp(c, Color.white, 0.35f), 0f), new GradientColorKey(c, 0.4f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        /// <summary>Lanza la salpicadura en 'pos' sobre una superficie con normal 'arriba'.</summary>
        public static void Lanzar(MonoBehaviour dueno, Transform padre, Material baseBrillo, Vector3 pos, Vector3 arriba, Color color, float escala = 1f)
        {
            var raiz = new GameObject("Salpicadura").transform;
            raiz.SetParent(padre, false);
            raiz.position = pos;
            raiz.rotation = Quaternion.FromToRotation(Vector3.up, arriba);
            raiz.localScale = Vector3.one * escala / (padre != null ? padre.lossyScale.x : 1f);

            var mat = new Material(baseBrillo);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_Redondo", 1f);
            Vector3 g = -arriba * 9.8f * escala;

            // 1. Gotas
            var gotas = Sistema("Gotas", raiz, mat);
            var m = gotas.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.0f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2.2f * escala, 5.2f * escala);
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f * escala, 0.15f * escala);
            m.startColor = color;
            m.gravityModifier = 0f;
            m.maxParticles = 80;
            var fuerza = gotas.forceOverLifetime;
            fuerza.enabled = true;
            fuerza.space = ParticleSystemSimulationSpace.World;
            fuerza.x = new ParticleSystem.MinMaxCurve(g.x * 0.25f);
            fuerza.y = new ParticleSystem.MinMaxCurve(g.y * 0.25f);
            fuerza.z = new ParticleSystem.MinMaxCurve(g.z * 0.25f);
            var forma = gotas.shape;
            forma.shapeType = ParticleSystemShapeType.Cone;
            forma.angle = 55f;
            forma.radius = 0.12f;
            forma.rotation = new Vector3(-90f, 0, 0);
            var col = gotas.colorOverLifetime;
            col.enabled = true;
            col.color = Desvanecer(color);
            var tam = gotas.sizeOverLifetime;
            tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));
            gotas.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 46), new ParticleSystem.Burst(0.08f, 18) });

            // 2. Chorros estirados (salpicón)
            var chorros = Sistema("Chorros", raiz, mat);
            var mc = chorros.main;
            mc.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            mc.startSpeed = new ParticleSystem.MinMaxCurve(4f * escala, 7f * escala);
            mc.startSize = new ParticleSystem.MinMaxCurve(0.04f * escala, 0.08f * escala);
            mc.startColor = Color.Lerp(color, Color.white, 0.3f);
            mc.maxParticles = 30;
            var fc = chorros.shape;
            fc.shapeType = ParticleSystemShapeType.Cone;
            fc.angle = 35f;
            fc.radius = 0.05f;
            fc.rotation = new Vector3(-90f, 0, 0);
            var colc = chorros.colorOverLifetime;
            colc.enabled = true;
            colc.color = Desvanecer(color);
            var rc = chorros.GetComponent<ParticleSystemRenderer>();
            rc.renderMode = ParticleSystemRenderMode.Stretch;
            rc.velocityScale = 0.12f;
            rc.lengthScale = 2.2f;
            chorros.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

            // 3. Neblina
            var niebla = Sistema("Neblina", raiz, mat);
            var mn = niebla.main;
            mn.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            mn.startSpeed = new ParticleSystem.MinMaxCurve(0.4f * escala, 1.2f * escala);
            mn.startSize = new ParticleSystem.MinMaxCurve(0.25f * escala, 0.45f * escala);
            var cn = color; cn.a = 0.35f;
            mn.startColor = cn;
            mn.maxParticles = 12;
            var fn = niebla.shape;
            fn.shapeType = ParticleSystemShapeType.Sphere;
            fn.radius = 0.15f;
            var coln = niebla.colorOverLifetime;
            coln.enabled = true;
            coln.color = Desvanecer(cn);
            var tn = niebla.sizeOverLifetime;
            tn.enabled = true;
            tn.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
            niebla.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });

            gotas.Play(); chorros.Play(); niebla.Play();
            dueno.StartCoroutine(Ondas(raiz, baseBrillo, color, escala));
        }

        static IEnumerator Ondas(Transform raiz, Material baseBrillo, Color color, float escala)
        {
            var mat = new Material(baseBrillo);
            var anillos = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(raiz, false);
                go.transform.localPosition = new Vector3(0, -0.28f, 0);
                go.GetComponent<Renderer>().sharedMaterial = mat;
                anillos[i] = go.transform;
            }
            float t = 0f, dur = 0.9f;
            while (t < dur && raiz != null)
            {
                t += Time.deltaTime;
                for (int i = 0; i < 2; i++)
                {
                    float u = Mathf.Clamp01((t - i * 0.15f) / (dur - 0.15f));
                    float r = Mathf.Lerp(0.2f, 1.6f, 1f - (1f - u) * (1f - u));
                    anillos[i].localScale = new Vector3(r, 0.004f, r);
                }
                var c = color; c.a = 0.55f * (1f - t / dur);
                mat.SetColor("_Color", c);
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
            if (raiz != null) Object.Destroy(raiz.gameObject);
            Object.Destroy(mat);
        }
    }
}
