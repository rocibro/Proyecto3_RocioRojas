using UnityEngine;
using System.Collections.Generic;
using System.Text;

// Compara cadenas de Markov de distinto orden.
// Para cada orden mide: contextos aprendidos, % de niveles jugables, cuánto copia de los
// ejemplos (sobreajuste) y qué tan distintos son entre sí los niveles generados.
public static class ExperimentoMarkov
{
    public static string Ejecutar(TextAsset archivo, ReglasSettings reglas, MarkovSettings ajustes,
        int generados, int seed)
    {
        List<int[]> ejemplos = MarkovNivel.LeerNiveles(archivo);

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== Markov por orden (" + generados + " niveles por orden, seed " + seed + ") ===");

        for (int orden = 1; orden <= 4; orden++)
        {
            // un modelo nuevo por orden, con la misma seed para poder repetir el experimento
            MarkovNivel modelo = new MarkovNivel(seed);
            modelo.Entrenar(ejemplos, orden);

            List<int[]> niveles = new List<int[]>();
            int jugables = 0;
            int callejonesTotal = 0;       // veces que hubo que reiniciar, sumadas
            int nivelesConCallejon = 0;    // niveles donde ocurrió al menos un reinicio

            for (int i = 0; i < generados; i++)
            {
                int[] nivel = modelo.Generar(ajustes.largoNivel);
                niveles.Add(nivel);
                if (ReglasNivel.Revisar(nivel, reglas).EsJugable) jugables++;

                callejonesTotal += modelo.callejones;
                if (modelo.callejones > 0) nivelesConCallejon++;
            }

            // sobreajuste: tramo más largo copiado tal cual desde un ejemplo (primeros 300 niveles)
            int muestraCopia = Mathf.Min(300, generados);
            float sumaCopia = 0f;
            for (int i = 0; i < muestraCopia; i++)
            {
                sumaCopia += TramoCopiadoMasLargo(niveles[i], ejemplos);
            }

            // diversidad: distancia promedio entre todos los pares de los primeros 200 niveles
            int muestraDiv = Mathf.Min(200, generados);
            float diversidad = MetricasNivel.Diversidad(niveles.GetRange(0, muestraDiv));

            sb.AppendLine("Orden " + orden +
                ": contextos " + modelo.CantidadContextos +
                " | jugables " + (100f * jugables / generados).ToString("F1") + "%" +
                " | tramo copiado " + (sumaCopia / muestraCopia).ToString("F1") + " de " + ajustes.largoNivel +
                " | diversidad " + diversidad.ToString("F2") +
                " | callejones " + callejonesTotal + " (en " + nivelesConCallejon + " niveles)"); ;
        }

        return sb.ToString();
    }

    // largo del tramo de columnas seguidas más largo que el nivel comparte con algún ejemplo
    static int TramoCopiadoMasLargo(int[] nivel, List<int[]> ejemplos)
    {
        int mejor = 0;

        foreach (int[] e in ejemplos)
        {
            for (int i = 0; i < nivel.Length; i++)
            {
                for (int j = 0; j < e.Length; j++)
                {
                    int k = 0;
                    while (i + k < nivel.Length && j + k < e.Length && nivel[i + k] == e[j + k]) k++;
                    if (k > mejor) mejor = k;
                }
            }
        }

        return mejor;
    }
}