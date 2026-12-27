using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// US-340 AC-1: every picture under <c>Assets/Resources</c> is stored as ASTC 4x4 with its mipmaps on iOS. Unity gives a mipmapped picture four times that size,
    /// and says nothing, when its sides are not powers of two (ADR 0319), so the stored format is read, never the import setting. <see cref="IosBuildStep"/> stops a
    /// build that has one. Run it from the Editor (iOS as the active platform) with <c>unity command eval "return Game.Editor.PictureFormatCheck.Report();"</c>.
    /// </summary>
    public static class PictureFormatCheck
    {
        /// <summary>Each picture that is stored wrongly: its path, size, format and mipmap count. Empty when all are right.</summary>
        public static List<string> Check(out int pictures, out long bytes)
        {
            var problems = new List<string>();
            pictures = 0;
            bytes = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter)) continue; // a font's own letter sheet
                var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (picture == null) { problems.Add(path + ": cannot be read"); continue; }
                pictures++;
                bytes += UnityEngine.Experimental.Rendering.GraphicsFormatUtility.ComputeMipChainSize(picture.width, picture.height, picture.graphicsFormat, picture.mipmapCount);
                if (picture.format != TextureFormat.ASTC_4x4 || picture.mipmapCount < 2)
                    problems.Add(path + ": " + picture.width + " x " + picture.height + " " + picture.format + ", " + picture.mipmapCount + " mipmap levels");
                Resources.UnloadAsset(picture); // all of them together are over a gigabyte
            }
            return problems;
        }

        public static string Report()
        {
            List<string> p = Check(out int pictures, out long bytes);
            var sb = new StringBuilder();
            sb.Append("PictureFormatCheck: ").Append(p.Count).Append(" of ").Append(pictures).Append(" pictures are not ASTC 4x4 with mipmaps; ").Append(bytes / 1000000).Append(" MB in all");
            foreach (string s in p) sb.Append('\n').Append(s);
            return sb.ToString();
        }
    }
}
