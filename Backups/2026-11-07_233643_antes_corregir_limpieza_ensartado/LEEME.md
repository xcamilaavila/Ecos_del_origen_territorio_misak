# Correcci?n de limpieza al salir de N3 - 2Santiago

La excepci?n notificada acced?a a RectTransform.localRotation desde EnsartadoAnimaciones.Restaurar, llamado por EnsartadoRitmicoManager.OnDestroy. Unity puede destruir el Canvas y sus im?genes antes que el Manager.

Se comprueba la existencia nativa de cada Image y RectTransform antes de restaurar rotaciones/escalas o cancelar destellos. Los botones de Saltar y Reintentar tambi?n se comprueban antes de retirar sus listeners. Los objetos vivos conservan exactamente sus valores originales.

Cambios limitados a EnsartadoAnimaciones.cs y EnsartadoRitmicoManager.cs. No se modificaron escenas, paneles de pausa, sliders, audio, sprites, velocidades ni reglas. snapshot conserva ambos scripts anteriores. manifest.json registra los hashes del proyecto al iniciar esta correcci?n.

Validaci?n: 140 scripts compilados contra las DLL reales de Unity. Prueba nativa en copia temporal con Unity 6000.5.10f1: 69 comprobaciones correctas, reproduciendo la MissingReferenceException de RectTransform y probando restauraci?n normal/repetida, interfaz destruida, destrucci?n parcial y OnDestroy del Manager con ambos ?rdenes. InformeLimpieza.json y RegresionLimpiezaEnsartado.cs conservan la evidencia. Las pruebas anteriores de propagaci?n no hab?an reproducido el orden espec?fico de destrucci?n del error notificado.

Todos los archivos originales fuera de los dos scripts conservaron su hash durante esta correcci?n. Para comparar o deshacer, usar las copias concretas de snapshot, evitando sobrescribir ediciones posteriores.
