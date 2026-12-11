// Chat de voz propio, por la misma conexión del juego (no necesita Unity Cloud ni Vivox).
// Se graba el micrófono, se manda cuando hablas (detector de voz) y cada quien lo oye:
//   · Por cercanía: la voz sale del muñeco de quien habla (audio 3D), más bajito entre más lejos.
//   · Por radio: el Galán oye al Wingman en su audífono cuando el Wingman está en la consola.
//   · Por el micrófono de la mesa: en la Van se oye al Galán (y a quien esté junto a la mesa).
// La radio y el micrófono dependen de la señal de la Van: si se va lejos se oyen más bajito, con
// estática, y si se va muy lejos se pierde la conexión. V apaga o prende tu micrófono.
// Ojo: si alguien del equipo habla muy cerca de Ella, ¡ella lo oye!
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class Voz : MonoBehaviour
{
    public static Voz I;

    public enum Estado { Apagada, Lista, SinMicro }
    public Estado EstadoActual { get; private set; } = Estado.Apagada;
    public bool Silenciado { get; private set; }
    public bool Hablando => Time.time < hablandoHasta && !Silenciado;
    public float Nivel { get; private set; }

    public const int Frecuencia = 16000, Cuadro = 320;   // 20 ms por paquete
    const float Umbral = 0.012f;

    AudioClip micro; string dispositivo; int leido;
    readonly float[] cuadro = new float[Cuadro];
    float hablandoHasta;
    NetworkManager registrado;
    readonly Dictionary<ulong, Altavoz> altavoces = new Dictionary<ulong, Altavoz>();

    void Awake() { I = this; Config.MicroCambiado += Reabrir; }
    System.Collections.IEnumerator Start()
    {
        // Android e iPhone piden permiso para usar el micrófono; se abre cuando el jugador dice que sí
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            float hasta = Time.realtimeSinceStartup + 30f;
            while (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone) && Time.realtimeSinceStartup < hasta)
                yield return new WaitForSecondsRealtime(0.5f);
        }
#elif UNITY_IOS && !UNITY_EDITOR
        if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
