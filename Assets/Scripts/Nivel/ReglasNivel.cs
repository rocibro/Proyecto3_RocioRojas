using UnityEngine;
using System.Collections.Generic;   

// Parámetros de las reglas, editables en el Inspector
[System.Serializable]
public class ReglasSettings
{
    [Range(1, 6)] public int maxHueco = 3;    // máximo de columnas vacías seguidas entre dos plataformas
    [Range(1, 5)] public int maxSubida = 2;   // máximo que se puede subir entre dos plataformas
}

// Lo que devuelve la revisión de un nivel
public class ResultadoReglas
{
    public int violaciones;                                  // cuántas reglas se rompen (0 = jugable)
    public List<int> columnasProblema = new List<int>();     // columnas que hay que marcar en rojo

    public bool EsJugable
    {
        get { return violaciones == 0; }
    }
}

// Clase estática: solo se usa como herramienta, no se pega a ningún objeto
public static class ReglasNivel
{
    public static ResultadoReglas Revisar(int[] nivel, ReglasSettings r)
    {
        ResultadoReglas res = new ResultadoReglas();
        int n = nivel.Length;

        // regla 1: debe empezar y terminar en plataforma
        if (nivel[0] == 0)
        {
            res.violaciones++;
            res.columnasProblema.Add(0);
        }
        if (nivel[n - 1] == 0)
        {
            res.violaciones++;
            res.columnasProblema.Add(n - 1);
        }

        // reglas 2 y 3: recorremos el nivel mirando de plataforma en plataforma
        int ultimaPlataforma = -1;   // posición de la última columna con altura mayor que 0

        for (int x = 0; x < n; x++)
        {
            // si es un hueco, no hacemos nada: lo revisamos cuando llegue la siguiente plataforma
            if (nivel[x] == 0) continue;

            // si ya había una plataforma antes, revisamos el salto entre las dos
            if (ultimaPlataforma >= 0)
            {
                int hueco = x - ultimaPlataforma - 1;                // columnas vacías entre las dos
                int subida = nivel[x] - nivel[ultimaPlataforma];     // positivo = hay que subir

                // regla 2: el hueco es muy ancho
                if (hueco > r.maxHueco)
                {
                    res.violaciones++;
                    for (int g = ultimaPlataforma + 1; g < x; g++)
                    {
                        res.columnasProblema.Add(g);                 // marcamos todo el hueco
                    }
                }

                // regla 3: hay que subir demasiado
                if (subida > r.maxSubida)
                {
                    res.violaciones++;
                    res.columnasProblema.Add(x);                     // marcamos la columna muy alta
                }
            }

            ultimaPlataforma = x;
        }

        return res;
    }
}