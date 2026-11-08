# Revisión de pantallas para Android — 8 de noviembre de 2026

Se revisaron las 20 escenas de Assets/Scenes. La build contiene ahora 19: SampleScene permanece en el proyecto, excluida de la build porque solo contiene cámara y pausa. El arranque queda en Escena iniciall y después N1 - 1Juanfe.

## Cambios

- Referencia horizontal 1920 × 1080. Se conservó la orientación Android existente: horizontal, con giro a ambos lados y retrato deshabilitado. La resolución física depende del teléfono; no se fuerza una resolución de pantalla desde código.
- Los Canvas de pantalla usan Scale With Screen Size y Expand: escalado uniforme que mantiene al menos el espacio de diseño completo. También se adapta el Canvas de pausa.
- FondoPantallaCompleta se agregó explícitamente a 49 fondos/imagen de video. Cambia solo la geometría dibujada y las UV, no los RectTransform. Cubre los bordes y conserva la proporción de la ilustración mediante recorte centrado. En un teléfono más ancho se recorta parte del fondo; no se estiran sus píxeles ni se aplica ese recorte a los botones o textos hijos.
- El esquilado de 3 - Felipe conserva su Canvas World Space y los SpriteRenderer alineados con las líneas de interacción. CamaraLienzoAdaptable mantiene el encuadre 16:9 y amplía solo para proporciones más estrechas. El tamaño guardado de cámara continúa siendo 5.
- La cinemática inicial usa FitOutside y ambas cámaras de video tienen negro durante la preparación, para evitar el azul de fondo antes del primer cuadro. El video final conserva su RenderTexture 1280 × 720 y su proporción.
- PanelCinematica de N1 - 1Juanfe queda inactivo al arrancar: el botón Empezar existente lo activa. Antes estaba activo detrás del menú.
- No se borraron botones de pausa. No se alteraron scripts de mecánicas, audios, ganancias, sprites ni posiciones/tamaños de los objetos.

## Verificación

Unity real 6000.5.10f1, Play Mode en una copia temporal con otra identidad de preferencias. 95 combinaciones: las 19 escenas en 1920×1080, 1280×720, 2400×1080, 2340×1080 y 1600×1200. Pasaron las 2.715 comprobaciones de escalado, cobertura de fondos y conservación de proporciones. Ningún botón activo/interactuable de entrada quedó fuera de pantalla en esos casos. Los fondos de paneles desactivados se comprobaron activándolos temporalmente en la copia de prueba.

Se comprobó una sola escena cargada en cada caso. Se revisaron las transiciones serializadas: los destinos corresponden a las escenas habilitadas; no hay cargas aditivas ni DontDestroyOnLoad en los scripts del juego. No se reprodujo una escena duplicada. Sin conocer la escena del teléfono anterior no puede atribuirse de forma concluyente esa incidencia al menú/cinemática que estaban superpuestos.

Se generaron 34 capturas de revisión (17 escenas de interfaz × 16:9/20:9), renderizadas en la copia temporal usando temporalmente Canvas ScreenSpaceCamera para poder leer el resultado de cámara. Son capturas de entrada, algunas antes de escribir el diálogo; no se guardaron esos cambios de render en ninguna escena. Revision_1920.png y Revision_2400.png permiten comparar el conjunto.

Integridad: se conservaron los 1.409 RectTransform y los Transform originales. 2.174 archivos preexistentes fuera de la intervención conservan su hash. Integridad.json y Cambios.json detallan el alcance. Las diferencias intencionales de documentos originales son los CanvasScaler, la activación inicial de PanelCinematica y el aspecto/color de preparación de las cinemáticas; se agregaron componentes de dibujo de fondos y uno de encuadre.

### Incidencias previas detectadas

- Escena iniciall tiene botonMenuPrincipal = 0 en PausaEnsartadoController. El controlador ya registraba «Pausa: asigna el panel y los tres botones». Se conservó, junto con su botón, respetando la indicación de no tocar esa pausa. Su corrección no forma parte del ajuste de resolución.
- El Editor registró ArgumentOutOfRangeException de UnityEditor.Search.SearchDatabase al arrancar el índice de la copia. Es del buscador del Editor, fuera de los scripts del juego.

Esta revisión no sustituye una prueba del APK en el teléfono que mostró el problema. No se generó ni instaló una build Android en esta tarea y no se recorrió manualmente cada minijuego completo.

| Escena habilitada | Fondos comprobados | Cinco resoluciones |
|---|---:|---|
| Escena iniciall | 0 | Correcto |
| N1 - 1Juanfe | 2 | Correcto |
| N1 - 2Angeles | 10 | Correcto |
| N1 - 3Alejo | 1 | Correcto |
| N1 - 4Esteban | 2 | Correcto |
| N1 - 5 Camila-Santiago | 3 | Correcto |
| N1- 6Juanfe (desbloqueo trofeo) | 1 | Correcto |
| 1-Angeles | 6 | Correcto |
| 2-Alejandro | 1 | Correcto |
| 3 - Felipe | 2 | Correcto |
| 4- Santiago | 1 | Correcto |
| 5- Camila | 4 | Correcto |
| N3 - 1Angeles | 8 | Correcto |
| N3 - 2Santiago | 1 | Correcto |
| N3 - 3Alejandro | 1 | Correcto |
| N3 - 4Juanfe | 1 | Correcto |
| N3 - 5Camila | 3 | Correcto |
| CInematica FInal | 1 | Correcto |
| Puntuacion | 1 | Correcto |

## Respaldo y reversión

Esta carpeta guarda las escenas originales, ProjectSettings y scripts originales bajo sus rutas relativas, además del manifiesto de hashes de Assets, Packages y ProjectSettings previo a la intervención. Es un respaldo de los archivos que esta intervención puede modificar; el respaldo completo anterior permanece por separado.

Para deshacer únicamente esta intervención, con Unity detenido, restaurar desde aquí los 20 archivos .unity de Assets/Scenes y ProjectSettings/EditorBuildSettings.asset a sus mismas rutas. Retirar únicamente los archivos nuevos Assets/Santiago/Scripts/FondoPantallaCompleta.cs y CamaraLienzoAdaptable.cs, junto a sus respectivos .meta. No restaurar otras opciones del proyecto ni scripts si después se han hecho cambios ajenos a esta tarea. Revisar Cambios.json antes de restaurar.
