# Estimación de almacenamiento Android

Fecha: 8 de noviembre de 2026. Análisis sin modificar escenas, recursos ni opciones de importación.

## Resultado orientativo

Para una build normal, sin Development Build y con una arquitectura, el rango estimado del APK es **220–330 MB** (MB decimales). Como referencia central aproximada: **280 MB**.

El espacio total atribuido a la aplicación instalada se presupuesta de forma más conservadora en **300–500 MB**. Este segundo rango es menos preciso: no se ha instalado un APK y depende del empaquetado, las bibliotecas nativas, la versión de Android y los datos/caché del dispositivo. No se ha medido almacenamiento real instalado ni el espacio temporal necesario durante la instalación.

## Mediciones y supuestos

Se analizaron las dependencias de las 19 escenas habilitadas y los recursos de las carpetas Resources mediante AssetDatabase.GetDependencies en una copia temporal de Unity 6000.5.10f1. La configuración leída usa IL2CPP y ARMv7. No se cambió a Android el proyecto original ni se generó un APK.

| Categoría | Base del cálculo |
|---|---:|
| Texturas antes de comprimir el contenedor APK | ≈179,4 MB estimados |
| Audios comprimidos importados en la copia del Editor | ≈51,9 MB medidos |
| Videos, salida del importador en la copia del Editor | ≈57,2 MB medidos |

Texturas: se consultaron dimensiones de origen, límite de tamaño, mipmaps y formato automático/override Android. Predomina ASTC 6×6 (≈126,2 MB), junto a ASTC 4×4 (≈0,35 MB), RGBA32 (≈44,3 MB), RGB24 (≈8,5 MB) y Alpha8. El cálculo usa bloques ASTC de 16 bytes y redimensionado al máximo configurado. No es una importación/empaquetado Android real; algunos detalles de redimensionado y recursos de Editor que se descartan pueden variar el total.

Audio: se sumaron los archivos de artefacto comprimidos, no el tamaño PCM descomprimido del clip en memoria. Se midieron 189 audios; ninguno tiene override Android. La codificación Vorbis se mantiene como referencia, aunque el build definitivo puede variar. Los metadatos de artefactos aportan un margen pequeño.

Video: la cinemática inicial aporta ≈17,1 MB y la final ≈40,1 MB de salida importada. El resultado final en Android depende del transcodificador y la configuración de la plataforma.

Para estimar el APK se supusieron rangos de compresión ZIP: 65–100 % del tamaño ASTC, 20–65 % de las texturas sin comprimir, 96–100 % de audio comprimido y 98–100 % de video. Se añadió un presupuesto de 25–55 MB para motor, código IL2CPP, fuentes, shaders y otros datos. El modelo da ≈224–325 MB, redondeado a 220–330 MB. **Estos porcentajes y el presupuesto son heurísticos, no una medición de un APK real.**

Cambiar arquitecturas, opciones de desarrollo, formatos de textura/video o paquetes puede sacar la build de este rango. La cifra exacta se obtiene del APK y del Build Report; el tamaño instalado debe medirse en el dispositivo.

Las carpetas Library, Temp y Backups no forman parte del cálculo del contenido del juego. No se sumó el tamaño de toda la carpeta de trabajo.
