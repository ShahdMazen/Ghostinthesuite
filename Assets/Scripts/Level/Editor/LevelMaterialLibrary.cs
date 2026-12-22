#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Creates the materials and textures shared by the level, including the floor tiles and signs.
/// </summary>
public static class LevelMaterialLibrary
{
    public const string MaterialsFolder = "Assets/Materials/Level";
    public const string TexturesFolder = "Assets/Textures/Level";

    private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

    public static void ClearCache()
    {
        Cache.Clear();
    }

    public static void EnsureAllAssets()
    {
        EnsureFolder(MaterialsFolder);
        EnsureFolder(TexturesFolder);
        ClearCache();

        EnsureTileTexture("tile_lobby.png", new Color(0.76f, 0.82f, 0.89f), new Color(0.62f, 0.69f, 0.78f), 4);
        EnsureTileTexture("tile_corridor.png", new Color(0.24f, 0.27f, 0.31f), new Color(0.16f, 0.18f, 0.22f), 4);
        EnsureTileTexture("tile_office.png", new Color(0.28f, 0.30f, 0.34f), new Color(0.23f, 0.25f, 0.29f), 8);
        EnsureTileTexture("tile_restricted.png", new Color(0.18f, 0.21f, 0.24f), new Color(0.11f, 0.15f, 0.18f), 6);
        EnsureSignTexture("sign_exit.png", new Color(0.05f, 0.22f, 0.10f), new Color(0.25f, 1f, 0.50f), "EXIT");
        EnsureSignTexture("sign_aether.png", new Color(0.06f, 0.11f, 0.18f), new Color(0.55f, 0.85f, 1f), "AETHER");

        // Floors
        GetOrCreateTextured("Floor_Lobby", "tile_lobby.png", new Color(0.86f, 0.91f, 0.96f), 0.12f, 0.68f, new Vector2(4f, 3f));
        GetOrCreateTextured("Floor_Corridor", "tile_corridor.png", new Color(0.72f, 0.76f, 0.82f), 0.08f, 0.32f, new Vector2(4f, 4f));
        GetOrCreateTextured("Floor_Office", "tile_office.png", new Color(0.82f, 0.80f, 0.78f), 0.0f, 0.12f, new Vector2(5f, 5f));
        GetOrCreateTextured("Floor_Restricted", "tile_restricted.png", new Color(0.74f, 0.82f, 0.88f), 0.28f, 0.48f, new Vector2(5f, 4f));
        GetOrCreateTextured("Floor_Final", "tile_corridor.png", new Color(0.45f, 0.48f, 0.52f), 0.22f, 0.42f, new Vector2(2f, 4f));
        GetOrCreateTextured("Floor_Exit", "tile_restricted.png", new Color(0.52f, 0.72f, 0.60f), 0.15f, 0.45f, new Vector2(3f, 2f));

        // Walls & Ceilings
        GetOrCreateLit("Wall_Lobby", new Color(0.76f, 0.82f, 0.88f), 0.08f, 0.38f);
        GetOrCreateLit("Wall_Corridor", new Color(0.30f, 0.34f, 0.39f), 0.10f, 0.28f);
        GetOrCreateLit("Wall_Office", new Color(0.56f, 0.54f, 0.50f), 0.0f, 0.18f);
        GetOrCreateLit("Wall_Restricted", new Color(0.20f, 0.24f, 0.28f), 0.42f, 0.46f);
        GetOrCreateLit("Wall_Final", new Color(0.16f, 0.18f, 0.22f), 0.48f, 0.40f);
        GetOrCreateLit("Wall_Exit", new Color(0.22f, 0.30f, 0.26f), 0.22f, 0.35f);
        GetOrCreateLit("Ceiling_Dark", new Color(0.18f, 0.20f, 0.24f), 0.12f, 0.20f);
        GetOrCreateLit("Ceiling_Lobby", new Color(0.68f, 0.74f, 0.82f), 0.05f, 0.25f);

        // Trim, Props & Furniture
        GetOrCreateLit("Metal_Dark", new Color(0.15f, 0.17f, 0.20f), 0.82f, 0.55f);
        GetOrCreateLit("Metal_Steel", new Color(0.58f, 0.62f, 0.66f), 0.88f, 0.65f);
        GetOrCreateLit("Wood_Walnut", new Color(0.36f, 0.23f, 0.14f), 0.0f, 0.38f);
        GetOrCreateLit("Wood_Light", new Color(0.58f, 0.44f, 0.30f), 0.0f, 0.28f);
        GetOrCreateLit("Door_Standard", new Color(0.34f, 0.26f, 0.19f), 0.08f, 0.35f);
        GetOrCreateLit("Door_Security", new Color(0.22f, 0.27f, 0.33f), 0.72f, 0.50f);
        GetOrCreateLit("Door_Vault", new Color(0.20f, 0.22f, 0.26f), 0.88f, 0.60f);
        GetOrCreateLit("Fabric_Slate", new Color(0.22f, 0.28f, 0.36f), 0.0f, 0.08f);
        GetOrCreateLit("Fabric_Charcoal", new Color(0.18f, 0.19f, 0.22f), 0.0f, 0.08f);
        GetOrCreateLit("Plant_Leaf", new Color(0.16f, 0.42f, 0.22f), 0.0f, 0.25f);
        GetOrCreateLit("Plant_Pot", new Color(0.46f, 0.48f, 0.50f), 0.0f, 0.22f);
        GetOrCreateLit("Paper_White", new Color(0.88f, 0.87f, 0.83f), 0.0f, 0.10f);
        GetOrCreateLit("Safe_Gold", new Color(0.72f, 0.58f, 0.24f), 0.85f, 0.62f);
        GetOrCreateGlass("Glass_Partition", new Color(0.62f, 0.82f, 0.94f, 0.28f));

        // Emissive lights, accents & signs
        GetOrCreateEmissive("Emissive_LobbyLight", new Color(0.85f, 0.94f, 1f), new Color(0.76f, 0.90f, 1f), 2.8f);
        GetOrCreateEmissive("Emissive_CorridorLight", new Color(0.82f, 0.86f, 0.92f), new Color(0.70f, 0.78f, 0.90f), 2.0f);
        GetOrCreateEmissive("Emissive_OfficeLight", new Color(1f, 0.92f, 0.78f), new Color(1f, 0.86f, 0.64f), 2.3f);
        GetOrCreateEmissive("Emissive_RestrictedStrip", new Color(0.32f, 0.92f, 0.82f), new Color(0.24f, 0.88f, 0.78f), 2.6f);
        GetOrCreateEmissive("Emissive_ScreenBlue", new Color(0.16f, 0.48f, 0.72f), new Color(0.20f, 0.66f, 1f), 1.8f);
        GetOrCreateEmissive("Emissive_ScreenAmber", new Color(0.76f, 0.54f, 0.16f), new Color(1f, 0.72f, 0.18f), 2.0f);
        GetOrCreateEmissive("Emissive_ExitGreen", new Color(0.22f, 0.95f, 0.48f), new Color(0.18f, 1f, 0.46f), 3.4f);
        GetOrCreateEmissive("Emissive_AlarmDome", new Color(0.32f, 0.06f, 0.06f), new Color(0.28f, 0.05f, 0.05f), 0.4f);
        GetOrCreateEmissive("Emissive_Led", new Color(0.2f, 0.95f, 0.45f), new Color(0.2f, 0.95f, 0.45f), 3.0f);
        GetOrCreateEmissive("Emissive_HideMarker", new Color(0.18f, 0.86f, 0.36f), new Color(0.18f, 0.86f, 0.36f), 1.4f);
        GetOrCreateEmissive("Emissive_SearchMarker", new Color(0.88f, 0.76f, 0.24f), new Color(0.95f, 0.80f, 0.22f), 1.3f);
        GetOrCreateEmissiveTextured("Sign_Exit", "sign_exit.png", new Color(0.22f, 1f, 0.48f), 3.2f);
        GetOrCreateEmissiveTextured("Sign_Aether", "sign_aether.png", new Color(0.55f, 0.86f, 1f), 2.0f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static Material Get(string name)
    {
        if (Cache.TryGetValue(name, out Material cached) && cached != null)
        {
            return cached;
        }

        string path = $"{MaterialsFolder}/{name}.mat";
        Material loaded = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (loaded != null)
        {
            Cache[name] = loaded;
        }
        return loaded;
    }

    private static Shader GetLitShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        return shader != null ? shader : Shader.Find("Standard");
    }

    private static Material GetOrCreateLit(string name, Color baseColor, float metallic, float smoothness)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(GetLitShader());
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        Cache[name] = mat;
        return mat;
    }

