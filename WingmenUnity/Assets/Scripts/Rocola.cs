// La rocola del comedor. Cualquiera que ande caminando puede poner una canción: si es el género que le
// gusta a la cita (está en el expediente), sube la química; si no, le da igual o le choca.
// Las canciones se generan aquí mismo con sintetizador (batería, bajo, acordes y melodía), una por género.
using System.Collections.Generic;
using UnityEngine;

public class Rocola : MonoBehaviour
{
    public static Rocola I;

    const int Frecuencia = 32000;
    AudioSource fuente;
    readonly Dictionary<int, AudioClip> canciones = new Dictionary<int, AudioClip>();
    int vezPuesta;
    public bool Abierta { get; private set; }

    void Awake() { I = this; }

    void Start()
    {
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.loop = true;
        fuente.spatialBlend = 0.8f;
        fuente.rolloffMode = AudioRolloffMode.Linear;
        fuente.minDistance = 5f;
        fuente.maxDistance = 32f;
        fuente.dopplerLevel = 0;
        transform.position = Lugares.Rocola + Vector3.up * 1.2f;
    }

    void Update()
    {
        var e = Mundo.I ? Mundo.I.Estado : null;
        if (e != null && e.rocolaVez != vezPuesta && e.rocola >= 0)
        {
            vezPuesta = e.rocolaVez;
            fuente.clip = Cancion(e.rocola);
            fuente.Play();
        }
        fuente.volume = 0.6f * Config.Musica;
        if (e != null && e.rayones != rayonesVistos)
        {
            if (rayonesVistos >= 0) { Sonidos.I?.Rayon(); rayandoHasta = Time.time + 0.45f; fuente.pitch = 0.6f; }
            rayonesVistos = e.rayones;
        }
        if (Time.time > rayandoHasta) fuente.pitch = Mathf.MoveTowards(fuente.pitch, 1f, Time.deltaTime * 3f);
        GirarDiscos();

        if (!Abierta) return;
        for (int i = 0; i < Mundo.Generos.Length; i++)
            if (Teclas.Abajo(KeyCode.Alpha1 + i)) Elegir(i);
        if (dj)
        {
            if (Teclas.Abajo(KeyCode.Z)) Luz(0);
            if (Teclas.Abajo(KeyCode.X)) Luz(1);
            if (Teclas.Abajo(KeyCode.C)) Luz(2);
            if (Teclas.Abajo(KeyCode.R)) Rayar();
            if (Teclas.Abajo(KeyCode.Q)) CambiarDisco(-1);
            if (Teclas.Abajo(KeyCode.E)) CambiarDisco(1);
        }
        if (Teclas.Abajo(KeyCode.Escape) || Teclas.Abajo(KeyCode.Space) ||
            Lugares.DistPlano(Red.I.jugador.transform.position, dj ? Lugares.CabinaDJ : Lugares.Rocola) > 2.5f) Cerrar();
    }

    bool dj;            // la cabina del DJ: además de canciones, controla las luces y no se cierra al elegir
    public void Abrir(bool cabina = false) { Abierta = true; dj = cabina; JugadorFPS.BloquearCursor(false); }
    public void Cerrar() { Abierta = false; JugadorFPS.BloquearCursor(true); Debug.Log("WINGMEN-ROCOLA: cerrada"); }

    void Elegir(int i)
    {
        Mundo.I.Accion("rocola " + i);
        Sonidos.I?.Pop();
        if (!dj) Cerrar();
    }

    void Luz(int i) { Mundo.I.Accion("luces " + i); Sonidos.I?.Pop(); }

    // ================= LA TORNAMESA =================
    int rayonesVistos = -1; float rayandoHasta;
    readonly List<Transform> discos = new List<Transform>();
    void Rayar() { Mundo.I.Accion("rayar"); }
    void CambiarDisco(int d)
    {
        int actual = Mundo.I.Estado.rocola < 0 ? 0 : Mundo.I.Estado.rocola;
        Elegir((actual + d + Mundo.Generos.Length) % Mundo.Generos.Length);
    }

    // Los discos giran mientras suena algo; al rayar van y vienen
    bool discosBuscados;
    void GirarDiscos()
    {
        if (!discosBuscados)   // una sola vez (antes, si no había discos, buscaba en toda la escena cada cuadro)
            foreach (var g in FindObjectsByType<Girador>(FindObjectsSortMode.None))
                if (g.name == "Disco") { discos.Add(g.transform); g.enabled = false; }
        discosBuscados = true;
        bool suena = fuente.isPlaying;
        float vel = Time.time < rayandoHasta ? Mathf.Sin(Time.time * 30f) * 900f : suena ? 200f : 0f;
        for (int i = 0; i < discos.Count; i++)
            if (discos[i]) discos[i].Rotate(Vector3.up, (i == 0 ? vel : (suena ? 200f : 0f)) * Time.deltaTime, Space.Self);
    }

