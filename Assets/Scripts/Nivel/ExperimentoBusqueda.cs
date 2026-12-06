using UnityEngine;
using System.Collections.Generic;
using System.Text;

// Guarda los resultados de un algoritmo después de realizar varias corridas.
// Los valores se utilizan para comparar el rendimiento de los algoritmos.
public class ResumenExperimento
{
    public string nombre;
    public int corridas;

    public float fitnessInicial;             // Promedio del fitness de los niveles al comenzar.
    public float fitnessFinal;               // Promedio del fitness de los mejores niveles encontrados.
    public int jugablesInicial;              // Cantidad de niveles que ya eran jugables al inicio.
    public int jugablesFinal;                // Cantidad de niveles que terminaron siendo jugables.
    public float iteracionesHastaJugable;    // Promedio de iteraciones necesarias para conseguir un nivel jugable.
    public int llegaronAJugable;             // Cantidad de corridas que consiguieron llegar a un nivel jugable.
    public float dificultadFinal;            // Dificultad promedio de los niveles finales.
    public float estiloFinal;                // Estilo promedio de los niveles finales.
    public float diversidad;                 // Diferencia que existe entre los niveles finales.
    public float msPorBusqueda;              // Tiempo promedio que demora cada búsqueda en milisegundos.
    public float[] curvaMedia;               // Guarda el fitness promedio alcanzado en cada iteración.

    // Recibe el nombre del algoritmo que se está evaluando.
    public ResumenExperimento(string nombre)
    {
        this.nombre = nombre;
    }
}

// Ejecuta varios experimentos con Hill Climbing y Simulated Annealing.
// Al finalizar, calcula los promedios para poder comparar los resultados.
public static class ExperimentoBusqueda
{
    public static List<ResumenExperimento> Ejecutar(int corridas, bool desdeMarkov,
        ReglasSettings reglas, FitnessSettings fit, MarkovNivel modelo, MarkovSettings markov,
        BusquedaSettings bus, int seed)
    {
        // Se crean los registros donde se guardarán los resultados de cada algoritmo.
        ResumenExperimento hc = new ResumenExperimento("Hill Climbing");
        ResumenExperimento sa = new ResumenExperimento("Simulated Annealing");

        hc.corridas = corridas;
        sa.corridas = corridas;

        // Se utilizan semillas diferentes para controlar los números aleatorios.
        // Esto permite repetir los experimentos y obtener resultados comparables.
        System.Random rngInicio = new System.Random(seed);
        System.Random rngHC = new System.Random(seed + 1);
        System.Random rngSA = new System.Random(seed + 2);

        // Estos arreglos acumulan el fitness de cada iteración de todas las corridas.
        // Después se utilizarán para calcular la curva promedio de cada algoritmo.
        float[] sumaCurvaHC = new float[bus.iteraciones];
        float[] sumaCurvaSA = new float[bus.iteraciones];

        // Se guardan los mejores niveles de cada corrida para calcular su diversidad.
        List<int[]> finalesHC = new List<int[]>();
        List<int[]> finalesSA = new List<int[]>();

        // Se calcula el valor mínimo de fitness necesario para considerar
        // que un nivel es jugable, según el peso de cada criterio.
        // La jugabilidad tiene mayor importancia que los otros criterios.
        float pesos = fit.pesoJugabilidad + fit.pesoDificultad + fit.pesoVariedad + fit.pesoEstilo;
        float umbral = fit.pesoJugabilidad / pesos;

        // Se repite el experimento la cantidad de veces indicada.
        for (int c = 0; c < corridas; c++)
        {
            // Ambos algoritmos comienzan con exactamente el mismo nivel.
            // Esto permite comparar sus resultados sin que uno tenga ventaja por haber recibido un nivel inicial diferente.
            int[] inicio;

            if (desdeMarkov)
            {
                // Si está activada esta opción, el nivel inicial se genera utilizando el modelo de Markov.
                inicio = modelo.Generar(markov.largoNivel);
            }
            else
            {
                // Si no se utiliza Markov, se genera un nivel aleatorio.
                inicio = BusquedaNivel.NivelAleatorio(markov.largoNivel, bus.alturaMaximaNivel, rngInicio);
            }

            // Se registra el tiempo antes de ejecutar Hill Climbing.
            float t0 = Time.realtimeSinceStartup;

            // Se entrega una copia del nivel inicial para que el algoritmo no modifique el arreglo original que utilizará el otro algoritmo.
            ResultadoBusqueda resHC = BusquedaNivel.HillClimbing((int[])inicio.Clone(), null, reglas, fit, modelo, bus, rngHC);

            // Se acumula el tiempo que demoró la búsqueda, convertido a milisegundos.
            hc.msPorBusqueda += (Time.realtimeSinceStartup - t0) * 1000f;

            // Se mide el tiempo de ejecución de Simulated Annealing.
            t0 = Time.realtimeSinceStartup;

            // También se utiliza una copia del mismo nivel inicial.
            ResultadoBusqueda resSA = BusquedaNivel.SimulatedAnnealing((int[])inicio.Clone(), null, reglas, fit, modelo, bus, rngSA);

            sa.msPorBusqueda += (Time.realtimeSinceStartup - t0) * 1000f;

            // Se guardan los resultados obtenidos por cada algoritmo.
            // La función Acumular se encarga de sumar sus métricas.
            Acumular(hc, inicio, resHC, reglas, fit, modelo, umbral, sumaCurvaHC, finalesHC);
            Acumular(sa, inicio, resSA, reglas, fit, modelo, umbral, sumaCurvaSA, finalesSA);
        }

        // Cuando terminan todas las corridas, se calculan los promedios.
        Terminar(hc, corridas, sumaCurvaHC, finalesHC);
        Terminar(sa, corridas, sumaCurvaSA, finalesSA);

        // Se guardan los dos resúmenes en una lista para poder utilizarlos
        // posteriormente al mostrar los resultados del experimento.
        List<ResumenExperimento> lista = new List<ResumenExperimento>();
        lista.Add(hc);
        lista.Add(sa);

        return lista;
    }

