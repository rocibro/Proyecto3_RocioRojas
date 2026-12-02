using UnityEngine;
using UnityEngine.UI;

public class MenuNiveles : MonoBehaviour
{
    public NivelRenderer nivel;          // el que genera, evalúa y dibuja los niveles

    [Header("Botones")]
    public Button botonGenerar;
    public Button botonCandidatos;
    public Button botonHillClimbing;
    public Button botonRecocido;
    public Button botonLimpiar;
    public Button botonModo;
    public Text textoModo;               // el texto que lleva el botón de modo
    public Text textoAyuda;              // texto que explica el modo actual

    [Header("Sliders")]
    public Slider sliderDificultad;
    public Slider sliderHueco;
    public Slider sliderSubida;
    public Text textoDificultad;
    public Text textoHueco;
    public Text textoSubida;

    void Start()
    {
        // le decimos a cada botón qué función ejecutar cuando se presiona
        botonGenerar.onClick.AddListener(nivel.Generar);
        botonCandidatos.onClick.AddListener(nivel.GenerarCandidatos);
        botonHillClimbing.onClick.AddListener(() => nivel.MejorarNivel(false));
        botonRecocido.onClick.AddListener(() => nivel.MejorarNivel(true));
        botonLimpiar.onClick.AddListener(nivel.LimpiarBloqueos);
        botonModo.onClick.AddListener(CambiarModo);

        // slider de dificultad objetivo: de 0 a 1
        sliderDificultad.minValue = 0f;
        sliderDificultad.maxValue = 1f;
        sliderDificultad.wholeNumbers = false;
        sliderDificultad.SetValueWithoutNotify(nivel.evaluacion.dificultadObjetivo);
        sliderDificultad.onValueChanged.AddListener(AlCambiarDificultad);

        // slider de hueco máximo: números enteros de 1 a 5
        sliderHueco.minValue = 1;
        sliderHueco.maxValue = 5;
        sliderHueco.wholeNumbers = true;
        sliderHueco.SetValueWithoutNotify(nivel.reglas.maxHueco);
        sliderHueco.onValueChanged.AddListener(AlCambiarHueco);

        // slider de subida máxima: números enteros de 1 a 4
        sliderSubida.minValue = 1;
        sliderSubida.maxValue = 4;
        sliderSubida.wholeNumbers = true;
        sliderSubida.SetValueWithoutNotify(nivel.reglas.maxSubida);
        sliderSubida.onValueChanged.AddListener(AlCambiarSubida);

        ActualizarTextos();
    }

    // alterna entre editar y bloquear
    void CambiarModo()
    {
        nivel.modoBloquear = !nivel.modoBloquear;
        ActualizarTextos();
    }

    // cuando se mueve un slider: se guarda el valor y se vuelve a evaluar el nivel actual
    void AlCambiarDificultad(float valor)
    {
        nivel.evaluacion.dificultadObjetivo = valor;
        ActualizarTextos();
        nivel.Reevaluar();
    }

    void AlCambiarHueco(float valor)
    {
        nivel.reglas.maxHueco = (int)valor;
        ActualizarTextos();
        nivel.Reevaluar();
    }

    void AlCambiarSubida(float valor)
    {
        nivel.reglas.maxSubida = (int)valor;
        ActualizarTextos();
        nivel.Reevaluar();
    }

    void ActualizarTextos()
    {
        textoModo.text = nivel.modoBloquear ? "Modo: BLOQUEAR" : "Modo: EDITAR";

        textoDificultad.text = "Dificultad objetivo: " + nivel.evaluacion.dificultadObjetivo.ToString("F2");
        textoHueco.text = "Hueco máximo: " + nivel.reglas.maxHueco;
        textoSubida.text = "Subida máxima: " + nivel.reglas.maxSubida;
    }
}