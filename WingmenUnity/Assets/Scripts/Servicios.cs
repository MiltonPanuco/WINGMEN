// Servicios en línea de Unity: inicio de sesión anónimo (para Relay).
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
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