    private static Material GetOrCreateTextured(
        string name,
        string textureFile,
        Color tint,
        float metallic,
        float smoothness,
        Vector2 tiling)
    {
        Material mat = GetOrCreateLit(name, tint, metallic, smoothness);
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{textureFile}");
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", tiling);
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", tex);
                mat.SetTextureScale("_MainTex", tiling);
            }
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static Material GetOrCreateGlass(string name, Color tint)
    {
        Material mat = GetOrCreateLit(name, tint, 0.08f, 0.92f);
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material GetOrCreateEmissive(string name, Color baseColor, Color emissionColor, float intensity)
    {
        Material mat = GetOrCreateLit(name, baseColor, 0.05f, 0.45f);
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", emissionColor * intensity);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material GetOrCreateEmissiveTextured(string name, string textureFile, Color emissionColor, float intensity)
    {
        Material mat = GetOrCreateEmissive(name, Color.white, emissionColor, intensity);
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{textureFile}");
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            // The outward cube face maps the sign artwork upside down.
            foreach (var map in new[] { "_BaseMap", "_MainTex", "_EmissionMap" })
            {
                if (!mat.HasProperty(map)) continue;
                mat.SetTextureScale(map, -Vector2.one);
                mat.SetTextureOffset(map, Vector2.one);
            }
            if (mat.HasProperty("_EmissionMap"))
            {
                mat.SetTexture("_EmissionMap", tex);
            }
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static void EnsureTileTexture(string filename, Color fillColor, Color groutColor, int gridCount)
    {
        string assetPath = $"{TexturesFolder}/{filename}";
        if (File.Exists(assetPath))
        {
            return;
        }

        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        int cell = size / gridCount;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isGrout = (x % cell) < 2 || (y % cell) < 2;
                float grain = Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.06f - 0.03f;
                int tileX = x / cell;
                int tileY = y / cell;
                float checker = ((tileX + tileY) % 2 == 0) ? 0.015f : -0.015f;

                Color c = isGrout ? groutColor : new Color(
                    Mathf.Clamp01(fillColor.r + grain + checker),
                    Mathf.Clamp01(fillColor.g + grain + checker),
                    Mathf.Clamp01(fillColor.b + grain + checker),
                    1f);
                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath);
    }

    private static void EnsureSignTexture(string filename, Color background, Color foreground, string label)
    {
        string assetPath = $"{TexturesFolder}/{filename}";
        if (File.Exists(assetPath))
        {
            return;
        }

        const int w = 512;
        const int h = 160;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool border = x < 10 || x >= w - 10 || y < 10 || y >= h - 10;
                tex.SetPixel(x, y, border ? foreground : background);
            }
        }

        DrawBlockWord(tex, label, foreground);
        tex.Apply();
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath);
    }

    private static void DrawBlockWord(Texture2D tex, string word, Color color)
    {
        // Minimal crisp 5x7 pixel font for EXIT and AETHER signs.
        var glyphs = new Dictionary<char, string[]>
        {
            ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
            ['H'] = new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['I'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "11111" },
            ['R'] = new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
            ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
            ['X'] = new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" }
        };

        int pixelSize = word.Length <= 4 ? 14 : 11;
        int glyphW = 5 * pixelSize;
        int spacing = pixelSize * 2;
        int totalW = word.Length * glyphW + (word.Length - 1) * spacing;
        int startX = (tex.width - totalW) / 2;
        int startY = (tex.height - 7 * pixelSize) / 2;

        for (int i = 0; i < word.Length; i++)
        {
            if (!glyphs.TryGetValue(word[i], out string[] rows))
            {
                continue;
            }

            int ox = startX + i * (glyphW + spacing);
            for (int r = 0; r < 7; r++)
            {
                string row = rows[6 - r];
                for (int c = 0; c < 5; c++)
                {
                    if (row[c] != '1') continue;
                    for (int py = 0; py < pixelSize; py++)
                    {
                        for (int px = 0; px < pixelSize; px++)
                        {
                            tex.SetPixel(ox + c * pixelSize + px, startY + r * pixelSize + py, color);
                        }
                    }
                }
            }
        }
    }

    public static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath))
        {
            return;
        }

        string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
        string folderName = Path.GetFileName(assetPath);
        if (!AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, folderName);
    }
}
#endif
