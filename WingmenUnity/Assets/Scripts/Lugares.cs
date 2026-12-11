// El plano del restaurante (en metros). Lo usan el constructor de la escena, los NPCs, los meseros y la red,
// así todos están de acuerdo en dónde está cada cosa.
//
//   z=16 ┌──────────────── comedor ─────────────┬──── baño M ────┬──── baño H ────┐
//        │ rocola        BARRA (bancos)          │                │                │
//        │  mesas                                ├──── pasillo ───┴────────────────┤ z=10.4 / 8
//        │  mesas                         pase ══╡            COCINA               │
//        │  mesas      MESA DE LA CITA     puerta│  isla      estufas →           │
//   z=0  └── ventana ─────────── puerta ─────────┴──────────────────────────────────┘
//        x=0                                    x=15                             x=26
//   La calle y la Van están al sur (z < 0).
using UnityEngine;

public static class Lugares
{
    // ---- Edificio ----
    public const float AnchoComedor = 15f, FondoEdificio = 16f, AnchoEdificio = 26f;
    public static readonly Rect Comedor = new Rect(0.2f, 0.2f, 14.6f, 15.6f);

    // ---- La cita ----
    public static readonly Vector3 MesaCita = new Vector3(6.6f, 0, 2.6f);
    public static readonly Vector3 SillaGalan = new Vector3(7.6f, 0, 2.6f);
    public static readonly Vector3 SillaElla = new Vector3(5.65f, 0, 2.6f);
    public static readonly Vector3 ServirCita = new Vector3(6.6f, 0, 3.6f);     // donde se para el mesero

    // ---- Mesas de los clientes (dos sillas, a los lados en x) ----
    public static readonly Vector3[] Mesas =
    {
        new Vector3(2.0f, 0, 2.8f), new Vector3(11.2f, 0, 2.8f),
        new Vector3(2.2f, 0, 6.2f), new Vector3(6.4f, 0, 6.2f), new Vector3(10.6f, 0, 6.2f),
        new Vector3(2.2f, 0, 9.6f), new Vector3(6.4f, 0, 9.6f), new Vector3(10.6f, 0, 9.6f),
        new Vector3(2.2f, 0, 12.8f), new Vector3(5.4f, 0, 12.8f),
    };
    public const float SeparacionSillas = 0.85f;

    // Pasillos por donde caminan los meseros
    public const float PasilloX = 13.5f;
    public static readonly float[] PasillosZ = { 4.5f, 7.9f, 11.2f };

    // ---- La barra ----
    public static readonly Vector3[] Bancos =
    {
        new Vector3(7.6f, 0, 13.4f), new Vector3(8.8f, 0, 13.4f), new Vector3(10.0f, 0, 13.4f),
        new Vector3(11.2f, 0, 13.4f), new Vector3(12.4f, 0, 13.4f),
    };
    public const int BancoCliente = 1;     // el cliente de la barra (NPC o jugador)
    public static readonly Vector3 Cantinero = new Vector3(10.4f, 0, 15.2f);
    public static readonly Vector3 Rocola = new Vector3(0.75f, 0, 15.2f);
    public static readonly Vector3 CabinaDJ = new Vector3(3.0f, 0.2f, 15.15f);     // donde se para el DJ: atrás de la consola, viendo al público (sobre la tarima)
    public static readonly Vector3 Fusibles = new Vector3(14.8f, 0, 12.8f);       // la caja de fusibles (pared entre comedor y baños)

    // ---- Lo que usa el Chef ----
    public static readonly Vector3 InicioChef = new Vector3(23.6f, 0, 2.6f);
    public static readonly Vector3 Refri = new Vector3(17.0f, 0, 6.6f);
    public static readonly Vector3 TablaPicar = new Vector3(20.2f, 0, 2.45f);
    public static readonly Vector3 Tarja = new Vector3(20.52f, 0, 1.3f);        // la tarja de la cocina (lavar antes de picar)

    // ---- El pase (ventana entre la cocina y el comedor) ----
    public static readonly Vector3 PaseComedor = new Vector3(14.3f, 0, 6.05f);   // el mesero recoge aquí
    public static readonly Vector3 PaseCocina = new Vector3(15.8f, 0, 6.05f);    // el cocinero deja aquí
    public static Vector3 PuntoPase(int i) => new Vector3(15f, 1.1f, 5.45f + i * 0.4f);
    public const int LugaresPase = 4;
    public static readonly Vector3[] EsperaMeseros = { new Vector3(13.9f, 0, 7.4f) };   // un solo mesero (antes eran dos parados ahí)

