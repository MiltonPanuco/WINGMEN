// Antojos: a media cita a ella se le antoja algo ("unos chocolates", "unas flores"...). Alguien del equipo
// tiene que ir a comprarlo y llevarlo a la mesa antes de que se le pase el antojo.
//   · En la barra del restaurante sale más barato, pero ahí no hay de todo.
//   · Afuera: los abarrotes de Don Chuy, la tiendita de la gasolinera y el puesto de flores de Doña Lupe.
// Se paga con la cartera del Galán. Si llega a tiempo, sube la química; si traen otra cosa, ni modo.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Antojo
{
    public string nombre, frase, articulo;
    public int[] precios;   // por tienda (ver Antojos.Tiendas); 0 = ahí no hay
    public Color color;
}

public static class Antojos
{
    // 0 barra del restaurante, 1 Abarrotes Don Chuy, 2 tiendita de la gasolinera, 3 puesto de flores
    // Quién atiende cada tienda y cómo se llama su muñeco en la escena ("Tendero " + local)
    public static readonly string[] Tenderos = { "", "Don Chuy", "Rocío", "Doña Lupe" };
    public static readonly string[] Locales = { "", "Abarrotes Don Chuy", "Tiendita 24 horas", "Flores Doña Lupe" };

    // Lo que dice el tendero sale en un globo sobre su cabeza (para todos los que estén cerca)
    public static void Hablar(int tienda, string texto)
    {
        if (tienda < 1 || tienda >= Locales.Length || !Gente.I) return;
        var t = GameObject.Find("Tendero " + Locales[tienda]);
        if (t) Gente.I.Decir(t.transform, $"<b>{Tenderos[tienda]}:</b> {texto}", 4.5f + texto.Length * 0.03f);
        else Debug.LogWarning("WINGMEN: no encontré al tendero de " + Locales[tienda]);
    }

    public static readonly string[] Tiendas = { "la barra del restaurante", "Abarrotes Don Chuy", "la tiendita de la gasolinera", "el puesto de flores de Doña Lupe" };
    public static readonly Vector3[] Mostrador =
    {
        // La barra, y afuera tres locales a los que se entra: lejos del restaurante para que cueste trabajo
        new Vector3(10.4f, 0, 13.0f), new Vector3(7.7f, 0, -46.65f), new Vector3(25.5f, 0, -29.05f), new Vector3(-27.05f, 0, -16.3f),
    };

    public static readonly Antojo[] Lista =
    {
        new Antojo { nombre = "chocolates", articulo = "unos", frase = "Ay... se me antojaron unos chocolates. De esos rellenos.", precios = new[] { 45, 60, 70, 0 }, color = new Color(0.45f, 0.25f, 0.15f) },
        new Antojo { nombre = "flores", articulo = "unas", frase = "¿Sabes qué me encantaría? Que alguien me regalara flores. Así, de la nada.", precios = new[] { 0, 0, 0, 90 }, color = new Color(1f, 0.35f, 0.55f) },
        new Antojo { nombre = "helado", articulo = "un", frase = "Hace calor, ¿no? Mataría por un heladito.", precios = new[] { 35, 45, 50, 0 }, color = new Color(1f, 0.9f, 0.75f) },
        new Antojo { nombre = "papitas", articulo = "unas", frase = "No me juzgues, pero se me antojaron unas papitas con limón.", precios = new[] { 0, 25, 30, 0 }, color = new Color(1f, 0.8f, 0.2f) },
        new Antojo { nombre = "peluche", articulo = "un", frase = "De chiquita siempre quise que me regalaran un peluche. Qué tonto, ¿verdad?", precios = new[] { 0, 0, 120, 0 }, color = new Color(0.75f, 0.55f, 0.35f) },
        new Antojo { nombre = "mentas", articulo = "unas", frase = "¿No traes unas mentitas? Comí con ajo...", precios = new[] { 10, 15, 20, 0 }, color = new Color(0.6f, 0.95f, 0.85f) },
        new Antojo { nombre = "globo de corazón", articulo = "un", frase = "Vi a una niña con un globo de corazón allá afuera y me dio envidia, jaja.", precios = new[] { 0, 0, 0, 50 }, color = new Color(1f, 0.15f, 0.3f) },
        new Antojo { nombre = "refresco de vidrio", articulo = "un", frase = "Se me antoja un refresco de vidrio, bien frío. Como los de antes.", precios = new[] { 30, 35, 40, 0 }, color = new Color(0.3f, 0.15f, 0.1f) },
    };