    // ================= INTERFAZ =================
    Texture2D blanco; GUIStyle estilo;
    void OnGUI()
    {
        if (!Abierta) return;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala;
        var r = new Rect(W / 2 - 230, dj ? 60 : 150, 460, 90 + Mundo.Generos.Length * 52 + (dj ? 200 : 0));
        GUI.DrawTexture(r, blanco, ScaleMode.StretchToFill, true, 0, new Color(0.35f, 0.1f, 0.5f, 0.96f), 0, 16);
        Txt(new Rect(r.x, r.y + 12, r.width, 30), dj ? "<b>CABINA DEL DJ</b>  ·  tú mandas el ambiente" : "<b>ROCOLA</b>  ·  $0, la casa invita", 20, TextAnchor.MiddleCenter);
        // Botón de salir siempre a la vista (en el celular no hay ESC ni ESPACIO)
        // En la esquina, fuera del título
        var salir = new Rect(r.xMax - 26, r.y - 14, 40, 40);
        GUI.DrawTexture(salir, blanco, ScaleMode.StretchToFill, true, 0, salir.Contains(Event.current.mousePosition) ? new Color(1f, 0.35f, 0.4f) : new Color(0.85f, 0.15f, 0.3f), 0, 20);
        Txt(salir, "<b>×</b>", 24, TextAnchor.MiddleCenter);
        if (Estilo.Clic(salir)) { Cerrar(); return; }
        if (dj)
        {
            // Las luces del comedor
            string[] luces = { "Z  Normales", "X  Románticas", "C  De fiesta" };
            int actual = Mundo.I.Estado.luces;
            float y0 = r.y + 54 + Mundo.Generos.Length * 52 + 8;
            Txt(new Rect(r.x + 24, y0, r.width - 48, 24), actual == 3 ? "<b>¡Se fue la luz!</b> Que alguien suba los fusibles (pasillo de los baños)" : "<b>Luces del comedor</b>", 14, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.4f));
            float bw = (r.width - 48 - 16) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(r.x + 24 + i * (bw + 8), y0 + 30, bw, 44);
                bool sel = actual == i, encima = b.Contains(Event.current.mousePosition);
                GUI.DrawTexture(b, blanco, ScaleMode.StretchToFill, true, 0, sel ? new Color(1f, 0.45f, 0.7f) : encima ? new Color(1f, 0.85f, 0.3f) : new Color(1, 1, 1, 0.15f), 0, 10);
                Txt(b, luces[i], 15, TextAnchor.MiddleCenter, encima && !sel ? Color.black : Color.white);
                if (Estilo.Clic(b)) Luz(i);
            }
            // La tornamesa
            float y1 = y0 + 84;
            Txt(new Rect(r.x + 24, y1, r.width - 48, 24), "<b>Tornamesa</b>", 14, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.4f));
            string[] tb = { "Q  ◀ Disco", "R  ¡Rayar!", "E  Disco ▶" };
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(r.x + 24 + i * (bw + 8), y1 + 30, bw, 44);
                bool encima = b.Contains(Event.current.mousePosition);
                GUI.DrawTexture(b, blanco, ScaleMode.StretchToFill, true, 0, encima ? new Color(1f, 0.85f, 0.3f) : i == 1 ? new Color(0.9f, 0.2f, 0.5f) : new Color(1, 1, 1, 0.15f), 0, 10);
                Txt(b, tb[i], 15, TextAnchor.MiddleCenter, encima ? Color.black : Color.white);
                if (Estilo.Clic(b)) { if (i == 1) Rayar(); else CambiarDisco(i == 0 ? -1 : 1); }
            }
        }
        for (int i = 0; i < Mundo.Generos.Length; i++)
        {
            var b = new Rect(r.x + 24, r.y + 54 + i * 52, r.width - 48, 44);
            bool encima = b.Contains(Event.current.mousePosition);
            GUI.DrawTexture(b, blanco, ScaleMode.StretchToFill, true, 0, encima ? new Color(1f, 0.85f, 0.3f) : new Color(1, 1, 1, 0.15f), 0, 10);
            Txt(b, $"<b>{i + 1}</b>   {Mundo.Generos[i]}", 17, TextAnchor.MiddleCenter, encima ? Color.black : Color.white);
            if (Estilo.Clic(b)) Elegir(i);
        }
        Txt(new Rect(r.x, r.yMax - 28, r.width, 22), dj ? (Tactil.Activo ? "Atínale a su música y al ambiente. × para salir" : "Atínale a su música y al ambiente. ESC, ESPACIO o × para salir") : (Tactil.Activo ? "Si le atinas a la música que le gusta, sube la química. × cerrar" : "Si le atinas a la música que le gusta, sube la química. ESC o × cerrar"), 12, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.7f));
    }

    void Txt(Rect r, string t, int tam, TextAnchor a, Color? c = null)
    {
        estilo.fontSize = tam; estilo.alignment = a; estilo.normal.textColor = c ?? Color.white;
        GUI.Label(r, Estilo.Glifos(t), estilo);
    }

    // ================= SINTETIZADOR =================
    AudioClip Cancion(int genero)
    {
        if (canciones.TryGetValue(genero, out var c) && c) return c;
        if (genero == 5) c = Resources.Load<AudioClip>("musica_menu");
        else c = Sintetizar(genero);
        canciones[genero] = c;
        return c;
    }

    static float Nota(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    static AudioClip Sintetizar(int g)
    {
        // tempo, compases, progresión (raíces MIDI) y tipo de acorde (0 mayor, 1 menor, 2 séptima)
        float bpm; int[] raices; int[] tipos; int compases = 8;
        switch (g)
        {
            case 0: bpm = 124; raices = new[] { 52, 59, 61, 57 }; tipos = new[] { 0, 0, 1, 0 }; break;           // rock: E B C#m A
            case 1: bpm = 92; raices = new[] { 57, 53, 60, 55 }; tipos = new[] { 1, 0, 0, 0 }; break;            // reguetón: Am F C G
            case 2: bpm = 132; raices = new[] { 50, 55, 48, 48 }; tipos = new[] { 3, 2, 4, 4 }; break;           // jazz: Dm7 G7 Cmaj7
            case 3: bpm = 104; raices = new[] { 55, 50, 55, 50 }; tipos = new[] { 0, 2, 0, 2 }; break;           // cumbia/regional: G D7
            default: bpm = 126; raices = new[] { 57, 53, 48, 55 }; tipos = new[] { 1, 0, 0, 0 }; break;          // k-pop: Am F C G
        }
        float beat = 60f / bpm;
        int total = Mathf.RoundToInt(compases * 4 * beat * Frecuencia);
        var s = new float[total];
        var rnd = new System.Random(g * 77 + 3);

        int[] Acorde(int i)
        {
            int r = raices[i % raices.Length];
            switch (tipos[i % tipos.Length])
            {
                case 1: return new[] { r, r + 3, r + 7 };
                case 2: return new[] { r, r + 4, r + 7, r + 10 };
                case 3: return new[] { r, r + 3, r + 7, r + 10 };
                case 4: return new[] { r, r + 4, r + 7, r + 11 };
                default: return new[] { r, r + 4, r + 7 };
            }
        }

        void Agregar(float t0, float dur, System.Func<float, float> onda, float vol, float ataque = 0.005f, float caida = 4f)
        {
            int a = Mathf.RoundToInt(t0 * Frecuencia), n = Mathf.RoundToInt(dur * Frecuencia);
            for (int i = 0; i < n; i++)
            {
                int k = (a + i) % total;   // da la vuelta: el loop no tiene corte
                float t = i / (float)Frecuencia;
                float env = Mathf.Min(1f, t / ataque) * Mathf.Exp(-t * caida);
                s[k] += onda(t) * env * vol;
            }
        }
        float Seno(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t);
        float Cuadrada(float f, float t) => Mathf.Sign(Seno(f, t)) * 0.6f;
        float Sierra(float f, float t) => 2f * (t * f - Mathf.Floor(t * f + 0.5f));
        float Ruido() => (float)rnd.NextDouble() * 2 - 1;

        void Bombo(float t0) => Agregar(t0, 0.3f, t => Seno(Mathf.Lerp(120, 45, Mathf.Min(1, t * 12)), t), 0.9f, 0.001f, 12f);
        void Tarola(float t0, float v = 0.45f) => Agregar(t0, 0.2f, t => Ruido() * 0.8f + Seno(190, t) * 0.4f, v, 0.001f, 18f);
        void Platillo(float t0, float v = 0.12f) => Agregar(t0, 0.08f, t => Ruido(), v, 0.001f, 45f);

        int compasesTotal = compases;
        for (int c = 0; c < compasesTotal; c++)
        {
            float t0 = c * 4 * beat;
            var acorde = Acorde(c);
            int raiz = acorde[0];
            switch (g)
            {
                case 0: // rock
                    for (int b = 0; b < 4; b++)
                    {
                        if (b % 2 == 0) Bombo(t0 + b * beat); else Tarola(t0 + b * beat);
                        Platillo(t0 + b * beat); Platillo(t0 + (b + 0.5f) * beat, 0.08f);
                    }
                    for (int o = 0; o < 8; o++) Agregar(t0 + o * beat / 2, beat / 2, t => Cuadrada(Nota(raiz - 12), t), 0.22f, 0.003f, 6f);
                    foreach (var n in new[] { raiz, raiz + 7, raiz + 12 })
                        Agregar(t0, 4 * beat, t => Mathf.Clamp(Sierra(Nota(n), t) * 3f, -1, 1), 0.06f, 0.01f, 0.6f);
                    break;
                case 1: // reguetón (dembow)
                    for (int b = 0; b < 4; b++) Bombo(t0 + b * beat);
                    foreach (var x in new[] { 0.75f, 1.5f, 2.75f, 3.5f }) Tarola(t0 + x * beat, 0.35f);
                    for (int b = 0; b < 8; b++) Platillo(t0 + b * beat / 2, 0.07f);
                    Agregar(t0, 4 * beat, t => Seno(Nota(raiz - 24), t), 0.35f, 0.01f, 0.4f);
                    for (int o = 0; o < 8; o++)
                    {
                        int n = acorde[o % acorde.Length] + 12;
                        Agregar(t0 + o * beat / 2, beat / 2, t => Cuadrada(Nota(n), t) * 0.5f + Seno(Nota(n), t) * 0.5f, 0.07f, 0.002f, 9f);
                    }
                    break;
                case 2: // jazz (swing)
                    for (int b = 0; b < 4; b++)
                    {
                        Platillo(t0 + b * beat, 0.1f); Platillo(t0 + (b + 0.66f) * beat, 0.06f);
                        int nb = acorde[b % acorde.Length] - 12 - (b == 3 ? 1 : 0);
                        Agregar(t0 + b * beat, beat, t => Seno(Nota(nb), t) + 0.3f * Seno(Nota(nb) * 2, t), 0.28f, 0.01f, 3f);
                    }
                    foreach (var x in new[] { 0.66f, 2.66f })
                        foreach (var n in acorde) Agregar(t0 + x * beat, beat, t => Seno(Nota(n + 12), t) * Mathf.Exp(-t * 2), 0.07f, 0.005f, 3f);
                    break;
                case 3: // cumbia / regional
                    for (int b = 0; b < 4; b++)
                    {
                        if (b % 2 == 0) Bombo(t0 + b * beat);
                        Agregar(t0 + (b + 0.5f) * beat, 0.12f, t => Ruido() * Mathf.Abs(Seno(60, t)), 0.25f, 0.002f, 20f);   // güiro
                        int nb = b % 2 == 0 ? raiz - 12 : raiz - 5;
                        Agregar(t0 + b * beat, beat * 0.9f, t => Seno(Nota(nb), t), 0.35f, 0.01f, 3f);
                    }
                    for (int o = 0; o < 8; o++)
                    {
                        int n = acorde[(o * 2) % acorde.Length] + 12;
                        Agregar(t0 + o * beat / 2, beat / 2, t => Sierra(Nota(n) * (1 + 0.006f * Seno(6, t)), t), 0.06f, 0.01f, 3f);   // acordeón
                    }
                    break;
                default: // k-pop
                    for (int b = 0; b < 4; b++)
                    {
                        Bombo(t0 + b * beat);
                        if (b % 2 == 1) Tarola(t0 + b * beat, 0.4f);
                        Platillo(t0 + (b + 0.5f) * beat, 0.1f);
                    }
                    for (int o = 0; o < 16; o++)
                    {
                        int n = acorde[o % acorde.Length] + 12 + (o % 4 == 3 ? 12 : 0);
                        Agregar(t0 + o * beat / 4, beat / 4, t => Cuadrada(Nota(n), t), 0.06f, 0.002f, 10f);
                    }
                    Agregar(t0, 4 * beat, t => Sierra(Nota(raiz - 12), t), 0.14f, 0.01f, 0.5f);
                    break;
            }
        }

        float max = 0.01f;
        foreach (var x in s) max = Mathf.Max(max, Mathf.Abs(x));
        for (int i = 0; i < total; i++) s[i] = s[i] / max * 0.8f;
        var clip = AudioClip.Create("Rocola " + Mundo.Generos[g], total, 1, Frecuencia, false);
        clip.SetData(s, 0);
        return clip;
    }
}
