using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PedalExpress
{
    /// <summary>
    /// Persona o animal que actúa en las animaciones (bajar de la bici, entrar al local, entregar…).
    /// Si existe su modelo de Meshy con esqueleto, reproduce sus clips con Playables (mezcla suave);
    /// si no, usa un modelo hecho por código y anima brazos y piernas a mano.
    /// Acciones: "quieto", "caminar", "correr", "saludar", "hablar", "aplaudir", "sentarse", "levantarse",
    /// "agacharse", "celular", "dar", "beber", "comer", "trotar", "galopar", "olfatear", "cola", "volar".
    /// </summary>
    public class Actor : MonoBehaviour
    {
        public string accion = "quieto";
        public bool esMeshy;
        public Transform manoDer, manoIzq, espalda;

        Animator animator;
        PlayableGraph grafo;
        AnimationMixerPlayable mezcla;
        AnimationClip[] clips;
        string clipActual;
        float mezclaT = 1f;
        PersonaVisual proc;
        PerroVisual procPerro;
        float fase;

        public static Actor Crear(string modelo, Transform padre, float altura, Color tinte, Color ropaProc, bool perro = false)
        {
            var go = new GameObject("Actor_" + (modelo ?? "proc"));
            go.transform.SetParent(padre, false);
            var a = go.AddComponent<Actor>();
            var m = ModelosForja.Buscar(modelo);
            if (m != null && m.animado)
            {
                var inst = ModelosForja.Animado(modelo, go.transform, altura, tinte);
                a.Preparar(inst, m.clips);
            }
            if (!a.esMeshy)
            {
                if (perro) a.procPerro = Modelos.Perro(ropaProc, altura / .8f, go.transform);
                else
                {
                    a.proc = Modelos.Persona(ropaProc, new Color(.18f, .2f, .3f), Catalogo.TonosPiel[1], new Color(.12f, .08f, .05f), altura / 1.75f, go.transform);
                    a.manoDer = a.proc.brazoD; a.manoIzq = a.proc.brazoI; a.espalda = a.proc.raiz;
                }
            }
            Sombras.Agregar(go);
            return a;
        }

        void Preparar(GameObject inst, AnimationClip[] lista)
        {
            if (inst == null) return;
            animator = inst.GetComponentInChildren<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            clips = lista ?? new AnimationClip[0];
            esMeshy = true;
            grafo = PlayableGraph.Create("Actor");
            grafo.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var salida = AnimationPlayableOutput.Create(grafo, "salida", animator);
            mezcla = AnimationMixerPlayable.Create(grafo, 2);
            salida.SetSourcePlayable(mezcla);
            grafo.Play();
            if (animator.isHuman)
            {
                manoDer = animator.GetBoneTransform(HumanBodyBones.RightHand);
                manoIzq = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                espalda = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
            }
            if (manoDer == null) manoDer = inst.transform;
            if (manoIzq == null) manoIzq = inst.transform;
            if (espalda == null) espalda = inst.transform;
            Hacer("quieto");
        }

        void OnDestroy() { if (grafo.IsValid()) grafo.Destroy(); }

        static readonly string[][] Claves =
        {
            new[] { "caminar", "walk", "casual", "accion_30" },
            new[] { "correr", "run" },
            new[] { "saludar", "wave", "hello", "accion_28" },
            new[] { "hablar", "discuss", "talk" },
            new[] { "aplaudir", "clap", "accion_35" },
            new[] { "sentarse", "sit" },
            new[] { "levantarse", "arise", "stand" },
            new[] { "quieto", "idle" },
            new[] { "trotar", "trot" },
            new[] { "galopar", "gallop" },
            new[] { "olfatear", "sniff" },
            new[] { "cola", "mover_cola", "tail" },
            new[] { "volar", "fly", "flap" },
            new[] { "despegar", "takeoff", "volar" },
            new[] { "planear", "glide" },
        };

        AnimationClip BuscarClip(string accion)
        {
            if (clips == null || clips.Length == 0) return null;
            string[] palabras = null;
            foreach (var c in Claves) if (c[0] == accion) { palabras = c; break; }
            // equivalencias para acciones sin clip propio
            if (palabras == null)
            {
                switch (accion)
                {
                    case "celular": case "dar": case "beber": case "comer": palabras = new[] { "hablar", "discuss", "talk", "idle" }; break;
                    case "agacharse": palabras = new[] { "sentarse", "sit", "idle" }; break;
                    default: palabras = new[] { accion }; break;
                }
            }
            foreach (var p in palabras)
                foreach (var c in clips)
                    if (c != null && c.name.ToLowerInvariant().Contains(p)) return c;
            if (accion == "quieto") return null;
            return null;
        }

        public void Hacer(string nueva)
        {
            accion = nueva;
            if (!esMeshy) return;
            var clip = BuscarClip(nueva) ?? BuscarClip("quieto") ?? (clips.Length > 0 ? clips[0] : null);
            if (clip == null || clip.name == clipActual) return;
            clipActual = clip.name;
            // la entrada 0 queda como la anterior y la 1 como la nueva; se mezcla en 0.25 s
            var previo = mezcla.GetInput(1);
            if (mezcla.GetInput(0).IsValid()) { var viejo = mezcla.GetInput(0); mezcla.DisconnectInput(0); viejo.Destroy(); }
            if (previo.IsValid()) { mezcla.DisconnectInput(1); grafo.Connect(previo, 0, mezcla, 0); }
            var nuevo = AnimationClipPlayable.Create(grafo, clip);
            nuevo.SetApplyFootIK(true);
            grafo.Connect(nuevo, 0, mezcla, 1);
            mezclaT = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (esMeshy)
            {
                mezclaT = Mathf.Min(1f, mezclaT + dt / .25f);
                if (mezcla.GetInput(0).IsValid()) mezcla.SetInputWeight(0, 1f - mezclaT);
                mezcla.SetInputWeight(1, mezclaT);
                // clips sin bucle: los de una sola vez se quedan en su último cuadro
                var actual = mezcla.GetInput(1);
                if (actual.IsValid())
                {
                    var cp = (AnimationClipPlayable)actual;
                    var c = cp.GetAnimationClip();
                    if (c != null && !c.isLooping && actual.GetTime() > c.length) actual.SetTime(c.isLooping ? 0 : c.length - .01f);
                    if (c != null && c.isLooping && actual.GetTime() > c.length * 50) actual.SetTime(0);
                }
                return;
            }
            fase += dt;
            if (proc != null) AnimarPersona(dt);
            else if (procPerro != null) AnimarPerro();
        }

        void AnimarPersona(float dt)
        {
            float paso = accion == "correr" ? 11f : 6.5f;
            float a = 0, bi = 0, bd = 0;
            Vector3 raiz = Vector3.zero;
            switch (accion)
            {
                case "caminar": case "correr":
                    a = Mathf.Sin(fase * paso) * (accion == "correr" ? 42f : 28f);
                    bi = -a * .8f; bd = a * .8f;
                    break;
                case "saludar": bd = -160f + Mathf.Sin(fase * 9f) * 18f; break;
                case "aplaudir": bi = bd = -70f + Mathf.Sin(fase * 14f) * 8f; break;
                case "hablar": bd = -30f + Mathf.Sin(fase * 3f) * 15f; break;
                case "celular": bd = -95f; bi = -60f; break;
                case "dar": bi = bd = -80f; break;
                case "beber": case "comer": bd = -150f + Mathf.Sin(fase * 6f) * 10f; break;
                case "agacharse": case "sentarse": raiz = new Vector3(0, -.35f, 0); a = -60f; bi = bd = -30f; break;
            }
            proc.piernaI.localRotation = Quaternion.Euler(a, 0, 0);
            proc.piernaD.localRotation = Quaternion.Euler(-a, 0, 0);
            proc.brazoI.localRotation = Quaternion.Euler(bi, 0, 0);
            proc.brazoD.localRotation = Quaternion.Euler(bd, 0, 0);
            proc.raiz.localPosition = Vector3.Lerp(proc.raiz.localPosition, raiz, 8f * dt);
        }

        void AnimarPerro()
        {
            float v = accion == "galopar" || accion == "correr" ? 16f : (accion == "trotar" ? 11f : (accion == "caminar" ? 7f : 0f));
            float a = v > 0 ? Mathf.Sin(fase * v) * 40f : 0;
            procPerro.patas[0].localRotation = procPerro.patas[3].localRotation = Quaternion.Euler(a, 0, 0);
            procPerro.patas[1].localRotation = procPerro.patas[2].localRotation = Quaternion.Euler(-a, 0, 0);
            procPerro.cola.localRotation = Quaternion.Euler(-140, Mathf.Sin(fase * 12f) * 30f, 0);
        }

        /// <summary>Pega un objeto a la mano (o a la espalda).</summary>
        public void Sostener(Transform objeto, bool izquierda = false, Vector3? local = null)
        {
            var hueso = izquierda ? manoIzq : manoDer;
            if (hueso == null || objeto == null) return;
            objeto.SetParent(hueso, true);
            objeto.localPosition = local ?? (esMeshy ? Vector3.zero : new Vector3(0, -.62f, .05f));
        }
    }
}