    public static string Donde(int i)
    {
        var l = new List<string>();
        for (int t = 0; t < Tiendas.Length; t++) if (Lista[i].precios[t] > 0) l.Add($"{Tiendas[t]} (${Lista[i].precios[t]})");
        return string.Join(", ", l);
    }

    public static int TiendaCerca(Vector3 p)
    {
        for (int t = 0; t < Mostrador.Length; t++) if (Lugares.DistPlano(p, Mostrador[t]) < 2f) return t;
        return -1;
    }
}

public partial class CitaManager
{
    // ---- Lo que se sincroniza (lo escribe Foto/EstadoMundo)
    public int AntojoActual { get; private set; } = -1;
    public float AntojoQueda => AntojoActual >= 0 ? Mathf.Max(0, antojoHasta - Time.time) : 0;
    float antojoHasta, antojoPlazo, siguienteAntojo; int antojosPedidos, antojosCumplidos;
    // Balance: si lo venden en la barra hay menos tiempo; si hay que salir a la calle, más (y más con poca gente)
    float PlazoAntojo(int i)
    {
        bool enBarra = Antojos.Lista[i].precios[0] > 0;
        int compas = Unity.Netcode.NetworkManager.Singleton ? Unity.Netcode.NetworkManager.Singleton.ConnectedClientsIds.Count - 1 : 0;
        return (enBarra ? 120f : 170f) + (compas <= 1 ? 30f : 0f);
    }
    readonly Dictionary<ulong, int> antojosEnMano = new Dictionary<ulong, int>();

    // Solo si hay equipo que vaya a comprar (jugando solo no tiene caso)
    static bool HayEquipo => Unity.Netcode.NetworkManager.Singleton && Unity.Netcode.NetworkManager.Singleton.IsServer &&
                             Unity.Netcode.NetworkManager.Singleton.ConnectedClientsIds.Count > 1;
    bool TocaAntojo => AjustesSala.Actual.antojos && antojosPedidos < 2 && AntojoActual < 0 && Time.time > siguienteAntojo && (HayEquipo || PruebaAntojo);
    static bool PruebaAntojo => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-antojo") >= 0;

    void ReiniciarAntojos()
    {
        AntojoActual = -1; antojosPedidos = antojosCumplidos = 0; antojosEnMano.Clear();
        siguienteAntojo = Time.time + (PruebaAntojo ? 5f : Random.Range(70f, 110f));
    }

    IEnumerator PedirAntojo()
    {
        antojosPedidos++;
        siguienteAntojo = Time.time + Random.Range(110f, 160f);
        // Algo que no sea lo que ya pidió
        int i = rng.Next(Antojos.Lista.Length);
        var a = Antojos.Lista[i];
        AntojoActual = i;
        antojoPlazo = PlazoAntojo(i);
        antojoHasta = Time.time + antojoPlazo;
        ella.Expresar(Expresion.Enamorada, 2.5f);
        AvisoRed($"¡Se le antojó {a.articulo} {a.nombre}! Hay en: {Antojos.Donde(i)}. Llévenlo a la mesa en {(int)antojoPlazo / 60}:{(int)antojoPlazo % 60:00}.");
        Memorable($"A {pj.nombre} se le antojaron {a.articulo} {a.nombre}");
        yield return Decir(pj.nombre, a.frase, 3.5f);
    }

    void RevisarAntojo()
    {
        if (AntojoActual < 0 || Time.time < antojoHasta) return;
        var a = Antojos.Lista[AntojoActual];
        AntojoActual = -1;
        Aplicar(new Efecto { p = -6 }, $"Se le pasó el antojo de {a.nombre}...");
        ella.Expresar(Expresion.Molesta, 2f);
        Sonidos.I?.Suspiro(1.1f);
    }

