# Panel de pausa y volumen general en todas las escenas

## Punto de restauración

`snapshot` contiene las 20 escenas antes de esta propagación. `manifest.json` registra los hashes de los 2195 archivos originales de Assets, Packages y ProjectSettings. El respaldo completo anterior sigue intacto en `Backups/2026-11-07_230435_respaldo_completo_antes_cambios`, con recursos, scripts, configuración e historial de Git.

Para deshacer únicamente este trabajo, cerrar Unity y comparar/restaurar las escenas de snapshot que figuran en Montaje.json. No restaurar a ciegas sobre escenas que se hayan seguido editando después de este punto.

## Resultado

Se tomó como modelo el CanvasPausaSantiago guardado en N3 - 2Santiago. Se actualizó el menú de las otras 18 escenas que ya tenían pausa: ahora las 19 comparten marco, título, imagen de volumen, slider y botones. N3 - 2Santiago conserva su archivo original como modelo; Puntuacion, que no tenía pausa, permanece intacta.

Se mantuvieron los identificadores de los objetos/componentes de pausa ya existentes y se asignaron IDs nuevos solo a los elementos añadidos. Se conservaron las referencias particulares de cada controlador, su destino del menú y el estado inicial guardado de PanelPausa. En N1 - 1Juanfe se conserva la referencia al menú inicial, que impide mostrar/activar pausa hasta comenzar la cinemática.

No se modificó ningún script de producción, AudioSource, volumen individual, clip, ganancia, diálogo, contador, mecánica, Canvas de juego ni cámara. Todos los documentos serializados fuera de los menús de pausa permanecen idénticos.

## Revisión del audio

Se revisaron los 37 scripts que acceden directamente a audio y sus conexiones en las 20 escenas: 56 AudioSource serializados y 2 VideoPlayer, además de fuentes creadas al iniciar los controladores. La verificación en Play detectó también las fuentes dinámicas de Esteban y Ángeles.

Los controladores de siembra, cosecha, ovejas, esquilado, remedios, hilado, tejido, chaquiras, collar, museo y cinemáticas conservan sus fuentes, fundidos, efectos, voces y ganancias. Ninguno de los controladores ajenos escribe AudioListener.volume, establece ignoreListenerVolume=true ni modifica directamente el volumen de video. VolumenExperiencia es el único escritor del volumen general.

El control general multiplica la salida de AudioListener, de modo que los fundidos o cambios individuales de AudioSource.volume siguen funcionando bajo ese volumen. Las cinemáticas usan salida Direct de VideoPlayer y se ajustan por separado, conservando el valor base de cada pista y aplicándolo al preparar/cargar el video. El ajuste se conserva entre escenas y mediante PlayerPrefs al reiniciar.

## Comprobaciones

- Compilación de 140 scripts de producción contra 362 referencias reales de Unity/paquetes: correcta, con avisos previos de FlujoCierre/Benchmark01.
- 102 pruebas del servicio de volumen y enlace del slider: correctas (pausa, balance, preferencias, reinicio, escenas y pistas de video).
- 20 escenas YAML válidas: 6561 documentos deserializados. Se preservaron 5212 documentos originales ajenos a la pausa.
- 19 paneles coinciden con el modelo en jerarquía, geometría, sprites, colores, textos y enlaces. Solo se conservan sus cuatro referencias particulares y el estado inicial del panel.
- 2177 archivos originales ajenos a las 18 escenas modificadas conservan su SHA-256. Incluye todos los scripts de producción, imágenes, música, voces, Packages, ProjectSettings, N3 - 2Santiago y Puntuacion.

### Prueba en Play con Unity 6000.5.10f1

Se ejecutó una copia temporal del proyecto con identidad de producto distinta para no alterar las preferencias del juego real. Se usaron los mismos recursos, escenas y scripts de producción y el paquete UGUI instalado; se omitieron paquetes de asistencia del editor y las pruebas internas de UGUI para reducir dependencias de esta comprobación. No se abrió ni guardó el proyecto original en esa instancia.

Pasaron 369 comprobaciones recorriendo las 20 escenas:

- Inicio con el panel cerrado y botón de pausa activo cuando corresponde.
- En el menú inicial, botón oculto y pausa bloqueada; tras Empezar, se habilita.
- Pausar y Reanudar mediante los botones reales.
- Raycast nativo de UI sobre el slider en los 19 menús.
- Clic con PointerEventData sobre el slider: posición, valor y AudioListener.volume coherentes mientras timeScale=0 y AudioListener.pause=true.
- Volúmenes de las fuentes y balance individual conservados al mover la barra.
- Preferencia guardada, recuperada al reabrir el menú y mantenida al cambiar de escena.
- Volver al menú carga N1 - 1Juanfe, restaura la pausa y conserva el volumen.
- Ninguna fuente cargada en las escenas ignora el volumen general.

El informe conserva una excepción de UnityEditor.Search durante la creación del índice inicial de la copia temporal; su traza corresponde exclusivamente al buscador interno de Unity. No hubo errores de scripts del juego en esta prueba. Las comprobaciones de los menús y el volumen pasaron en todas las escenas.

Esta prueba es un recorrido automatizado de los menús al cargar las escenas; no completa todos los minijuegos ni sustituye la escucha, revisión visual y prueba táctil final en Android. El modo sin gráficos no verifica el sonido físico de los altavoces.

## Archivos de evidencia

- Montaje.json: escenas modificadas, identificadores y referencias conservadas.
- AuditoriaAudio.json: controladores, fuentes, clips y rutas de salida revisados.
- ValidacionEstructural.json: preservación, alcance y cobertura.
- InformeUnity.json: resultados por escena en Play.
- ComprobarPausaGlobal.cs y UnityVerificacionPlay.log: comprobador y registro de ejecución en la copia temporal.

## Escenas actualizadas

- Assets/Scenes/CInematica FInal/CInematica FInal.unity
- Assets/Scenes/Nivel 1 - escenas/Escena iniciall.unity
- Assets/Scenes/Nivel 1 - escenas/N1 - 1Juanfe.unity
- Assets/Scenes/Nivel 1 - escenas/N1 - 2Angeles.unity
- Assets/Scenes/Nivel 1 - escenas/N1 - 3Alejo.unity
- Assets/Scenes/Nivel 1 - escenas/N1 - 4Esteban.unity
- Assets/Scenes/Nivel 1 - escenas/N1 - 5 Camila-Santiago.unity
- Assets/Scenes/Nivel 1 - escenas/N1- 6Juanfe (desbloqueo trofeo).unity
- Assets/Scenes/Nivel 2 - escenas/1-Angeles.unity
- Assets/Scenes/Nivel 2 - escenas/2-Alejandro.unity
- Assets/Scenes/Nivel 2 - escenas/3 - Felipe.unity
- Assets/Scenes/Nivel 2 - escenas/4- Santiago.unity
- Assets/Scenes/Nivel 2 - escenas/5- Camila.unity
- Assets/Scenes/Nivel 3 - escenas/N3 - 1Angeles.unity
- Assets/Scenes/Nivel 3 - escenas/N3 - 3Alejandro.unity
- Assets/Scenes/Nivel 3 - escenas/N3 - 4Juanfe.unity
- Assets/Scenes/Nivel 3 - escenas/N3 - 5Camila.unity
- Assets/Scenes/SampleScene.unity
