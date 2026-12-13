// Cocinar de verdad: cada paso de la cocina es un minijuego en lugar de picarle E muchas veces.
//  · Lavar (tarja): tallas con el mouse o el dedo (arrastrando) hasta quitarle toda la mugre.
//  · Picar (tabla): el cuchillo va y viene; cortas (clic, toque, E o ESPACIO) justo cuando pasa por la línea.
//  · Estufa: prendes la lumbre y sacas la comida cuando la aguja está en lo verde (ni cruda ni quemada).
//  · Emplatar: arrastras cada cosa (en orden) a su lugar en el plato.
// Cada acierto manda la misma acción de siempre al host (chef_lavar, chef_picar...), así que la red no cambia.
// No es MonoBehaviour: lo mueve y lo dibuja Interaccion.
using UnityEngine;

public static class MiniCocina
{
    public enum Tipo { Ninguno, Lavar, Picar, Estufa, Emplatar }
    public static Tipo Actual { get; private set; }
    public static bool Abierta => Actual != Tipo.Ninguno;
    public static bool Demo;   // pruebas: juega solo
    static float demoSig;

    static int pasoAlAbrir;
    static string mensaje = ""; static float mensajeHasta; static Color mensajeColor;
    // Lavar
    static Vector2[] mugre; static float[] sucio; static int lavadasMandadas;
    static Vector2 ultimoTallon; static float espuma;
    // Picar
    static float cuchillo, velCuchillo; static bool[] cortadas; static float golpe = -1;
    // Emplatar
    static int agarrado = -1, emplatados;
    static float esperaEstufa;
    static float abiertoEn;

    static Personal Per => Personal.I;

