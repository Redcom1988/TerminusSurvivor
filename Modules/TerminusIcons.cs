using System.IO;
using System.Reflection;
using UnityEngine;

namespace TerminusSurvivor.Modules
{
    internal static class TerminusIcons
    {
        static Sprite portrait;

        internal static Sprite Portrait
        {
            get
            {
                if (!portrait)
                    portrait = LoadEmbeddedSprite("Champion_Terminus_Icon_nobg.png");
                return portrait;
            }
        }

        internal static Sprite LoadEmbeddedSprite(string fileName)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            Stream stream = assembly.GetManifestResourceStream("TerminusSurvivor." + fileName);
            if (stream == null)
            {
                Log.Warning("Embedded icon not found: " + fileName);
                return null;
            }

            byte[] bytes = new byte[stream.Length];
            stream.Read(bytes, 0, bytes.Length);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(bytes))
            {
                Log.Warning("Embedded icon failed to decode: " + fileName);
                return null;
            }
            texture.name = Path.GetFileNameWithoutExtension(fileName);
            texture.filterMode = FilterMode.Trilinear;
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
