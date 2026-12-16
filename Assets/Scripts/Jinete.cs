using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PedalExpress
{
    /// <summary>
    /// El repartidor de Meshy montado en la bici. Su clip de reposo es la base y un trabajo de animación
    /// (IK humanoide) pone los pies en los pedales, las manos en el manubrio y las rodillas hacia adelante.
    /// La pose de trucos (Superman, sin manos, can-can) suelta pies o manos según el caso.
    /// </summary>
    public class Jinete : MonoBehaviour
    {
        struct TrabajoIK : IAnimationJob
        {
            public Vector3 pieI, pieD, manoI, manoD, rodI, rodD;
            public Quaternion rotPie;
            public float pesoPies, pesoManos;

            public void ProcessRootMotion(AnimationStream stream) { }

            public void ProcessAnimation(AnimationStream stream)
            {
                if (!stream.isHumanStream) return;
                var h = stream.AsHuman();
                Meta(h, AvatarIKGoal.LeftFoot, pieI, pesoPies);
                Meta(h, AvatarIKGoal.RightFoot, pieD, pesoPies);
                h.SetGoalRotation(AvatarIKGoal.LeftFoot, rotPie); h.SetGoalWeightRotation(AvatarIKGoal.LeftFoot, pesoPies * .7f);
                h.SetGoalRotation(AvatarIKGoal.RightFoot, rotPie); h.SetGoalWeightRotation(AvatarIKGoal.RightFoot, pesoPies * .7f);
                h.SetHintPosition(AvatarIKHint.LeftKnee, rodI); h.SetHintWeightPosition(AvatarIKHint.LeftKnee, pesoPies);
                h.SetHintPosition(AvatarIKHint.RightKnee, rodD); h.SetHintWeightPosition(AvatarIKHint.RightKnee, pesoPies);
                Meta(h, AvatarIKGoal.LeftHand, manoI, pesoManos);
                Meta(h, AvatarIKGoal.RightHand, manoD, pesoManos);
                h.SolveIK();
            }

            static void Meta(AnimationHumanStream h, AvatarIKGoal g, Vector3 p, float w)
            {
                h.SetGoalPosition(g, p);
                h.SetGoalWeightPosition(g, w);
            }
        }

        public Transform modelo, pecho;
        Animator animator;
        PlayableGraph grafo;
        AnimationScriptPlayable ik;
        Transform espacio;          // espacio de la bici (el padre del ciclista)
        BiciVisual bici;
        float pesoPies = 1f, pesoManos = 1f;

        public static Jinete Crear(Transform raizCiclista, BiciVisual bici, Atuendo a)
        {
            var m = ModelosForja.Buscar("repartidor");
            if (m == null || !m.animado) return null;
            var go = ModelosForja.Animado("repartidor", raizCiclista, 1.74f, Color.white);
            if (go == null) return null;
            var anim = go.GetComponentInChildren<Animator>();
            if (anim == null || !anim.isHuman) { Destroy(go); return null; }

            var j = raizCiclista.gameObject.AddComponent<Jinete>();
            j.modelo = go.transform;
            j.animator = anim;
            j.bici = bici;
            j.espacio = raizCiclista.parent;
            AplicarAtuendo(go, a);

            // inclinado hacia el manubrio y con la cadera sobre el asiento
            go.transform.localRotation = Quaternion.Euler(17f, 0, 0);
            var cadera = anim.GetBoneTransform(HumanBodyBones.Hips);
            Vector3 asiento = bici.asiento + new Vector3(0, .1f, -.02f);
            if (cadera != null)
            {
                Vector3 off = raizCiclista.InverseTransformPoint(cadera.position) - go.transform.localPosition;
                go.transform.localPosition = asiento - off;
            }
            else go.transform.localPosition = asiento - new Vector3(0, .95f, 0);

            j.pecho = anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine);
            j.PonerMochila(a);
            j.Preparar(m.clips);
            return j;
        }

        /// <summary>El atuendo elegido en la casa cambia el color de la ropa del repartidor de Meshy.</summary>
        public static void AplicarAtuendo(GameObject go, Atuendo a)
        {
            if (go == null) return;
            Color.RGBToHSV(a.playera, out float hRopa, out float sRopa, out _);
            // la piel elegida relativa a un tono medio de referencia
            Color refPiel = new Color(.87f, .67f, .53f);
            Color piel = new Color(Mathf.Clamp(a.piel.r / refPiel.r, .35f, 1.2f), Mathf.Clamp(a.piel.g / refPiel.g, .35f, 1.2f), Mathf.Clamp(a.piel.b / refPiel.b, .35f, 1.2f));
            // giro desde el naranja de la chamarra original (~0.07) hasta el color de la playera elegida
            ModelosForja.Variar(go, hRopa - .07f, Mathf.Lerp(.5f, 1.3f, sRopa), piel);
        }

        void PonerMochila(Atuendo a)
        {
            if (pecho == null) return;
            GameObject mochila;
            if (ModelosForja.Tiene("mochila"))
                mochila = ModelosForja.Objeto("mochila", null, .5f, true, Color.white);
            else
            {
                var mt = new Malla();
                mt.Caja(Matrix4x4.TRS(new Vector3(0, .22f, 0), Quaternion.identity, new Vector3(.44f, .44f, .32f)), a.mochila);
                mt.Caja(Matrix4x4.TRS(new Vector3(0, .22f, -.162f), Quaternion.identity, new Vector3(.3f, .1f, .01f)), Color.white, Tipo.Neon);
                mochila = new GameObject("Mochila");
                mochila.AddComponent<MeshFilter>().sharedMesh = mt.Crear("Mochila");
                mochila.AddComponent<MeshRenderer>().sharedMaterial = Mundo.matCiudad;
            }
            if (mochila == null) return;
            // a la espalda: detrás del pecho, con la base a la altura de la cintura
            mochila.transform.SetPositionAndRotation(
                pecho.position + modelo.rotation * new Vector3(0, -.3f, -.26f),
                modelo.rotation);
            mochila.transform.SetParent(pecho, true);
            mochila.name = "Mochila";
        }

        void Preparar(AnimationClip[] clips)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            AnimationClip reposo = null;
            if (clips != null)
                foreach (var c in clips)
                {
                    if (c == null) continue;
                    string n = c.name.ToLowerInvariant();
                    if (n.Contains("idle") || n.Contains("quieto")) { reposo = c; break; }
                    if (reposo == null) reposo = c;
                }
            grafo = PlayableGraph.Create("Jinete");
            grafo.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var salida = AnimationPlayableOutput.Create(grafo, "salida", animator);
            ik = AnimationScriptPlayable.Create(grafo, new TrabajoIK { pesoPies = 1, pesoManos = 1, rotPie = Quaternion.identity }, 1);
            if (reposo != null)
            {
                var cp = AnimationClipPlayable.Create(grafo, reposo);
                cp.SetApplyFootIK(false);
                grafo.Connect(cp, 0, ik, 0);
                ik.SetInputWeight(0, 1f);
            }
            salida.SetSourcePlayable(ik);
            grafo.Play();
        }

        /// <summary>Lo llama Jugador cada cuadro con los pedales en coordenadas de la bici.</summary>
        public void Actualizar(Vector3 pedalI, Vector3 pedalD, bool sueltaPies, bool sueltaManos, float dt)
        {
            if (!grafo.IsValid() || espacio == null) return;
            pesoPies = Mathf.MoveTowards(pesoPies, sueltaPies ? 0f : 1f, dt * 5f);
            pesoManos = Mathf.MoveTowards(pesoManos, sueltaManos ? 0f : 1f, dt * 5f);
            Vector3 manubrio = bici.manubrioPos;
            float ancho = bici.manubrioPos.y < .95f ? .3f : .24f;
            Quaternion giroManubrio = bici.manubrio != null ? bici.manubrio.localRotation : Quaternion.identity;
            Vector3 mI = manubrio + giroManubrio * new Vector3(-ancho, .02f, -.02f);
            Vector3 mD = manubrio + giroManubrio * new Vector3(ancho, .02f, -.02f);
            var t = new TrabajoIK
            {
                pieI = espacio.TransformPoint(pedalI + new Vector3(0, .05f, 0)),
                pieD = espacio.TransformPoint(pedalD + new Vector3(0, .05f, 0)),
                rodI = espacio.TransformPoint(Vector3.Lerp(bici.asiento, pedalI, .5f) + new Vector3(-.12f, .1f, .55f)),
                rodD = espacio.TransformPoint(Vector3.Lerp(bici.asiento, pedalD, .5f) + new Vector3(.12f, .1f, .55f)),
                manoI = espacio.TransformPoint(mI),
                manoD = espacio.TransformPoint(mD),
                rotPie = espacio.rotation,
                pesoPies = pesoPies,
                pesoManos = pesoManos,
            };
            ik.SetJobData(t);
        }

        void OnDestroy() { if (grafo.IsValid()) grafo.Destroy(); }
    }
}
