using UnityEditor;
using UnityEngine;

namespace Deathrun.Editor
{
    internal sealed class IndustrialParallaxTexturePostprocessor : AssetPostprocessor
    {
        private const string ArtFolder = "Assets/_Project/Art/Backgrounds/IndustrialPainterly/";

        private void OnPostprocessTexture(Texture2D texture)
        {
            Color32 edgeLimit;
            bool removeBridgeMatte;
            switch (assetPath)
            {
                case ArtFolder + "MidFactory.png":
                    edgeLimit = new Color32(83, 105, 128, 255);
                    removeBridgeMatte = true;
                    break;
                case ArtFolder + "NearFrame.png":
                    edgeLimit = new Color32(64, 78, 94, 255);
                    removeBridgeMatte = false;
                    break;
                default:
                    return;
            }

            Color32[] pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];
                if (removeBridgeMatte && pixel.a > 8)
                {
                    float x = (i % texture.width + 0.5f) / texture.width;
                    float yFromTop = 1f - (i / texture.width + 0.5f) / texture.height;
                    pixel.a = (byte)Mathf.RoundToInt(pixel.a * (1f - BridgeMatteMask(x, yFromTop)));
                }

                if (pixel.a <= 8)
                {
                    pixels[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                if (pixel.a < 224)
                {
                    // Suppress the pale matte in soft edges while retaining the painted fog gradient.
                    float edgeWeight = 1f - Feather(80f, 224f, pixel.a);
                    pixel.r = LimitChannel(pixel.r, edgeLimit.r, edgeWeight);
                    pixel.g = LimitChannel(pixel.g, edgeLimit.g, edgeWeight);
                    pixel.b = LimitChannel(pixel.b, edgeLimit.b, edgeWeight);
                }
                pixels[i] = pixel;
            }

            texture.SetPixels32(pixels);
        }

        private static float BridgeMatteMask(float x, float yFromTop)
        {
            // The two openings contain a separate painted skyline that should show through to the far layer.
            float belowDeck = Feather(0.647f, 0.705f, yFromTop);
            float wideOpening = Feather(0.645f, 0.666f, x) * (1f - Feather(0.739f, 0.754f, x));
            float narrowOpening = Feather(0.784f, 0.792f, x) * (1f - Feather(0.799f, 0.81f, x));
            return belowDeck * Mathf.Max(wideOpening, narrowOpening);
        }

        private static float Feather(float from, float to, float value)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
        }

        private static byte LimitChannel(byte channel, byte limit, float weight)
        {
            return (byte)Mathf.RoundToInt(Mathf.Lerp(channel, Mathf.Min(channel, limit), weight));
        }
    }
}
