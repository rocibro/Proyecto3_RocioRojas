using UnityEngine;

// Parámetros de la función de evaluación, editables en el Inspector
[System.Serializable]
public class FitnessSettings
{
    [Range(0f, 1f)] public float dificultadObjetivo = 0.3f;  // dificultad que quiere el usuario

    public float pesoJugabilidad = 0.7f;   // cuánto importa que sea jugable
    public float pesoDificultad = 0.15f;    // cuánto importa acercarse a la dificultad objetivo
    public float pesoVariedad = 0.05f;      // cuánto importa que no sea plano
    public float pesoEstilo = 0.1f;         // cuánto importa parecerse a los niveles de ejemplo
    public float desviacionMaxima = 2f;    // desviación estándar que se considera "muy variado"
}

// Lo que devuelve la evaluación de un nivel
public class ResultadoFitness
{
    public int violaciones;     // reglas rotas
    public float jugabilidad;   // 0 a 1
    public float dificultad;    // 0 a 1
    public float variedad;      // 0 a 1
    public float estilo;        // 0 a 1
    public float fitness;       // nota final, 0 a 1
}


public static class EvaluadorNivel
{
    public static ResultadoFitness Evaluar(int[] nivel, ReglasSettings reglas, FitnessSettings f, MarkovNivel modelo)
    {
        ResultadoFitness r = new ResultadoFitness();
        int n = nivel.Length;

        // 1) jugabilidad: usamos las reglas del paso 2
        r.violaciones = ReglasNivel.Revisar(nivel, reglas).violaciones;
        r.jugabilidad = 1f / (1f + r.violaciones);

        // 2) dificultad: contamos columnas vacías y subidas
        int vacias = 0;
        int subidas = 0;
        int ultima = -1;   // posición de la última plataforma

        for (int x = 0; x < n; x++)
        {
            if (nivel[x] == 0)
            {
                vacias++;
                continue;
            }

            // una subida es cuando la plataforma es más alta que la plataforma anterior
            if (ultima >= 0 && nivel[x] > nivel[ultima]) subidas++;
            ultima = x;
        }
        r.dificultad = Mathf.Clamp01((vacias + subidas) / (float)n);

        // 3) variedad: desviación estándar de las alturas de las plataformas
        float suma = 0f;
        int plataformas = 0;
        for (int x = 0; x < n; x++)
        {
            if (nivel[x] > 0)
            {
                suma += nivel[x];
                plataformas++;
            }
        }

        if (plataformas >= 2)
        {
            float promedio = suma / plataformas;
            float sumaCuadrados = 0f;
            for (int x = 0; x < n; x++)
            {
                if (nivel[x] > 0)
                {
                    float diferencia = nivel[x] - promedio;
                    sumaCuadrados += diferencia * diferencia;
                }
            }
            float desviacion = Mathf.Sqrt(sumaCuadrados / plataformas);
            r.variedad = Mathf.Clamp01(desviacion / Mathf.Max(0.01f, f.desviacionMaxima));
        }
        else
        {
            r.variedad = 0f;   // con una o ninguna plataforma no hay variedad
        }

        // 4) estilo: qué tan parecido es a los niveles de ejemplo (solo si hay modelo)
        float pesoEstilo = 0f;
        if (modelo != null)
        {
            r.estilo = modelo.Fidelidad(nivel);
            pesoEstilo = f.pesoEstilo;
        }

        // 5) fitness: mezcla de las tres medidas
        // la dificultad vale más mientras más cerca esté de la que pidió el usuario
        float cercania = 1f - Mathf.Abs(r.dificultad - f.dificultadObjetivo);

        float pesos = f.pesoJugabilidad + f.pesoDificultad + f.pesoVariedad + pesoEstilo;
        if (pesos <= 0f) pesos = 1f;   // para no dividir por 0

        r.fitness = (f.pesoJugabilidad * r.jugabilidad
                   + f.pesoDificultad * cercania
                   + f.pesoVariedad * r.variedad
                   + pesoEstilo * r.estilo) / pesos;

        return r;
    }
}