#endif
        Abrir();
        yield break;
    }
    void OnDestroy() { Config.MicroCambiado -= Reabrir; if (micro != null) Microphone.End(dispositivo); }

    // El micrófono se abre siempre (también jugando solo y en el menú, para probarlo en F1).
    // Mandar la voz por la red es aparte: eso empieza con Entrar().
    public bool MicAbierto => micro != null;
    public string Problema { get; private set; }   // por qué no se oye nada (para mostrarlo en F1)
    float sinAvanzar, soloCeros, ultimaRevision; int ultimaPos = -1;

    void Abrir()
    {
        if (micro != null) Microphone.End(dispositivo);
        micro = null; Problema = null; sinAvanzar = soloCeros = 0; ultimaPos = -1;
        if (!Config.HayMicro) { Problema = Application.isMobilePlatform ? "El juego no tiene permiso de usar el micrófono (revísalo en los ajustes del teléfono)." : "Windows no ve ningún micrófono conectado."; Debug.LogWarning("WINGMEN-VOZ: no hay micrófono"); return; }
        dispositivo = Config.Microfono;
        micro = Microphone.Start(dispositivo, true, 2, Frecuencia);
        leido = 0;
        if (micro == null) Problema = "No se pudo abrir el micrófono. Prueba con otro en F1.";
        Debug.Log("WINGMEN-VOZ: micrófono " + (dispositivo ?? "predeterminado") + " · dispositivos: " + string.Join(" | ", Microphone.devices));
    }

    // Cambiaron el micrófono en Configuración: se cierra el actual y se abre el nuevo
    void Reabrir() => Abrir();

    // Detecta los dos fallos típicos: el micro no avanza (otro programa lo tiene o se desconectó)
    // o solo manda silencio exacto (Windows bloquea el micrófono a las apps de escritorio).
    void Revisar(float rmsCrudo)
    {
        if (rmsCrudo < 1e-6f) soloCeros += Time.unscaledDeltaTime; else { soloCeros = 0; if (Problema != null && Problema.StartsWith("Solo llega")) Problema = null; }
        if (soloCeros > 4f)
            Problema = "Solo llega silencio. Revisa en Windows: Configuración › Privacidad › Micrófono › " +
                       "\"Permitir que las apps de escritorio accedan\", que no esté silenciado, o elige otro micrófono aquí.";
    }

    public void Reintentar() => Abrir();

    // Cada cuadro de 20 ms del micrófono (el reconocedor de voz del Galán lo escucha de aquí)
    public static event System.Action<float[], bool> AlCuadro;

    // Se llama al entrar a una partida en red (el nombre de la sala ya no importa).
    public void Entrar(string sala, string nombre)
    {
        if (EstadoActual == Estado.Lista) return;
        if (micro == null) Abrir();
        if (micro == null) { EstadoActual = Estado.SinMicro; return; }
        EstadoActual = Estado.Lista;
    }

    public void AlternarMicro()
    {
        Silenciado = !Silenciado;
        Sonidos.I?.Pop();
    }

    void Update()
    {
        bool escribiendo = (Red.I && Red.I.van && Red.I.van.Escribiendo) || CitaManager.GalanEscribiendo;
        if (!escribiendo && !PanelConfig.Abierto && (Teclas.Abajo(KeyCode.V) || Mando.Boton(Mando.B.Arriba) && !(Red.I && Red.I.cita && Red.I.cita.EnCita))) AlternarMicro();

        var nm = NetworkManager.Singleton;
        bool enRed = nm != null && nm.IsListening;
        if (!enRed)
        {
            registrado = null;
            if (altavoces.Count > 0) { foreach (var a in altavoces.Values) if (a) Destroy(a.gameObject); altavoces.Clear(); }
        }
        else if (nm != registrado)
        {
            registrado = nm;
            nm.CustomMessagingManager.RegisterNamedMessageHandler("habla", AlRecibir);
        }
        if (micro != null) Grabar(enRed && EstadoActual == Estado.Lista ? nm : null);
    }

    // ================= GRABAR Y MANDAR =================
    void Grabar(NetworkManager nm)
    {
        int pos = Microphone.GetPosition(dispositivo);
        int largo = micro.samples;
        // ¿El micro avanza? Si en 2 s no se mueve, algo lo tiene agarrado
        if (pos == ultimaPos) { sinAvanzar += Time.unscaledDeltaTime; if (sinAvanzar > 2f) Problema = "El micrófono no responde: puede que otro programa (Discord, Zoom…) lo tenga ocupado o se desconectó. Elige otro o toca Reintentar."; }
        else { sinAvanzar = 0; if (Problema != null && Problema.StartsWith("El micrófono no responde")) Problema = null; }
        ultimaPos = pos;
        int disponibles = (pos - leido + largo) % largo;
        while (disponibles >= Cuadro)
        {
            Leer(leido, largo);
            leido = (leido + Cuadro) % largo;
            disponibles -= Cuadro;

            float suma = 0, g = Config.GananciaMicro;
            for (int i = 0; i < Cuadro; i++) { suma += cuadro[i] * cuadro[i]; cuadro[i] = Mathf.Clamp(cuadro[i] * g, -1f, 1f); }
            float crudo = Mathf.Sqrt(suma / Cuadro), rms = crudo * g;
            Revisar(crudo);
            Nivel = Mathf.Lerp(Nivel, rms, 0.3f);
            AlCuadro?.Invoke(cuadro, Silenciado);
            if (rms > Umbral) hablandoHasta = Time.time + 0.35f;
            if (!Hablando || nm == null) continue;

            var datos = new byte[Cuadro];
            for (int i = 0; i < Cuadro; i++) datos[i] = MuLaw.Codificar(cuadro[i] * 1.1f);
            if (nm.IsServer) Reenviar(nm, nm.LocalClientId, datos, ulong.MaxValue);
            else Mandar(nm, NetworkManager.ServerClientId, ulong.MaxValue, datos);
        }
    }

    void Leer(int desde, int largo)
    {
        if (desde + Cuadro <= largo) { micro.GetData(cuadro, desde); return; }
        int a = largo - desde;
        var p1 = new float[a]; var p2 = new float[Cuadro - a];
        micro.GetData(p1, desde); micro.GetData(p2, 0);
        System.Array.Copy(p1, 0, cuadro, 0, a);
        System.Array.Copy(p2, 0, cuadro, a, Cuadro - a);
    }

    static void Mandar(NetworkManager nm, ulong a, ulong origen, byte[] datos)
    {
        using (var w = new FastBufferWriter(Cuadro + 32, Allocator.Temp))
        {
            w.WriteValueSafe(origen);
            w.WriteValueSafe(datos);
            nm.CustomMessagingManager.SendNamedMessage("habla", a, w, NetworkDelivery.Unreliable);
        }
    }

    // Host: lo oye él (si no es suyo) y se lo pasa a los demás.
    void Reenviar(NetworkManager nm, ulong origen, byte[] datos, ulong noA)
    {
        foreach (var id in nm.ConnectedClientsIds)
            if (id != nm.LocalClientId && id != origen && id != noA) Mandar(nm, id, origen, datos);
        if (origen != nm.LocalClientId) Reproducir(origen, datos);
    }

    void AlRecibir(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out ulong origen);
        r.ReadValueSafe(out byte[] datos);
        var nm = NetworkManager.Singleton;
        if (nm.IsServer) Reenviar(nm, quien, datos, quien);
        else Reproducir(origen, datos);
    }

    void Reproducir(ulong origen, byte[] datos)
    {
        if (!altavoces.TryGetValue(origen, out var a) || !a)
        {
            a = new GameObject("Voz de " + origen).AddComponent<Altavoz>();
            a.transform.SetParent(transform, false);
            a.Iniciar(origen);
            altavoces[origen] = a;
        }
        a.Meter(datos);
    }

    // ================= INTERFAZ =================
    Texture2D blanco;
    GUIStyle estilo;

    void OnGUI()
    {
        if (EstadoActual == Estado.Apagada || CitaManager.PintaMicro || CitaManager.EnPeriodico || (Red.I && Red.I.EnSala)) return;
        GUI.depth = -5;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13, alignment = TextAnchor.MiddleLeft };
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float H = 720, W = Screen.width / escala;

        // Lo normal: el icono del micrófono abajo a la izquierda (sin letreros), y a su lado quién del equipo está hablando
        bool enEstacion = Red.I && ((Red.I.van && Red.I.van.EnConsola) || (Laptop.I && Laptop.I.Sentado));
        bool eligiendo = Red.I && Red.I.cita && Red.I.cita.Eligiendo;
        if (!enEstacion && !eligiendo)
        {
            var ic = Estilo.Microfono(46, H - 46, Nivel * 12f, Silenciado, EstadoActual == Estado.SinMicro || Problema != null);
            if (Tactil.Activo) Tactil.Zona(ic, "V");
            float xs = ic.xMax + 10;
            foreach (var a in altavoces.Values)
                if (a && a.Sonando) xs += Estilo.Etiqueta(xs, H - 58, "» " + a.Nombre, Estilo.Turquesa, Color.white, 12) + 6;
            return;
        }
        string txt;
        if (EstadoActual == Estado.SinMicro) txt = "<color=#FF8080>No hay micrófono</color> <size=11>(solo escuchas · F1)</size>";
        else if (Problema != null) txt = "<color=#FF8080>Micrófono sin señal</color> <size=11>[F1 para revisarlo]</size>";
        else if (Silenciado) txt = "<color=#FF8080>Micrófono apagado</color> <size=11>[V]</size>";
        else txt = (Hablando ? "<color=#7CFC00>● Hablando</color>" : "<color=#9AD99A>Micrófono abierto</color>") + " <size=11>[V silenciar]</size>";
        foreach (var a in altavoces.Values)
            if (a && a.Sonando) txt += $"\n<color=#7FD4FF>» {a.Nombre}</color>";
        int lineas = txt.Split('\n').Length;
        // En la consola o la laptop va arriba (abajo están los botones); caminando, arriba de la barra de controles.
        bool arriba = Red.I && ((Red.I.van && Red.I.van.EnConsola) || (Laptop.I && Laptop.I.Sentado));
        float fondo = Red.I && Red.I.Modo == ModoJuego.Wingman ? H - 64 : H - 34;
        float alto = 10 + 20 * lineas;
        // El Galán tiene la tarjeta de la cita arriba a la izquierda: su micrófono va debajo
        bool galan = Red.I && (Red.I.Modo == ModoJuego.Galan || Red.I.Modo == ModoJuego.Solo);
        bool pizarra = galan && Red.I.cita && Red.I.cita.Eligiendo;   // eligiendo cita: abajo a la derecha, sin tapar fotos
        var r = arriba ? new Rect(W / 2 + 130, 6, 250, alto) : pizarra ? new Rect(W - 330, H - 72 - alto, 310, alto) : galan ? new Rect(20, 240, 280, alto) : new Rect(16, 16, 250, alto);
        Estilo.Tarjeta(r, Silenciado ? new Color(.95f, .8f, .8f) : Estilo.Crema, 12, 4, 2);
        Estilo.Rect(new Rect(r.x + 8, r.y + 7, 12, 12), Silenciado || EstadoActual == Estado.SinMicro ? Estilo.Rojo : Hablando ? Estilo.Verde : new Color(.6f, .6f, .6f), 6);
        if (!Silenciado && EstadoActual == Estado.Lista)
            Estilo.Rect(new Rect(r.x + 8, r.yMax - 6, (r.width - 16) * Mathf.Clamp01(Nivel * 12f), 3), Estilo.Verde, 1);
        txt = txt.Replace("#FF8080", "#B0182E").Replace("#7CFC00", "#2E7D32").Replace("#9AD99A", "#1E1016").Replace("#7FD4FF", "#0F6E66");
        estilo.normal.textColor = Estilo.Tinta; estilo.font = Estilo.Titulo; estilo.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(r.x + 26, r.y, r.width - 30, r.height), txt, estilo);
    }
}

