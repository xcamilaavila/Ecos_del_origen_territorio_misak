#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Menú: Ecos del Origen > Construir pantallas de cierre
//
// Arma en la escena "Puntuacion" las tres pantallas del cierre con las imágenes de
// Assets/Esteban/UI Cierre y las conecta con CierreExperiencia:
//   1. Panel final (FIN + Continuar)
//   2. Registro del nombre (campo + Registrar mi progreso)
//   3. Clasificación (tabla + Volver al inicio)
// También agrega Puntuacion y CInematica FInal al Build Settings si faltan.
// Se puede volver a ejecutar: borra lo que creó antes y lo arma de nuevo.
public static class ConstruirPantallasCierre
{
    const string CarpetaUI = "Assets/Esteban/UI Cierre/";
    const string RutaEscena = "Assets/Scenes/Puntuacion.unity";
    const string RutaCinematica = "Assets/Scenes/CInematica FInal/CInematica FInal.unity";
    const string NombreCanvas = "CanvasCierre";

    // Zona del pergamino dentro de cada marco (fracción de la imagen: izq, abajo, der, arriba)
    static readonly Vector4 InteriorMarcoPequeno = new Vector4(0.264f, 0.362f, 0.735f, 0.770f);
    static readonly Vector4 InteriorMarcoGrande = new Vector4(0.267f, 0.241f, 0.719f, 0.860f);

    static readonly Color Cafe = new Color(0.30f, 0.16f, 0.06f);
    static readonly Color Crema = new Color(1f, 0.96f, 0.86f);
    static readonly Color RojoError = new Color(0.70f, 0.12f, 0.08f);

    [MenuItem("Ecos del Origen/Construir pantallas de cierre")]
    public static void Construir()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        PrepararImagenes();
        Sprite fondo = Cargar("fondo.jpg");
        Sprite marcoPequeno = Cargar("marco_pequeno.png");
        Sprite marcoGrande = Cargar("marco_grande.png");
        Sprite boton = Cargar("boton.png");
        Sprite campo = Cargar("campo_nombre.png");
        Sprite fila = Cargar("fila.png");
        Sprite tituloFin = Cargar("titulo_fin.png");
        if (new[] { fondo, marcoPequeno, marcoGrande, boton, campo, fila, tituloFin }.Any(s => s == null))
        {
            EditorUtility.DisplayDialog("Cierre", "Faltan imágenes en " + CarpetaUI, "OK");
            return;
        }

