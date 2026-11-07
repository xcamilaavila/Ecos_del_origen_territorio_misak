using System;
using System.Collections.Generic;
using UnityEngine;

// Guarda en el dispositivo (PlayerPrefs) los registros de las partidas: nombre y tiempo total.
// Los datos quedan aunque se cierre el juego.
//
//   string id = RegistroRanking.Guardar("Ana", 312.4f);
//   List<RegistroRanking.Registro> lista = RegistroRanking.ObtenerOrdenados();
//   RegistroRanking.BorrarTodo();   // solo para pruebas
public static class RegistroRanking
{
    private const string Clave = "EcosDelOrigen_Ranking";

    [Serializable]
    public class Registro
    {
        public string id;
        public string nombre;
        public float segundos;
        public long fecha;   // ticks, para desempatar
    }

    [Serializable]
    private class Lista
    {
        public List<Registro> registros = new List<Registro>();
    }

    public static string Guardar(string nombre, float segundos)
    {
        Lista lista = Cargar();
        Registro r = new Registro
        {
            id = Guid.NewGuid().ToString("N"),
            nombre = nombre,
            segundos = segundos,
            fecha = DateTime.Now.Ticks
        };
        lista.registros.Add(r);

        PlayerPrefs.SetString(Clave, JsonUtility.ToJson(lista));
        PlayerPrefs.Save();
        Debug.Log($"[Ranking] Guardado: {nombre} - {CronometroPartida.Formatear(segundos)}");
        return r.id;
    }

    // Menor tiempo primero; si empatan, el que llegó antes.
    public static List<Registro> ObtenerOrdenados()
    {
        List<Registro> registros = Cargar().registros;
        registros.Sort((a, b) =>
        {
            int c = a.segundos.CompareTo(b.segundos);
            return c != 0 ? c : a.fecha.CompareTo(b.fecha);
        });
        return registros;
    }

    public static void BorrarTodo()
    {
        PlayerPrefs.DeleteKey(Clave);
        PlayerPrefs.Save();
        Debug.Log("[Ranking] Se borraron todos los registros");
    }

    private static Lista Cargar()
    {
        string json = PlayerPrefs.GetString(Clave, "");
        if (string.IsNullOrEmpty(json)) return new Lista();
        try
        {
            Lista l = JsonUtility.FromJson<Lista>(json);
            return l ?? new Lista();
        }
        catch
        {
            Debug.LogWarning("[Ranking] Los datos guardados estaban dañados; se empieza una lista nueva.");
            return new Lista();
        }
    }
}
