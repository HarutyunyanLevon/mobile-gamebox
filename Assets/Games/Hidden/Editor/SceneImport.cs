using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gamebox.Hidden.Rules;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace Gamebox.Hidden.Editor
{
    // Brings what Tools/HiddenObject has drawn into the game: a new export replaces the old one, and references to it stay.
    // From the command line: -executeMethod Gamebox.Hidden.Editor.SceneImport.All
    // A scene with a problem is not imported at all, so the last good one stays.
    public static class SceneImport
    {
        const string Exports = "Tools/HiddenObject/out", Home = "Assets/Games/Hidden", Icons = "Assets/UI/Icons", Group = "Hidden scenes", CardGroup = "Hidden cards";
        const string Backdrop = "back", HubIcon = "hidden.png";
        const string Cards = "Cards", LargeCards = "Large cards"; // for the list, in the atlas; for a held one, loaded alone
        const int Largest = 4096, CardSize = 256, AtlasPadding = 4;

        [MenuItem("Gamebox/Import the hidden object scenes")]
        public static void All()
        {
            foreach (string folder in Directory.GetDirectories(Exports))
                if (File.Exists($"{folder}/scene.json")) Import(folder);
            ImportIcons($"{Exports}/ui");
        }

        public static void Import(string from)
        {
            var scene = JsonUtility.FromJson<SceneData>(File.ReadAllText($"{from}/scene.json"));
            Check(scene, from);
            string to = $"{Home}/Scenes/{scene.name}";
            Copy(from, $"{to}/Backdrop", new[] { Backdrop });
            Copy(from, $"{to}/Layers", scene.layers.Select(l => l.file).Where(f => f != Backdrop).Distinct());
            foreach (string cards in new[] { Cards, LargeCards }) Copy($"{from}/cards", $"{to}/{cards}", scene.things.Select(t => t.name));
            AssetDatabase.Refresh();
            foreach (string folder in Directory.GetDirectories(to))
                foreach (string file in Directory.GetFiles(folder, "*.png"))
                    SetUp(file, alone: Path.GetFileName(folder) is "Backdrop" or LargeCards, Path.GetFileName(folder) == Cards ? CardSize : Largest);

            var pictures = Asset<SceneAsset>($"{to}/{scene.name}.asset");
            pictures.Layers = scene.layers.Select(l => Load($"{to}/{(l.file == Backdrop ? "Backdrop" : "Layers")}/{l.file}.png")).ToArray();
            pictures.Cards = scene.things.Select(t => Load($"{to}/{Cards}/{t.name}.png")).ToArray();
            pictures.LargeCards = scene.things.Select(t => new AssetReferenceSprite(AssetDatabase.AssetPathToGUID($"{to}/{LargeCards}/{t.name}.png"))).ToArray();
            for (int i = 0; i < scene.layers.Length; i++)
                if (scene.layers[i].HasThing) scene.layers[i].outlines = Outlines(scene.layers[i], pictures.Layers[i]);
            var data = Asset<SceneDataAsset>($"{Home}/Content/{scene.name}.asset"); // not beside the pictures: it would be in their bundle
            data.Data = scene;
            EditorUtility.SetDirty(pictures);
            EditorUtility.SetDirty(data);

            MakeAtlas($"{to}/{scene.name}.spriteatlasv2", $"{to}/Layers", $"{to}/{Cards}");
            // Not the folder: it would bring each picture a second time, beside the atlas.
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            foreach (string end in new[] { "asset", "spriteatlasv2" }) settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID($"{to}/{scene.name}.{end}"), settings.FindGroup(Group));
            foreach (var card in pictures.LargeCards) settings.CreateOrMoveEntry(card.AssetGUID, settings.FindGroup(CardGroup));
            AssetDatabase.SaveAssets();
            Debug.Log($"Imported {scene.name}: {scene.layers.Length} layers, {scene.things.Length} things");
        }

        static void Check(SceneData scene, string from)
        {
            var config = AssetDatabase.LoadAssetAtPath<HiddenConfigAsset>($"{Home}/Content/Config.asset").Config;
            var problems = SceneCheck.Problems(scene, config);
            foreach (string file in scene.layers.Select(l => $"{l.file}.png").Concat(scene.things.Select(t => $"cards/{t.name}.png")).Distinct())
                if (!File.Exists($"{from}/{file}")) problems.Add($"{file} is missing");
            if (problems.Count > 0) throw new InvalidDataException($"{from} is not imported:\n{string.Join("\n", problems)}");
        }

        // What is not there any more goes, what stays keeps its .meta and so its references.
        static void Copy(string from, string to, IEnumerable<string> names)
        {
            var wanted = names.Select(n => $"{n}.png").ToHashSet();
            Directory.CreateDirectory(to);
            foreach (string old in Directory.GetFiles(to, "*.png"))
                if (!wanted.Contains(Path.GetFileName(old))) AssetDatabase.DeleteAsset(old.Replace('\\', '/'));
            foreach (string name in wanted) File.Copy($"{from}/{name}", $"{to}/{name}", true);
        }

        static void ImportIcons(string from)
        {
            if (!Directory.Exists(from)) return;
            string to = $"{Home}/Art/Pictures";
            Directory.CreateDirectory(to);
            foreach (string file in Directory.GetFiles(from, "*.png"))
            {
                if (File.Exists(file.Replace(".png", "_0.png"))) continue; // there is one for each number of repairs instead
                string target = $"{(Path.GetFileName(file) == HubIcon ? Icons : to)}/{Path.GetFileName(file)}";
                File.Copy(file, target, true);
                AssetDatabase.ImportAsset(target);
                SetUp(target, alone: false, Largest);
            }
        }

        // alone = in no atlas, so it is compressed here.
        static void SetUp(string file, bool alone, int size)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            (settings.textureType, settings.spriteMode, settings.spritePixelsPerUnit) = (TextureImporterType.Sprite, (int)SpriteImportMode.Single, SceneAsset.PixelsPerUnit);
            (settings.spriteMeshType, settings.spriteGenerateFallbackPhysicsShape, settings.mipmapEnabled, settings.alphaIsTransparency) = (SpriteMeshType.Tight, true, false, true);
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = size;
            importer.textureCompression = alone ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            if (alone) importer.SetPlatformTextureSettings(OnAndroid(TextureImporterFormat.ASTC_5x5));
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        }

        static TextureImporterPlatformSettings OnAndroid(TextureImporterFormat format) =>
            new() { name = "Android", overridden = true, maxTextureSize = Largest, format = format, compressionQuality = (int)UnityEditor.TextureCompressionQuality.Normal };

        static void MakeAtlas(string path, params string[] folders)
        {
            if (File.Exists(path)) return;
            var atlas = new SpriteAtlasAsset();
            atlas.Add(folders.Select(AssetDatabase.LoadAssetAtPath<Object>).ToArray());
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path);
            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            importer.packingSettings = new() { padding = AtlasPadding, enableRotation = false, enableTightPacking = false, blockOffset = 1 };
            var usual = importer.GetPlatformSettings("DefaultTexturePlatform");
            usual.maxTextureSize = Largest;
            importer.SetPlatformSettings(usual);
            importer.SetPlatformSettings(OnAndroid(TextureImporterFormat.ASTC_5x5));
            importer.SaveAndReimport();
        }

        // The sprite's own outline, in pixels of the scene.
        static Polygon[] Outlines(LayerData layer, Sprite sprite)
        {
            var points = new List<Vector2>();
            var size = sprite.rect.size;
            return Enumerable.Range(0, sprite.GetPhysicsShapeCount()).Select(i =>
            {
                sprite.GetPhysicsShape(i, points);
                return new Polygon { points = points.SelectMany(p => new[]
                {
                    layer.x + layer.w * (0.5f + p.x * SceneAsset.PixelsPerUnit / size.x),
                    layer.y + layer.h * (0.5f - p.y * SceneAsset.PixelsPerUnit / size.y),
                }).ToArray() };
            }).ToArray();
        }

        static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path) is { } sprite && sprite != null ? sprite : throw new FileNotFoundException("No sprite", path);

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
