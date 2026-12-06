using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class NivelRenderer : MonoBehaviour
{
    public RawImage pantalla;        // dónde se muestra el nivel
    public Text textoEstado;         // texto que dice si el nivel es jugable
    public int alturaMaxima = 8;     // alto del dibujo, en celdas

    public ReglasSettings reglas;    // reglas de jugabilidad (se editan en el Inspector)
    public FitnessSettings evaluacion;   // parámetros de la función de evaluación

    [Header("Markov")]
    public TextAsset nivelesEjemplo;     // archivo con los niveles hechos a mano
    public MarkovSettings markov;        // parámetros de la cadena de Markov

    [Header("Búsqueda")]
    public BusquedaSettings busqueda;    // parámetros de Hill Climbing y Simulated Annealing

    [Header("Iniciativa mixta")]
    public bool modoBloquear = false;    // false: el clic edita la altura | true: el clic bloquea la columna

    [Header("Candidatos")]
    public int cantidadGenerados = 8;    // cuántos niveles se generan
    public int cantidadMostrados = 4;    // cuántos se le muestran al usuario
    public Button[] botonesCandidatos;   // las miniaturas (cada una es un botón con una imagen)

    [Header("Experimento")]
    public int experimentoCorridas = 30;    // cuántas búsquedas por algoritmo
    public string nombreExperimento = "A";  // se usa en el nombre de los archivos de resultados

    public Color colorCielo = new Color(0.55f, 0.8f, 0.95f);
    public Color colorSuelo = new Color(0.45f, 0.3f, 0.15f);
    public Color colorPasto = new Color(0.3f, 0.7f, 0.25f);
    public Color colorError = new Color(0.9f, 0.2f, 0.2f);          // plataforma que rompe una regla
    public Color colorCieloError = new Color(0.95f, 0.65f, 0.65f);  // hueco que rompe una regla
    public Color colorBloqueado = new Color(0.95f, 0.75f, 0.15f, 1f);      // columna bloqueada por el usuario
    public Color colorCieloBloqueado = new Color(1f, 0.93f, 0.65f, 1f);    // hueco bloqueado por el usuario

    Texture2D texturaActual;   // para borrar la imagen anterior y no acumular memoria
    MarkovNivel modelo;        // el modelo entrenado
    int ordenEntrenado = -1;   // con qué orden se entrenó (para volver a entrenar si cambia)
    int[] nivelActual;           // el nivel que se está mostrando
    bool[] bloqueadas;           // true en las columnas que el usuario bloqueó
    System.Random rngBusqueda;   // números al azar para la búsqueda

    List<int[]> candidatos = new List<int[]>();   // los candidatos que se están mostrando
    Texture2D[] texturasCandidatos;               // las imágenes de las miniaturas

    void Start()
    {
        rngBusqueda = new System.Random(busqueda.seed);
        PrepararModelo();

        // cada miniatura es un botón: al hacer clic se elige ese candidato
        int cantidadBotones = (botonesCandidatos != null) ? botonesCandidatos.Length : 0;
        texturasCandidatos = new Texture2D[cantidadBotones];
        for (int i = 0; i < cantidadBotones; i++)
        {
            int indice = i;   // copia de i, para que cada botón recuerde su propio número
            botonesCandidatos[i].onClick.AddListener(() => ElegirCandidato(indice));
            botonesCandidatos[i].gameObject.SetActive(false);   // ocultos hasta que haya candidatos
        }

        Mostrar(modelo.Generar(markov.largoNivel));   // el programa parte con un nivel de Markov
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M)) GenerarConMarkov();    // M = nivel con Markov
        if (Input.GetKeyDown(KeyCode.R)) GenerarAleatorio();    // R = nivel al azar
        if (Input.GetKeyDown(KeyCode.H)) MejorarNivel(false);   // H = mejorar con Hill Climbing
        if (Input.GetKeyDown(KeyCode.S)) MejorarNivel(true);    // S = mejorar con Simulated Annealing

        // clic del mouse sobre el nivel
        if (Input.GetMouseButtonDown(0)) ClicSobreNivel();
        #if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.E)) CorrerExperimento();   // E = correr el experimento
            if (Input.GetKeyDown(KeyCode.K)) CorrerExperimentoMarkov();   // K = comparar órdenes de Markov
        #endif
    }

    // entrena el modelo de Markov si todavía no existe o si cambió el orden
    void PrepararModelo()
    {
        if (modelo == null || ordenEntrenado != markov.orden)
        {
            modelo = new MarkovNivel(markov.seed);
            modelo.Entrenar(MarkovNivel.LeerNiveles(nivelesEjemplo), markov.orden);
            ordenEntrenado = markov.orden;
            Debug.Log("Markov orden " + markov.orden + ": " + modelo.CantidadContextos + " contextos aprendidos");
        }
    }

    //INICIATIVA MIXTA

    // el usuario hizo clic: ¿fue sobre el nivel? ¿en qué columna y a qué altura?
    void ClicSobreNivel()
    {
        if (nivelActual == null) return;

        RectTransform rt = pantalla.rectTransform;
        Vector2 local;

        // convierte la posición del mouse en pantalla a una posición dentro de la imagen
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, Input.mousePosition, null, out local);

        Rect r = rt.rect;
        if (!r.Contains(local)) return;   // el clic fue fuera de la imagen

        // columna: de izquierda a derecha | fila: de abajo hacia arriba
        int columna = Mathf.FloorToInt((local.x - r.xMin) / r.width * nivelActual.Length);
        int fila = Mathf.FloorToInt((local.y - r.yMin) / r.height * alturaMaxima);
        columna = Mathf.Clamp(columna, 0, nivelActual.Length - 1);
        fila = Mathf.Clamp(fila, 0, alturaMaxima - 1);

        InvalidarCandidatos();
        if (modoBloquear)
        {
            // modo bloquear: el clic fija o libera la columna
            bloqueadas[columna] = !bloqueadas[columna];
            Mostrar(nivelActual);
        }
        else
        {
            // modo editar: la columna termina en la fila donde se hizo clic
            // (si el clic fue por encima de la altura máxima, la columna queda vacía)
            int[] copia = (int[])nivelActual.Clone();
            copia[columna] = (fila >= busqueda.alturaMaximaNivel) ? 0 : fila + 1;
            Mostrar(copia);
        }
    }

    public void LimpiarBloqueos()
    {
        InvalidarCandidatos();
        if (nivelActual == null) return;
        bloqueadas = new bool[nivelActual.Length];
        Mostrar(nivelActual);
    }

    // vuelve a evaluar el nivel actual (se usa cuando el usuario mueve un slider)
    public void Reevaluar()
    {
        InvalidarCandidatos();
        if (nivelActual != null) Mostrar(nivelActual);
    }

    //CANDIDATOS

    // genera varios niveles, se queda con los jugables y muestra los más distintos entre sí
    public void GenerarCandidatos()
    {
        if (botonesCandidatos == null || botonesCandidatos.Length == 0)
        {
            Debug.LogWarning("No hay botones de candidatos conectados");
            return;
        }

        PrepararModelo();

        int largo = markov.largoNivel;
        if (bloqueadas == null || bloqueadas.Length != largo) bloqueadas = new bool[largo];

        // 1) generamos varios niveles: Markov los propone y Simulated Annealing los arregla
        List<int[]> jugables = new List<int[]>();
        for (int i = 0; i < cantidadGenerados; i++)
        {
            int[] candidato = modelo.Generar(largo);

            // las columnas bloqueadas se copian del nivel actual
            if (nivelActual != null && nivelActual.Length == largo)
            {
                for (int x = 0; x < largo; x++)
                {
                    if (bloqueadas[x]) candidato[x] = nivelActual[x];
                }
            }

            ResultadoBusqueda res = BusquedaNivel.SimulatedAnnealing(
                candidato, bloqueadas, reglas, evaluacion, modelo, busqueda, rngBusqueda);

            // 2) nos quedamos solo con los que son jugables
            if (ReglasNivel.Revisar(res.mejorNivel, reglas).EsJugable) jugables.Add(res.mejorNivel);
        }

        int cantidadJugables = jugables.Count;

        // 3) de los jugables, elegimos los más distintos entre sí
        int cuantos = Mathf.Min(cantidadMostrados, botonesCandidatos.Length);
        candidatos = ElegirDiversos(jugables, cuantos);
        DibujarMiniaturas();

        // 4) escribimos el resumen
        if (nivelActual != null) Mostrar(nivelActual);

        string resumen;
        if (candidatos.Count == 0)
        {
            resumen = "Candidatos: ninguno es jugable (revisa las columnas bloqueadas)";
        }
        else
        {
            resumen = "Candidatos: " + cantidadJugables + " jugables de " + cantidadGenerados +
                      "  |  se muestran " + candidatos.Count +
                      "  |  diversidad " + MetricasNivel.Diversidad(candidatos).ToString("F2");
        }
        Debug.Log(resumen);
        if (textoEstado != null) textoEstado.text += "\n" + resumen;
    }

    // elige k niveles: primero el de mejor fitness, y luego siempre el más distinto a los ya elegidos
    List<int[]> ElegirDiversos(List<int[]> lista, int k)
    {
        List<int[]> elegidos = new List<int[]>();
        if (lista.Count == 0) return elegidos;

        // empezamos con el de mejor fitness
        int mejor = 0;
        float mejorFitness = -1f;
        for (int i = 0; i < lista.Count; i++)
        {
            float f = EvaluadorNivel.Evaluar(lista[i], reglas, evaluacion, modelo).fitness;
            if (f > mejorFitness)
            {
                mejorFitness = f;
                mejor = i;
            }
        }
        elegidos.Add(lista[mejor]);
        lista.RemoveAt(mejor);

        // luego agregamos, de a uno, el nivel más lejano a los ya elegidos
        while (elegidos.Count < k && lista.Count > 0)
        {
            int masDistinto = 0;
            float mayorDistancia = -1f;

            for (int i = 0; i < lista.Count; i++)
            {
                // qué tan cerca está de su "vecino" más parecido entre los elegidos
                float distanciaMinima = float.MaxValue;
                foreach (int[] e in elegidos)
                {
                    distanciaMinima = Mathf.Min(distanciaMinima, MetricasNivel.Distancia(lista[i], e));
                }

                if (distanciaMinima > mayorDistancia)
                {
                    mayorDistancia = distanciaMinima;
                    masDistinto = i;
                }
            }

            elegidos.Add(lista[masDistinto]);
            lista.RemoveAt(masDistinto);
        }

        return elegidos;
    }

    // dibuja cada candidato en su miniatura (y oculta las que sobran)
    void DibujarMiniaturas()
    {
        for (int i = 0; i < botonesCandidatos.Length; i++)
        {
            bool hay = i < candidatos.Count;
            botonesCandidatos[i].gameObject.SetActive(hay);
            if (!hay) continue;

            Texture2D tex = CrearTextura(candidatos[i], new List<int>());

            if (texturasCandidatos[i] != null) Destroy(texturasCandidatos[i]);
            texturasCandidatos[i] = tex;
            botonesCandidatos[i].GetComponent<RawImage>().texture = tex;
        }
    }

    // el usuario hizo clic en una miniatura
    void ElegirCandidato(int indice)
    {
        if (indice < candidatos.Count) Mostrar(candidatos[indice]);
    }

    //GENERACIÓN 

    // Markov genera un nivel y Simulated Annealing lo arregla, sin tocar las columnas bloqueadas
    public void Generar()
    {
        PrepararModelo();

        int largo = markov.largoNivel;
        int[] candidato = modelo.Generar(largo);

        // las columnas bloqueadas se copian del nivel actual (solo si tiene el mismo largo)
        if (nivelActual != null && nivelActual.Length == largo && bloqueadas != null && bloqueadas.Length == largo)
        {
            for (int x = 0; x < largo; x++)
            {
                if (bloqueadas[x]) candidato[x] = nivelActual[x];
            }
        }
        else
        {
            bloqueadas = new bool[largo];   // el largo cambió: no se pueden conservar los bloqueos
        }

        ResultadoBusqueda res = BusquedaNivel.SimulatedAnnealing(
            candidato, bloqueadas, reglas, evaluacion, modelo, busqueda, rngBusqueda);

        Mostrar(res.mejorNivel);
        AgregarResumen("Generar (Markov + Simulated Annealing)", res);
    }

    public void GenerarConMarkov()
    {
        PrepararModelo();
        Mostrar(modelo.Generar(markov.largoNivel));
    }

    public void GenerarAleatorio()
    {
        Mostrar(BusquedaNivel.NivelAleatorio(markov.largoNivel, busqueda.alturaMaximaNivel, rngBusqueda));
    }

    // borra los candidatos mostrados: ya no corresponden a lo que el usuario cambió
    void InvalidarCandidatos()
    {
        candidatos.Clear();
        if (botonesCandidatos == null) return;
        foreach (Button b in botonesCandidatos) b.gameObject.SetActive(false);
    }

    // mejora el nivel que se está mostrando con una de las dos búsquedas
    public void MejorarNivel(bool usarRecocido)
    {
        if (nivelActual == null) return;
        PrepararModelo();

        ResultadoBusqueda res;
        string nombre;

        if (usarRecocido)
        {
            nombre = "Simulated Annealing";
            res = BusquedaNivel.SimulatedAnnealing(nivelActual, bloqueadas, reglas, evaluacion, modelo, busqueda, rngBusqueda);
        }
        else
        {
            nombre = "Hill Climbing";
            res = BusquedaNivel.HillClimbing(nivelActual, bloqueadas, reglas, evaluacion, modelo, busqueda, rngBusqueda);
        }

        Mostrar(res.mejorNivel);

        string resumen = nombre + ": fitness " + res.fitnessInicial.ToString("F2") + " -> " +
                         res.fitnessFinal.ToString("F2") + "  (" + res.aceptados +
                         " cambios aceptados de " + busqueda.iteraciones + ")";
        Debug.Log(resumen);
        if (textoEstado != null) textoEstado.text += "\n" + resumen;
    }

    // agrega una línea con el resultado de la búsqueda al texto de la pantalla
    void AgregarResumen(string nombre, ResultadoBusqueda res)
    {
        string resumen = nombre + ": fitness " + res.fitnessInicial.ToString("F2") + " -> " +
                         res.fitnessFinal.ToString("F2") + "  (" + res.aceptados +
                         " cambios aceptados de " + busqueda.iteraciones + ")";
        Debug.Log(resumen);
        if (textoEstado != null) textoEstado.text += "\n" + resumen;
    }

    //PANTALLA 

    // revisa el nivel con las reglas, lo evalúa, lo dibuja y escribe el resultado
    public void Mostrar(int[] nivel)
    {
        nivelActual = nivel;

        // Inicializamos los bloqueos si todavía no existen
        // o si cambió la longitud del nivel.
        if (bloqueadas == null || bloqueadas.Length != nivel.Length)
        {
            bloqueadas = new bool[nivel.Length];
        }

        ResultadoReglas resultado = ReglasNivel.Revisar(nivel, reglas);
        ResultadoFitness fit = EvaluadorNivel.Evaluar(nivel, reglas, evaluacion, modelo);
        Dibujar(nivel, resultado.columnasProblema);

        int cantidadBloqueadas = 0;
        foreach (bool b in bloqueadas)
        {
            if (b) cantidadBloqueadas++;
        }

        string estado;
        if (resultado.EsJugable)
            estado = "Nivel JUGABLE";
        else
            estado = "Nivel NO jugable (" + resultado.violaciones + " violaciones)";

        string mensaje = estado + "\n" +
            "Fitness " + fit.fitness.ToString("F2") +
            "  |  Jugabilidad " + fit.jugabilidad.ToString("F2") +
            "  |  Dificultad " + fit.dificultad.ToString("F2") +
            "  |  Variedad " + fit.variedad.ToString("F2") +
            "  |  Estilo " + fit.estilo.ToString("F2");

        if (cantidadBloqueadas > 0) mensaje += "  |  Bloqueadas " + cantidadBloqueadas;

        // conflicto: lo que bloqueó el usuario puede impedir que el nivel sea jugable
        if (!resultado.EsJugable && cantidadBloqueadas > 0)
            mensaje += "\nAviso: puede que las columnas bloqueadas impidan que el nivel sea jugable";

        Debug.Log(mensaje);
        if (textoEstado != null) textoEstado.text = mensaje;
    }

    // dibuja el nivel actual en la pantalla principal
    public void Dibujar(int[] nivel, List<int> problemas)
    {
        Texture2D tex = CrearTextura(nivel, problemas);

        if (texturaActual != null) Destroy(texturaActual);
        texturaActual = tex;
        pantalla.texture = tex;
    }

    // crea la imagen de un nivel: una columna por cada número del arreglo
    Texture2D CrearTextura(int[] nivel, List<int> problemas)
    {
        Texture2D tex = new Texture2D(nivel.Length, alturaMaxima);
        tex.filterMode = FilterMode.Point;   // sin suavizado, cada celda se ve como un cuadrito

        for (int x = 0; x < nivel.Length; x++)
        {
            int altura = Mathf.Min(nivel[x], alturaMaxima);
            bool conProblema = problemas.Contains(x);                                      // ¿rompe una regla?
            bool fijada = bloqueadas != null && x < bloqueadas.Length && bloqueadas[x];   // ¿está bloqueada?

            for (int y = 0; y < alturaMaxima; y++)
            {
                Color c = colorCielo;
                if (fijada) c = colorCieloBloqueado;       // el cielo de una columna bloqueada se ve amarillento
                if (conProblema) c = colorCieloError;      // el hueco problemático se ve rosado

                if (y < altura) c = colorSuelo;            // bajo la altura es tierra
                if (y == altura - 1)                       // la celda de arriba lleva pasto
                {
                    if (conProblema) c = colorError;
                    else if (fijada) c = colorBloqueado;
                    else c = colorPasto;
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        return tex;
    }

    //MEDICIÓN
    // corre el experimento: muchas búsquedas con cada algoritmo, desde niveles aleatorios y desde niveles de Markov
    public void CorrerExperimento()
    {
        PrepararModelo();
        int corridas = experimentoCorridas;

        List<ResumenExperimento> desdeAleatorio = ExperimentoBusqueda.Ejecutar(
            corridas, false, reglas, evaluacion, modelo, markov, busqueda, busqueda.seed);
        List<ResumenExperimento> desdeMarkov = ExperimentoBusqueda.Ejecutar(
            corridas, true, reglas, evaluacion, modelo, markov, busqueda, busqueda.seed);

        string configuracion = "Experimento " + nombreExperimento + ": dificultad objetivo " +
            evaluacion.dificultadObjetivo.ToString("F2") + ", pesos (jugabilidad " + evaluacion.pesoJugabilidad +
            ", dificultad " + evaluacion.pesoDificultad + ", variedad " + evaluacion.pesoVariedad +
            ", estilo " + evaluacion.pesoEstilo + "), " + busqueda.iteraciones + " iteraciones, " +
            "orden de Markov " + markov.orden + "\n\n";

        string informe = configuracion +
        ExperimentoBusqueda.Texto("Inicio: nivel aleatorio", desdeAleatorio) + "\n" +
        ExperimentoBusqueda.Texto("Inicio: nivel de Markov", desdeMarkov);

        // las curvas promedio, como puntos (iteración, fitness) cada 50 iteraciones
        informe += "\nCURVA PROMEDIO, inicio aleatorio\n" +
            "Hill Climbing: " + ExperimentoBusqueda.CurvaComoCoordenadas(desdeAleatorio[0], 50) + "\n" +
            "Simulated Annealing: " + ExperimentoBusqueda.CurvaComoCoordenadas(desdeAleatorio[1], 50) + "\n" +
            "\nCURVA PROMEDIO, inicio Markov\n" +
            "Hill Climbing: " + ExperimentoBusqueda.CurvaComoCoordenadas(desdeMarkov[0], 50) + "\n" +
            "Simulated Annealing: " + ExperimentoBusqueda.CurvaComoCoordenadas(desdeMarkov[1], 50) + "\n";

        Debug.Log(informe);

        if (textoEstado != null)
            textoEstado.text = "Experimento " + nombreExperimento + " terminado (" + corridas + " corridas por algoritmo).\n" +
                               "Resultados en la Console.";
    }

    public void CorrerExperimentoMarkov()
    {
        PrepararModelo();
        Debug.Log(ExperimentoMarkov.Ejecutar(nivelesEjemplo, reglas, markov, 1000, markov.seed));
    }
}