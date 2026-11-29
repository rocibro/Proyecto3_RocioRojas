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

    // nivel de prueba: cada número es la altura de una columna (0 = vacío)
    public int[] nivelPrueba = { 2, 2, 3, 3, 0, 0, 1, 2, 4, 4, 0, 3, 3, 2, 2, 5 };

    public Color colorCielo = new Color(0.55f, 0.8f, 0.95f);
    public Color colorSuelo = new Color(0.45f, 0.3f, 0.15f);
    public Color colorPasto = new Color(0.3f, 0.7f, 0.25f);
    public Color colorError = new Color(0.9f, 0.2f, 0.2f);          // plataforma que rompe una regla
    public Color colorCieloError = new Color(0.95f, 0.65f, 0.65f);  // hueco que rompe una regla

    Texture2D texturaActual;   // para borrar la imagen anterior y no acumular memoria

    void Start()
    {
        Mostrar(nivelPrueba);
    }

    // revisa el nivel con las reglas, lo evalúa, lo dibuja y escribe el resultado
    public void Mostrar(int[] nivel)
    {
        ResultadoReglas resultado = ReglasNivel.Revisar(nivel, reglas);
        ResultadoFitness fit = EvaluadorNivel.Evaluar(nivel, reglas, evaluacion);
        Dibujar(nivel, resultado.columnasProblema);

        string estado;
        if (resultado.EsJugable)
            estado = "Nivel JUGABLE";
        else
            estado = "Nivel NO jugable (" + resultado.violaciones + " violaciones)";

        string mensaje = estado + "\n" +
            "Fitness " + fit.fitness.ToString("F2") +
            "  |  Jugabilidad " + fit.jugabilidad.ToString("F2") +
            "  |  Dificultad " + fit.dificultad.ToString("F2") +
            "  |  Variedad " + fit.variedad.ToString("F2");

        Debug.Log(mensaje);
        if (textoEstado != null) textoEstado.text = mensaje;
    }

    // dibuja un nivel: una columna por cada número del arreglo
    public void Dibujar(int[] nivel, List<int> problemas)
    {
        Texture2D tex = new Texture2D(nivel.Length, alturaMaxima);
        tex.filterMode = FilterMode.Point;   // sin suavizado, cada celda se ve como un cuadrito

        for (int x = 0; x < nivel.Length; x++)
        {
            int altura = Mathf.Min(nivel[x], alturaMaxima);
            bool conProblema = problemas.Contains(x);   // ¿esta columna rompe una regla?

            for (int y = 0; y < alturaMaxima; y++)
            {
                Color c = colorCielo;
                if (conProblema) c = colorCieloError;      // el hueco problemático se ve rosado

                if (y < altura) c = colorSuelo;            // bajo la altura es tierra
                if (y == altura - 1)                       // la celda de arriba lleva pasto
                {
                    c = conProblema ? colorError : colorPasto;
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();

        if (texturaActual != null) Destroy(texturaActual);
        texturaActual = tex;
        pantalla.texture = tex;
    }
}