    // ---- Acciones (llegan por Mundo.Hacer en el host)
    public int EnMano(ulong quien) => antojosEnMano.TryGetValue(quien, out var i) ? i : -1;

    public string Comprar(ulong quien, int tienda, int item)
    {
        if (estado != Estado.Cita) return "Ahorita no hay cita.";
        if (item < 0 || item >= Antojos.Lista.Length || tienda < 0) return "";
        int precio = Antojos.Lista[item].precios[tienda];
        bool tendero = tienda >= 1;   // en las tiendas de la calle contesta quien atiende
        if (precio <= 0) return tendero ? $"Uy, aquí no vendemos {Antojos.Lista[item].nombre}. Búsquele en otro lado." : $"En {Antojos.Tiendas[tienda]} no venden {Antojos.Lista[item].nombre}.";
        if (EnMano(quien) >= 0) return tendero ? "Ya trae algo en las manos, joven. Primero entréguelo." : "Ya traes algo en las manos.";
        if (dinero < precio) return tendero ? $"Son ${precio} y nomás trae ${dinero}... aquí no fío, ¿eh?" : $"No alcanza: en la cartera del Galán quedan ${dinero}.";
        dinero -= precio; cuenta += precio; gastoHasta = Time.time + 2.5f; gastoUltimo = precio;
        antojosEnMano[quien] = item;
        if (tendero) return $"¡Ahí tiene {Antojos.Lista[item].articulo} {Antojos.Lista[item].nombre}! Son ${precio}. Córrale, que lo esperan.";
        return $"Compraste {Antojos.Lista[item].articulo} {Antojos.Lista[item].nombre} (-${precio}). ¡Llévalo a la mesa!";
    }

    public void Entregar(ulong quien)
    {
        int item = EnMano(quien);
        if (item < 0 || estado != Estado.Cita) return;
        antojosEnMano.Remove(quien);
        var a = Antojos.Lista[item];
        var rol = Red.I ? Red.I.RolDe(quien) : RolJugador.Galan;
        Efectos.Estallido(ella.cabeza.position + Vector3.up * 0.35f, TipoEfecto.Corazones, 10);
        Sonidos.I?.Campanita();
        if (item == AntojoActual)
        {
            AntojoActual = -1; antojosCumplidos++;
            bool rapido = antojoHasta - Time.time > antojoPlazo * 0.5f;
            Aplicar(new Efecto { q = rapido ? 14 : 10 }, $"¡Le trajeron {a.articulo} {a.nombre}! {(rapido ? "Y rapidísimo" : "Justo a tiempo")}");
            ella.Expresar(Expresion.Enamorada, 3f);
            ella.Aplaudir(1.8f);
            Puntos(rol, rapido ? 30 : 20, "Antojo cumplido");
            Memorable($"Le llevaron {a.articulo} {a.nombre} a la mesa y se le iluminó la cara");
            StartCoroutine(DecirLuego($"¡¿En serio?! ¡{char.ToUpper(a.nombre[0]) + a.nombre.Substring(1)}! Ay, qué detalle..."));
        }
        else
        {
            Aplicar(new Efecto { q = 2 }, $"Le trajeron {a.nombre}... no era lo que quería, pero algo es algo");
            ella.Expresar(Expresion.Confundida, 2f);
        }
    }

    IEnumerator DecirLuego(string t) { yield return Decir(pj.nombre, t, 2.6f); }

    // Para el estado del mundo: quién trae qué
    public void EscribirAntojos(EstadoMundo e)
    {
        e.antojo = AntojoActual; e.antojoQueda = AntojoQueda;
        e.antojoIds = new long[antojosEnMano.Count]; e.antojoItems = new int[antojosEnMano.Count];
        int k = 0;
        foreach (var kv in antojosEnMano) { e.antojoIds[k] = (long)kv.Key; e.antojoItems[k] = kv.Value; k++; }
    }
}