// La voz de un jugador en esta máquina. Decide de dónde y qué tan fuerte se oye.
public class Altavoz : MonoBehaviour
{
    public ulong Id { get; private set; }
    public bool Sonando => Time.time - ultimoPaquete < 0.3f;
    public string Nombre { get; private set; } = "Alguien";

    AudioSource fuente;
    readonly float[] anillo = new float[Voz.Frecuencia * 2];
    int escribe, lee, guardadas;
    bool listo;
    float ultimoPaquete, ruido, ellaOyendo, ellaCooldown;
    readonly object candado = new object();
    readonly System.Random azar = new System.Random();

    public void Iniciar(ulong id)
    {
        Id = id;
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.clip = AudioClip.Create("voz" + id, Voz.Frecuencia, 1, Voz.Frecuencia, true, AlLeer);
        fuente.loop = true;
        fuente.rolloffMode = AudioRolloffMode.Linear;
        fuente.minDistance = 1.5f;
        fuente.maxDistance = 16f;
        fuente.dopplerLevel = 0;
        fuente.Play();
    }

    public void Meter(byte[] datos)
    {
        ultimoPaquete = Time.time;
        lock (candado)
        {
            for (int i = 0; i < datos.Length; i++)
            {
                anillo[escribe] = MuLaw.Decodificar(datos[i]);
                escribe = (escribe + 1) % anillo.Length;
                if (guardadas < anillo.Length) guardadas++; else lee = (lee + 1) % anillo.Length;
            }
            if (!listo && guardadas >= Voz.Cuadro * 5) listo = true;   // 100 ms de colchón
        }
    }

