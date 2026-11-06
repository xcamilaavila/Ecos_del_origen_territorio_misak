# Punto de guardado antes de pausa

Fecha local: 2026-11-05 22:24:05 (America/Bogota).

Se copiaron 1226 archivos y se comprobó SHA-256 contra cada original.

Incluye todas las escenas de Assets (también pruebas), metadatos de Assets, scripts C#, prefabs, animaciones, controladores, materiales, shaders, assets serializados, asmdef/asmref y toda la configuración de ProjectSettings y Packages. Incluye EditorBuildSettings.asset con sus estados y orden actuales.

No es una copia multimedia completa: no incluye imágenes, audios ni vídeos binarios. Sus archivos originales permanecen en el proyecto y se guardan sus .meta. No incluye Library, Temp, Logs ni .git. No incluye cambios que Unity o el editor todavía no hayan guardado en disco.

snapshot/ contiene los originales con sus rutas relativas. snapshot.zip contiene la misma copia comprimida. manifest-sha256.json identifica cada archivo por ruta, tamaño y hash. inventario-escenas.json contiene la estructura y campos de las 19 escenas principales; RESUMEN-ESCENAS.md facilita su revisión. git-status-inicial.txt conserva el estado previo de Git; no se hizo commit, reset ni limpieza.

Para revertir un cambio futuro, comparar primero el archivo actual con su copia dentro de snapshot/, seleccionar solo las rutas que se deseen recuperar y verificar su SHA-256 con el manifiesto. Esta revisión no ejecuta ninguna restauración ni elimina archivos creados después del respaldo. Mantener intactos este directorio y sus archivos.

El inventario describe el estado serializado; no constituye una prueba de ejecución en Play o Android.