    // ---- Cocina ----
    public static readonly Vector3[] Estufas = { new Vector3(24.6f, 0, 2.6f), new Vector3(24.6f, 0, 4.4f), new Vector3(24.6f, 0, 6.2f) };
    public const float CocinaPasilloX = 23.3f, CocinaPasilloZ = 6.6f;
    public static readonly Vector3 Uniformes = new Vector3(15.7f, 0, 1.0f);
    public static readonly Vector3 PuertaServicio = new Vector3(15f, 0, 3.1f);

    // ---- Baños: los excusados (uno se sienta viendo hacia la puerta del cubículo, -z) ----
    public static readonly Vector3[] Inodoros =
    {
        new Vector3(16.85f, 0, 15.45f), new Vector3(18.25f, 0, 15.45f), new Vector3(19.65f, 0, 15.45f),   // damas: pegados a la pared de la derecha
        new Vector3(22.0f, 0, 15.45f), new Vector3(23.4f, 0, 15.45f),
    };
    // Lavabos (dónde te paras y dónde sale el agua), secadores, la banca del pasillo y las plantas
    public static readonly (Vector3 parado, Vector3 llave)[] Lavabos =
    {
        (new Vector3(15.95f, 0, 12.5f), new Vector3(15.3f, 1.07f, 12.5f)),
        (new Vector3(21.6f, 0, 11.3f), new Vector3(21.6f, 1.07f, 10.68f)),
    };
    public static readonly (Vector3 parado, Vector3 aparato)[] Secadores =
    {
        (new Vector3(15.85f, 0, 13.9f), new Vector3(15.2f, 1.3f, 13.9f)),
        (new Vector3(25.2f, 0, 11.2f), new Vector3(25.85f, 1.3f, 11.2f)),
    };
    public static readonly Vector3 BancaPasillo = new Vector3(20.6f, 0, 8.35f);
    public static readonly Vector3[] PlantasBano = { new Vector3(20.05f, 0, 10.85f), new Vector3(24.95f, 0, 15.55f) };

    public static int InodoroCerca(Vector3 p, float alcance = 1.2f)
    {
        for (int i = 0; i < Inodoros.Length; i++) if (DistPlano(p, Inodoros[i]) < alcance) return i;
        return -1;
    }

    // ---- Calle y Van ----
    public static readonly Vector3 VanInicio = new Vector3(5.5f, 0, -4.45f);   // estacionada en el carril de junto a la banqueta
    // El barrio: la avenida del restaurante, dos calles que bajan y la calle de atrás (una vuelta a la manzana).
    public static readonly Rect[] Calles =
    {
        // 8 m de ancho (antes 6): con la Van de 2.9 m casi no había espacio para dar vuelta
        new Rect(-23f, -9.4f, 62f, 6.6f),   // avenida (6.6 m); la banqueta del restaurante es de 2.8 m para que quepa la gente
        new Rect(-23f, -42f, 8f, 39.2f),    // calle oeste
        new Rect(31f, -42f, 8f, 39.2f),     // calle este
        new Rect(-23f, -42f, 62f, 8f),      // calle de atrás
    };
    // ¿Este punto está sobre la calle, con margen?
    public static bool EnLaCalle(Vector3 p, float margen)
    {
        foreach (var c in Calles)
            if (p.x > c.xMin + margen && p.x < c.xMax - margen && p.z > c.yMin + margen && p.z < c.yMax - margen) return true;
        return false;
    }
    // La ventana del comedor: si la Van está enfrente, Ella la puede ver.
    public const float VentanaXMin = -0.5f, VentanaXMax = 13f;
    // Señal de las cámaras y los micrófonos: completa cerca; más lejos se debilita y luego se pierde.
    public const float SenalCompleta = 14f, AlcanceSenal = 28f;

    // ¿Dónde se para el mesero para servir en la mesa i? Del lado del pasillo más cercano.
    public static Vector3 ServirMesa(int i, out float pasilloZ)
    {
        var m = Mesas[i];
        pasilloZ = PasillosZ[0];
        foreach (var z in PasillosZ) if (Mathf.Abs(z - m.z) < Mathf.Abs(pasilloZ - m.z)) pasilloZ = z;
        return new Vector3(m.x, 0, m.z + Mathf.Sign(pasilloZ - m.z) * 0.8f);
    }

    public static Vector2 Plano(Vector3 v) => new Vector2(v.x, v.z);
    public static float DistPlano(Vector3 a, Vector3 b) => Vector2.Distance(Plano(a), Plano(b));
}
