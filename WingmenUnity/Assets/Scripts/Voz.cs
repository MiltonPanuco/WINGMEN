// Servicios en línea de Unity: inicio de sesión anónimo (para Relay y Vivox) y chat de voz con Vivox.
// El Galán y el Wingman entran a un canal de voz con el nombre de la sala. Es voz "de audífono":
// se oyen igual estén donde estén. V silencia o activa tu micrófono.
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine;

public static class Servicios
{
    static Task<bool> inicio;

    // Se puede llamar varias veces: solo inicia la primera.
    public static Task<bool> Iniciar() => inicio ??= IniciarInterno();

    public static string Error { get; private set; } = "";

    static async Task<bool> IniciarInterno()
    {
        try
        {
            // Un perfil distinto por cada copia del juego, para poder probar dos en la misma PC
            // sin que compartan la misma cuenta anónima.
            string perfil = "j" + System.Guid.NewGuid().ToString("N").Substring(0, 12);
            await UnityServices.InitializeAsync(new InitializationOptions().SetProfile(perfil));
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log("WINGMEN-SERVICIOS: sesión iniciada " + AuthenticationService.Instance.PlayerId);
            return true;
        }
        catch (System.Exception e)
        {
            Error = "No se pudo conectar con los servicios de Unity. ¿El proyecto está vinculado a Unity Cloud?";
            Debug.LogWarning("WINGMEN-SERVICIOS: " + e);
            inicio = null; // permitir reintentar
            return false;
        }
    }
}

public class Voz : MonoBehaviour
{
    public static Voz I;

    public enum Estado { Apagada, Conectando, Lista, Error }
    public Estado EstadoActual { get; private set; } = Estado.Apagada;
    public bool Silenciado { get; private set; }

    string canal;
    readonly List<VivoxParticipant> participantes = new List<VivoxParticipant>();

    void Awake() { I = this; }

    public async void Entrar(string sala, string nombre)
    {
        if (EstadoActual == Estado.Conectando || EstadoActual == Estado.Lista) return;
        EstadoActual = Estado.Conectando;
        try
        {
            if (!await Servicios.Iniciar()) { EstadoActual = Estado.Error; return; }
            await VivoxService.Instance.InitializeAsync();
            if (!VivoxService.Instance.IsLoggedIn)
                await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = nombre });
            VivoxService.Instance.ParticipantAddedToChannel += AlEntrar;
            VivoxService.Instance.ParticipantRemovedFromChannel += AlSalir;
            canal = "wingmen_" + Limpiar(sala);
            await VivoxService.Instance.JoinGroupChannelAsync(canal, ChatCapability.AudioOnly);
            EstadoActual = Estado.Lista;
            Debug.Log("WINGMEN-VOZ: en el canal " + canal);
        }
        catch (System.Exception e)
        {
            EstadoActual = Estado.Error;
            Debug.LogWarning("WINGMEN-VOZ: no se pudo entrar al chat de voz: " + e);
        }
    }

    static string Limpiar(string s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in s) if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    void AlEntrar(VivoxParticipant p) { participantes.Add(p); }
    void AlSalir(VivoxParticipant p) { participantes.Remove(p); }

    public void AlternarMicro()
    {
        if (EstadoActual != Estado.Lista) return;
        Silenciado = !Silenciado;
        if (Silenciado) VivoxService.Instance.MuteInputDevice();
        else VivoxService.Instance.UnmuteInputDevice();
    }

    void Update()
    {
        bool escribiendo = Red.I && Red.I.van && Red.I.van.Escribiendo;
        if (!escribiendo && Input.GetKeyDown(KeyCode.V)) AlternarMicro();
    }

    async void OnApplicationQuit()
    {
        if (EstadoActual != Estado.Lista) return;
        try { await VivoxService.Instance.LeaveAllChannelsAsync(); } catch { }
    }

    // Recuadro chico abajo a la izquierda: micrófono y quién está hablando.
    Texture2D blanco;
    GUIStyle estilo;

    void OnGUI()
    {
        if (EstadoActual == Estado.Apagada) return;
        GUI.depth = -5;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13, alignment = TextAnchor.MiddleLeft };

        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float H = 720;

        string txt;
        switch (EstadoActual)
        {
            case Estado.Conectando: txt = "<color=#FFD24C>Voz: conectando...</color>"; break;
            case Estado.Error: txt = "<color=#FF8080>Voz no disponible</color> <size=11>(usen Discord)</size>"; break;
            default:
                txt = Silenciado ? "<color=#FF8080>Micrófono apagado</color> <size=11>[V]</size>"
                                 : "<color=#7CFC00>Micrófono abierto</color> <size=11>[V silenciar]</size>";
                foreach (var p in participantes)
                    if (p.SpeechDetected)
                        txt += $"\n<color=#7FD4FF>» {(p.IsSelf ? "Tú" : p.DisplayName)}</color>";
                break;
        }
        int lineas = txt.Split('\n').Length;
        // En la Van va arriba de los botones de señales; en el restaurante, arriba de la barra de controles.
        float fondo = Red.I && Red.I.Modo == ModoJuego.Wingman ? H - 112 : H - 34;
        float alto = 8 + 20 * lineas;
        var r = new Rect(10, fondo - alto, 230, alto);
        GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(r, blanco); GUI.color = Color.white;
        GUI.Label(new Rect(r.x + 8, r.y, r.width - 8, r.height), txt, estilo);
    }
}
