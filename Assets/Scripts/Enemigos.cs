using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    public enum Tipo { Buitre, Cazador, Triciclo, Torreta, Lavadora, Gusano, Lancha, Mina, Manta }

    public class Enemigo : Blanco
    {
        public Tipo tipo; public Modelo m; public Vector3 p, v, off; public float vida, t, cad, fase; public int grupo, paso; public bool vivo, molesto; public string mod; float flash;
        public bool Criatura { get { return tipo == Tipo.Gusano || tipo == Tipo.Manta; } }
        public Vector3 Pos { get { return p; } }
        public bool Vivo { get { return vivo && p.z > 2; } }
        public float Radio { get { return tipo == Tipo.Gusano ? 2.6f : tipo == Tipo.Manta ? 4.5f : tipo == Tipo.Mina ? 2.6f : tipo == Tipo.Lancha ? 3.8f : tipo == Tipo.Lavadora ? 2.4f : tipo == Tipo.Torreta ? 4.0f : 3.9f; } }
        public void Recibir(float d, Vector3 q)
        {
            if (!vivo) return; vida -= d; flash = .09f; m.Destello(.75f);
            if (tipo == Tipo.Manta) Juego.I.enemigos.Molestar();
            if (tipo == Tipo.Gusano && !molesto) { molesto = true; Juego.I.ui.Radio("CAFETERA", "No le gustó. A mí tampoco me habría gustado."); }
            Sonidos.En("clic", p, .5f, .8f);
            if (vida <= 0) Juego.I.enemigos.Matar(this);
        }
        public void Flash(float dt) { if (flash > 0) { flash -= dt; if (flash <= 0) m.Destello(0); } }
        public void Apagar() { vivo = false; m.go.SetActive(false); m.Destello(0); flash = 0; }
    }

    public class Enemigos
    {
        static readonly string[] Nombres = { "buitre", "cazador", "triciclo", "torreta", "lavadora", "cabeza_gusano", "lancha", "mina", "manta" };
        static readonly string[] NombresSelva = { "dron_fumigacion", "avispon_dominio", "talador", "flor_escupe", "barril_veneno", "cabeza_gusano", "dron_fumigacion", "globo_vigilancia", "polilla_luna" };
        static readonly string[] NombresCiudad = { "patrulla", "caza_vibora", "moto_neon", "francotirador", "pantalla_anuncio", "cabeza_gusano", "patrulla", "baliza", "polilla_neon" };
        static readonly string[] NombresTormenta = { "cazatormentas", "caza_vibora", "globo_sonda", "zepelin_pararrayos", "bloque_granizo", "cabeza_gusano", "cazatormentas", "nube_electrica", "medusa_plasma" };
        static readonly string[] NombresMar = { "gaviota_chapa", "hidroavion", "lancha", "boya_torreta", "lavadora", "cabeza_gusano", "lancha", "mina", "manta" };
        static readonly float[] Vida = { 30, 60, 50, 90, 22, 160, 55, 16, 140 };
        static readonly float[] Escala = { 2.3f, 2.0f, 2.1f, 2.0f, 1.8f, 1.6f, 2.0f, 1.7f, 1.9f };
        public readonly List<Enemigo> todos = new List<Enemigo>(); readonly Transform padre;
        readonly Dictionary<int, int> faltan = new Dictionary<int, int>(); int sigGrupo = 1;
        readonly List<Modelo> cuerpo = new List<Modelo>();

        struct BalaE { public Vector3 p, v; public float t, d; public int clase; }
        readonly BalaE[] bs = new BalaE[40];
        public int derribados, balasVivas; public bool HayDetras; public float ladoDetras;

        public Enemigos(Transform padre) { this.padre = padre; for (int i = 0; i < 11; i++) { var s = Modelo.Crear("segmento", padre, 1.75f - i * .075f); s.go.SetActive(false); cuerpo.Add(s); } }
        public void Reiniciar()
        {
            foreach (var e in todos) e.Apagar(); foreach (var s in cuerpo) s.go.SetActive(false);
            faltan.Clear(); sigGrupo = 1; derribados = 0; mantasTranquilas = false; HayDetras = false; Limpiar();
        }
        public void Limpiar() { for (int i = 0; i < bs.Length; i++) bs[i].t = 0; }
        public int Vivos { get { int n = 0; foreach (var e in todos) if (e.vivo) n++; return n; } }

        Enemigo Nuevo(Tipo t, Vector3 p)
        {
            string mod = Juego.I.mision == 4 ? NombresTormenta[(int)t] : Juego.I.mision == 3 ? NombresCiudad[(int)t] : Juego.I.mision == 2 ? NombresSelva[(int)t] : Juego.I.mision == 1 ? NombresMar[(int)t] : Nombres[(int)t]; Enemigo e = todos.Find(x => !x.vivo && x.tipo == t && x.mod == mod);
            if (e == null) { e = new Enemigo { tipo = t, mod = mod, m = Modelo.Crear(mod, padre, Escala[(int)t]) }; todos.Add(e); }
            e.p = p; e.v = e.off = Vector3.zero; e.vida = Vida[(int)t] * (Juego.I.mision == 4 ? 1.85f : Juego.I.mision == 3 ? 1.65f : Juego.I.mision == 2 ? 1.45f : Juego.I.mision == 1 ? 1.25f : 1); e.t = 0; e.fase = Random.value * 6; e.cad = Random.Range(1.5f, 3.5f); e.grupo = 0; e.paso = 0; e.vivo = true; e.molesto = false;
            e.m.Destello(0); e.m.go.SetActive(true); e.m.tr.position = p; e.m.tr.rotation = Quaternion.identity; return e;
        }
        // ---------------------------------------------------------------- oleadas
        public void Formacion(int n, float x, float y, int forma)
        {
            int g = sigGrupo++; faltan[g] = n;
            for (int i = 0; i < n; i++)
            {
                float k = i - (n - 1) * .5f; var e = Nuevo(Tipo.Buitre, new Vector3(x, y, 260 + i * 5)); e.grupo = g;
                e.off = forma == 0 ? new Vector3(k * 8.5f, -Mathf.Abs(k) * 2.4f, Mathf.Abs(k) * 7) : forma == 1 ? new Vector3(k * 2, k * 6, i * 8) : new Vector3(Mathf.Cos(i * 6.28f / n) * 10, Mathf.Sin(i * 6.28f / n) * 8, 0);
                e.v = new Vector3(x, y, 0); e.fase = forma == 2 ? i * 6.28f / n : 1.3f; e.paso = forma;
            }
        }
        public void Cazador()
        {
            float s = Random.value < .5f ? -1 : 1; var e = Nuevo(Tipo.Cazador, Juego.I.nave.pos + new Vector3(s * 9, 4, -26)); e.off.x = s; e.cad = 1.6f;
            Juego.I.ui.Radio("CAFETERA", "Tenemos cola. Desliza hacia ARRIBA: un rizo y quedas detrás de él.", true); Sonidos.Toca("alerta", .8f, 1, s * .8f);
        }
        public void Toro(float x) { var e = Nuevo(Tipo.Triciclo, new Vector3(x, 14, 240)); e.cad = 0; }
        public void Torreta(float x, float z = 320) { Nuevo(Tipo.Torreta, new Vector3(x, 0, z)); }
        public void Gusano(float lado) { var e = Nuevo(Tipo.Gusano, new Vector3(lado * 34, -8, 235)); e.off.x = lado; foreach (var s in cuerpo) s.go.SetActive(true); Sonidos.Toca("temblor", 1); Vibrar.Ms(400, 70); }
        public void Lancha(float x) { var e = Nuevo(Tipo.Lancha, new Vector3(x, 0, 240)); e.cad = 1.6f; Sonidos.En("turbo", e.p, .6f, 1.4f); }
        public void Mina(Vector3 p) { Nuevo(Tipo.Mina, p); }
        public void CampoMinas(int n, float z = 250) { for (int i = 0; i < n; i++) Mina(new Vector3(-20 + (i * 17 % 41), 7 + (i * 11 % 25), z + i * 17)); }
        bool mantasTranquilas; float mantaT; int roces;
        public void Mantas()
        {
            mantasTranquilas = true; mantaT = 0; roces = 0; for (int i = 0; i < 3; i++) { var e = Nuevo(Tipo.Manta, Juego.I.nave.pos + new Vector3((i - 1) * 16, 13 + (i == 1 ? 5 : 0), -30 - i * 6)); e.off = new Vector3((i - 1) * 22, i == 1 ? 19 : 14, i == 1 ? 44 : 34); e.fase = i * 1.4f; }
            if (Juego.I.mision < 2) Juego.I.ui.Radio("CAFETERA", "Mantas volantes en migración. Si no disparas, nos cubren.", true); Sonidos.Toca("nana", .5f, .5f);
        }
        public void Molestar() { if (!mantasTranquilas) return; if (++roces < 4) { if (roces == 1) Juego.I.ui.Aviso(Juego.I.mision == 4 ? "¡CUIDADO CON LAS MEDUSAS!" : Juego.I.mision >= 2 ? "¡CUIDADO CON LAS POLILLAS!" : "¡CUIDADO CON LAS MANTAS!"); return; } mantasTranquilas = false; Juego.I.nave.cubierto = false; Juego.I.ui.Radio("CAFETERA", "Les disparaste. Se van. Yo también me iría.", true); foreach (var e in todos) if (e.vivo && e.tipo == Tipo.Manta) e.paso = 1; }
        public void Lavadora(Vector3 p, Vector3 v) { var e = Nuevo(Tipo.Lavadora, p); e.v = v; }

        public void Rizo()
        {
            foreach (var e in todos) if (e.vivo && e.tipo == Tipo.Cazador && e.paso == 0) { e.paso = 1; e.t = 0; e.p = new Vector3(e.p.x * .5f, Juego.I.nave.pos.y + 2, 18); e.cad = 3.2f; Juego.I.ui.Aviso("¡QUEDÓ ADELANTE!"); }
        }

        public void Matar(Enemigo e)
        {
            var j = Juego.I; e.vivo = false; derribados++; Efectos.Explosion(e.p, e.tipo == Tipo.Lavadora ? 2 : 3.2f, e.tipo == Tipo.Cazador ? new Color(.3f, .32f, .36f, 1) : new Color(.7f, .33f, .11f, 1));
            Sonidos.En("explosion", e.p, .9f, Random.Range(.9f, 1.2f)); if (e.p.z < 70) { j.nave.sacudida = Mathf.Max(j.nave.sacudida, .2f); Vibrar.Ms(35, 110); }
            if (e.tipo == Tipo.Triciclo) Efectos.Recibos(e.p, 26);
            int[] oro = { 4, 12, 10, 14, 2, 0, 10, 3, 0 }, xp = { 3, 8, 6, 7, 1, 0, 6, 2, 0 }; j.Ganar(oro[(int)e.tipo], e.p); j.xpVuelo += xp[(int)e.tipo];
            if (e.tipo == Tipo.Mina) { Efectos.Aro(e.p, 9, .5f, new Color(1, .6f, .2f, 1), 26); foreach (var x in todos) if (x.vivo && !x.Criatura && x.p.z > 2 && (x.p - e.p).magnitude < 12) { x.vida -= 40; x.cad = Mathf.Max(x.cad, 1); if (x.vida <= 0) x.vida = .01f; } if ((j.nave.pos - e.p).magnitude < 10) j.nave.Daño(15, e.p); }
            int f; if (e.grupo > 0 && faltan.TryGetValue(e.grupo, out f)) { faltan[e.grupo] = --f; if (f == 0) { j.capsulas.Soltar(e.p, -1); j.formaciones++; j.ui.Aviso("¡FORMACIÓN COMPLETA!"); } }
            else if (e.tipo == Tipo.Cazador || (e.tipo == Tipo.Torreta && Random.value < .4f)) j.capsulas.Soltar(e.p, e.tipo == Tipo.Cazador ? 0 : 1);
            if (e.tipo == Tipo.Gusano) foreach (var s in cuerpo) { if (s.go.activeSelf) Efectos.Explosion(s.tr.position, 1.5f, new Color(.8f, .4f, .15f, 1)); s.go.SetActive(false); }
            e.Apagar();
        }

        // ---------------------------------------------------------------- balas enemigas
        public void Dispara(Vector3 p, Vector3 meta, float vel, float d, int clase, float error = 0)
        {
            for (int i = 0; i < bs.Length; i++) if (bs[i].t <= 0)
                {
                    bs[i] = new BalaE { p = p, v = (meta + Random.insideUnitSphere * error - p).normalized * vel, t = 6, d = d, clase = clase };
                    Sonidos.En("navaja", p, .5f, clase == 0 ? .5f : .35f); Efectos.Punto(p, 1.4f, new Color(1, .6f, .2f)); return;
                }
        }
        Vector3 Guia(Vector3 desde, float vel) { var n = Juego.I.nave; float t = (n.pos - desde).magnitude / vel; return n.pos + (Vector3)n.vel * t * .45f; }

        public void Tick(Nave n, float dt, float t)
        {
            HayDetras = false; float mundo = n.velocidad;
            for (int i = 0; i < todos.Count; i++) { var e = todos[i]; if (!e.vivo) continue; e.t += dt; e.cad -= dt; e.Flash(dt); Mover(e, n, dt, t, mundo); }
            balasVivas = 0; float pel = 99; Vector2 donde = Vector2.zero;
            for (int i = 0; i < bs.Length; i++)
            {
                if (bs[i].t <= 0) continue; balasVivas++; var b = bs[i]; b.t -= dt; Vector3 q = b.p + b.v * dt;
                if (Armas.Distancia(n.pos, b.p, q) < 1.35f) { n.Daño(b.d, b.p); b.t = 0; }
                else if (q.z < -30 || q.y < -1 || q.z > 260) b.t = 0;
                // aviso en el vidrio: dónde y cuándo va a pegar
                if (b.v.z < 0 && q.z > 1)
                {
                    float k = q.z / -b.v.z; Vector3 cae = q + b.v * k; Vector2 dif = (Vector2)(cae - n.pos) - n.vel * k;
                    if (k < 1.0f && dif.magnitude < 2.6f) Juego.I.ui.Peligro(q, k);
                }
                b.p = q; bs[i] = b; if (b.t <= 0) continue;
                float tam = b.clase == 0 ? .55f : .95f; Color c = b.clase == 0 ? new Color(1, .50f, .12f) : new Color(1, .16f, .12f);
                Efectos.Trazo(q - b.v.normalized * (b.clase == 0 ? 5 : 8), q, tam * .45f, c * .8f); Efectos.Punto(q, tam * 2.1f, c); Efectos.Punto(q, tam * .85f, new Color(1, .97f, .85f));
            }
        }

        void Mover(Enemigo e, Nave n, float dt, float t, float mundo)
        {
            Vector3 antes = e.p; Transform tr = e.m.tr;
            switch (e.tipo)
            {
                case Tipo.Buitre:
                    {
                        float z = e.t < 13 ? Mathf.Lerp(250, 62 + e.off.z, 1 - Mathf.Exp(-e.t * .9f)) : e.p.z - dt * 75;
                        float x = e.v.x + Mathf.Sin(e.t * .62f + (e.paso == 1 ? e.off.z * .06f : 0)) * 13, y = e.v.y + Mathf.Sin(e.t * .9f + 1) * 4.5f; Vector3 o = e.off;
                        if (e.paso == 2) { float a = e.fase + e.t * 1.1f; o = new Vector3(Mathf.Cos(a) * 11, Mathf.Sin(a) * 8, 0); }
                        e.p = new Vector3(x + o.x, Mathf.Max(5, y + o.y), z); if (e.t >= 13) e.v.y += dt * 9;
                        if (e.cad <= 0 && e.t > 2 && e.t < 12.5f) { e.cad = Random.Range(2.6f, 4.8f); Dispara(e.p + Vector3.back * 3, Guia(e.p, 62), 62, 8, 0, 2.2f); }
                        float al = Mathf.Sin(t * 9 + e.fase * 3) * 24; e.m.G("ala_i").localRotation = Quaternion.Euler(0, 0, -al); e.m.G("ala_d").localRotation = Quaternion.Euler(0, 0, al);
                        break;
                    }
                case Tipo.Cazador:
                    if (e.paso == 0)
                    {
                        HayDetras = true; ladoDetras = e.p.x - n.pos.x;
                        e.p = Vector3.Lerp(e.p, n.pos + new Vector3(e.off.x * (5 + Mathf.Sin(e.t * 1.7f) * 4), 3, -24), 1 - Mathf.Exp(-dt * 2.2f));
                        if (e.cad <= 0 && n.manT <= 0) { e.cad = 1.0f; Dispara(e.p + new Vector3(0, 0, 3), Guia(e.p, 75), 75, 7, 0, 2.4f); }
                        if (e.t > 7.5f) { e.paso = 1; e.t = 0; e.p = new Vector3(n.pos.x + e.off.x * 10, n.pos.y + 5, 4); e.cad = 1.5f; }
                    }
                    else
                    {
                        float z = e.t < 11 ? Mathf.Lerp(e.p.z, 64, dt * 1.2f) : e.p.z + dt * 70;
                        e.p = new Vector3(Mathf.Lerp(e.p.x, Mathf.Sin(e.t * 1.25f + e.fase) * 21, dt * 1.8f), Mathf.Lerp(e.p.y, 19 + Mathf.Cos(e.t * 1.7f) * 11, dt * 1.8f), z);
                        if (e.cad <= 0 && e.t < 11) { e.cad = e.paso++ % 4 == 3 ? 2.1f : .24f; Dispara(e.p + Vector3.back * 3, Guia(e.p, 74), 74, 7, 0, 2); }
                        if (e.t > 11 && e.p.z > 280) { e.Apagar(); return; }
                    }
                    break;
                case Tipo.Triciclo:
                    e.m.G("helice").localRotation = Quaternion.Euler(0, 0, t * 1300);
                    if (e.paso == 0) { e.p.z = Mathf.Lerp(e.p.z, 105, dt * 1.5f); e.p.x = Mathf.Lerp(e.p.x, n.pos.x, dt * .9f); e.p.y = Mathf.Lerp(e.p.y, n.pos.y, dt * .9f); if (e.t > 3) { e.paso = 1; e.t = 0; Sonidos.En("alerta", e.p, 1); } }
                    else if (e.paso == 1) { e.m.Destello(Mathf.Repeat(e.t * 8, 1) < .5f ? .5f : 0); e.p.x += Mathf.Sin(t * 40) * .06f; if (e.t > .95f) { e.paso = 2; e.m.Destello(0); e.v = (Guia(e.p, 88) - e.p).normalized * 88; Sonidos.En("turbo", e.p, 1, 1.3f); } }
                    else { e.p += e.v * dt; Efectos.Humo(e.p + Vector3.forward * 2, Vector3.zero, .7f, new Color(.2f, .16f, .14f, .5f), .6f); if (Armas.Distancia(n.pos, antes, e.p) < 3.1f && n.Daño(18, e.p)) { Matar(e); return; } }
                    break;
                case Tipo.Torreta:
                    {
                        e.p.z -= mundo * dt; if (Juego.I.mapa.EsMar) e.p.y = EscenarioMar.Altura(e.p.x, e.p.z); var can = e.m.G("canon"); Vector3 boca = e.p + new Vector3(0, 3, 0);
                        can.rotation = Quaternion.Slerp(can.rotation, Quaternion.LookRotation(boca - n.pos), 1 - Mathf.Exp(-dt * 5));
                        if (e.cad <= 0 && e.p.z > 35 && e.p.z < 185) { e.paso++; e.cad = e.paso % 3 == 0 ? 1.9f : .28f; Dispara(boca - can.forward * 4, Guia(boca, 66), 66, 8, 0, 1.4f); }
                        break;
                    }
                case Tipo.Lavadora:
                    e.p += e.v * dt; if (e.paso == 1) e.v.y -= 18 * dt; tr.rotation = Quaternion.Euler(t * 170 + e.fase * 60, t * 120, 0);
                    if (e.paso == 0 && Armas.Distancia(n.pos, antes, e.p) < 2.9f) { if (n.Daño(13, e.p)) { Matar(e); return; } }
                    break;
                case Tipo.Gusano: Serpear(e, n, mundo, dt); return;
                case Tipo.Lancha:
                    {
                        float sup = EscenarioMar.Altura(e.p.x, e.p.z);
                        if (e.paso == 0)
                        {
                            e.p.z -= dt * 62; e.p.x = Mathf.Lerp(e.p.x, n.pos.x, dt * .6f); e.p.y = sup + .6f; if (Random.value < dt * 26) Efectos.Espuma(e.p + new Vector3(0, 0, 4), new Vector3(Random.Range(-5f, 5f), 5, 8), 1.1f);
                            if (e.cad <= 0 && e.p.z > 90) { e.cad = 1.1f; Dispara(e.p + new Vector3(0, 2, -4), Guia(e.p, 64), 64, 8, 0, 2); }
                            if (e.p.z < 74) { e.paso = 1; float tv = 1.05f; e.v = new Vector3((n.pos.x + n.vel.x * .5f - e.p.x) / tv, (n.pos.y - e.p.y) / tv + 11 * tv, -74 / tv); Sonidos.En("salpica", e.p, 1, .8f); for (int i = 0; i < 12; i++) Efectos.Espuma(e.p, new Vector3(Random.Range(-9f, 9f), 12, 0), 1.6f); }
                        }
                        else
                        {
                            e.v.y -= 22 * dt; e.p += e.v * dt; if (Armas.Distancia(n.pos, antes, e.p) < 3.4f && n.Daño(16, e.p)) { Matar(e); return; }
                            if (e.p.y < sup - 1) { for (int i = 0; i < 8; i++) Efectos.Espuma(e.p, new Vector3(Random.Range(-9f, 9f), 12, 0), 1.6f); e.Apagar(); return; }
                        }
                        break;
                    }
                case Tipo.Mina:
                    {
                        e.p.z -= mundo * .62f * dt; e.p.y += Mathf.Sin(t * 1.6f + e.fase) * dt * 1.5f; float dis = (e.p - n.pos).magnitude; bool susto = e.p.z < 42 && e.p.z > 0; if (susto && e.paso == 0) { e.paso = 1; Sonidos.En("alerta", e.p, .7f, 1.5f); }
                        tr.position = e.p; tr.localScale = Vector3.one * Escala[(int)e.tipo] * (susto ? 1.25f + .12f * Mathf.Sin(t * 26) : 1); tr.rotation = Quaternion.Euler(Mathf.Sin(t + e.fase) * 10, Mathf.Sin(t * .7f + e.fase) * 25, Mathf.Sin(t * 1.3f) * 12);
                        if (dis < 5.6f) { Matar(e); return; } if (e.p.z < -12) e.Apagar(); return;
                    }
                case Tipo.Manta:
                    {
                        float al = Mathf.Sin(t * 1.9f + e.fase) * 20; e.m.G("ala_i").localRotation = Quaternion.Euler(0, 0, -al); e.m.G("ala_d").localRotation = Quaternion.Euler(0, 0, al);
                        if (e.paso == 0)
                        {
                            e.p = Vector3.Lerp(e.p, new Vector3(n.pos.x * .7f, Mathf.Min(n.pos.y, 22), 0) + e.off + new Vector3(Mathf.Sin(t * .6f + e.fase) * 4, al * .06f, 0), 1 - Mathf.Exp(-dt * .9f)); if (e.fase < .1f) mantaT += dt; n.cubierto = mantasTranquilas && mantaT > 2;
                            if (mantaT > 15) { if (mantasTranquilas) { mantasTranquilas = false; n.cubierto = false; n.escudo = 3; n.Reparar(12); Juego.I.Respetar(); } foreach (var x in todos) if (x.vivo && x.tipo == Tipo.Manta) x.paso = 1; }
                        }
                        else { e.p += new Vector3(e.off.x * .5f, 9, 34) * dt; if (e.p.z > 260) e.Apagar(); }
                        tr.position = e.p; tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.Euler(al * .25f, 180, (e.p.x - antes.x) * -40), 1 - Mathf.Exp(-dt * 3)); return;
                    }
            }
            if (e.p.z < -12 && !(e.tipo == Tipo.Cazador && e.paso == 0) || e.p.y < -12) { e.Apagar(); return; }
            tr.position = e.p;
            if (e.tipo != Tipo.Torreta && e.tipo != Tipo.Lavadora && dt > 0)
            {
                Vector3 vv = (e.p - antes) / dt; tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.Euler(Mathf.Clamp(vv.y * 1.4f, -30, 30), e.tipo == Tipo.Cazador ? 180 : 0, Mathf.Clamp((e.tipo == Tipo.Cazador ? -1 : 1) * vv.x * 2.0f, -50, 50)), 1 - Mathf.Exp(-dt * 6));
            }
        }

        /// <summary>Gusano de cable: salta de duna a duna en arco. No persigue a nadie; si no le disparas, te regala experiencia.</summary>
        static Vector3 Arco(float k, float lado, float z) { return new Vector3(lado * Mathf.Lerp(36, -36, k), -7 + Mathf.Sin(k * Mathf.PI) * 33, z - 10 * k); }
        void Serpear(Enemigo e, Nave n, float mundo, float dt)
        {
            e.off.z = e.t < .01f || e.paso == 0 ? 235 : e.off.z - mundo * dt; if (e.paso == 0) e.paso = 1;
            float z = e.off.z; const float dur = 3.6f; float k = (e.t - 1.2f) / dur;
            if (e.t < 1.2f) { Efectos.Polvo(new Vector3(e.off.x * 33, 1, z), 4, 1); e.p = new Vector3(e.off.x * 36, -8, z); e.m.tr.position = e.p; return; }
            e.p = Arco(k, e.off.x, z); Vector3 sig = Arco(k + .02f, e.off.x, z); e.m.tr.position = e.p; e.m.tr.rotation = Quaternion.LookRotation(e.p - sig);
            if (e.paso == 1) { e.paso = 2; Sonidos.En("explosion", e.p, .8f, .5f); for (int i = 0; i < 5; i++) Efectos.Polvo(new Vector3(e.off.x * 33, 2, z), 6, 4); Juego.I.ui.Radio("CAFETERA", "Gusano de cable. Solo quiere cruzar. Sugiero modales.", true); }
            bool toca = (e.p - n.pos).magnitude < 4.2f;
            for (int i = 0; i < cuerpo.Count; i++)
            {
                float kk = k - (i + 1) * .030f; Vector3 p = Arco(kk, e.off.x, z), q = Arco(kk + .02f, e.off.x, z);
                cuerpo[i].go.SetActive(kk > -.08f && kk < 1.08f); cuerpo[i].tr.position = p; cuerpo[i].tr.rotation = Quaternion.LookRotation(p - q); if ((p - n.pos).magnitude < 3.6f) toca = true;
            }
            if (toca) n.Daño(16, e.p);
            if (k > 1.65f || z < -14)
            {
                if (!e.molesto) { Juego.I.Respetar(); }
                e.Apagar(); foreach (var s in cuerpo) s.go.SetActive(false);
            }
        }
    }

    public abstract class Jefe
    {
        public bool activo; public abstract float Vida { get; } public abstract bool Muriendo { get; }
        public abstract IEnumerable<Blanco> Blancos(); public abstract void Reiniciar(); public abstract void Entrar(); public abstract void Tick(Nave n, float dt);
    }

    /// <summary>La Cosechadora: tritura, aspira y escupe lavadoras. Solo le duele cuando abre la boca.</summary>
    public class Cosechadora : Jefe
    {
        class Muela : Blanco
        {
            public Cosechadora j; public Transform g; public float vida; public int i;
            public Vector3 Pos { get { return g.position; } }
            public float Radio { get { return 5.4f; } }
            public bool Vivo { get { return j.activo && vida > 0 && j.abierta > .6f; } }
            public void Recibir(float d, Vector3 p) { if (!Vivo) return; vida -= d; j.flash = .08f; j.m.Destello(.35f); Sonidos.En("clic", p, .6f, .6f); if (vida <= 0) j.Rota(this); }
        }
        public const float VidaMuela = 190;
        public float abierta; float flash, t, modoT, cad, muerte; int modo, ronda; public Vector3 p; readonly Modelo m; readonly List<Muela> mu = new List<Muela>(); float giro;
        public Cosechadora(Transform padre)
        {
            m = Modelo.Crear("cosechadora", padre, 2.1f); for (int i = 1; i <= 3; i++) mu.Add(new Muela { j = this, g = m.G("muela" + i), i = i }); m.go.SetActive(false);
        }
        public override IEnumerable<Blanco> Blancos() { foreach (var x in mu) yield return x; }
        public override float Vida { get { float s = 0; foreach (var x in mu) s += Mathf.Max(0, x.vida); return s / (VidaMuela * 3); } }
        public int Muelas { get { int n = 0; foreach (var x in mu) if (x.vida > 0) n++; return n; } }
        public override bool Muriendo { get { return muerte > 0; } }
        public override void Reiniciar() { activo = false; muerte = 0; m.go.SetActive(false); m.Destello(0); foreach (var x in mu) { x.vida = VidaMuela; x.g.gameObject.SetActive(true); } }
        public override void Entrar()
        {
            Reiniciar(); activo = true; p = new Vector3(0, -38, 190); t = modoT = cad = abierta = 0; modo = 0; ronda = 0; m.go.SetActive(true);
            Sonidos.Toca("temblor", 1, .7f); Vibrar.Ms(700, 120); Juego.I.ui.Titulo("LA COSECHADORA", "Dispara a las muelas cuando abra la boca");
        }
        void Rota(Muela x)
        {
            Vector3 q = x.g.position; x.g.gameObject.SetActive(false); Efectos.Explosion(q, 7, new Color(.7f, .7f, .66f, 1)); Sonidos.En("explosion", q, 1, .7f); Juego.I.nave.sacudida = .6f; Vibrar.Ms(250, 230); Juego.I.Ganar(40, q);
            if (Muelas == 0) { activo = false; muerte = 5.5f; Juego.I.enemigos.Limpiar(); Juego.I.ui.Aviso("¡SE ATORÓ!"); Juego.I.ui.Radio("CAFETERA", "Se tragó una lavadora. Con la ropa adentro.", true); return; }
            Juego.I.ui.Radio("REMEDIOS", Muelas == 2 ? "¡Una muela! Así le sacaba yo los dientes a tu tío." : "¡Le queda una! No te me confíes.", true); modo = 0; modoT = 0; Juego.I.capsulas.Soltar(q, Muelas == 2 ? 2 : 0);
        }
        public override void Tick(Nave n, float dt)
        {
            if (flash > 0) { flash -= dt; if (flash <= 0) m.Destello(0); }
            if (muerte > 0) { Morir(dt); return; }
            if (!activo) return;
            t += dt; modoT += dt; cad -= dt; giro += dt * (modo == 1 ? 420 : 120); var en = Juego.I.enemigos;
            float zMeta = modo == 1 ? 82 : modo == 2 ? 98 : 112; p.z = Mathf.Lerp(p.z, zMeta, dt * 1.1f);
            p.x = Mathf.Lerp(p.x, Mathf.Sin(t * .55f) * 15, dt); p.y = Mathf.Lerp(p.y, 12 + Mathf.Sin(t * .8f) * 4, dt * 1.2f);
            abierta = Mathf.MoveTowards(abierta, modo > 0 ? 1 : 0, dt * 1.9f);
            if (t < 4.5f) modoT = 0;
            else if (modo == 0)
            {
                if (cad <= 0) { ronda++; cad = ronda % 5 == 0 ? 1.1f : .26f; float s = ronda % 2 == 0 ? 1 : -1; en.Dispara(p + new Vector3(s * 29, 10, -3), n.pos + (Vector3)n.vel * .6f, 66, 8, 0, 4.5f); }
                if (modoT > 4.2f) { modo = Random.value < .5f && Muelas < 3 || ronda > 14 && Muelas == 3 ? 2 : 1; modoT = 0; cad = 1.2f; ronda = modo == 2 ? 0 : 20; Sonidos.En("alerta", p, 1, .7f); Juego.I.ui.Aviso(modo == 1 ? "¡ASPIRA! DISPARA A LAS MUELAS" : "¡ESCUPE LAVADORAS!"); }
            }
            else
            {
                if (modo == 1)
                {
                    Vector2 a = (Vector2)(p - n.pos); n.fuerza += a.normalized * Mathf.Min(8.5f, a.magnitude);
                    for (int i = 0; i < 2; i++) { Vector3 q = p + new Vector3(Random.Range(-26f, 26f), Random.Range(-14f, 18f), -50); Efectos.Trazo(q, Vector3.Lerp(q, p, .12f), .12f, new Color(1, .8f, .5f, .7f)); }
                    if (cad <= 0) { cad = 1.5f; en.Dispara(p + Vector3.back * 6, n.pos, 46, 11, 1, 1); }
                }
                else if (cad <= 0) { cad = .85f; Vector3 o = p + new Vector3(Random.Range(-6f, 6f), 2, -9); en.Lavadora(o, (n.pos + (Vector3)n.vel * .7f + Random.insideUnitSphere * 5 - o).normalized * 47); Sonidos.En("olla", o, 1, .6f); }
                if (modoT > 6.5f) { modo = 0; modoT = 0; cad = .8f; ronda = modo; }
            }
            Colocar(0);
        }
        void Colocar(float ladeo)
        {
            m.tr.position = p; m.tr.rotation = Quaternion.Euler(0, 0, ladeo + Mathf.Sin(t * .55f + 1.5f) * 4); m.G("mandibula").localRotation = Quaternion.Euler(-34 * (1 - abierta), 0, 0);
            foreach (var x in mu) x.g.localRotation = Quaternion.Euler(0, 0, giro * (x.i % 2 == 0 ? -1 : 1));
        }
        void Morir(float dt)
        {
            float antes = muerte; muerte -= dt; t += dt; p.y -= dt * 2.2f; p.z = Mathf.Lerp(p.z, 95, dt); abierta = .5f + .5f * Mathf.Sin(t * 9); Colocar(Mathf.Sin(t * 21) * 5 + (5.5f - muerte) * 4);
            if (Random.value < dt * 5) { Vector3 q = p + new Vector3(Random.Range(-18f, 18f), Random.Range(-4f, 14f), Random.Range(-4f, 10f)); Efectos.Explosion(q, 3.5f, new Color(.7f, .33f, .1f, 1)); Sonidos.En("explosion", q, .6f, 1.2f); }
            if (antes > 2.2f && muerte <= 2.2f)
            {   // el gran estornudo
                Sonidos.Toca("tos", 1, .5f); Sonidos.Toca("explosion", 1, .6f); Efectos.Explosion(p, 22, new Color(.7f, .33f, .1f, 1)); Juego.I.nave.sacudida = .95f; Vibrar.Ms(600, 255); m.go.SetActive(false);
                for (int i = 0; i < 12; i++) { Juego.I.enemigos.Lavadora(p + Random.insideUnitSphere * 9, new Vector3(Random.Range(-22f, 22f), Random.Range(8f, 26f), Random.Range(-30f, 6f))); Juego.I.enemigos.todos.FindLast(x => x.vivo && x.tipo == Tipo.Lavadora && x.paso == 0).paso = 1; }
                Efectos.Recibos(p, 60);
            }
            if (muerte <= 0) Juego.I.Ganaste();
        }
    }

    /// <summary>Cápsulas con paracaídas. 0 roja: arma · 1 azul: escudo · 2 verde: reparación.</summary>
    public class Capsulas
    {
        class C { public Modelo[] ms; public int tipo; public Vector3 p; public float t, cambio; public bool viva; }
        static readonly string[] N = { "capsula_roja", "capsula_azul", "capsula_verde" }; readonly List<C> cs = new List<C>(); readonly Transform padre; int rueda; public int fija;
        public Capsulas(Transform p) { padre = p; }
        public void Reiniciar() { foreach (var c in cs) Apagar(c); rueda = fija = 0; }
        static void Apagar(C c) { c.viva = false; foreach (var m in c.ms) m.go.SetActive(false); }
        public Vector3? Cercana { get { foreach (var c in cs) if (c.viva && c.p.z > 0) return c.p; return null; } }
        public void Soltar(Vector3 p, int tipo)
        {
            var c = cs.Find(x => !x.viva); if (c == null) { c = new C { ms = new[] { Modelo.Crear(N[0], padre, 1.5f), Modelo.Crear(N[1], padre, 1.5f), Modelo.Crear(N[2], padre, 1.5f) } }; cs.Add(c); }
            if (tipo < 0) { tipo = Juego.I.nave.casco < 55 ? 2 : rueda++ % 2 == 0 ? 0 : 1; }
            c.p = new Vector3(Mathf.Clamp(p.x, -22, 22), Mathf.Clamp(p.y, 9, 30), Mathf.Clamp(p.z, 60, 130)); c.tipo = tipo; c.t = 0; c.cambio = 0; c.viva = true; Pintar(c);
        }
        static void Pintar(C c) { for (int i = 0; i < 3; i++) c.ms[i].go.SetActive(i == c.tipo); }
        public void Rescate() { var n = Juego.I.nave; Soltar(n.pos + new Vector3(Random.Range(-7f, 7f), Random.Range(-3f, 4f), 60), 2); var c = cs.FindLast(x => x.viva && x.tipo == 2); c.p.z = 62; }
        /// <summary>Dispararle a una cápsula cambia lo que trae.</summary>
        public bool Tiro(Vector3 a, Vector3 b, bool gancho = false)
        {
            if (gancho) { foreach (var c in cs) if (c.viva && Armas.Distancia(c.p, a, b) < 3.5f) { Juego.I.ui.Aviso("¡ENGANCHADA!"); Coger(c, Juego.I.nave); return true; } return false; }
            foreach (var c in cs) if (c.viva && c.cambio <= 0 && Juego.I.nave.respiro <= 0 && Armas.Distancia(c.p, a, b) < 2.2f) { c.tipo = (c.tipo + 1) % 3; c.cambio = .9f; Pintar(c); Sonidos.En("campana", c.p, .6f, 1.4f); Efectos.Chispas(c.p, 10, Color.white, 6); return true; }
            return false;
        }
        public void Tick(Nave n, float dt, float t)
        {
            foreach (var c in cs)
            {
                if (!c.viva) continue; c.t += dt; c.cambio -= dt; Vector3 d = n.pos - c.p; float v = n.respiro > 0 ? 22 : 13; c.p.z -= v * dt; c.p.y = Mathf.Max(4, c.p.y - dt * .7f); c.p.x += Mathf.Sin(t * 1.3f + c.p.y) * dt * 2;
                if (Mathf.Abs(d.z) < 26 && ((Vector2)d).magnitude < 11) { c.p.x += d.x * dt * 2.2f; c.p.y += d.y * dt * 2.2f; }
                c.ms[c.tipo].tr.position = c.p; c.ms[c.tipo].tr.rotation = Quaternion.Euler(Mathf.Sin(t * 2) * 8, 0, Mathf.Sin(t * 1.6f) * 11);
                Color col = new[] { new Color(1, .3f, .2f), new Color(.3f, .65f, 1), new Color(.35f, 1, .5f) }[c.tipo]; Efectos.Punto(c.p, 5, col * .32f); Efectos.Aro(c.p, 3 + Mathf.Sin(t * 5) * .3f, .10f, col * .9f);
                if (Mathf.Abs(c.p.z) < 5 && ((Vector2)(n.pos - c.p)).magnitude < 5.2f) { Coger(c, n); continue; }
                if (c.p.z < -6) Apagar(c);
            }
        }
        void Coger(C c, Nave n)
        {
            Apagar(c); Sonidos.Toca("capsula", .9f); Vibrar.Ms(60, 120); Juego.I.ui.Destello(new[] { new Color(1, .5f, .3f), new Color(.4f, .7f, 1), new Color(.4f, 1, .6f) }[c.tipo]);
            if (c.tipo == 0) { int a; do a = Random.Range(2, Juego.I.mision == 4 ? 9 : Juego.I.mision == 3 ? 8 : Juego.I.mision == 2 ? 7 : Juego.I.mision == 1 ? 6 : 5); while (a == Juego.I.armas.temporal); if (fija > 0) { a = fija; fija = 0; } Juego.I.armas.Recoger(a); }
            else if (c.tipo == 1) { n.escudo = 3; n.pulsos = Mathf.Min(3, n.pulsos + 1); Juego.I.ui.Aviso("ESCUDO LLENO  +1 PULSO"); }
            else n.Reparar(25);
        }
    }
}
