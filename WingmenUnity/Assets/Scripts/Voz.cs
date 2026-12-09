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
    void OnDestroy() { Config.MicroCambiado -= Reabrir; }

    // Cambiaron el micrófono en Configuración: se cierra el actual y se abre el nuevo
    void Reabrir()
    {
        if (EstadoActual != Estado.Lista) return;
        Microphone.End(dispositivo);
        dispositivo = Config.Microfono;
        micro = Microphone.Start(dispositivo, true, 2, Frecuencia);
        leido = 0;
        Debug.Log("WINGMEN-VOZ: micrófono " + dispositivo);
    }

    // Cada cuadro de 20 ms del micrófono (el reconocedor de voz del Galán lo escucha de aquí)
    public static event System.Action<float[], bool> AlCuadro;

    // Se llama al entrar a una partida en red (el nombre de la sala ya no importa).
    public void Entrar(string sala, string nombre)
    {
        if (EstadoActual == Estado.Lista) return;
        if (Microphone.devices.Length == 0) { EstadoActual = Estado.SinMicro; Debug.LogWarning("WINGMEN-VOZ: no hay micrófono"); return; }
        dispositivo = Config.Microfono;
        micro = Microphone.Start(dispositivo, true, 2, Frecuencia);
        leido = 0;
        EstadoActual = Estado.Lista;
        Debug.Log("WINGMEN-VOZ: micrófono " + dispositivo);
    }

    public void AlternarMicro()
    {
        Silenciado = !Silenciado;
        Sonidos.I?.Pop();
    }

    void Update()
    {
        bool escribiendo = (Red.I && Red.I.van && Red.I.van.Escribiendo) || CitaManager.GalanEscribiendo;
        if (!escribiendo && !PanelConfig.Abierto && Input.GetKeyDown(KeyCode.V)) AlternarMicro();

        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsListening)
        {
            registrado = null;
            if (altavoces.Count > 0) { foreach (var a in altavoces.Values) if (a) Destroy(a.gameObject); altavoces.Clear(); }
            return;
        }
        if (nm != registrado)
        {
            registrado = nm;
            nm.CustomMessagingManager.RegisterNamedMessageHandler("habla", AlRecibir);
        }
        if (EstadoActual == Estado.Lista) Grabar(nm);
    }

    // ================= GRABAR Y MANDAR =================
    void Grabar(NetworkManager nm)
    {
        int pos = Microphone.GetPosition(dispositivo);
        int largo = micro.samples;
        int disponibles = (pos - leido + largo) % largo;
        while (disponibles >= Cuadro)
        {
            Leer(leido, largo);
            leido = (leido + Cuadro) % largo;
            disponibles -= Cuadro;

            float suma = 0;
            for (int i = 0; i < Cuadro; i++) suma += cuadro[i] * cuadro[i];
            float rms = Mathf.Sqrt(suma / Cuadro);
            Nivel = Mathf.Lerp(Nivel, rms, 0.3f);
            AlCuadro?.Invoke(cuadro, Silenciado);
            if (rms > Umbral) hablandoHasta = Time.time + 0.35f;
            if (!Hablando) continue;

            var datos = new byte[Cuadro];
            for (int i = 0; i < Cuadro; i++) datos[i] = MuLaw.Codificar(cuadro[i] * 1.6f);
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
        if (EstadoActual == Estado.Apagada || CitaManager.PintaMicro || CitaManager.EnPeriodico) return;
        GUI.depth = -5;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13, alignment = TextAnchor.MiddleLeft };
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float H = 720, W = Screen.width / escala;

        string txt;
        if (EstadoActual == Estado.SinMicro) txt = "<color=#FF8080>No hay micrófono</color> <size=11>(solo escuchas)</size>";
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
        var r = arriba ? new Rect(W / 2 + 130, 6, 250, alto) : galan ? new Rect(20, 240, 280, alto) : new Rect(16, 16, 250, alto);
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
