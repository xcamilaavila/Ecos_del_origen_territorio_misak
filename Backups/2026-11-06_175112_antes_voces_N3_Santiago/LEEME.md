# Voces — Nivel 3, N3 - 2Santiago

`snapshot` conserva la escena y los dos scripts antes de esta integración. Los hashes originales están en `manifest.json`. No restaurar toda la escena si después se han guardado cambios nuevos: usar esta copia para comparar los archivos concretos.

Documento consultado en solo lectura: `C:/Users/santi/Escritorio/Audios Santiago.docx`. Las asociaciones siguen la numeración del documento, según la instrucción del usuario; no se escucharon ni transcribieron automáticamente los MP3.

## Dónde configurar

- Objeto nuevo en la raíz: **VozGuiaEnsartado**.
- **Audio Source > Volume**: volumen de las voces, inicialmente 0.9.
- **Remedios Voz Guia > Grabaciones**: diez espacios numerados con descripción y texto de referencia. Asignar/cambiar el campo Audio de cada elemento.
- **Pausa Tras Dialogo**: 2 segundos.
- **EnsartadoRitmicoManager > Voz Guia**: conectado al nuevo objeto. Se reutiliza el servicio de voz de los dos niveles anteriores.

## Grabaciones encontradas

La carpeta contiene **ocho MP3**, no diez: `01` a `07` y `10`.

| Nº | Momento | Archivo / estado |
| --- | --- | --- |
| 01 | Bienvenida al ensartado rítmico | VOZ_H_N3ens_01.mp3 |
| 02 | Instrucciones: 30 aciertos y 10 pérdidas | VOZ_H_N3ens_02.mp3 |
| 03 | «¡VAMOS!» en el comienzo de ambas rondas | VOZ_H_N3ens_03.mp3 |
| 04 | Felicitación blanca y paso a las chaquiras azules | VOZ_H_N3ens_04.mp3 |
| 05 | Felicitación final con la composición de chaquiras | VOZ_H_N3ens_05.mp3 |
| 06 | Derrota en la ronda blanca | VOZ_H_N3ens_06.mp3 |
| 07 | Derrota en la ronda azul | VOZ_H_N3ens_07.mp3 |
| 08 | «Espera a que se alinee» | **Vacío: falta grabación** |
| 09 | «¡Bien!» | **Vacío: falta grabación** |
| 10 | «¡Sigue el ritmo!» al perder una nota | VOZ_H_N3ens_10.mp3 |

Los espacios 08 y 09 funcionan en cuanto se les asigne un AudioClip. Mientras estén vacíos, se conserva el texto sin avisos repetitivos en la consola. Los números 11–14 del documento corresponden a la instrucción fija y los carteles de comienzo/victoria/derrota; conservan su presentación y efectos existentes.

## Comportamiento

Las voces principales empiezan con la escritura. Las transiciones esperan a que terminen tanto el texto como la voz y luego dos segundos. Saltar completa la escritura y corta la voz en el primer clic; tras dos segundos se avanza automáticamente, o un segundo clic permite avanzar antes. Se mantiene oculto durante el minijuego, la cuenta de inicio y los carteles de resultado.

El cartel de comienzo dura como mínimo sus tres segundos originales y también espera a «¡VAMOS!» más la pausa final. El cartel de victoria mantiene su duración antes de la felicitación. Tras la felicitación blanca se juega la ronda azul en la misma escena. La felicitación final, con las seis hileras, es la que permite cargar el destino **N3 - 3Alejandro** ya guardado en el Manager. Sin destino, el final permanece visible; un destino inválido se advierte una sola vez automáticamente y puede reintentarse con Saltar.

Los avisos 08/09/10 son retroalimentación del juego: no detienen las notas y no se superponen con una voz en curso. La explicación de derrota sustituye el aviso breve; Reintentar corta esa explicación antes de comenzar de nuevo. La pausa y la pérdida de foco suspenden la voz, la escritura y las esperas; Reanudar continúa la misma reproducción.

No se alteraron las reglas de 30 aciertos / 10 pérdidas, la velocidad de ambas rondas, posiciones, tamaños, sprites, textos guardados, animaciones, paneles, cámara, Canvas, música, efectos ni sus volúmenes. El servicio compartido añade suspensión local para este Manager y muestra todo el texto al acabar de escribir, evitando recortes al cambiar los avisos instantáneos; N1/N2 conservan su flujo.

## Validación

- Compilación de 127 scripts del proyecto contra 362 referencias reales de Unity/paquetes: correcta. Advertencia previa de un campo sin uso en Benchmark01 de TextMesh Pro.
- 523 comprobaciones de producción de N3 con adaptadores de UI/audio/tiempo: ambas rondas completas, 30 aciertos / 10 pérdidas, todos los clips, espacios vacíos y posteriormente asignados, escritura, Saltar, pausas, foco, derrota/reintento, composición final, destinos vacíos/inválidos y funcionamiento sin referencia de voz.
- Regresión de N1: 207 comprobaciones correctas; N2: 390 correctas.
- 279 documentos YAML válidos. 274 componentes originales conservados salvo el enlace nuevo de voz; referencias y jerarquía válidas. Ocho GUID de MP3 comprobados y dos espacios vacíos.
- 22 archivos protegidos sin cambios, incluidas todas las demás escenas, los scripts de N2 y el modelo de diálogo.
- Falta la comprobación real en Play/Android para escuchar correspondencia, volumen y presentación; los adaptadores no sustituyen esa revisión.

Catálogo completo: `Asignaciones.json`. Los comprobadores reproducibles se encuentran en `Temp/VozEnsartado` (carpeta temporal; este respaldo y su catálogo permanecen fuera de Temp).
