// Permisos que Unity no pone solo:
//  - Android: CHANGE_WIFI_MULTICAST_STATE, para que el teléfono oiga los avisos de la sala en el WiFi.
//  - iPhone: el texto de "red local" (iOS pregunta antes de dejar hablar con otros aparatos del WiFi).
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

#if UNITY_ANDROID
public class PermisosAndroid : UnityEditor.Android.IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 0;
    public void OnPostGenerateGradleAndroidProject(string ruta)
    {
        string manifiesto = System.IO.Path.Combine(ruta, "src/main/AndroidManifest.xml");
        if (!System.IO.File.Exists(manifiesto)) { Debug.LogWarning("WINGMEN: no encontré " + manifiesto); return; }
        string x = System.IO.File.ReadAllText(manifiesto);
        foreach (var p in new[] { "android.permission.CHANGE_WIFI_MULTICAST_STATE", "android.permission.ACCESS_WIFI_STATE", "android.permission.ACCESS_NETWORK_STATE" })
        {
            if (x.Contains(p)) continue;
            int i = x.IndexOf("<application");
            if (i < 0) continue;
            x = x.Insert(i, $"<uses-permission android:name=\"{p}\" />\n  ");
        }
        System.IO.File.WriteAllText(manifiesto, x);
        Debug.Log("WINGMEN: permisos de WiFi agregados al manifiesto de Android");
    }
}
#endif

#if UNITY_IOS
public class PermisosIOS : IPostprocessBuildWithReport
{
    public int callbackOrder => 0;
    public void OnPostprocessBuild(BuildReport reporte)
    {
        if (reporte.summary.platform != BuildTarget.iOS) return;
        string plist = System.IO.Path.Combine(reporte.summary.outputPath, "Info.plist");
        var doc = new UnityEditor.iOS.Xcode.PlistDocument();
        doc.ReadFromFile(plist);
        doc.root.SetString("NSLocalNetworkUsageDescription", "Para encontrar la sala de tus amigos en el mismo WiFi.");
        doc.WriteToFile(plist);
        Debug.Log("WINGMEN: permiso de red local agregado al Info.plist");
    }
}
#endif