    // Recibe los resultados de una corrida y los agrega a los acumuladores.
    // Se utiliza tanto para Hill Climbing como para Simulated Annealing.
    static void Acumular(ResumenExperimento r, int[] inicio, ResultadoBusqueda res,
        ReglasSettings reglas, FitnessSettings fit, MarkovNivel modelo, float umbral,
        float[] sumaCurva, List<int[]> finales)
    {
        // Se suman los valores de fitness inicial y final de la corrida.
        // La división para obtener el promedio se realiza después.
        r.fitnessInicial += res.fitnessInicial;
        r.fitnessFinal += res.fitnessFinal;

        // Se revisa si el nivel inicial y el mejor nivel encontrado cumplen las reglas necesarias para ser considerados jugables.
        if (ReglasNivel.Revisar(inicio, reglas).EsJugable) r.jugablesInicial++;
        if (ReglasNivel.Revisar(res.mejorNivel, reglas).EsJugable) r.jugablesFinal++;

        // Se revisa cuántas iteraciones fueron necesarias para alcanzar el umbral de fitness que se considera suficiente para ser jugable.
        if (res.fitnessInicial >= umbral)
        {
            r.llegaronAJugable++;   // Si ya comenzó siendo jugable, necesita 0 iteraciones.
        }
        else
        {
            // Se recorre el historial para encontrar la primera iteración en la que el fitness alcanzó el umbral establecido.
            for (int i = 0; i < res.historialMejor.Count; i++)
            {
                if (res.historialMejor[i] >= umbral)
                {
                    // Se suma la cantidad de iteraciones necesarias y se cuenta
                    // esta corrida entre las que consiguieron un nivel jugable.
                    r.iteracionesHastaJugable += i + 1;
                    r.llegaronAJugable++;
                    break;
                }
            }
        }

        // Se evalúa el mejor nivel encontrado para obtener sus valores de dificultad y estilo.
        ResultadoFitness f = EvaluadorNivel.Evaluar(res.mejorNivel, reglas, fit, modelo);
        r.dificultadFinal += f.dificultad;
        r.estiloFinal += f.estilo;

        // Se suman los valores del historial para construir la curva promedio.
        // Cada posición representa una iteración de la búsqueda.
        for (int i = 0; i < sumaCurva.Length && i < res.historialMejor.Count; i++)
        {
            sumaCurva[i] += res.historialMejor[i];
        }

        // Se guarda el mejor nivel de esta corrida para calcular
        // la diversidad que existe entre los resultados finales.
        finales.Add(res.mejorNivel);
    }

