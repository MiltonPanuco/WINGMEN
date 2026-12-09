// Para reportar errores sin internet: copia el registro del juego (Player.log) al escritorio,
// quitándole cualquier cosa que parezca una clave, y abre la carpeta para que el jugador decida qué hacer con él.
using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

public static class Registro
{
    public static string CopiarAlEscritorio(string carpeta = null, bool abrir = true)
    {
        try
        {
            string origen = Application.consoleLogPath;
            if (string.IsNullOrEmpty(origen) || !File.Exists(origen)) return "No encontré el registro (en el editor de Unity no hay).";
            string texto;
            using (var fs = new FileStream(origen, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var sr = new StreamReader(fs)) texto = sr.ReadToEnd();
            texto = Limpiar(texto);
            string encabezado = $"Flores y Plomería {Red.Version} · {SystemInfo.operatingSystem} · {SystemInfo.graphicsDeviceName} · {DateTime.Now:yyyy-MM-dd HH:mm}\n\n";
            string escritorio = carpeta ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string destino = Path.Combine(escritorio, $"FloresYPlomeria-registro-{DateTime.Now:yyyyMMdd-HHmm}.txt");
            File.WriteAllText(destino, encabezado + texto);
            if (abrir) try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + destino + "\""); } catch { }
            Debug.Log("WINGMEN-REGISTRO: copiado a " + destino);
            return "Listo: quedó en tu escritorio como " + Path.GetFileName(destino) + ".";
        }
        catch (Exception e) { return "No se pudo copiar: " + e.Message; }
    }

    // Claves de API, tokens y la ruta de tu usuario de Windows no van en el reporte
    public static string Limpiar(string t)
    {
        t = Regex.Replace(t, @"sk-ant-[A-Za-z0-9_\-]+", "sk-ant-[QUITADA]");
        t = Regex.Replace(t, @"(?i)(x-api-key|authorization|api_key|apikey)\s*[:=]\s*\S+", "$1: [QUITADA]");
        string usuario = Environment.UserName;
        if (!string.IsNullOrEmpty(usuario) && usuario.Length > 1) t = t.Replace("\\" + usuario + "\\", "\\[usuario]\\").Replace("/" + usuario + "/", "/[usuario]/");
        return t;
    }

    public static void AbrirLicencias()
    {
        string ruta = Path.Combine(Application.streamingAssetsPath, "LICENCIAS.txt");
        try { if (File.Exists(ruta)) System.Diagnostics.Process.Start("notepad.exe", "\"" + ruta + "\""); } catch { }
    }
}
