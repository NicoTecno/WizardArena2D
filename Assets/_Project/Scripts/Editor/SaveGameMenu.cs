#if UNITY_EDITOR
using Game.Core;
using UnityEditor;
using UnityEngine;

/// <summary>Atajos del editor para probar el guardado.</summary>
public static class SaveGameMenu
{
    [MenuItem("Tools/WizardArena/Partida/Borrar partida guardada")]
    private static void Delete()
    {
        GameState.DeleteSave();
        Debug.Log("Partida borrada: " + GameState.SavePath);
    }

    [MenuItem("Tools/WizardArena/Partida/Mostrar archivo de guardado")]
    private static void Reveal()
    {
        string path = System.IO.File.Exists(GameState.SavePath) ? GameState.SavePath : Application.persistentDataPath;
        EditorUtility.RevealInFinder(path);
    }
}
#endif
