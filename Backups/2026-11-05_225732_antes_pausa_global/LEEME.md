# Pausa común en todas las escenas

Copia tomada antes de extender el menú de pausa. Fecha local: 2026-11-05.

## Copia de seguridad

- snapshot conserva los archivos C#, escenas Unity y metadatos de Assets, además de ProjectSettings y Packages.
- manifest-sha256.json registra 1150 archivos de la versión anterior.
- No se copiaron los binarios de imágenes, sonidos o videos. Estos no se modificaron durante la implementación.
- La copia anterior 2026-11-05_222109_antes_pausa también se conserva.
- Para un retroceso, comparar y restaurar solo los archivos afectados desde snapshot, conservando cualquier trabajo posterior del equipo. El archivo nuevo Assets/Santiago/Scripts/PausaGlobal.cs y su .meta no existían en esta copia.

## Implementación

- Se replicó el menú guardado de N3 - 2Santiago en las otras 18 escenas de Assets/Scenes.
- Marco.png, botonSaltar.png y Pausa.png conservan los sprites, tintes y transformaciones del modelo del usuario.
- CanvasPausaSantiago es un Canvas independiente Overlay (1920x1080, match 0.5, orden 1000); no se alteraron cámaras ni Canvas existentes.
- PausaEnsartadoController conserva su nombre y GUID para no romper la escena original; ahora sirve para cualquier nivel sin exigir un EnsartadoRitmicoManager.
- Destino editable: CanvasPausaSantiago > PausaEnsartadoController > Escena Menú Principal. Valor actual: N1 - 1Juanfe.
- Solo N1 - 1Juanfe asigna Panel Menú Principal al objeto Menu (1198255742). El icono inicia oculto y se activa cuando Empezar desactiva ese objeto.
- PausaGlobal congela el reloj sin escala y las esperas de las corrutinas. Los scripts existentes solo recibieron protecciones de pausa y accesos a ese reloj; se conservaron los valores de escena y los textos originales.
- Se bloquean los raycasters de juego; el Canvas de pausa sigue recibiendo entrada. El toque inicial de pausa y el de reanudar no avanzan el diálogo.
- AudioListener, excepciones de audio, animadores, videos, partículas y secuencias conservan y recuperan su estado anterior. Los videos que ya estaban detenidos no se inician al reanudar.
- Las escenas sin EventSystem recibieron uno (SampleScene y Escena iniciall).
- Build Settings permanece sin cambios; también se incluyó la cinemática final aunque no está en la lista de compilación actual.

## Validación

- Compilación C# contra las DLL reales de Unity: correcta. Solo queda la advertencia preexistente de un campo sin uso en Benchmark01 de TextMesh Pro.
- 100 comprobaciones existentes del ensartado y 32 adicionales de pausa global: correctas con adaptadores de prueba; no sustituyen una prueba visual en Unity/Android.
- 19 escenas YAML válidas, exactamente un controlador y un EventSystem por escena, sin referencias locales faltantes ni IDs duplicados.
- 5045 documentos originales de las escenas preservados (ignorando únicamente terminadores de línea finales). N3 - 2Santiago no requirió cambiar su archivo de escena.
- validacion-pausa-global.json contiene el resultado por escena.
- Aún se debe probar en Play y Android la presentación y la interacción real de cada nivel.

## Escenas cubiertas

- Assets/Scenes/SampleScene.unity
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
- Assets/Scenes/Nivel 3 - escenas/N3 - 2Santiago.unity
- Assets/Scenes/Nivel 3 - escenas/N3 - 3Alejandro.unity
- Assets/Scenes/Nivel 3 - escenas/N3 - 4Juanfe.unity
- Assets/Scenes/Nivel 3 - escenas/N3 - 5Camila.unity