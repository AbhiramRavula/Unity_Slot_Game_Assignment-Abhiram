#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SlotGame.Editor
{
    /// <summary>
    /// Editor utility to configure all imported textures in Assets/Sprites as UI/2D Sprites
    /// with appropriate filter modes and sprite import modes, and slice button sheets.
    /// </summary>
    public static class SlotSpriteSetup
    {
        private const string SpritesFolder = "Assets/Sprites";

        [MenuItem("Tools/Slot Machine/1. Configure Sprites")]
        public static void ConfigureAllSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { SpritesFolder });
            int updatedCount = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                bool isMultiSheet = fileName.StartsWith("slot_machine_buttons-") || fileName == "Yes_No_Btn";
                bool isPixelArt = fileName.StartsWith("slot-symbol") || fileName.StartsWith("slot-machine");

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = isMultiSheet ? SpriteImportMode.Multiple : SpriteImportMode.Single;
                importer.filterMode = isPixelArt ? FilterMode.Point : FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;

                if (isMultiSheet)
                {
                    SliceButtonSheet(importer, fileName);
                }

                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
                updatedCount++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[SlotSpriteSetup] Configured {updatedCount} sprite assets in {SpritesFolder}.");
        }

        private static void SliceButtonSheet(TextureImporter importer, string fileName)
        {
            SerializedObject so = new SerializedObject(importer);
            SerializedProperty spritesProp = so.FindProperty("m_SpriteSheet.m_Sprites");
            if (spritesProp == null) return;

            spritesProp.ClearArray();

            if (fileName == "Yes_No_Btn")
            {
                // 990x690 -> 2 columns x 3 rows (each 495x230)
                string[] names =
                {
                    "Yes_Normal", "No_Normal",
                    "Yes_Highlighted", "No_Highlighted",
                    "Yes_Pressed", "No_Pressed"
                };

                int cellW = 495;
                int cellH = 230;
                int index = 0;

                for (int row = 0; row < 3; row++)
                {
                    // Unity sprite rects have Y=0 at the bottom
                    int y = (2 - row) * cellH;
                    for (int col = 0; col < 2; col++)
                    {
                        int x = col * cellW;
                        AddSpriteRect(spritesProp, names[index++], new Rect(x, y, cellW, cellH));
                    }
                }
            }
            else
            {
                // slot_machine_buttons-02/03/04 -> 256x1024 -> 1 column x 4 rows (each 256x256)
                string[] states = { "Normal", "Highlighted", "Pressed", "Disabled" };
                int cellW = 256;
                int cellH = 256;

                for (int row = 0; row < 4; row++)
                {
                    int y = (3 - row) * cellH;
                    AddSpriteRect(spritesProp, $"{fileName}_{states[row]}", new Rect(0, y, cellW, cellH));
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddSpriteRect(SerializedProperty spritesProp, string spriteName, Rect rect)
        {
            int idx = spritesProp.arraySize;
            spritesProp.InsertArrayElementAtIndex(idx);
            SerializedProperty elem = spritesProp.GetArrayElementAtIndex(idx);

            elem.FindPropertyRelative("m_Name").stringValue = spriteName;
            elem.FindPropertyRelative("m_Rect").rectValue = rect;
            elem.FindPropertyRelative("m_Alignment").intValue = (int)SpriteAlignment.Center;
            elem.FindPropertyRelative("m_Pivot").vector2Value = new Vector2(0.5f, 0.5f);
            elem.FindPropertyRelative("m_Border").vector4Value = Vector4.zero;
        }
    }
}
#endif
