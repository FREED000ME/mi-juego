using UnityEngine;

namespace PedalExpress
{
    /// <summary>Cámara de persecución: detrás de la bici, se acerca si hay una pared y se aleja con la velocidad.</summary>
    public class Camara : MonoBehaviour
    {
        public Jugador objetivo;
        public float distancia = 5.2f, altura = 2.3f;
        Vector3 vel;
        Vector3 adelanteSuave = Vector3.forward;
        float distActual;
        public bool vistaMapa;
        public bool cine;
        Vector3 focoCine;
        float anguloCine;

        /// <summary>Cámara de escena: gira despacio alrededor del punto donde pasa la acción.</summary>
        public void Cine(Vector3 foco)
        {
            cine = true;
            focoCine = foco;
            Vector3 d = transform.position - foco; d.y = 0;
            anguloCine = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        void LateUpdate()
        {
            if (objetivo == null) return;
            float dt = Mathf.Max(Time.unscaledDeltaTime, .0001f);
            Vector3 p = objetivo.transform.position;
            Vector3 adelante = objetivo.AdelantePlano;
            if (objetivo.estado == Jugador.Estado.Caido) adelante = adelanteSuave;
            adelanteSuave = Vector3.Slerp(adelanteSuave, adelante, (objetivo.EnSuelo ? 4f : 1.5f) * dt).normalized;

            if (cine)
            {
                anguloCine += 9f * dt;
                Vector3 off = Quaternion.Euler(0, anguloCine, 0) * new Vector3(0, 0, 6.5f) + Vector3.up * 2.6f;
                Vector3 meta = focoCine + off;
                if (Physics.SphereCast(focoCine, .3f, off.normalized, out RaycastHit hc, off.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    meta = focoCine + off.normalized * Mathf.Max(1.5f, hc.distance - .2f);
                transform.position = Vector3.SmoothDamp(transform.position, meta, ref vel, .35f, Mathf.Infinity, dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(focoCine - transform.position), 5f * dt);
                return;
            }
            if (vistaMapa)
            {
                transform.position = Vector3.Lerp(transform.position, p + Vector3.up * 140f - adelanteSuave * 30f, 3f * dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(p - transform.position), 4f * dt);
                return;
            }

            float v = Mathf.Abs(objetivo.Velocidad);
            float dist = distancia + v * .12f;
            Vector3 foco = p + Vector3.up * 1.4f;
            Vector3 deseada = foco - adelanteSuave * dist + Vector3.up * (altura - 1.4f + (objetivo.EnSuelo ? 0 : .6f));

            // evitar paredes
            Vector3 dir = deseada - foco;
            float largo = dir.magnitude;
            if (Physics.SphereCast(foco, .3f, dir / largo, out RaycastHit h, largo, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                largo = Mathf.Max(1.2f, h.distance - .1f);
            distActual = Mathf.Lerp(distActual <= 0 ? largo : distActual, largo, (largo < distActual ? 18f : 3f) * dt);
            Vector3 final = foco + dir.normalized * distActual;

            transform.position = Vector3.SmoothDamp(transform.position, final, ref vel, .08f, Mathf.Infinity, dt);
            Vector3 mira = foco + adelanteSuave * 4f - Vector3.up * .3f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mira - transform.position), 10f * dt);

            var cam = GetComponent<Camera>();
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 62f + v * .9f, 3f * dt);
        }
    }
}