    public static void Abrir(Tipo t)
    {
        Actual = t; pasoAlAbrir = Per.ChefPaso; abiertoEn = Time.unscaledTime;
        mensaje = ""; agarrado = -1; emplatados = Per.ChefPicadas; esperaEstufa = 0;
        if (t == Tipo.Lavar)
        {
            var r = new System.Random(Per.ChefItem * 7 + 3);
            int n = Personal.LavadasNecesarias * 3;
            mugre = new Vector2[n]; sucio = new float[n];
            for (int i = 0; i < n; i++)
            {
                float a = (float)r.NextDouble() * Mathf.PI * 2, d = Mathf.Sqrt((float)r.NextDouble()) * 0.85f;
                mugre[i] = new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * 0.7f);
                sucio[i] = 1f;
            }
            lavadasMandadas = Per.ChefPicadas;
            // Lo que ya se lavó antes (si alguien empezó) ya está limpio
            for (int i = 0; i < Mathf.Min(n, lavadasMandadas * 3); i++) sucio[i] = 0;
        }
        if (t == Tipo.Picar)
        {
            cortadas = new bool[Personal.PicadasNecesarias];
            for (int i = 0; i < Mathf.Min(cortadas.Length, Per.ChefPicadas); i++) cortadas[i] = true;
            cuchillo = 0.02f; velCuchillo = 0.55f;
        }
        JugadorFPS.BloquearCursor(false);
    }

    public static void Cerrar() { Actual = Tipo.Ninguno; agarrado = -1; }

    static void Aviso(string t, Color c) { mensaje = t; mensajeHasta = Time.unscaledTime + 1.6f; mensajeColor = c; }

    // Cada cuadro (desde Interaccion.Update)
    public static void Actualizar()
    {
        if (!Abierta) return;
        int paso = Per.ChefPaso;
        int esperado = Actual == Tipo.Lavar ? 5 : Actual == Tipo.Picar ? 1 : Actual == Tipo.Emplatar ? 6 : -1;
        // Ya se acabó este paso (lo terminaste tú o alguien más): se cierra solo
        if (esperado >= 0 && paso != esperado) { Cerrar(); return; }
        if (Actual == Tipo.Estufa && paso != 2 && paso != 3) { Cerrar(); return; }
        if (Time.unscaledTime - abiertoEn > 0.2f && (Teclas.Abajo(KeyCode.Escape) || Teclas.Abajo(KeyCode.Q))) { Cerrar(); return; }

        if (Actual == Tipo.Picar)
        {
            cuchillo += velCuchillo * Time.deltaTime;
            if (cuchillo > 1f) { cuchillo = 1f; velCuchillo = -Mathf.Abs(velCuchillo); }
            if (cuchillo < 0f) { cuchillo = 0f; velCuchillo = Mathf.Abs(velCuchillo); }
            if (Demo && Time.unscaledTime > demoSig) { int s = SiguienteCerca(); if (s < cortadas.Length && !cortadas[s] && Mathf.Abs(Linea(s) - cuchillo) < 0.012f) { Cortar(); demoSig = Time.unscaledTime + 0.3f; } }
            if (Time.unscaledTime - abiertoEn > 0.2f && (Teclas.Abajo(KeyCode.E) || Teclas.Abajo(KeyCode.Space) || Mando.Boton(Mando.B.A))) Cortar();
        }
        if (Actual == Tipo.Estufa && Time.unscaledTime - abiertoEn > 0.2f && (Teclas.Abajo(KeyCode.E) || Teclas.Abajo(KeyCode.Space) || Mando.Boton(Mando.B.A)))
            Estufa();
        if (Demo && Actual == Tipo.Estufa && Time.unscaledTime > demoSig)
        {
            var v = Personal.Punto(Mathf.Max(0, Per.ChefItem));
            if (Per.ChefPaso == 2 || (Per.ChefPaso == 3 && Per.ChefCoccion > (v.x + v.y) / 2)) { Estufa(); demoSig = Time.unscaledTime + 1f; }
        }
        espuma = Mathf.Max(0, espuma - Time.deltaTime * 0.8f);
    }

    // Las líneas de corte, repartidas a lo largo de la verdura (0..1)
    static float Linea(int i) => 0.1f + 0.8f * (i + 0.5f) / Personal.PicadasNecesarias;

    static void Cortar()
    {
        golpe = Time.unscaledTime;
        int mejor = -1; float dist = 1;
        for (int i = 0; i < cortadas.Length; i++)
            if (!cortadas[i] && Mathf.Abs(Linea(i) - cuchillo) < dist) { dist = Mathf.Abs(Linea(i) - cuchillo); mejor = i; }
        if (mejor < 0) return;
        if (dist < 0.035f)
        {
            cortadas[mejor] = true;
            Mundo.I.Accion("chef_picar");
            Aviso(dist < 0.015f ? "¡Corte perfecto!" : "¡Bien cortado!", Estilo.Verde);
            velCuchillo = Mathf.Sign(velCuchillo) * Mathf.Min(1.1f, Mathf.Abs(velCuchillo) + 0.06f);   // cada vez un poquito más rápido
        }
        else
        {
            Aviso("¡Chueco! Corta justo en la línea", Estilo.Rojo);
            Sonidos.I?.Buzzer();
        }
    }

    static void Estufa()
    {
        int paso = Per.ChefPaso;
        if (Time.unscaledTime < esperaEstufa) return;   // en red el paso tarda un poquito en cambiar: no mandar dos veces
        esperaEstufa = Time.unscaledTime + 0.6f;
        if (paso == 2) { Mundo.I.Accion("chef_estufa"); Aviso("¡Ya está en el fuego! Sácalo cuando la aguja llegue a lo verde", Estilo.Mostaza); return; }
        if (paso == 3) { Mundo.I.Accion("chef_estufa"); Cerrar(); }
    }

    // ================= DIBUJO (desde Interaccion.OnGUI, en coordenadas de 720 de alto) =================
    public static void Pintar(float W, float H)
    {
        if (!Abierta) return;
        var ev = Event.current;
        var rec = Recetas.De(Per.ChefItem);
        string titulo = Actual == Tipo.Lavar ? rec.lavar : Actual == Tipo.Picar ? rec.picar : Actual == Tipo.Estufa ? (Per.ChefPaso == 2 ? rec.cocinar : rec.punto) : rec.emplatar;
        var r = new Rect(W / 2 - 330, H / 2 - 230, 660, 420);
        Estilo.Rect(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.35f));
        Estilo.Tarjeta(r, Estilo.Crema, 14, 6, 2.5f);
        Estilo.Rect(new Rect(r.x, r.y, r.width, 54), Estilo.Vino, 14);
        Estilo.Rect(new Rect(r.x, r.y + 40, r.width, 14), Estilo.Vino);
        Estilo.Texto(new Rect(r.x + 22, r.y + 6, r.width - 90, 42), titulo, 22, Estilo.Crema, TextAnchor.MiddleLeft, true);
        var x = new Rect(r.xMax - 48, r.y + 9, 36, 36);
        Estilo.Rect(x, new Color(1, 1, 1, x.Contains(ev.mousePosition) ? 0.3f : 0.15f), 18);
        Estilo.Texto(x, "×", 24, Estilo.Crema, TextAnchor.MiddleCenter, true);
        if (Estilo.Clic(x)) { Cerrar(); return; }
        var area = new Rect(r.x + 20, r.y + 70, r.width - 40, 290);

        switch (Actual)
        {
            case Tipo.Lavar: PintarLavar(area, ev); break;
            case Tipo.Picar: PintarPicar(area, ev); break;
            case Tipo.Estufa: PintarEstufa(area, ev); break;
            case Tipo.Emplatar: PintarEmplatar(area, ev, rec); break;
        }
        if (Time.unscaledTime < mensajeHasta && mensaje != "")
        {
            float w = Estilo.Ancho(mensaje, 17, true) + 40;
            var m = new Rect(W / 2 - w / 2, r.y + 64, w, 34);
            Estilo.Tarjeta(m, mensajeColor, 17, 3, 0);
            Estilo.Texto(m, mensaje, 17, Color.white, TextAnchor.MiddleCenter, true);
        }
        Estilo.Texto(new Rect(r.x, r.yMax - 46, r.width, 30), Estilo.SinTeclas(Ayuda()), 14, new Color(0.35f, 0.25f, 0.3f), TextAnchor.MiddleCenter);
    }

    static string Ayuda()
    {
        switch (Actual)
        {
            case Tipo.Lavar: return Tactil.Activo ? "Talla con el dedo hasta que quede limpio" : "Mantén el clic y talla con el mouse hasta que quede limpio · Q para salir";
            case Tipo.Picar: return Tactil.Activo ? "Toca la pantalla cuando el cuchillo pase por la línea" : "Clic, E o ESPACIO cuando el cuchillo pase por la línea · Q para salir";
            case Tipo.Estufa: return Per.ChefPaso == 2 ? "Prende la lumbre" : "Sácalo cuando la aguja esté en lo verde (puedes salirte y regresar)";
            default: return "Arrastra cada cosa al plato, en orden";
        }
    }

    static Color ColorIngrediente()
    {
        string n = Per.ChefItem >= 0 && Per.ChefItem < Datos.Menu.Count ? Datos.Menu[Per.ChefItem].nombre : "";
        return n == "mariscos" ? new Color(1f, 0.55f, 0.45f) : n == "sushi" ? new Color(0.98f, 0.97f, 0.92f) : n == "postre" ? new Color(0.9f, 0.15f, 0.25f)
             : n == "pasta" ? new Color(0.9f, 0.2f, 0.15f) : new Color(0.35f, 0.7f, 0.3f);
    }

    // ---- Lavar: tallar ----
    static void PintarLavar(Rect a, Event ev)
    {
        var c = a.center + new Vector2(0, 10);
        // Tarja y chorro de agua
        Estilo.Rect(new Rect(c.x - 230, c.y - 120, 460, 250), new Color(0.72f, 0.76f, 0.8f), 30);
        Estilo.Rect(new Rect(c.x - 214, c.y - 104, 428, 218), new Color(0.55f, 0.62f, 0.7f), 24);
        float t = Time.unscaledTime;
        for (int i = 0; i < 5; i++) Estilo.Rect(new Rect(c.x - 8 + i * 4 + Mathf.Sin(t * 20 + i) * 1.5f, c.y - 150, 3, 70), new Color(0.6f, 0.85f, 1f, 0.7f), 1.5f);
        Estilo.Rect(new Rect(c.x - 22, c.y - 165, 44, 18), new Color(0.75f, 0.78f, 0.82f), 6);
        // El ingrediente
        float R = 150;
        Estilo.Rect(new Rect(c.x - R, c.y - R * 0.7f, R * 2, R * 1.4f), ColorIngrediente(), R * 0.7f, 0);
        Estilo.Rect(new Rect(c.x - R, c.y - R * 0.7f, R * 2, R * 1.4f), new Color(0, 0, 0, 0.25f), R * 0.7f, 3);
        // Tallar: con el botón (o dedo) apretado, lo que pase debajo se limpia
        bool tallando = Input.GetMouseButton(0) || Input.touchCount > 0;
        var mp = ev.mousePosition;
        if (Demo) { tallando = true; float d = Time.unscaledTime * 2.2f; mp = c + new Vector2(Mathf.Cos(d * 3.1f) * (0.3f + 0.6f * Mathf.Abs(Mathf.Sin(d * 0.37f))), Mathf.Sin(d * 2.3f) * 0.65f * Mathf.Abs(Mathf.Cos(d * 0.29f))) * R; }
        if (ev.type == EventType.Repaint && tallando)
        {
            float mov = (mp - ultimoTallon).magnitude;
            ultimoTallon = mp;
            if (mov > 1.5f && mov < 200f)
                for (int i = 0; i < mugre.Length; i++)
                {
                    var p = c + mugre[i] * R;
                    if (sucio[i] > 0 && (p - mp).magnitude < 42f) { sucio[i] = Mathf.Max(0, sucio[i] - mov * 0.012f); espuma = Mathf.Min(1, espuma + 0.05f); }
                }
        }
        else if (ev.type == EventType.Repaint) ultimoTallon = mp;
        int limpias = 0;
        for (int i = 0; i < mugre.Length; i++)
        {
            var p = c + mugre[i] * R;
            if (sucio[i] <= 0) { limpias++; continue; }
            float s = 22 + 14 * sucio[i];
            Estilo.Rect(new Rect(p.x - s / 2, p.y - s / 2, s, s), new Color(0.38f, 0.26f, 0.14f, 0.35f + 0.6f * sucio[i]), s / 2);
        }
        // Espuma donde tallas
        if (tallando && espuma > 0.05f)
            for (int i = 0; i < 6; i++)
            {
                float s = 10 + (i * 7) % 14;
                Estilo.Rect(new Rect(mp.x + Mathf.Sin(t * 9 + i * 2) * 24 - s / 2, mp.y + Mathf.Cos(t * 7 + i) * 18 - s / 2, s, s), new Color(1, 1, 1, 0.75f * espuma), s / 2);
            }
        // Cada 3 manchas limpias = una lavada para el host
        int toca = limpias / 3;
        while (lavadasMandadas < toca && lavadasMandadas < Personal.LavadasNecesarias)
        {
            lavadasMandadas++;
            Mundo.I.Accion("chef_lavar");
            if (lavadasMandadas < Personal.LavadasNecesarias) Aviso("¡Rechinando de limpio!", Estilo.Turquesa);
        }
        Barra(new Rect(a.x + 120, a.yMax - 6, a.width - 240, 14), limpias / (float)mugre.Length, Estilo.Turquesa);
    }

    // ---- Picar: el cuchillo va y viene ----
    static void PintarPicar(Rect a, Event ev)
    {
        // Tabla de picar
        var tabla = new Rect(a.x + 30, a.y + 70, a.width - 60, 170);
        Estilo.Rect(tabla, new Color(0.78f, 0.58f, 0.36f), 18);
        Estilo.Rect(new Rect(tabla.x + 8, tabla.y + 8, tabla.width - 16, tabla.height - 16), new Color(0.85f, 0.66f, 0.42f), 14);
        // La verdura: un tubo que se va rebanando
        var v = new Rect(tabla.x + 50, tabla.y + 50, tabla.width - 100, 70);
        var col = ColorIngrediente();
        float xAnt = 0; int pieza = 0;
        for (int i = 0; i <= cortadas.Length; i++)
        {
            float xCorte = i < cortadas.Length ? Linea(i) : 1f;
            bool cortado = i < cortadas.Length && cortadas[i];
            if (i == cortadas.Length || cortado)
            {
                float sep = pieza * 6f;
                var pr = new Rect(v.x + xAnt * v.width + sep, v.y, (xCorte - xAnt) * v.width - 2, v.height);
                Estilo.Rect(pr, col, 14);
                Estilo.Rect(pr, new Color(0, 0, 0, 0.2f), 14, 2);
                xAnt = xCorte; pieza++;
            }
        }
        // Líneas punteadas donde falta cortar
        for (int i = 0; i < cortadas.Length; i++)
        {
            if (cortadas[i]) continue;
            float lx = v.x + Linea(i) * v.width + CuantasAntes(i) * 6f;
            for (int k = 0; k < 6; k++) Estilo.Rect(new Rect(lx - 1.5f, v.y - 14 + k * 17, 3, 9), new Color(1f, 1f, 1f, 0.9f), 1.5f);
        }
        // El cuchillo
        float cx = v.x + cuchillo * v.width + CuantasAntes(SiguienteCerca()) * 6f;
        float bajada = golpe > 0 ? Mathf.Clamp01(1f - (Time.unscaledTime - golpe) / 0.15f) : 0;
        float hoja = v.y - 70 + bajada * 70;
        Estilo.Rect(new Rect(cx - 4, hoja, 8, 80), new Color(0.82f, 0.85f, 0.9f), 3);
        Estilo.Rect(new Rect(cx - 4, hoja, 8, 80), new Color(0.3f, 0.32f, 0.36f), 3, 1.5f);
        Estilo.Rect(new Rect(cx - 7, hoja - 46, 14, 48), new Color(0.25f, 0.15f, 0.1f), 5);
        // Clic o toque en el área = cortar
        if (ev.type == EventType.MouseDown && a.Contains(ev.mousePosition) && ev.button == 0) { Cortar(); ev.Use(); }
        int hechas = 0; foreach (var c in cortadas) if (c) hechas++;
        Barra(new Rect(a.x + 120, a.yMax - 6, a.width - 240, 14), hechas / (float)cortadas.Length, Estilo.Verde);
    }
    static int CuantasAntes(int i) { int n = 0; for (int k = 0; k < i && k < cortadas.Length; k++) if (cortadas[k]) n++; return n; }
    static int SiguienteCerca() { for (int i = 0; i < cortadas.Length; i++) if (Linea(i) >= cuchillo) return i; return cortadas.Length; }

    // ---- Estufa: lumbre y aguja ----
    static void PintarEstufa(Rect a, Event ev)
    {
        int paso = Per.ChefPaso;
        var c = new Vector2(a.center.x - 120, a.center.y + 10);
        float t = Time.unscaledTime;
        // Hornilla, flama y sartén
        Estilo.Rect(new Rect(c.x - 130, c.y + 40, 260, 30), new Color(0.2f, 0.2f, 0.22f), 8);
        if (paso == 3)
            for (int i = 0; i < 9; i++)
            {
                float h = 18 + Mathf.PerlinNoise(t * 6, i) * 22;
                Estilo.Rect(new Rect(c.x - 100 + i * 24, c.y + 40 - h, 14, h), new Color(0.3f, 0.55f, 1f, 0.85f), 7);
            }
        Estilo.Rect(new Rect(c.x - 120, c.y - 30, 240, 60), new Color(0.15f, 0.15f, 0.17f), 30);
        Estilo.Rect(new Rect(c.x + 110, c.y - 14, 120, 22), new Color(0.15f, 0.15f, 0.17f), 8);   // mango
        float coc = Per.ChefCoccion;
        var v = Personal.Punto(Mathf.Max(0, Per.ChefItem));
        float k = paso == 3 ? Mathf.Clamp01(coc / (v.y + 6f)) : 0;
        var crudo = ColorIngrediente();
        var dorado = new Color(0.8f, 0.5f, 0.15f); var quemado = new Color(0.15f, 0.1f, 0.08f);
        float kd = coc < v.y ? coc / v.y : 1f + (coc - v.y) / 6f;
        var comida = kd <= 1 ? Color.Lerp(crudo, dorado, kd) : Color.Lerp(dorado, quemado, Mathf.Clamp01(kd - 1f));
        for (int i = 0; i < 5; i++)
        {
            float bx = c.x - 80 + i * 36 + (paso == 3 ? Mathf.Sin(t * 8 + i) * 2 : 0);
            Estilo.Rect(new Rect(bx, c.y - 22, 30, 24), comida, 10);
        }
        if (paso == 3 && kd > 0.3f)
            for (int i = 0; i < 4; i++)
            {
                float yy = Mathf.Repeat(t * 40 + i * 25, 90);
                Estilo.Rect(new Rect(c.x - 50 + i * 30 + Mathf.Sin(t * 3 + i) * 6, c.y - 40 - yy, 14, 14), new Color(kd > 1.4f ? 0.2f : 1f, kd > 1.4f ? 0.2f : 1f, kd > 1.4f ? 0.2f : 1f, 0.45f * (1 - yy / 90)), 7);
            }
        // Medidor: crudo | en su punto | quemado
        var m = new Rect(a.xMax - 200, a.y + 20, 60, 220);
        float total = v.y + 6f;
        float yVerde0 = 1 - v.x / total, yVerde1 = 1 - v.y / total, yAmarillo = 1 - (v.y + 3f) / total;
        Estilo.Rect(m, new Color(0.9f, 0.88f, 0.84f), 10);
        Estilo.Rect(new Rect(m.x, m.y + m.height * yVerde0, m.width, m.height * (1 - yVerde0)), new Color(0.55f, 0.75f, 0.95f), 10);   // crudo
        Estilo.Rect(new Rect(m.x, m.y + m.height * yVerde1, m.width, m.height * (yVerde0 - yVerde1)), Estilo.Verde);                // en su punto
        Estilo.Rect(new Rect(m.x, m.y + m.height * yAmarillo, m.width, m.height * (yVerde1 - yAmarillo)), Estilo.Mostaza);           // pasadito
        Estilo.Rect(new Rect(m.x, m.y, m.width, m.height * yAmarillo), Estilo.Rojo, 10);                                               // quemado
        Estilo.Rect(m, Estilo.Tinta, 10, 2.5f);
        float ya = m.y + m.height * (1 - k);
        Estilo.Rect(new Rect(m.x - 14, ya - 3, m.width + 28, 6), Estilo.Tinta, 3);
        Estilo.Texto(new Rect(m.xMax + 8, m.y + m.height * yVerde1, 110, m.height * (yVerde0 - yVerde1)), "en su\npunto", 14, Estilo.Verde, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(m.xMax + 8, m.y, 110, 30), "quemado", 13, Estilo.Rojo, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(m.xMax + 8, m.yMax - 30, 110, 30), "crudo", 13, new Color(0.3f, 0.45f, 0.7f), TextAnchor.MiddleLeft, true);
        // Botón grande
        var b = new Rect(c.x - 110, a.yMax - 54, 220, 48);
        string txt = paso == 2 ? "Prender la lumbre" : "¡Sacarlo ya!";
        bool sobre = b.Contains(ev.mousePosition);
        Estilo.Tarjeta(b, paso == 2 ? Estilo.Mostaza : (k >= 1 - yVerde0 && k <= 1 - yVerde1 ? Estilo.Verde : Estilo.Rosa), 24, sobre ? 2 : 4, 2.5f);
        Estilo.Texto(b, txt, 19, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        if (Estilo.Clic(b)) Estufa();
    }

    // ---- Emplatar: arrastrar al plato ----
    static void PintarEmplatar(Rect a, Event ev, Recetas.Receta rec)
    {
        int hechos = Mathf.Max(Per.ChefPicadas, emplatados);
        var plato = new Vector2(a.center.x + 110, a.center.y);
        Estilo.Rect(new Rect(plato.x - 120, plato.y - 120, 240, 240), Color.white, 120);
        Estilo.Rect(new Rect(plato.x - 120, plato.y - 120, 240, 240), new Color(0, 0, 0, 0.2f), 120, 2);
        Estilo.Rect(new Rect(plato.x - 90, plato.y - 90, 180, 180), new Color(0.95f, 0.95f, 0.97f), 90);
        Vector2 Lugar(int i) => plato + new Vector2(Mathf.Cos(i * 2.1f + 0.6f), Mathf.Sin(i * 2.1f + 0.6f)) * (i == 0 ? 0 : 52);
        var cols = new[] { ColorIngrediente(), new Color(0.85f, 0.2f, 0.15f), new Color(0.3f, 0.7f, 0.3f) };
        // Lo que ya se puso
        for (int i = 0; i < Mathf.Min(hechos, rec.adornos.Length); i++)
        {
            var p = Lugar(i); float s = i == 0 ? 110 : 46;
            Estilo.Rect(new Rect(p.x - s / 2, p.y - s / 2, s, s), cols[i % 3], s / 2);
        }
        // El lugar del que sigue, parpadeando
        if (hechos < rec.adornos.Length)
        {
            var p = Lugar(hechos); float s = hechos == 0 ? 110 : 50;
            float al = 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 6);
            Estilo.Rect(new Rect(p.x - s / 2, p.y - s / 2, s, s), new Color(1f, 0.42f, 0.6f, al), s / 2, 3);
        }
        // Fichas a la izquierda: solo se agarra la que sigue
        for (int i = 0; i < rec.adornos.Length; i++)
        {
            var f = new Rect(a.x + 10, a.y + 20 + i * 78, 230, 64);
            bool hecho = i < hechos, sigue = i == hechos;
            Estilo.Tarjeta(f, hecho ? new Color(0.85f, 0.85f, 0.82f) : sigue ? Estilo.Mostaza : new Color(0.97f, 0.95f, 0.9f), 12, sigue ? 4 : 2, 2);
            Estilo.Rect(new Rect(f.x + 12, f.y + 16, 32, 32), cols[i % 3], 16);
            Estilo.Texto(new Rect(f.x + 54, f.y, f.width - 60, f.height), rec.adornos[i], 15, hecho ? new Color(0.45f, 0.45f, 0.45f) : Estilo.Tinta, TextAnchor.MiddleLeft, true);
            if (sigue && ev.type == EventType.MouseDown && f.Contains(ev.mousePosition)) { agarrado = i; ev.Use(); }
        }
        if (Demo && agarrado < 0 && hechos < rec.adornos.Length && Time.unscaledTime > demoSig && ev.type == EventType.Repaint)
        { Mundo.I.Accion("chef_emplatar"); emplatados++; Aviso("¡Eso!", Estilo.Verde); demoSig = Time.unscaledTime + 1.2f; }
        // Arrastrando: la ficha sigue al mouse; al soltar sobre su lugar, cuenta
        if (agarrado >= 0)
        {
            var mp = ev.mousePosition;
            Estilo.Rect(new Rect(mp.x - 24, mp.y - 24, 48, 48), cols[agarrado % 3], 24);
            Estilo.Rect(new Rect(mp.x - 24, mp.y - 24, 48, 48), Estilo.Tinta, 24, 2);
            if (ev.type == EventType.Repaint && !(Input.GetMouseButton(0) || Input.touchCount > 0))
            {
                var p = Lugar(agarrado);
                if ((mp - p).magnitude < (agarrado == 0 ? 80 : 45)) { Mundo.I.Accion("chef_emplatar"); emplatados++; Aviso(agarrado == rec.adornos.Length - 1 ? "¡Qué presentación!" : "¡Eso!", Estilo.Verde); }
                else Aviso("Ponlo en el lugar que parpadea", Estilo.Rojo);
                agarrado = -1;
            }
        }
    }

    static void Barra(Rect r, float k, Color c)
    {
        Estilo.Rect(r, new Color(0, 0, 0, 0.12f), r.height / 2);
        Estilo.Rect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(k), r.height), c, r.height / 2);
    }
}
