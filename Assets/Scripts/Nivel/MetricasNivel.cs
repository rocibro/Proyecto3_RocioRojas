using UnityEngine;
using System.Collections.Generic;

// Medidas para comparar niveles entre sí
public static class MetricasNivel
{
    // distancia entre dos niveles: fracción de columnas con distinta altura
    // 0 = iguales, 1 = todas las columnas distintas
    public static float Distancia(int[] a, int[] b)
    {
        int largo = Mathf.Min(a.Length, b.Length);
        if (largo == 0) return 0f;

        int distintas = 0;
        for (int i = 0; i < largo; i++)
        {
            if (a[i] != b[i]) distintas++;
        }
        return (float)distintas / largo;
    }

    // diversidad de un grupo de niveles: promedio de la distancia entre todos los pares
    public static float Diversidad(List<int[]> niveles)
    {
        if (niveles.Count < 2) return 0f;

        float suma = 0f;
        int pares = 0;

        for (int i = 0; i < niveles.Count; i++)
        {
            for (int j = i + 1; j < niveles.Count; j++)
            {
                suma += Distancia(niveles[i], niveles[j]);
                pares++;
            }
        }
        return suma / pares;
    }
}