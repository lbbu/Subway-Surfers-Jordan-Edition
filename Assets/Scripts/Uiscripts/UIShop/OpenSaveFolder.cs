using UnityEditor;
using UnityEngine;

public static class OpenSaveFolder
{
    [MenuItem("Tools/Open Save Folder")]
    public static void Open()
    {
        EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}