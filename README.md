# Ecos del origen, territorio misak

Videojuego educativo 2D desarrollado en **Unity y C#**, orientado a Android. A través de guías, diálogos, narraciones y minijuegos, el jugador recorre actividades relacionadas con el cultivo, la preparación de remedios, la transformación de la lana, el tejido y la elaboración de collares de chaquiras en el contexto cultural Misak.

Este repositorio contiene el proyecto de Unity del **Sistema Multimedia Mínimo Viable (SMMV)**, sus recursos y la configuración de escenas.

**Repositorio:** [xcamilaavila/Ecos_del_origen_territorio_misak](https://github.com/xcamilaavila/Ecos_del_origen_territorio_misak)

## Contenido

- [Experiencia de juego](#experiencia-de-juego)
- [Tecnologías y requisitos](#tecnologías-y-requisitos)
- [Ejecución del proyecto](#ejecución-del-proyecto)
- [Generar una build para Android](#generar-una-build-para-android)
- [Estructura y arquitectura](#estructura-y-arquitectura)
- [Implementación y evidencias](#implementación-y-evidencias)
- [Verificación](#verificación)
- [Deuda técnica y próximos pasos](#deuda-técnica-y-próximos-pasos)
- [Trabajo en equipo y créditos](#trabajo-en-equipo-y-créditos)

## Experiencia de juego

El recorrido comienza con una cinemática de video y continúa en el menú principal. Desde **Empezar** se accede a la introducción y, después, a los tres niveles. Al finalizar se reproduce la cinemática de cierre y se permite registrar el nombre y el tiempo de la partida.

| Etapa | Contenido |
| --- | --- |
| Inicio | Video introductorio, menú principal e introducción narrativa. |
| Nivel 1 | Actividades de siembra y cosecha, preparación de remedios y desbloqueo de un trofeo. |
| Nivel 2 | Selección y esquilado de ovejas, hilado, tintado de lana y tejido de una mochila. |
| Nivel 3 | Selección de collares, ensartado de chaquiras, elaboración y presentación del collar, y cierre en el museo. |
| Cierre | Cinemática final, registro de nombre y clasificación por tiempo. |

### Funcionalidades principales

- Interfaces con Canvas, paneles, botones y textos del guía que aparecen progresivamente.
- Voces, música y efectos de sonido asociados a las actividades.
- Interacciones de selección, arrastrar y soltar, pulsación de botones y coordinación rítmica.
- Pantallas de comienzo, victoria, derrota y reintento.
- Menú de pausa con reanudación, acceso al menú principal y control del volumen general. La cinemática inicial ofrece únicamente reanudación.
- Clasificación local con los **seis mejores tiempos**, ordenados de menor a mayor. Se puede consultar desde el menú sin registrar una partida nueva.
- Interfaz con referencia de diseño **1920 × 1080 en horizontal**, adaptada a otras proporciones de pantalla.

### Controles

| Acción | Android | Pruebas en computador |
| --- | --- | --- |
| Seleccionar y pulsar botones | Tocar la pantalla. | Clic izquierdo. |
| Arrastrar objetos | Mantener el dedo, desplazar y soltar. | Mantener el clic, arrastrar y soltar. |
| Ensartado rítmico de `N3 - 2Santiago` | Pulsar el receptor del carril al alinearse la nota. | Clic en los receptores o teclas **A, S, D, F**, de izquierda a derecha. |
| Pausar o reanudar | Botón de pausa y botón Reanudar. | Los mismos botones o **Esc** en las escenas con el controlador de pausa. |

Cada actividad presenta sus instrucciones antes de comenzar. En los diálogos conectados al sistema compartido de voces, **Saltar** completa el texto y corta la voz; una segunda pulsación permite avanzar. El avance automático espera a que terminen texto y voz y, después, la pausa configurada.

## Tecnologías y requisitos

| Componente | Configuración del proyecto |
| --- | --- |
| Motor | **Unity 6000.5.10f1**, según `ProjectSettings/ProjectVersion.txt`. |
| Programación | C# y componentes `MonoBehaviour`. |
| Interfaz | Unity UI/uGUI **2.5.0**, Canvas y TextMeshPro. |
| Multimedia | `AudioSource`, `AudioClip`, `VideoPlayer`, animaciones y corutinas. |
| Entrada | Input Manager e interfaces de eventos para ratón y pantalla táctil. |
| Persistencia | `PlayerPrefs` y JSON para registros locales; preferencias de volumen. |
| Control de versiones | Git y GitHub. |
| Plataforma objetivo | Android, orientación horizontal. Mínimo configurado: **API 26**. |

Se necesita Unity Hub, la versión indicada del Editor y espacio para importar los recursos y generar la carpeta `Library`. Para compilar en Android se requiere **Android Build Support**, con **Android SDK & NDK Tools** y **OpenJDK**, instalados desde Unity Hub. Un editor de C#, como Visual Studio o Rider, permite modificar los scripts.

La lista completa de paquetes y versiones está en [Packages/manifest.json](Packages/manifest.json) y [Packages/packages-lock.json](Packages/packages-lock.json).

## Ejecución del proyecto

1. Clonar el repositorio:

   ```bash
   git clone https://github.com/xcamilaavila/Ecos_del_origen_territorio_misak.git
   cd Ecos_del_origen_territorio_misak
   ```

2. En **Unity Hub**, seleccionar **Add / Añadir proyecto desde disco** y escoger la carpeta que contiene `Assets`, `Packages` y `ProjectSettings`.
3. Abrirlo con **Unity 6000.5.10f1**. Esperar a que termine la importación y la resolución de paquetes.
4. En la ventana Project, abrir `Assets/Scenes/Nivel 1 - escenas/Escena iniciall.unity`.
5. Pulsar **Play**. Al terminar el video se abrirá el menú principal.
6. Pulsar **Empezar** para recorrer la experiencia o **Puntuación** para consultar los registros guardados en ese dispositivo.

Para probar directamente el menú, abrir `N1 - 1Juanfe.unity`. Para comprobar el recorrido y el tiempo total, iniciar desde el video y continuar normalmente; abrir una escena intermedia sirve para pruebas de esa actividad.

En la vista **Game**, utilizar **Full HD (1920 × 1080)** como referencia y probar también otras proporciones horizontales. No se necesita un servidor propio ni una base de datos externa para guardar la clasificación.

## Generar una build para Android

1. Instalar los módulos de Android indicados anteriormente.
2. Abrir **File → Build Profiles**, añadir o seleccionar el perfil Android y activar esa plataforma.
3. Revisar la lista de escenas del perfil. La configuración compartida está en [EditorBuildSettings.asset](ProjectSettings/EditorBuildSettings.asset): contiene **19 escenas habilitadas**, con `Escena iniciall` como primera escena. `SampleScene` está deshabilitada.
4. Conservar la orientación horizontal en **Player Settings** y revisar el identificador de la aplicación, la versión, la arquitectura de destino y la firma según el dispositivo o la distribución elegidos.
5. Generar un **APK** para instalación de prueba, o un **AAB** si el destino de publicación lo requiere. Guardar la salida en `Builds/Android/`.
6. Instalar y probar en un dispositivo Android compatible. Con depuración USB habilitada también se puede utilizar **Build and Run**.

La resolución de referencia de la interfaz no fuerza al teléfono a renderizar a 1920 × 1080: la presentación se adapta a su pantalla. La configuración actual de Android selecciona ARMv7; revisar la arquitectura y los requisitos de distribución antes de publicar una versión.

## Estructura y arquitectura

```text
Assets/
├── Scenes/                    Escenas de los tres niveles, videos y puntuación
├── Scripts/                   Menú, introducciones y diferentes mecánicas
├── Santiago/Scripts/          Hilado, tintado, ritmo, voces, pausa y volumen
├── Esteban/Scripts esteban/   Cultivo, cosecha, diálogos y cierre de la partida
│   └── Cierre/                Cronómetro, registro y clasificación
├── Angeles/                   Recursos y scripts de sus secciones
├── Alejandro/                 Recursos de sus secciones
├── Camila/                    Tejido, collar y cierre del museo
├── JuanFe/                    Mecánicas y recursos de sus secciones
├── Sprites/                   Fondos, personajes, objetos e interfaces
├── OST/                       Música, efectos, voces del guía y tipografía
├── Cinematicas/               Recursos de video
├── Resources/                 Recursos disponibles mediante carga por nombre
└── TextMesh Pro/              Recursos de texto
Packages/                      Dependencias de Unity
ProjectSettings/               Configuración del proyecto y escenas de la build
Backups/                       Respaldos e informes de intervenciones anteriores
Informes/                      Documentación técnica complementaria
```

El proyecto utiliza una **arquitectura basada en componentes de Unity**, con controladores por escena o mecánica y servicios compartidos para funciones transversales. Los elementos visuales se organizan principalmente en Canvas; los controladores activan paneles, actualizan textos, gestionan entradas y conectan el resultado de una actividad con la siguiente.

| Responsabilidad | Implementación representativa |
| --- | --- |
| Introducción y navegación | `CinematicManager`, `SecuenciaPaneles` y controladores de cada nivel; transiciones mediante `SceneManager`. |
| Cultivo y cosecha | `DiaNochePrueba`, `CorteManager`, `YatulCortable`, `Tijeras` y `ResultadoNivel`. |
| Remedios | `RemediosIntroduccion`, `RemediosAguaController`, `RemediosCalendulaController` y `RemediosBatidoController`. |
| Hilado y tintado | `HiladoTutorialManager`, `HiladoGameManager`, `HiladoLanaDrag`, `TintadoLanaManager` y `TinteLanaDrag`. |
| Ensartado rítmico | `EnsartadoRitmicoManager` coordina la interfaz; `EnsartadoRitmicoReglas` calcula aciertos, pérdidas y progreso; `EnsartadoAnimaciones` gestiona efectos visuales. |
| Diálogo con voz compartido | `DialogoGuia` y `RemediosVozGuia`; también existen controladores de diálogo propios de otras secciones. |
| Pausa y volumen | `PausaGlobal`, `PausaEnsartadoController`, `VolumenExperiencia` y `VolumenPausaSlider`. |
| Cierre y clasificación | `FlujoCierre`, `CronometroPartida`, `CierreExperiencia`, `RegistroRanking` y `FilaClasificacion`. |
| Adaptación visual | `FondoPantallaCompleta` y, para la escena que combina UI en el mundo y sprites, `CamaraLienzoAdaptable`. |

### Escenas del recorrido

Los nombres conservan la escritura exacta del proyecto. El orden de build se consulta en `EditorBuildSettings.asset`; las transiciones concretas también se configuran en los controladores de cada escena.

| Carpeta en `Assets/Scenes/` | Escenas habilitadas, en orden |
| --- | --- |
| `Nivel 1 - escenas/` | `Escena iniciall` → `N1 - 1Juanfe` → `N1 - 2Angeles` → `N1 - 3Alejo` → `N1 - 4Esteban` → `N1 - 5 Camila-Santiago` → `N1- 6Juanfe (desbloqueo trofeo)` |
| `Nivel 2 - escenas/` | `1-Angeles` → `2-Alejandro` → `3 - Felipe` → `4- Santiago` → `5- Camila` |
| `Nivel 3 - escenas/` | `N3 - 1Angeles` → `N3 - 2Santiago` → `N3 - 3Alejandro` → `N3 - 4Juanfe` → `N3 - 5Camila` |
| `CInematica FInal/` y raíz de Scenes | `CInematica FInal` → `Puntuacion` |

### Tiempo y almacenamiento

El cronómetro comienza al entrar en **`N1 - 2Angeles`** y se detiene al entrar en **`CInematica FInal`**. Acumula el tiempo de las actividades, los diálogos y los reintentos durante ese recorrido, excluyendo la pausa global. Volver al menú prepara una partida nueva.

Los resultados se guardan en el dispositivo con la clave `EcosDelOrigen_Ranking`. Se conserva el historial, aunque la tabla presenta únicamente los seis mejores tiempos; los empates se ordenan por fecha de registro. El volumen general se guarda con la clave `EcosDelOrigen_VolumenGeneral`. Estos datos no se sincronizan entre dispositivos.

## Implementación y evidencias

### Vista general del sistema

![Escenas del videojuego durante una revisión de presentación en Unity](docs/imagenes/vista-general-escenas.png)

La imagen procede de la revisión de pantallas del **8 de noviembre de 2026**. Muestra capturas de entrada de las escenas; algunas se tomaron antes de que terminara de escribirse el diálogo. Es una evidencia de esa revisión: el menú y otros elementos recibieron ajustes posteriores.

### Evolución del producto

El código y el historial permiten identificar estas líneas de implementación. **Esta agrupación describe componentes entregados; no sustituye el registro formal de sprints del equipo.**

| Línea de trabajo | Resultado implementado | Evidencia en el repositorio |
| --- | --- | --- |
| Recorrido y actividades | Escenas y mecánicas de los tres niveles, introducciones y cierre. | `Assets/Scenes/`, `Assets/Scripts/` y carpetas de los integrantes. |
| Acompañamiento multimedia | Voces del guía, música y efectos asociados a las interacciones. | `Assets/OST/`, controladores de audio y referencias guardadas en las escenas. |
| Retroalimentación visual | Aparición y salida de botones, balanceo del huso, progreso de chaquiras y efectos de victoria. | `HiladoGameManager.cs`, `TemblorInteractuable.cs` y `EnsartadoAnimaciones.cs`. |
| Pausa y volumen compartidos | Suspensión de la experiencia y ajuste general de sonido, incluido video con salida directa. | `PausaGlobal.cs`, `PausaEnsartadoController.cs` y `VolumenExperiencia.cs`. |
| Presentación en distintas pantallas | Escalado de Canvas y cobertura de fondos manteniendo la proporción de las ilustraciones. | `FondoPantallaCompleta.cs` e informe de revisión de pantallas. |
| Resultados y reintentos | Clasificación de seis puestos, consulta desde el menú y reintento de cosecha sin repetir la introducción. | Carpeta `Cierre/`, `BotonPuntuacionMenu.cs` y `DiaNochePrueba.cs`. |

Las dificultades de integración incluyeron controladores de diálogo diferentes entre escenas, audio de video que no pasa por `AudioListener`, fondos que dejaban márgenes en otras proporciones y restauración de referencias al reiniciar o cerrar una actividad. Se abordaron con servicios compartidos de pausa y volumen, tratamiento específico del video, adaptación de fondos y restablecimiento del estado del minijuego.

El [historial de commits](https://github.com/xcamilaavila/Ecos_del_origen_territorio_misak/commits) permite revisar los cambios del equipo.

### Relación con historias de usuario

Los siguientes identificadores están documentados explícitamente en los scripts:

| Historia | Implementación identificada | Estado observado en código |
| --- | --- | --- |
| HU6.1.1 | Panel de cierre y presentación del tiempo en `CierreExperiencia`. | Implementada. |
| HU6.2.2 | Registro y validación del nombre del jugador. | Implementada. |
| HU6.3.3 | Clasificación local y retorno al menú. | Implementada. |
| HU7.1.2 / HU7.1.3 | Video final con textos explicativos en `CinematicaFinal`. | Implementadas. |

**Pendiente de documentación del equipo:** incorporar la planificación y los resultados de cada sprint, los enlaces a sus evidencias y la matriz completa del backlog, indicando historias completas, parciales o no desarrolladas y sus justificaciones. No se dispone de esa planificación formal en los archivos revisados, por lo que no se asignan números de sprint ni estados al resto de las historias.

## Verificación

El repositorio conserva informes de comprobaciones anteriores realizadas en Unity, con copias separadas del proyecto:

- [Revisión de pantallas para Android](Backups/2026-11-08_150159_antes_ajuste_pantallas_android/INFORME.md): 19 escenas en cinco resoluciones, con 2.715 comprobaciones de escalado, cobertura y proporciones. El informe incluye sus limitaciones y las incidencias detectadas en ese momento.
- [Comprobación de la clasificación de seis puestos](Backups/2026-11-08_173507_antes_ranking_seis/InformeRanking.json).
- [Comprobación del acceso a puntuaciones desde el menú](Backups/2026-11-08_175258_antes_puntuacion_desde_menu/InformeUnity.json).
- [Comprobación del reintento de cosecha](Backups/2026-11-08_180607_antes_reintento_cosecha/InformeUnity.json).

Son evidencias de intervenciones concretas, no una certificación de todas las versiones posteriores ni de todos los teléfonos. Antes de entregar una build, comprobar:

- [ ] Video inicial → menú → recorrido completo → video final → registro y clasificación.
- [ ] Pausa y reanudación de minijuegos, voz, música, video y transiciones.
- [ ] Volumen general, silencio y conservación de la preferencia al cambiar de escena.
- [ ] Condiciones de victoria, derrota y reintento en las distintas mecánicas.
- [ ] En `4- Santiago`, ambas rondas de hilado: 20 aciertos para completar y 7 pérdidas para perder.
- [ ] En `N3 - 2Santiago`, rondas blanca y azul: 30 aciertos para completar y 10 pérdidas para perder.
- [ ] Tabla con hasta seis filas, orden ascendente por tiempo y consulta desde el menú sin registro nuevo.
- [ ] Legibilidad, botones accesibles, arrastre táctil y reproducción multimedia en dispositivos Android reales.

## Deuda técnica y próximos pasos

| Elemento | Impacto y decisión de continuidad |
| --- | --- |
| Distintos controladores de diálogo y audio | Los cambios globales requieren revisar varias implementaciones. Se conserva la compatibilidad con las escenas y se propone unificar progresivamente el contrato de diálogo. |
| Destinos de escena definidos por cadenas | Renombrar una escena puede romper una transición. Mantener los nombres actuales y validar los destinos al modificar el recorrido. |
| Textos y ajustes distribuidos entre escenas y scripts | Una traducción o cambio de dificultad exige revisar ambos lugares. Centralizar datos reutilizables es una mejora futura. |
| Clasificación mediante `PlayerPrefs` | Resuelve el registro local, pero no ofrece clasificación en línea ni protección frente a modificación de datos. Mantener este alcance para el SMMV. |
| Un único control general de volumen | Actualmente música, efectos y voz se regulan juntos. Separarlos por categorías queda como mejora. |
| Ensartado con cadencia configurable | La generación de notas utiliza pulsos por minuto; no constituye una sincronización automática con el contenido musical. |
| Voces de evaluación sin asignar en N3 Santiago | Las entradas 8 y 9, «Espera a que se alinee» y «¡Bien!», tienen texto y espacio de audio, pero no un clip asignado en la escena revisada. |
| Distribución Android | Completar pruebas en teléfonos y revisar arquitectura, tamaño, rendimiento y firma para cada entrega. Las comprobaciones en el Editor no sustituyen estas pruebas. |
| Evidencias de planificación | Completar el registro formal de sprints y la trazabilidad del backlog para la documentación académica. |

## Trabajo en equipo y créditos

El desarrollo está organizado entre las secciones de **Ángeles, Alejandro, Esteban, Juan Felipe, Camila y Santiago**, con integración de sus escenas en un recorrido común. Las contribuciones registradas se pueden consultar en [Contributors](https://github.com/xcamilaavila/Ecos_del_origen_territorio_misak/graphs/contributors).

Para colaborar:

1. Actualizar la rama de trabajo antes de editar y coordinar cambios sobre escenas compartidas.
2. Conservar los archivos `.meta` junto a sus recursos para mantener los GUID y las referencias de Unity.
3. Revisar los valores guardados en el Inspector antes de modificar scripts o escenas; los cambios de diseño, posiciones y audio forman parte del trabajo del equipo.
4. No añadir carpetas generadas como `Library`, `Temp`, `Logs`, `Obj` o builds; el proyecto incluye un `.gitignore` para Unity.
5. Comprobar el recorrido afectado, revisar el diff y registrar la modificación con un mensaje descriptivo.

Los recursos visuales, voces, música y tipografías deben conservar sus atribuciones y condiciones de uso. Este README no establece una licencia de redistribución para el código ni para los recursos; el equipo debe definirla y completar los créditos de los materiales utilizados antes de su publicación o distribución.
