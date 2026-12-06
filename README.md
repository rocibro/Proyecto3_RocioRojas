# PCG Tarea 3 - Herramienta de co-creación de niveles de plataformas

Proyecto de la Tarea 3 del curso **IA y PCG para videojuegos**.
Autora: Rocio Rojas Orellana.

## ¿Qué es?

Es una herramienta de apoyo al diseño hecha en Unity para crear niveles de plataformas 2D
junto a la IA. Un nivel es una fila de 32 columnas y el número de cada una es la altura de
su plataforma (0 = hueco). Combina tres ideas:

| Técnica | Qué hace |
|---|---|
| Cadena de Markov (PCG-ML) | Aprende de 8 niveles hechos a mano y propone niveles con ese estilo |
| Hill Climbing y Simulated Annealing (SB-PCG) | Mejoran un nivel según su jugabilidad, dificultad, variedad y estilo |
| Iniciativa mixta | El usuario edita columnas, las bloquea, elige entre candidatos y fija la dificultad |

## Versión jugable (sin instalar nada)

Se puede probar en el navegador: https://itsrocibro.itch.io/tarea3-rocio-rojas

## Requisitos

- Unity Hub
- Unity **2022.3.62f2** (sirve cualquier 2022.3)
- Git (opcional, solo si se clona con comandos)

## Instalación

1. Descargar el proyecto con git:

```
git clone https://github.com/rocibro/Proyecto3_RocioRojas.git
```

   También se puede descargar con el botón verde **Code → Download ZIP** y descomprimir.

2. Abrir **Unity Hub**, ir a **Projects → Add → Add project from disk**.
3. Elegir la carpeta `Proyecto3_RocioRojas` (la que tiene dentro `Assets` y `ProjectSettings`).
4. Abrir el proyecto con Unity 2022.3 (la primera vez tarda un rato).
5. En la ventana Project, abrir la escena `Assets/Scenes/Main.unity`.
6. Presionar el botón **Play**.

## Cómo usarlo

El programa parte con un nivel generado por Markov. El nivel se ve en el centro, sus métricas
arriba y los controles abajo:

- **Modo: EDITAR:** clic en una columna cambia su altura (clic arriba del todo deja un hueco).
- **Modo: BLOQUEAR:** clic en una columna la fija (se pone dorada). Al generar, el algoritmo
  no la modifica y solo cambia el resto. Otro clic la libera. **Quitar bloqueos** libera todas.
- **Generar:** crea un nivel con Markov y lo mejora con Simulated Annealing.
- **Candidatos:** genera 8 niveles y muestra los 4 jugables más distintos entre sí.
  Se elige uno con un clic.
- **Hill Climbing / Simulated Annealing:** mejoran el nivel que se está viendo.
- **Sliders:** dificultad objetivo, hueco máximo y subida máxima. El nivel se reevalúa al
  moverlos.
- **Colores:** las columnas en rojo rompen una regla de jugabilidad y las doradas están
  bloqueadas. Si lo bloqueado impide un nivel jugable, aparece un aviso.
- **Teclas:** `M` nivel con Markov, `R` nivel al azar, `H` Hill Climbing,
  `S` Simulated Annealing.

## Reglas de jugabilidad

Un nivel es jugable si empieza y termina en plataforma, ningún hueco supera el **hueco máximo**
(3 por defecto) y ninguna subida supera la **subida máxima** (2 por defecto).

## Cambiar el estilo

El modelo de Markov se entrena con `Assets/Niveles/ejemplos.txt`: una línea por nivel,
con las alturas separadas por espacios (las líneas que empiezan con `#` son comentarios).
Se pueden agregar o editar niveles para cambiar el estilo de lo que se genera.

## Archivos principales

```
Proyecto3_RocioRojas/Assets/
  Scenes/Main.unity                 escena del proyecto
  Niveles/ejemplos.txt              8 niveles de ejemplo para entrenar Markov
  Scripts/Algoritmos/               MarkovNivel.cs, BusquedaNivel.cs (Hill Climbing y Simulated Annealing)
  Scripts/Nivel/                    NivelRenderer.cs, ReglasNivel.cs, EvaluadorNivel.cs,
                                    MetricasNivel.cs, ExperimentoBusqueda.cs, ExperimentoMarkov.cs
  Scripts/UI/                       MenuNiveles.cs (botones y sliders)
```

## Notas

- Cada vez que se muestra un nivel, sus métricas (fitness, jugabilidad, dificultad, variedad
  y estilo) se escriben en pantalla y en la Console de Unity.
- Dentro del editor de Unity, la tecla `E` corre el experimento (30 búsquedas por algoritmo,
  desde niveles al azar y desde niveles de Markov) y escribe los resultados en la Console. La tecla `K`
  también escribe resultados en consola con comparaciones de distintos números de orden de Markov.
- Para exportar a la web: File → Build Settings → WebGL, con Compression Format en Disabled.
