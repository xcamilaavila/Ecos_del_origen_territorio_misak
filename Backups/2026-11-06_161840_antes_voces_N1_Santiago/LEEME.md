# Voces del guía — N1 - 5 Camila-Santiago

Implementado únicamente en Assets/Scenes/Nivel 1 - escenas/N1 - 5 Camila-Santiago.unity.
El documento Audios Santiago.docx se leyó como guion de referencia; no se modificó.

La copia anterior a los cambios está en snapshot y sus hashes en manifest.json.
Se conservan todos los campos originales de la escena, incluida su cámara, la estética del Canvas, las fuentes de música/efectos y el menú de pausa. Solo se añadieron las referencias de voz y el objeto raíz VozGuiaRemedios.

## Configuración editable

- Volumen: VozGuiaRemedios > Audio Source > Volume (valor inicial 0.9).
- Audios: VozGuiaRemedios > RemediosVozGuia > Grabaciones. Cada entrada contiene número del documento, momento, texto de referencia y AudioClip.
- Pausa después del diálogo: RemediosVozGuia > Pausa Tras Diálogo (2 segundos).
- Falta VOZ_H_N1rem_06.mp3. Su entrada 06 queda vacía; el texto se escribe y el juego sigue. Al tener el archivo, arrastrarlo a esa entrada.
- La entrada 19 repite el aviso 13 de caléndula y utiliza esa grabación para menta.
- La entrada 30 es la variante del globo de derrota y reutiliza el audio 29.

## Flujo

Se inicia la voz junto con la escritura. Las transiciones narrativas esperan a que ambas terminen y después cuentan dos segundos. Primer toque en Saltar durante la voz/escritura: texto completo, voz detenida y espera de dos segundos; otro toque: avance inmediato. Un mismo clic del botón compartido no puede saltar también el nuevo diálogo.

Las instrucciones interactivas (llenar vasos, arrastrar plantas) permanecen esperando la acción del jugador; Saltar no resuelve esas acciones. Durante el minijuego y los carteles de resultados se mantiene oculto Saltar, como antes. Tras el cartel de victoria vuelve el guía, reproduce 28 y permite Saltar. La derrota reproduce 29 en su globo; Reintentar corta esa voz antes de la nueva cuenta de inicio.

El cierre 32 y 33 ahora también puede avanzar automáticamente al terminar texto + voz + dos segundos, conservando el destino existente N1- 6Juanfe (desbloqueo trofeo).

La voz utiliza un AudioSource independiente en 2D y respeta AudioListener.pause y PausaGlobal. Escritura y espera final también quedan detenidas al pausar. No se modificaron las ganancias ni la música anterior.

## Código y pruebas

Código nuevo dentro de Assets/Santiago/Scripts: DialogoGuia.cs y RemediosVozGuia.cs, con sus .meta.
Se integró el servicio opcional en los cinco controladores de introducción, agua, plantas, batido y cierre. Si no se asigna ese servicio, se conserva la ruta de funcionamiento anterior.

- Compilación contra las DLL reales de Unity: correcta (solo advertencia preexistente en Benchmark01 de TextMesh Pro).
- 207 comprobaciones automatizadas de código de producción con adaptadores de UI/audio/corrutinas: correctas. Incluyen recorrido completo con tres plantas, con/sin Saltar, pausa de voz/texto/espera, derrota y reintento, victoria, cierre y cambio de escena, error de carga y audio ausente.
- YAML: 529 documentos, sin IDs duplicados ni referencias locales faltantes; 524 documentos originales conservados salvo referencias nuevas; los 30 MP3 aparecen asociados a sus GUID reales.
- Falta comprobar en Play/Android el sonido real, el volumen y la presentación de los diálogos. No se transcribió ni escuchó automáticamente el audio: las correspondencias provienen del documento del usuario.

## Correspondencias

| Nº | Momento | Audio |
| --- | --- | --- |
| 1 | Introducción: | VOZ_H_N1rem_01.mp3 |
| 2 | Explicación inicial: | VOZ_H_N1rem_02.mp3 |
| 3 | Al comenzar a llenar los vasos: | VOZ_H_N1rem_03.mp3 |
| 4 | Si intentas llenar un vaso que ya tiene agua: | VOZ_H_N1rem_04.mp3 |
| 5 | Al llenar el primer vaso: | VOZ_H_N1rem_05.mp3 |
| 6 | Al llenar el segundo vaso: | Sin archivo; campo preparado |
| 7 | Al completar los tres vasos: | VOZ_H_N1rem_07.mp3 |
| 8 | Selección de caléndula: | VOZ_H_N1rem_08.mp3 |
| 9 | Al tomar la caléndula: | VOZ_H_N1rem_09.mp3 |
| 10 | Si cancelas el arrastre de la caléndula: | VOZ_H_N1rem_10.mp3 |
| 11 | Al colocar la caléndula: | VOZ_H_N1rem_11.mp3 |
| 12 | Beneficios de la caléndula: | VOZ_H_N1rem_12.mp3 |
| 13 | Antes de revolver la caléndula: | VOZ_H_N1rem_13.mp3 |
| 14 | Selección de menta: | VOZ_H_N1rem_14.mp3 |
| 15 | Al tomar la menta: | VOZ_H_N1rem_15.mp3 |
| 16 | Si cancelas el arrastre de la menta: | VOZ_H_N1rem_16.mp3 |
| 17 | Al colocar la menta: | VOZ_H_N1rem_17.mp3 |
| 18 | Beneficios de la menta: | VOZ_H_N1rem_18.mp3 |
| 19 | Antes de revolver la menta — mismo texto que en caléndula: | VOZ_H_N1rem_13.mp3 |
| 20 | Selección de siempreviva: | VOZ_H_N1rem_20.mp3 |
| 21 | Al tomar la siempreviva: | VOZ_H_N1rem_21.mp3 |
| 22 | Si cancelas el arrastre de la siempreviva: | VOZ_H_N1rem_22.mp3 |
| 23 | Al colocar la siempreviva: | VOZ_H_N1rem_23.mp3 |
| 24 | Beneficios de la siempreviva: | VOZ_H_N1rem_24.mp3 |
| 25 | Antes de revolver la siempreviva: | VOZ_H_N1rem_25.mp3 |
| 26 | Si colocas cualquier planta en un vaso ocupado: | VOZ_H_N1rem_26.mp3 |
| 27 | Instrucción alternativa de batido: está configurada como respaldo; se utiliza si no se recibe el aviso específico de la planta. | VOZ_H_N1rem_27.mp3 |
| 28 | Al ganar el batido — se repite para cada planta: | VOZ_H_N1rem_28.mp3 |
| 29 | Mensaje de derrota configurado en el controlador de batido: | VOZ_H_N1rem_29.mp3 |
| 30 | Variante escrita en el cuadro del panel de derrota: | VOZ_H_N1rem_29.mp3 |
| 31 | Al terminar las tres aguas medicinales: | VOZ_H_N1rem_31.mp3 |
| 32 | Dato final sobre la caléndula: | VOZ_H_N1rem_32.mp3 |
| 33 | Despedida del nivel: | VOZ_H_N1rem_33.mp3 |