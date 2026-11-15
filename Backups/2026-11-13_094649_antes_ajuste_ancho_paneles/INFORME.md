# Ajuste de los fondos de comienzo, victoria y derrota — 13 de noviembre de 2026

## Resultado

Se conectó PanelAnchoPantalla a 33 imágenes en 11 escenas. Se reconocieron por los sprites Panel comenzar.png, Panel victoria.png y Panel derrota.png, incluidos sus usos en introducciones y en ambas rondas de hilado. Plan.json y Montaje.json enumeran todos los objetos.

El componente modifica únicamente las posiciones horizontales de los vértices dibujados por Image. Amplía el fondo hasta los extremos de pantalla sin reducir un fondo que ya los sobrepasa. Añade un desborde del 1 % por lado para cubrir los pequeños márgenes transparentes de los sprites. Conserva la altura proyectada, UV, colores y transparencia. El efecto se actualiza al cambiar la resolución, la transformación o la cámara.

El texto y los botones conservan sus RectTransform originales: no reciben este efecto. No se modifican cámaras, CanvasScaler, sprites, audio, estados de activación ni controladores de juego existentes. Solo se agregó PanelAnchoPantalla.cs y su .meta en Assets/Santiago/Scripts, y las referencias del componente en las 11 escenas.

## Verificación

- Unity real 6000.5.10f1 en una copia temporal, con una identidad de preferencias independiente del juego.
- Resoluciones: 1920 × 1080, 2400 × 1080, 2340 × 1080, 2560 × 1080 y 1600 × 1200.
- 165 casos de imagen/resolución, 17,485 comprobaciones y cero casos fallidos o errores del juego registrados.
- Se comprobó cobertura horizontal en la malla del efecto y en la entregada a CanvasRenderer; altura, UV y colores conservados; layout intacto; escalas temporales de 0,65 y 1,12 para simular la animación del cartel. Incluye la escena de esquilado que usa Canvas World Space.
- Capturas representativas en Full HD y formato ancho, con los recursos de tipografía del proyecto. Las letras conservan sus proporciones; las imágenes llegan hasta los bordes. Capturas/ guarda ejemplos.
- Comparación de archivos con el respaldo previo: los 1.655 Transform/RectTransform de las 20 escenas permanecen idénticos. Al retirar del texto YAML únicamente las adiciones del componente, cada escena coincide byte por byte con su copia previa. Todos los archivos preexistentes fuera de las 11 escenas conservan su hash.

Las pruebas aíslan los carteles: los controladores de juego se suspenden solamente en la copia de prueba y se activan los paneles para inspeccionarlos. Algunas capturas pueden mostrar textos de ejemplo o elementos que en el flujo normal se ocultan o actualizan; no se guardan estos estados en el proyecto original. Esto verifica el ajuste visual, no sustituye recorrer todas las mecánicas ni probar una APK en dispositivos. No se generó ni instaló una APK.

El Editor presenta una incidencia conocida de indexación de UnityEditor.Search en algunas aperturas y un aviso de API obsoleta en el generador de pantallas existente. No son errores de los scripts de juego y no se modificaron como parte de esta intervención.

## Respaldo

Original/ conserva las 20 escenas tal como estaban guardadas antes de esta intervención, incluidos los cambios locales previos del equipo. LEEME.md contiene las instrucciones de reversión. Manifest.json registra los hashes originales de Assets, Packages y ProjectSettings; no equivale a un respaldo de todos esos recursos.