        var escena = EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);

        // Limpiar una construcción anterior
        foreach (var go in escena.GetRootGameObjects())
            if (go.name == NombreCanvas || go.name == "EventSystem") Object.DestroyImmediate(go);

        CierreExperiencia cierre = Object.FindFirstObjectByType<CierreExperiencia>();
        if (cierre == null) cierre = new GameObject("CierreExperiencia").AddComponent<CierreExperiencia>();

        // Canvas
        var canvasGO = new GameObject(NombreCanvas, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        RectTransform raiz = canvasGO.GetComponent<RectTransform>();

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // Fondo compartido (cubre toda la pantalla)
        var imgFondo = CrearImagen(raiz, "Fondo", fondo, false);
        Estirar(imgFondo.rectTransform, 0, 0, 1, 1);
        imgFondo.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        imgFondo.GetComponent<AspectRatioFitter>().aspectRatio = fondo.rect.width / fondo.rect.height;
        imgFondo.raycastTarget = false;

        // ---------- 1. Panel final ----------
        var panelFinal = CrearPanel(raiz, "PanelFinal");
        var interiorFinal = CrearMarco(panelFinal, marcoPequeno, 900f, InteriorMarcoPequeno);
        var fin = CrearImagen(interiorFinal, "TituloFIN", tituloFin, true);
        Estirar(fin.rectTransform, 0.08f, 0.40f, 0.92f, 0.96f);
        var botonContinuar = CrearBoton(interiorFinal, "BotonContinuar", boton, "Continuar", 0.18f, 0.06f, 0.82f, 0.32f);

        // ---------- 2. Registro del nombre ----------
        var panelRegistro = CrearPanel(raiz, "PanelRegistro");
        var interiorReg = CrearMarco(panelRegistro, marcoPequeno, 900f, InteriorMarcoPequeno);
        var titulo = CrearTexto(interiorReg, "Titulo", "Escribe tu nombre:", 40, FontStyles.Bold, Cafe);
        Estirar(titulo.rectTransform, 0.03f, 0.74f, 0.97f, 0.97f);

        var campoGO = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        campoGO.name = "CampoNombre";
        campoGO.transform.SetParent(interiorReg, false);
        Estirar((RectTransform)campoGO.transform, 0.03f, 0.48f, 0.97f, 0.71f);
        var imgCampo = campoGO.GetComponent<Image>();
        imgCampo.sprite = campo;
        imgCampo.type = Image.Type.Simple;
        imgCampo.color = Color.white;
        var input = campoGO.GetComponent<TMP_InputField>();
        input.pointSize = 30;
        input.textComponent.color = Cafe;
        input.textComponent.alignment = TextAlignmentOptions.Center;
        if (input.placeholder is TMP_Text ph)
        {
            ph.text = "Tu nombre";
            ph.color = new Color(Cafe.r, Cafe.g, Cafe.b, 0.45f);
            ph.alignment = TextAlignmentOptions.Center;
            ph.fontStyle = FontStyles.Italic;
        }
        input.characterLimit = 15;

        var error = CrearTexto(interiorReg, "TextoError", "", 20, FontStyles.Normal, RojoError);
        Estirar(error.rectTransform, 0.03f, 0.34f, 0.97f, 0.47f);
        var botonRegistrar = CrearBoton(interiorReg, "BotonRegistrar", boton, "Registrar mi progreso", 0.06f, 0.05f, 0.94f, 0.32f);

        // ---------- 3. Clasificación ----------
        var panelClas = CrearPanel(raiz, "PanelClasificacion");
        var interiorClas = CrearMarco(panelClas, marcoGrande, 1000f, InteriorMarcoGrande);

        var encabezado = new GameObject("Encabezado", typeof(RectTransform)).GetComponent<RectTransform>();
        encabezado.SetParent(interiorClas, false);
        Estirar(encabezado, 0.02f, 0.905f, 0.98f, 0.99f);
        CrearColumnas(encabezado, "Posición", "Nombre", "Tiempo", FontStyles.Bold, 20);

        var contenido = new GameObject("Filas", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
        contenido.SetParent(interiorClas, false);
        Estirar(contenido, 0.02f, 0.165f, 0.98f, 0.90f);
        var vlg = contenido.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 3;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Plantilla de fila (desactivada)
        var filaImg = CrearImagen(contenido, "PlantillaFila", fila, false);
        filaImg.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;
        var textosFila = CrearColumnas(filaImg.rectTransform, "1", "Nombre", "00:00", FontStyles.Normal, 20);
        var filaComp = filaImg.gameObject.AddComponent<FilaClasificacion>();
        var soFila = new SerializedObject(filaComp);
        soFila.FindProperty("textoPosicion").objectReferenceValue = textosFila[0];
        soFila.FindProperty("textoNombre").objectReferenceValue = textosFila[1];
        soFila.FindProperty("textoTiempo").objectReferenceValue = textosFila[2];
        soFila.FindProperty("fondo").objectReferenceValue = filaImg;
        soFila.FindProperty("colorNormal").colorValue = new Color(1f, 1f, 1f, 0.75f);
        soFila.FindProperty("colorJugador").colorValue = new Color(1f, 0.62f, 0.25f, 1f);
        soFila.ApplyModifiedPropertiesWithoutUndo();
        filaImg.gameObject.SetActive(false);

        var botonMenu = CrearBoton(interiorClas, "BotonVolver", boton, "Volver al inicio", 0.10f, 0.02f, 0.90f, 0.15f);

        // Ocultar paneles (CierreExperiencia los muestra)
        panelFinal.gameObject.SetActive(false);
        panelRegistro.gameObject.SetActive(false);
        panelClas.gameObject.SetActive(false);

        // ---------- Conectar con CierreExperiencia ----------
        var so = new SerializedObject(cierre);
        so.FindProperty("mostrarAlIniciar").boolValue = true;
        so.FindProperty("panelFinal").objectReferenceValue = panelFinal.gameObject;
        so.FindProperty("botonContinuar").objectReferenceValue = botonContinuar;
        so.FindProperty("panelRegistro").objectReferenceValue = panelRegistro.gameObject;
        so.FindProperty("campoNombre").objectReferenceValue = input;
        so.FindProperty("botonRegistrar").objectReferenceValue = botonRegistrar;
        so.FindProperty("textoError").objectReferenceValue = error;
        so.FindProperty("panelClasificacion").objectReferenceValue = panelClas.gameObject;
        so.FindProperty("contenedorFilas").objectReferenceValue = contenido;
        so.FindProperty("plantillaFila").objectReferenceValue = filaComp;
        so.FindProperty("botonMenu").objectReferenceValue = botonMenu;
        so.FindProperty("puestosVisibles").intValue = 10;
        if (string.IsNullOrEmpty(so.FindProperty("escenaMenu").stringValue))
            so.FindProperty("escenaMenu").stringValue = "N1 - 1Juanfe";
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AgregarABuild(RutaCinematica);
        AgregarABuild(RutaEscena);

        EditorUtility.DisplayDialog("Cierre", "Listo: pantallas de cierre armadas en la escena Puntuacion.", "OK");
    }

    // ------------------------------------------------------------

    static void PrepararImagenes()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CarpetaUI.TrimEnd('/') }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (imp == null) continue;
            bool cambio = imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled || imp.maxTextureSize < 4096;
            if (!cambio) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 4096;
            imp.SaveAndReimport();
        }
    }

    static Sprite Cargar(string archivo) => AssetDatabase.LoadAssetAtPath<Sprite>(CarpetaUI + archivo);

    static RectTransform CrearPanel(RectTransform padre, string nombre)
    {
        var rt = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        Estirar(rt, 0, 0, 1, 1);
        return rt;
    }

    // Marco centrado con la altura indicada; devuelve el área del pergamino para poner contenido.
    static RectTransform CrearMarco(RectTransform panel, Sprite sprite, float alto, Vector4 interior)
    {
        var img = CrearImagen(panel, "Marco", sprite, false);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(alto * sprite.rect.width / sprite.rect.height, alto);
        rt.anchoredPosition = Vector2.zero;

        var area = new GameObject("Contenido", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(rt, false);
        Estirar(area, interior.x, interior.y, interior.z, interior.w);
        return area;
    }

    static Image CrearImagen(RectTransform padre, string nombre, Sprite sprite, bool conservarProporcion)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = conservarProporcion;
        return img;
    }

    static TextMeshProUGUI CrearTexto(RectTransform padre, string nombre, string texto, float tamano, FontStyles estilo, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = texto;
        t.fontSize = tamano;
        t.enableAutoSizing = true;
        t.fontSizeMin = 12;
        t.fontSizeMax = tamano;
        t.fontStyle = estilo;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    static Button CrearBoton(RectTransform padre, string nombre, Sprite sprite, string texto, float x0, float y0, float x1, float y1)
    {
        var img = CrearImagen(padre, nombre, sprite, true);
        Estirar(img.rectTransform, x0, y0, x1, y1);
        var b = img.gameObject.AddComponent<Button>();
        var colores = b.colors;
        colores.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = colores;

        var t = CrearTexto(img.rectTransform, "Texto", texto, 28, FontStyles.Bold, Crema);
        Estirar(t.rectTransform, 0.12f, 0.15f, 0.88f, 0.85f);
        return b;
    }

    static TextMeshProUGUI[] CrearColumnas(RectTransform fila, string a, string b, string c, FontStyles estilo, float tamano)
    {
        var t1 = CrearTexto(fila, "Posicion", a, tamano, estilo, Cafe);
        Estirar(t1.rectTransform, 0.00f, 0, 0.20f, 1);
        var t2 = CrearTexto(fila, "Nombre", b, tamano, estilo, Cafe);
        Estirar(t2.rectTransform, 0.20f, 0, 0.72f, 1);
        var t3 = CrearTexto(fila, "Tiempo", c, tamano, estilo, Cafe);
        Estirar(t3.rectTransform, 0.72f, 0, 1.00f, 1);
        return new[] { (TextMeshProUGUI)t1, t2, t3 };
    }

    static void Estirar(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    static void AgregarABuild(string ruta)
    {
        var lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (lista.Any(s => s.path == ruta)) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ruta) == null) return;
        lista.Add(new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = lista.ToArray();
    }
}
#endif
