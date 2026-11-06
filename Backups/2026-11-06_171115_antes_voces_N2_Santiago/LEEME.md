# Voces — Nivel 2, 4- Santiago

Copia previa de la escena y sus tres controladores: snapshot. Hashes: manifest.json.
Documento de referencia: C:/Users/santi/Escritorio/Audios Santiago.docx (solo lectura).
Los 12 MP3 existentes de Assets/OST/Audios Voz Guia/Nivel 2 Audios/Santiago audios se asociaron según la numeración de ese documento. La entrada 13 del documento es una victoria genérica alternativa que no se usa en las dos rondas actuales y no tiene grabación.

## Configuración

- Objeto nuevo en la raíz de la escena: VozGuiaHilado.
- Volumen: Audio Source > Volume (0.9 inicial).
- Catálogo: RemediosVozGuia > Grabaciones. Se reutiliza el servicio probado en N1 sin cambiar su código ni la escena del nivel 1.
- Espera después de voz + texto: Pausa Tras Diálogo (2 segundos).
- HiladoTutorialManager, los dos HiladoGameManager y TintadoLanaManager están conectados a ese canal único de voz.

## Comportamiento

Voz y escritura empiezan juntas. Las transiciones esperan a que ambas acaben y luego dos segundos. Saltar completa y corta inmediatamente la voz; otro clic avanza. La pausa detiene la voz, la escritura, las esperas y el minijuego. Las instrucciones de arrastrar siguen esperando la interacción real; Saltar no entrega la lana ni pinta automáticamente.

Se mantiene el cartel de victoria antes de la felicitación de la guía. La felicitación blanca 05 lleva a la selección café 06. Tras terminar café, la felicitación 07 lleva al tintado 09, sin saltarse esa sección. El último diálogo 12 se muestra con las tres lanas preparadas y es el único que permite pasar al destino existente 5- Camila (automáticamente tras voz + texto + dos segundos, o con Saltar).

Ambas derrotas reproducen 08; Reintentar corta esa voz antes de la cuenta de inicio. No se alteraron las reglas de 20 aciertos / 7 pérdidas, estados del huso, movimientos, sprites, posiciones, escalas, Canvas, música, volúmenes anteriores ni ganancias de campanilla/fricción.

## Validación

- Compilación de los scripts del proyecto contra las DLL reales de Unity: correcta; solo advertencia anterior en Benchmark01 de TextMesh Pro.
- 390 comprobaciones de código de producción con adaptadores de UI/audio/corrutinas: correctas. Recorridos con y sin Saltar, ambas lanas, derrota/reintento en las dos, 20 aciertos, cambios de sprite en 8/15/20, tintado, pausa y destino final.
- YAML y GUID de las 12 grabaciones validados; todos los componentes originales mantienen sus campos, salvo referencias nuevas.
- Hashes del servicio compartido y de las demás escenas (incluida N1 - 5) sin cambios.
- Falta comprobar en Play/Android las voces reales, el volumen y la presentación. Las correspondencias se tomaron del documento; no se escucharon ni transcribieron los archivos automáticamente.

## Correspondencias

| Nº | Momento | Audio |
| --- | --- | --- |
| 1 | Explicación del volante de huso: | VOZ_M_N2hil_01.mp3 |
| 2 | Selección de la primera lana: | VOZ_M_N2hil_02.mp3 |
| 3 | Al colocar la lana en el huso — se utiliza tanto con la blanca como con la café: | VOZ_M_N2hil_03.mp3 |
| 4 | Explicación del minijuego — compartida por ambas lanas: | VOZ_M_N2hil_04.mp3 |
| 5 | Al completar la lana blanca: | VOZ_M_N2hil_05.mp3 |
| 6 | Selección de la lana café: | VOZ_M_N2hil_06.mp3 |
| 7 | Al completar la lana café: esta es la frase que quedó guardada en la escena. | VOZ_M_N2hil_07.mp3 |
| 8 | Al perder el minijuego — compartido por ambas rondas: | VOZ_M_N2hil_08.mp3 |
| 9 | Introducción al tintado: | VOZ_M_N2hil_09.mp3 |
| 10 | Instrucción para aplicar el tinte: | VOZ_M_N2hil_10.mp3 |
| 11 | Después de pintar la lana: | VOZ_M_N2hil_11.mp3 |
| 12 | Con las tres lanas preparadas: | VOZ_M_N2hil_12.mp3 |