using UnityEngine;
using System.Collections.Generic;

// Parámetros de la búsqueda, editables en el Inspector
[System.Serializable]
public class BusquedaSettings
{
    public int iteraciones = 2000;                    // cuántos vecinos se prueban
    [Range(1, 6)] public int alturaMaximaNivel = 6;   // altura máxima de una columna

    [Header("Simulated Annealing")]
    public float temperaturaInicial = 0.1f;           // al inicio acepta más cambios malos
    [Range(0.9f, 0.9999f)] public float enfriamiento = 0.997f;   // cuánto baja T en cada iteración

    public int seed = 1;                              // misma seed = mismos resultados
}

// Lo que devuelve una búsqueda
public class ResultadoBusqueda
{
    public int[] mejorNivel;
    public float fitnessInicial;
    public float fitnessFinal;
    public int aceptados;                                         // cuántos cambios se aceptaron
    public List<float> historialActual = new List<float>();       // fitness del nivel actual en cada iteración
    public List<float> historialMejor = new List<float>();        // mejor fitness hasta cada iteración
}


public static class BusquedaNivel
{
    // nivel con alturas al azar (punto de partida malo, para ver cómo mejora)
    public static int[] NivelAleatorio(int largo, int alturaMax, System.Random rng)
    {
        int[] nivel = new int[largo];
        for (int i = 0; i < largo; i++)
        {
            nivel[i] = rng.Next(alturaMax + 1);
        }
        return nivel;
    }

    // VECINO: una copia del nivel con UNA columna cambiada a otra altura al azar
    static int[] Vecino(int[] nivel, bool[] bloqueadas, int alturaMax, System.Random rng)
    {
        int[] vecino = (int[])nivel.Clone();   

        // elegimos una columna que no esté bloqueada (probamos varias veces)
        for (int intento = 0; intento < 50; intento++)
        {
            int x = rng.Next(nivel.Length);
            if (bloqueadas != null && bloqueadas[x]) continue;

            int nuevo = rng.Next(alturaMax + 1);
            if (nuevo == nivel[x]) nuevo = (nuevo + 1) % (alturaMax + 1);   // que sea distinto

            vecino[x] = nuevo;
            return vecino;
        }

        return vecino;   // no había columnas libres: queda igual
    }

    // la nota (fitness) de un nivel
    static float Nota(int[] nivel, ReglasSettings reglas, FitnessSettings fit, MarkovNivel modelo)
    {
        return EvaluadorNivel.Evaluar(nivel, reglas, fit, modelo).fitness;
    }

    // HILL CLIMBING: nos quedamos con el vecino solo si es mejor
    public static ResultadoBusqueda HillClimbing(int[] inicio, bool[] bloqueadas,
        ReglasSettings reglas, FitnessSettings fit, MarkovNivel modelo,
        BusquedaSettings s, System.Random rng)
    {
        ResultadoBusqueda res = new ResultadoBusqueda();

        int[] actual = (int[])inicio.Clone();
        float fitnessActual = Nota(actual, reglas, fit, modelo);
        res.fitnessInicial = fitnessActual;

        for (int i = 0; i < s.iteraciones; i++)
        {
            int[] vecino = Vecino(actual, bloqueadas, s.alturaMaximaNivel, rng);
            float fitnessVecino = Nota(vecino, reglas, fit, modelo);

            // si el vecino es mejor, nos movemos hacia él
            if (fitnessVecino > fitnessActual)
            {
                actual = vecino;
                fitnessActual = fitnessVecino;
                res.aceptados++;
            }

            res.historialActual.Add(fitnessActual);
            res.historialMejor.Add(fitnessActual);   // en Hill Climbing el actual siempre es el mejor
        }

        res.mejorNivel = actual;
        res.fitnessFinal = fitnessActual;
        return res;
    }

    // SIMULATED ANNEALING: a veces acepta un vecino peor, para no quedarse atascado
    public static ResultadoBusqueda SimulatedAnnealing(int[] inicio, bool[] bloqueadas,
        ReglasSettings reglas, FitnessSettings fit, MarkovNivel modelo,
        BusquedaSettings s, System.Random rng)
    {
        ResultadoBusqueda res = new ResultadoBusqueda();

        int[] actual = (int[])inicio.Clone();
        float fitnessActual = Nota(actual, reglas, fit, modelo);
        res.fitnessInicial = fitnessActual;

        int[] mejor = (int[])actual.Clone();     // guardamos el mejor nivel que hayamos visto
        float fitnessMejor = fitnessActual;

        float temperatura = s.temperaturaInicial;

        for (int i = 0; i < s.iteraciones; i++)
        {
            int[] vecino = Vecino(actual, bloqueadas, s.alturaMaximaNivel, rng);
            float fitnessVecino = Nota(vecino, reglas, fit, modelo);

            float delta = fitnessVecino - fitnessActual;   // positivo = el vecino es mejor

            bool aceptar = false;
            if (delta > 0)
            {
                aceptar = true;   // si es mejor, siempre nos movemos
            }
            else
            {
                // si es peor, nos movemos con probabilidad exp(delta / T)
                // con T alta casi siempre acepta; con T baja casi nunca
                float probabilidad = Mathf.Exp(delta / Mathf.Max(temperatura, 0.00001f));
                if (rng.NextDouble() < probabilidad) aceptar = true;
            }

            if (aceptar)
            {
                actual = vecino;
                fitnessActual = fitnessVecino;
                res.aceptados++;

                if (fitnessActual > fitnessMejor)
                {
                    mejor = (int[])actual.Clone();
                    fitnessMejor = fitnessActual;
                }
            }

            res.historialActual.Add(fitnessActual);
            res.historialMejor.Add(fitnessMejor);

            temperatura *= s.enfriamiento;   // se enfría
        }

        res.mejorNivel = mejor;
        res.fitnessFinal = fitnessMejor;
        return res;
    }
}