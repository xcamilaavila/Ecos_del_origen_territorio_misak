# Respaldo anterior al ajuste del ancho de los carteles

Se guardaron las 20 escenas y sus metadatos tal como estaban en disco, incluidos los cambios locales del equipo. Original/ conserva las rutas relativas. Manifest.json registra el estado previo de Assets, Packages y ProjectSettings; no es una copia de todos esos recursos.

La intervención agrega PanelAnchoPantalla.cs y su .meta en Assets/Santiago/Scripts y conecta ese componente a las 33 imágenes enumeradas en Plan.json. No modifica los RectTransform ni el texto, los botones, las cámaras, la configuración de Canvas o la lógica del juego.

Para revertir únicamente esta intervención, con Unity fuera de Play y previa revisión de cambios posteriores, restaurar desde Original/ las 11 escenas incluidas en Plan.json y retirar los dos archivos nuevos del componente. No reemplazar otras escenas o scripts que tengan modificaciones posteriores. Este respaldo conserva los cambios existentes antes de la intervención, no el estado original del repositorio.
