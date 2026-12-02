#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Calcula la punta del báculo en cada cuadro del mago buscando los píxeles del orbe (celestes y brillantes)
/// y la guarda en SO_StaffTip. Volver a correrlo si cambian los dibujos del mago.
/// </summary>
public static class StaffTipBaker
{
    private const string SheetPath = "Assets/_Project/Sprites/Player/blue_wizard_with_hat_and-Idle.png";
    private const string MapPath = "Assets/_Project/ScriptableObjects/SO_StaffTip.asset";
    private const string PlayerPath = "Assets/_Project/Prefabs/Player.prefab";

    private static bool IsOrb(Color32 c) => c.a > 0 && c.b >= 230 && c.g >= 175;

    [MenuItem("Tools/WizardArena/Calcular punta del báculo")]
    public static void Bake()
    {
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.LoadImage(File.ReadAllBytes(SheetPath));
        Color32[] pixels = texture.GetPixels32();
        int width = texture.width;

        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
        List<Sprite> found = new List<Sprite>();
        List<Vector2> offsets = new List<Vector2>();
        int missing = 0;

        foreach (Sprite sprite in sprites)
        {
            Rect rect = sprite.rect;
            float sumX = 0f, sumY = 0f;
            int count = 0;
            for (int y = (int)rect.y; y < (int)rect.yMax; y++)
            {
                for (int x = (int)rect.x; x < (int)rect.xMax; x++)
                {
                    if (!IsOrb(pixels[y * width + x])) continue;
                    sumX += x + 0.5f;
                    sumY += y + 0.5f;
                    count++;
                }
            }

            if (count == 0) { missing++; continue; }

            // Desde el pivote del sprite (en píxeles dentro del cuadro) a unidades del sprite
            Vector2 orb = new Vector2(sumX / count - rect.x, sumY / count - rect.y);
            found.Add(sprite);
            offsets.Add((orb - sprite.pivot) / sprite.pixelsPerUnit);
        }
        Object.DestroyImmediate(texture);

        StaffTipMap map = AssetDatabase.LoadAssetAtPath<StaffTipMap>(MapPath);
        if (map == null)
        {
            map = ScriptableObject.CreateInstance<StaffTipMap>();
            AssetDatabase.CreateAsset(map, MapPath);
        }
        map.sprites = found.ToArray();
        map.offsets = offsets.ToArray();
        EditorUtility.SetDirty(map);

        // El jugador usa el mapa para mover su FirePoint
        GameObject player = PrefabUtility.LoadPrefabContents(PlayerPath);
        StaffTip tip = player.GetComponent<StaffTip>();
        if (tip == null) tip = player.AddComponent<StaffTip>();
        SerializedObject data = new SerializedObject(tip);
        data.FindProperty("map").objectReferenceValue = map;
        data.FindProperty("firePoint").objectReferenceValue = player.transform.Find("FirePoint");
        data.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
        PrefabUtility.UnloadPrefabContents(player);

        AssetDatabase.SaveAssets();
        Debug.Log($"Punta del báculo calculada en {found.Count} cuadros ({missing} sin orbe visible)");
    }
}
#endif