    // Hilo de audio: saca lo que hay en el anillo (con estática si la señal es mala).
    void AlLeer(float[] salida)
    {
        lock (candado)
        {
            for (int i = 0; i < salida.Length; i++)
            {
                if (!listo || guardadas == 0) { listo = false; salida[i] = 0; continue; }
                float s = anillo[lee];
                lee = (lee + 1) % anillo.Length; guardadas--;
                if (ruido > 0) s = s * (1f - ruido * 0.5f) + ((float)azar.NextDouble() * 2f - 1f) * ruido * 0.08f;
                salida[i] = s;
            }
        }
    }

    void Update()
    {
        var red = Red.I;
        if (!red || !fuente) return;
        var yo = red.jugador.transform.position;
        var miRol = red.MiRol;
        var av = Cuerpos.I ? Cuerpos.I.Avatar(Id) : null;
        if (!av) { fuente.spatialBlend = 0; fuente.volume = 0.6f; return; }
        Nombre = Cuerpos.NombreRol(av.Rol);
        var su = av.transform.position;
        transform.position = su + Vector3.up * 1.5f;

        float senal = Mundo.I ? Mundo.I.Senal : 1f;
        bool yoEnVan = (Manejo.I && Manejo.I.Adentro(yo)) || red.van.EnConsola || (Laptop.I && Laptop.I.Sentado) || (Manejo.I && Manejo.I.Manejando);
        bool suEnMesa = Lugares.DistPlano(su, Lugares.MesaCita) < 2.6f || av.Estado == EstadoCuerpo.Cita;

        // Radio del audífono y micrófono de la mesa
        float radio = 0; string como = "";
        if (av.Rol == RolJugador.Wingman && av.Estado == EstadoCuerpo.Consola && miRol == RolJugador.Galan) { radio = senal; como = " (audífono)"; }
        else if (suEnMesa && yoEnVan && !(Manejo.I && Manejo.I.Adentro(su))) { radio = 0.85f * senal; como = " (micrófono de la mesa)"; }

        float d = Vector3.Distance(yo, su);
        float cerca = 1f - Mathf.InverseLerp(fuente.minDistance, fuente.maxDistance, d);
        if (radio > 0 && radio >= cerca)
        {
            fuente.spatialBlend = 0; fuente.volume = radio; ruido = 1f - senal;
            Nombre += senal < 1f ? como + " · señal débil" : como;
        }
        else { fuente.spatialBlend = 1; fuente.volume = 1f; ruido = 0; }

        // ¿Ella oye a alguien del equipo que habla junto a ella?
        var nm = NetworkManager.Singleton;
        if (nm && nm.IsServer && av.Rol != RolJugador.Galan && red.cita.EnCita && Sonando && red.ella)
        {
            if (Vector3.Distance(su, red.ella.cabeza.position) < 3.2f) ellaOyendo += Time.deltaTime;
            else ellaOyendo = Mathf.Max(0, ellaOyendo - Time.deltaTime);
            if (ellaOyendo > 1.5f && Time.time > ellaCooldown)
            {
                ellaOyendo = 0; ellaCooldown = Time.time + 10f;
                red.cita.Sospecha(4, $"{red.cita.Pj.nombre} oyó a alguien cuchicheando junto a la mesa");
                red.ella.Expresar(Expresion.Confundida, 2f);
            }
        }
    }
}

// Compresión sencilla de audio: 16 bits -> 8 bits (como los teléfonos).
public static class MuLaw
{
    const int Sesgo = 0x84, Tope = 32635;

    public static byte Codificar(float f)
    {
        int muestra = (int)(Mathf.Clamp(f, -1f, 1f) * 32767f);
        int signo = (muestra >> 8) & 0x80;
        if (signo != 0) muestra = -muestra;
        if (muestra > Tope) muestra = Tope;
        muestra += Sesgo;
        int exponente = 7;
        for (int mascara = 0x4000; (muestra & mascara) == 0 && exponente > 0; exponente--, mascara >>= 1) { }
        int mantisa = (muestra >> (exponente + 3)) & 0x0F;
        return (byte)~(signo | (exponente << 4) | mantisa);
    }

    public static float Decodificar(byte b)
    {
        int u = ~b & 0xFF;
        int signo = u & 0x80, exponente = (u >> 4) & 0x07, mantisa = u & 0x0F;
        int muestra = ((mantisa << 3) + Sesgo) << exponente;
        muestra -= Sesgo;
        return (signo != 0 ? -muestra : muestra) / 32768f;
    }
}
