using UnityEngine;
using System.Collections.Generic;

// Parámetros de la cadena de Markov, editables en el Inspector
[System.Serializable]
public class MarkovSettings
{
    [Range(1, 4)] public int orden = 2;   // cuántas columnas anteriores mira el modelo
    public int largoNivel = 32;           // cuántas columnas tiene el nivel generado
    public int seed = 1;                  // misma seed = misma secuencia de niveles
}

// Cadena de Markov de orden n 
// contexto = las últimas n alturas, siguiente = la altura de la próxima columna
public class MarkovNivel
{
    int orden;

    // tabla de transiciones: contexto -> (altura siguiente -> cuántas veces apareció)
    Dictionary<string, Dictionary<int, int>> transiciones =
        new Dictionary<string, Dictionary<int, int>>();

    // los primeros n valores de cada nivel de ejemplo, sirven para empezar a generar
    List<List<int>> inicios = new List<List<int>>();

    System.Random rng;

    public int callejones;   // veces que no se encontró el contexto en la última generación

    // cuántos contextos distintos aprendió el modelo
    public int CantidadContextos
    {
        get { return transiciones.Count; }
    }

    public MarkovNivel(int seed)
    {
        rng = new System.Random(seed);
    }

    // lee el archivo de texto: una línea = un nivel, números separados por espacios
    public static List<int[]> LeerNiveles(TextAsset archivo)
    {
        List<int[]> niveles = new List<int[]>();
        string[] lineas = archivo.text.Split('\n');

        foreach (string linea in lineas)
        {
            string limpia = linea.Trim();

            // ignoramos las líneas vacías y los comentarios (los que empiezan con #)
            if (limpia == "" || limpia.StartsWith("#")) continue;

            string[] partes = limpia.Split(new char[] { ' ' },
                                           System.StringSplitOptions.RemoveEmptyEntries);
            int[] nivel = new int[partes.Length];
            for (int i = 0; i < partes.Length; i++)
            {
                nivel[i] = int.Parse(partes[i]);
            }
            niveles.Add(nivel);
        }
        return niveles;
    }

    // convierte n alturas seguidas en un texto
    string Clave(List<int> secuencia, int desde)
    {
        string clave = "";
        for (int i = desde; i < desde + orden; i++)
        {
            clave += secuencia[i] + "|";
        }
        return clave;
    }

    // ENTRENAMIENTO: cuenta qué altura aparece después de cada contexto
    public void Entrenar(List<int[]> niveles, int ordenModelo)
    {
        orden = ordenModelo;
        transiciones.Clear();
        inicios.Clear();

        foreach (int[] nivel in niveles)
        {
            if (nivel.Length <= orden) continue;   // nivel demasiado corto

            List<int> columnas = new List<int>(nivel);

            // guardamos el inicio del nivel (las primeras n columnas)
            inicios.Add(columnas.GetRange(0, orden));

            // recorremos el nivel: contexto = n columnas, siguiente = la columna que viene
            for (int i = 0; i + orden < columnas.Count; i++)
            {
                string clave = Clave(columnas, i);
                int siguiente = columnas[i + orden];

                if (!transiciones.ContainsKey(clave))
                    transiciones[clave] = new Dictionary<int, int>();

                if (!transiciones[clave].ContainsKey(siguiente))
                    transiciones[clave][siguiente] = 0;

                transiciones[clave][siguiente]++;   // una vez más que aparece
            }
        }
    }

    // elige la altura siguiente al azar, con más probabilidad para las que aparecieron más veces
    int ElegirSiguiente(Dictionary<int, int> opciones)
    {
        int total = 0;
        foreach (KeyValuePair<int, int> par in opciones) total += par.Value;

        int r = rng.Next(total);   // número entre 0 y total - 1

        foreach (KeyValuePair<int, int> par in opciones)
        {
            if (r < par.Value) return par.Key;
            r -= par.Value;
        }
        return 0;   // no debería llegar hasta aquí
    }

    // ESTILO: qué porcentaje de las transiciones del nivel aparecieron en los niveles de ejemplo
    // 1 = todo se parece a lo que aprendió el modelo, 0 = nada
    public float Fidelidad(int[] nivel)
    {
        if (nivel.Length <= orden) return 0f;

        List<int> columnas = new List<int>(nivel);
        int conocidas = 0;
        int total = 0;

        for (int i = 0; i + orden < columnas.Count; i++)
        {
            string clave = Clave(columnas, i);
            int siguiente = columnas[i + orden];
            total++;

            // ¿el modelo vio esta transición al entrenar?
            if (transiciones.ContainsKey(clave) && transiciones[clave].ContainsKey(siguiente))
                conocidas++;
        }

        return (float)conocidas / total;
    }

    // GENERACIÓN: arma un nivel nuevo columna por columna
    public int[] Generar(int largo)
    {
        callejones = 0;

        if (inicios.Count == 0)
        {
            Debug.LogError("El modelo no tiene datos: revisa el archivo de niveles de ejemplo");
            return new int[largo];
        }

        List<int> nivel = new List<int>();

        // empezamos con el inicio de uno de los niveles de ejemplo
        nivel.AddRange(inicios[rng.Next(inicios.Count)]);

        while (nivel.Count < largo)
        {
            string clave = Clave(nivel, nivel.Count - orden);

            if (!transiciones.ContainsKey(clave))
            {
                // callejón sin salida: este contexto nunca apareció al entrenar
                // reiniciamos con un inicio
                callejones++;
                nivel.AddRange(inicios[rng.Next(inicios.Count)]);
                continue;
            }

            nivel.Add(ElegirSiguiente(transiciones[clave]));
        }

        // si nos pasamos del largo pedido, cortamos lo que sobra
        if (nivel.Count > largo) nivel.RemoveRange(largo, nivel.Count - largo);

        return nivel.ToArray();
    }
}