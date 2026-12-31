using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Creates and caches simple coloured materials at runtime, so the village,
/// character and pistol need no external texture/model assets.
///
/// When the editor scene builder runs it sets <see cref="UseAssets"/> so the
/// materials are saved as real .mat files under Assets/Materials/Fizzled.
/// In play mode materials are simply created in memory and cached.
/// </summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public static partial class MaterialLibrary
{
    /// <summary>Only the editor builder sets this (and only in edit mode).</summary>
    public static bool UseAssets;

    private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

    private static Shader LitShader
    {
        get
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            return shader;
        }
    }

    public static Material Get(Color color, float smoothness = 0.35f, float metallic = 0f)
    {
        return Get(color, smoothness, metallic, Color.black, 0f);
    }

    public static Material Get(Color color, float smoothness, float metallic, Color emissionColor, float emissionIntensity)
    {
        string key = $"{ColorUtility.ToHtmlStringRGB(color)}-{smoothness:0.00}-{metallic:0.00}-{ColorUtility.ToHtmlStringRGB(emissionColor)}-{emissionIntensity:0.00}";

        if (Cache.TryGetValue(key, out Material cached) && cached != null)
            return cached;

        Material mat = null;

#if UNITY_EDITOR
        if (UseAssets && !Application.isPlaying)
            mat = LoadOrCreateAsset(key, color, smoothness, metallic, emissionColor, emissionIntensity);
#endif

        if (mat == null)
        {
            mat = new Material(LitShader);
            mat.name = "Fizzled_" + key;
            Apply(mat, color, smoothness, metallic, emissionColor, emissionIntensity);
        }

        Cache[key] = mat;
        return mat;
    }

    private static void Apply(Material mat, Color color, float smoothness, float metallic, Color emissionColor, float emissionIntensity)
    {
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

        if (emissionIntensity > 0.001f && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor * emissionIntensity);
        }
    }

#if UNITY_EDITOR
    private static Material LoadOrCreateAsset(string key, Color color, float smoothness, float metallic, Color emissionColor, float emissionIntensity)
    {
        const string folder = "Assets/Materials/Fizzled";
        string path = folder + "/Fizzled_" + key + ".mat";

        Material existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Materials"))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "Materials");
        if (!UnityEditor.AssetDatabase.IsValidFolder(folder))
            UnityEditor.AssetDatabase.CreateFolder("Assets/Materials", "Fizzled");

        Material mat = new Material(LitShader);
        mat.name = "Fizzled_" + key;
        Apply(mat, color, smoothness, metallic, emissionColor, emissionIntensity);
        UnityEditor.AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
#endif

    // ---- Handy palette ----------------------------------------------------
    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}
