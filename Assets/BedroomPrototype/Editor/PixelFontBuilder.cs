using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.TextCore.LowLevel;

// Builds the static pixel font asset for all non-laptop UI from Tiny5 (OFL). Tiny5 sits on a pixel grid, so it is
// rasterized hinted at 16 pt with point filtering and used only at 8, 16 or 24 UI units (see PixelUi).
public static class PixelFontBuilder
{
    const string FontPath = "Assets/BedroomPrototype/Fonts/Tiny5/Tiny5-Regular.ttf";
    public const string AssetPath = "Assets/BedroomPrototype/Fonts/Tiny5/Tiny5-Regular Pixel.asset";

    [MenuItem("Tools/Bedroom/Build Tiny5 pixel font")]
    public static void Build()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (!font) { Debug.LogError("Missing " + FontPath); return; }
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (existing) AssetDatabase.DeleteAsset(AssetPath);

        var asset = TMP_FontAsset.CreateFontAsset(font, 16, 2, GlyphRenderMode.RASTER_HINTED, 512, 512, AtlasPopulationMode.Dynamic, false);
        asset.name = "Tiny5-Regular Pixel";
        AssetDatabase.CreateAsset(asset, AssetPath);
        var atlas = asset.atlasTexture; atlas.name = asset.name + " Atlas"; atlas.filterMode = FilterMode.Point;
        AssetDatabase.AddObjectToAsset(atlas, asset);
        var material = asset.material; material.name = asset.name + " Material";
        AssetDatabase.AddObjectToAsset(material, asset);

        string wanted = Characters();
        asset.TryAddCharacters(wanted, out string missing);
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        asset.atlasTexture.filterMode = FilterMode.Point;
        EditorUtility.SetDirty(asset); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log(Report());
    }

    public static string Report()
    {
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (!asset) return "No pixel font asset at " + AssetPath;
        static string Name(char c) => $"'{c}' U+{(int)c:X4}";
        var notInFont = Characters().Where(c => !asset.HasCharacter(c)).Select(Name).ToArray();
        var used = UsedCharacters();
        var lacking = used.Where(c => !asset.HasCharacter(c)).Select(Name).ToArray();
        return $"Tiny5 pixel font: {asset.characterTable.Count} characters, atlas {asset.atlasTexture.width}x{asset.atlasTexture.height} {asset.atlasTexture.filterMode}, {asset.atlasPopulationMode}. " +
               $"Requested but not in Tiny5: {(notInFont.Length == 0 ? "none" : string.Join(" ", notInFont))}. " +
               $"{used.Count} characters used by the string tables; missing: {(lacking.Length == 0 ? "none" : string.Join(" ", lacking))}";
    }

    // ASCII, every Vietnamese letter with every tone in both cases, and the punctuation the game uses.
    public static string Characters()
    {
        var set = new SortedSet<char>();
        for (char c = ' '; c <= '~'; c++) set.Add(c);
        string bases = "aăâeêioôơuưy";
        string tones = "̣̀́̉̃";
        foreach (char b in bases)
            foreach (string baseCase in new[] { b.ToString(), b.ToString().ToUpperInvariant() })
            {
                set.Add(baseCase[0]);
                foreach (char t in tones) { var composed = (baseCase + t).Normalize(NormalizationForm.FormC); if (composed.Length == 1) set.Add(composed[0]); }
            }
        foreach (char c in "đĐ…—–“”‘’•·×«»°") set.Add(c);
        return new string(set.ToArray());
    }

    // Every character in every string table (all locales), so missing glyphs show up at build time.
    static SortedSet<char> UsedCharacters()
    {
        var set = new SortedSet<char>();
        foreach (var guid in AssetDatabase.FindAssets("t:StringTable"))
        {
            var table = AssetDatabase.LoadAssetAtPath<StringTable>(AssetDatabase.GUIDToAssetPath(guid));
            if (!table) continue;
            foreach (var entry in table.Values)
                if (entry != null && entry.Value != null) foreach (char c in entry.Value) if (c >= ' ' && c != ' ') set.Add(c);
        }
        return set;
    }
}
