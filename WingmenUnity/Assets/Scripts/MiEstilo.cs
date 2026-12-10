// Tu personaje: tono de piel, peinado, color de pelo, color de ropa y un accesorio, encima del look de tu rol.
// Se guarda en esta PC y viaja en tu "cuerpo" de red (2 bytes), así todos te ven igual.
// En cada opción, el 0 es "como venga el rol".
using UnityEngine;

public static class MiEstilo
{
    public static readonly Peinado[] Peinados =
        { Peinado.Plano, Peinado.Copete, Peinado.Chongo, Peinado.Largo, Peinado.Afro, Peinado.Rizos, Peinado.Bob,
          Peinado.Coletas, Peinado.Trenza, Peinado.Mohicano, Peinado.Calvo, Peinado.Gorra, Peinado.MediaCola };
    public static readonly string[] NombresPeinado =
        { "Lacio", "Copete", "Chongo", "Largo", "Afro", "Rizos", "Bob", "Coletas", "Trenza", "Mohicano", "Pelón", "Gorra", "Media cola" };
    public static readonly Color[] ColoresRopa =
    {
        new Color(0.22f, 0.32f, 0.78f), new Color(0.85f, 0.2f, 0.35f), new Color(0.2f, 0.6f, 0.4f), new Color(0.95f, 0.7f, 0.2f),
        new Color(0.55f, 0.35f, 0.85f), new Color(0.12f, 0.12f, 0.14f), new Color(0.95f, 0.94f, 0.9f), new Color(1f, 0.5f, 0.65f),
        new Color(0.2f, 0.65f, 0.75f), new Color(0.6f, 0.35f, 0.2f),
    };
    public static readonly (Accesorio a, string nombre)[] Accesorios =
    {
        (Accesorio.Ninguno, "Nada"), (Accesorio.Lentes, "Lentes"), (Accesorio.LentesSol, "Lentes oscuros"), (Accesorio.Bigote, "Bigote"),
        (Accesorio.Barba, "Barba"), (Accesorio.Arracadas, "Arracadas"), (Accesorio.Flor, "Flor"), (Accesorio.Collar, "Collar"),
    };

    const string K = "wingmen_estilo_";
    // Cada uno: 0 = el del rol; n = opción n-1
    public static int Piel { get => PlayerPrefs.GetInt(K + "piel", 0); set => Poner("piel", value, Munecos.TonosPiel.Length); }
    public static int Pelo { get => PlayerPrefs.GetInt(K + "pelo", 0); set => Poner("pelo", value, Peinados.Length); }
    public static int ColorPelo { get => PlayerPrefs.GetInt(K + "colorpelo", 0); set => Poner("colorpelo", value, Munecos.ColoresPelo.Length); }
    public static int Ropa { get => PlayerPrefs.GetInt(K + "ropa", 0); set => Poner("ropa", value, ColoresRopa.Length); }
    public static int Acc { get => PlayerPrefs.GetInt(K + "acc", 0); set => Poner("acc", value, Accesorios.Length); }

    static void Poner(string k, int v, int opciones)
    {
        int n = opciones + 1;
        v = ((v % n) + n) % n;
        PlayerPrefs.SetInt(K + k, v); PlayerPrefs.Save();
        Version++;
    }
    public static int Version { get; private set; }   // cambia cada vez que tocas algo (para redibujar)

    // 3 + 4 + 3 + 4 bits = 14 (cabe en un ushort); el bit 15 avisa que hay estilo
    public static ushort Empacado =>
        (ushort)(0x8000 | Mathf.Min(Piel, 7) | Mathf.Min(Pelo, 15) << 3 | Mathf.Min(ColorPelo, 7) << 7 | Mathf.Min(Ropa, 15) << 10);
    // El accesorio va aparte (cabe en un byte)
    public static byte AccesorioEmpacado => (byte)Acc;

    public static Look Aplicar(Look baseLook, ushort e, byte acc)
    {
        if ((e & 0x8000) == 0) return baseLook;
        var l = Looks.Copiar(baseLook);
        int piel = e & 7, pelo = (e >> 3) & 15, cPelo = (e >> 7) & 7, ropa = (e >> 10) & 15;
        if (piel > 0 && piel <= Munecos.TonosPiel.Length) l.piel = Munecos.TonosPiel[piel - 1];
        if (pelo > 0 && pelo <= Peinados.Length) l.peinado = Peinados[pelo - 1];
        if (cPelo > 0 && cPelo <= Munecos.ColoresPelo.Length) l.pelo = Munecos.ColoresPelo[cPelo - 1];
        if (ropa > 0 && ropa <= ColoresRopa.Length) l.ropa = ColoresRopa[ropa - 1];
        if (acc > 0 && acc <= Accesorios.Length)
        {
            // Se quitan los accesorios "de cara" del rol y se pone el elegido (los del oficio, como audífonos o mandil, se quedan)
            l.accesorios &= ~(Accesorio.Lentes | Accesorio.LentesSol | Accesorio.Bigote | Accesorio.Barba
                              | Accesorio.Arracadas | Accesorio.Flor | Accesorio.Collar);
            l.accesorios |= Accesorios[acc - 1].a;
        }
        return l;
    }

    public static Look Mio(Look baseLook) => Aplicar(baseLook, Empacado, AccesorioEmpacado);
}