    // Convierte los valores acumulados en promedios al finalizar el experimento.
    static void Terminar(ResumenExperimento r, int corridas, float[] sumaCurva, List<int[]> finales)
    {
        // Se divide cada suma por la cantidad total de corridas.
        r.fitnessInicial /= corridas;
        r.fitnessFinal /= corridas;
        r.dificultadFinal /= corridas;
        r.estiloFinal /= corridas;
        r.msPorBusqueda /= corridas;

        // Solo se calcula el promedio de iteraciones entre las corridas que realmente consiguieron alcanzar un nivel jugable.
        if (r.llegaronAJugable > 0) r.iteracionesHastaJugable /= r.llegaronAJugable;

        // Se calcula qué tan diferentes son entre sí los niveles finales.
        r.diversidad = MetricasNivel.Diversidad(finales);

        // Se crea el arreglo que almacenará el fitness promedio por iteración.
        r.curvaMedia = new float[sumaCurva.Length];

        for (int i = 0; i < sumaCurva.Length; i++)
        {
            // Se divide la suma de cada iteración por la cantidad de corridas.
            r.curvaMedia[i] = sumaCurva[i] / corridas;
        }
    }

    // Convierte una cantidad en porcentaje para mostrarla en los resultados.
    static string Porcentaje(int parte, int total)
    {
        return (100f * parte / total).ToString("F0") + "%";
    }

    // Genera un texto con los resultados de ambos algoritmos.
    public static string Texto(string titulo, List<ResumenExperimento> lista)
    {
        StringBuilder sb = new StringBuilder();

        // Se agrega el título del experimento.
        sb.AppendLine("=== " + titulo + " ===");

        // Se recorren los resultados de cada algoritmo.
        foreach (ResumenExperimento r in lista)
        {
            sb.AppendLine(r.nombre + " (" + r.corridas + " corridas)");
            sb.AppendLine("  Fitness promedio: " + r.fitnessInicial.ToString("F2") + " -> " + r.fitnessFinal.ToString("F2"));
            sb.AppendLine("  Niveles jugables: " + Porcentaje(r.jugablesInicial, r.corridas) + " -> " + Porcentaje(r.jugablesFinal, r.corridas));
            sb.AppendLine("  Iteraciones hasta nivel jugable: " + r.iteracionesHastaJugable.ToString("F0") +
                          " (llegaron " + r.llegaronAJugable + " de " + r.corridas + ")");
            sb.AppendLine("  Dificultad final promedio: " + r.dificultadFinal.ToString("F2"));
            sb.AppendLine("  Estilo final promedio: " + r.estiloFinal.ToString("F2"));
            sb.AppendLine("  Diversidad entre niveles finales: " + r.diversidad.ToString("F2"));
            sb.AppendLine("  Tiempo por búsqueda: " + r.msPorBusqueda.ToString("F1") + " ms");
        }

        return sb.ToString();
    }

    // Convierte la curva de fitness en puntos para poder graficarla.
    public static string CurvaComoCoordenadas(ResumenExperimento r, int paso)
    {
        StringBuilder sb = new StringBuilder();

        // Agrega el fitness inicial, antes de comenzar la búsqueda.
        sb.Append("(0," + r.fitnessInicial.ToString("F3",
            System.Globalization.CultureInfo.InvariantCulture) + ") ");

        // Agrega un punto cada cierta cantidad de iteraciones.
        for (int i = paso - 1; i < r.curvaMedia.Length; i += paso)
        {
            sb.Append("(" + (i + 1) + "," +
                r.curvaMedia[i].ToString("F3",
                System.Globalization.CultureInfo.InvariantCulture) + ") ");
        }

        return sb.ToString();
    }
}
