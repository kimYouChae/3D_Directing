using UnityEditor;
using UnityEngine;

// Apply only to the room's material libraries. Miku uses her own Toon materials.
public static class RoomToonPalette
{
    public const string Folder = "Assets/2.Model/Room/Toon";

    [MenuItem("Tools/Room Shading/1 - Soft")]
    public static void Soft() => Apply(.20f, .36f, .10f, .65f);

    [MenuItem("Tools/Room Shading/2 - Pastel")]
    public static void Pastel() => Apply(.46f, .20f, .26f, .48f);

    [MenuItem("Tools/Room Shading/3 - Defined")]
    public static void Defined() => Apply(.62f, .07f, .36f, .32f);

    static void Apply(float hardStrength, float hardFeather, float clothStrength, float clothFeather)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Folder }))
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
        {
            if (!(asset is Material mat)) continue;
            bool fabric = mat.GetTag("RoomSurface", false) == "Fabric";
            float strength = fabric ? clothStrength : hardStrength;
            float feather = fabric ? clothFeather : hardFeather;
            Color baseColor = mat.GetColor("_BaseColor");
            Color lavender = new Color(.64f, .55f, .85f);
            mat.SetColor("_1st_ShadeColor", baseColor * Color.Lerp(Color.white, lavender, strength));
            mat.SetColor("_2nd_ShadeColor", baseColor * Color.Lerp(Color.white, lavender * .76f, Mathf.Min(1, 1.65f * strength)));
            mat.SetFloat("_BaseColor_Step", .58f);
            mat.SetFloat("_ShadeColor_Step", .31f);
            mat.SetFloat("_BaseShade_Feather", feather);
            mat.SetFloat("_1st2nd_Shades_Feather", feather);
            EditorUtility.SetDirty(mat);
        }
        AssetDatabase.SaveAssets();
    }
}
