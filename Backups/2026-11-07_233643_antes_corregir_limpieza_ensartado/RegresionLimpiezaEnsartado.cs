#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Santiago.Ensartado;

public static class RegresionLimpiezaEnsartado
{
    [Serializable] public class Informe
    {
        public bool success, originalMissingReferenceReproduced;
        public int checks;
        public string engine, error;
        public List<string> cases = new List<string>();
    }
    static Informe report;
    sealed class Fixture
    {
        public GameObject root;
        public Image[] white, blue, final, notes;
        public Image glowWhite, glowBlue;
        public EnsartadoAnimaciones animations;
        public readonly Dictionary<Image, Quaternion> rotations = new Dictionary<Image, Quaternion>();
        public readonly Dictionary<Image, Vector3> scales = new Dictionary<Image, Vector3>();
        public Fixture()
        {
            root = new GameObject("FixtureLimpieza");
            white = Images("White", 3); blue = Images("Blue", 3); final = Images("Final", 6); notes = Images("Note", 2);
            glowWhite = Images("GlowWhite", 1)[0]; glowBlue = Images("GlowBlue", 1)[0];
            animations = new EnsartadoAnimaciones(white, blue, final, glowWhite, glowBlue, new EnsartadoAnimaciones.Ajustes());
            foreach (Image note in notes) animations.ActivarNota(note);
            animations.MostrarDestello(false);
            animations.Actualizar(.27f, false, false, true);
        }
        Image[] Images(string prefix, int count)
        {
            var result = new Image[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(prefix + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(root.transform, false);
                var image = go.GetComponent<Image>();
                image.rectTransform.localRotation = Quaternion.Euler(0, 0, 12 + i * 3);
                image.rectTransform.localScale = new Vector3(1.2f + i * .1f, .9f, 1);
                image.fillAmount = .5f;
                rotations.Add(image, image.rectTransform.localRotation);
                scales.Add(image, image.rectTransform.localScale);
                result[i] = image;
            }
            return result;
        }
        public void CheckLiveRestored()
        {
            foreach (var group in new[] {white, blue, final}) foreach (Image image in group)
                if (image != null) Check(Quaternion.Angle(image.rectTransform.localRotation, rotations[image]) < .001f, "Rotación original conservada");
            foreach (Image note in notes) if (note != null)
                Check(Vector3.Distance(note.rectTransform.localScale, scales[note]) < .0001f, "Escala original de nota conservada");
            foreach (Image glow in new[] {glowWhite, glowBlue}) if (glow != null)
            {
                Check(!glow.gameObject.activeSelf, "Destello desactivado");
                Check(Vector3.Distance(glow.rectTransform.localScale, scales[glow]) < .0001f, "Escala original de destello conservada");
            }
        }
    }
    static void Check(bool ok, string message) { report.checks++; if (!ok) throw new Exception(message); }
    static void Set(object target, string field, object value) => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    static void Cleanup(EnsartadoRitmicoManager manager) => typeof(EnsartadoRitmicoManager).GetMethod("OnDestroy", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(manager, null);

    public static void Run()
    {
        if (Application.dataPath.IndexOf("ProyectoVerificacionUnity", StringComparison.OrdinalIgnoreCase) < 0)
            throw new InvalidOperationException("Esta prueba solo se ejecuta en la copia temporal.");
        report = new Informe { engine = Application.unityVersion };
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var live = new Fixture();
            live.animations.Restaurar(); live.CheckLiveRestored();
            live.animations.Restaurar(); live.CheckLiveRestored();
            report.cases.Add("Objetos vivos: restauración correcta y repetible");
            UnityEngine.Object.DestroyImmediate(live.root);

            var destroyed = new Fixture(); var rect = destroyed.white[0].rectTransform;
            UnityEngine.Object.DestroyImmediate(destroyed.root);
            try { rect.localRotation = Quaternion.identity; }
            catch (MissingReferenceException) { report.originalMissingReferenceReproduced = true; }
            Check(report.originalMissingReferenceReproduced, "Reproducción nativa del RectTransform destruido");
            destroyed.animations.Restaurar(); destroyed.animations.Restaurar(); destroyed.animations.CancelarDestellos();
            report.cases.Add("Canvas destruido antes de la limpieza: sin excepción");

            var mixed = new Fixture();
            foreach (Image image in new[] { mixed.white[0], mixed.blue[1], mixed.final[2], mixed.notes[0], mixed.glowWhite })
                UnityEngine.Object.DestroyImmediate(image.gameObject);
            mixed.animations.Restaurar(); mixed.CheckLiveRestored();
            report.cases.Add("Destrucción parcial: se omiten objetos destruidos y se restauran los restantes");
            UnityEngine.Object.DestroyImmediate(mixed.root);

            foreach (bool uiFirst in new[] { true, false })
            {
                var f = new Fixture();
                var skip = new GameObject("Skip", typeof(RectTransform), typeof(Button)); skip.transform.SetParent(f.root.transform);
                var retry = new GameObject("Retry", typeof(RectTransform), typeof(Button)); retry.transform.SetParent(f.root.transform);
                var owner = new GameObject("Manager"); var manager = owner.AddComponent<EnsartadoRitmicoManager>();
                Set(manager, "configurado", true); Set(manager, "animaciones", f.animations);
                Set(manager, "saltar", skip.GetComponent<Button>()); Set(manager, "reintentar", retry.GetComponent<Button>());
                if (uiFirst) UnityEngine.Object.DestroyImmediate(f.root);
                Cleanup(manager); Check(true, "OnDestroy sin referencias destruidas: uiFirst=" + uiFirst);
                if (!uiFirst) { f.CheckLiveRestored(); UnityEngine.Object.DestroyImmediate(f.root); }
                Cleanup(manager); UnityEngine.Object.DestroyImmediate(owner);
                report.cases.Add("OnDestroy del Manager, UI primero=" + uiFirst + ": seguro y repetible");
            }
            report.success = true;
        }
        catch (Exception e) { report.error = e.ToString(); }
        var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../InformeLimpieza.json"));
        File.WriteAllText(output, JsonUtility.ToJson(report, true));
        Debug.Log("REGRESION_LIMPIEZA success=" + report.success + " checks=" + report.checks + " " + output);
        EditorApplication.Exit(report.success ? 0 : 1);
    }
}
#endif
