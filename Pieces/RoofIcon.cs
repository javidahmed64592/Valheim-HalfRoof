using System;

using Jotunn.Managers;

using UnityEngine;

namespace HalfRoof.Pieces;

/// <summary>
/// Makes a piece's icon by taking a picture of it, turned the way the game's roof icons are. The picture is taken
/// larger and then averaged, as Jotunn's pictures have jagged edges, which thin straw suffers from most.
/// </summary>
internal static class RoofIcon
{
    /// <summary>The size of the game's own icons.</summary>
    private const int Size = 64;
    private const int Oversampling = 8;

    /// <summary>Jotunn's light is dimmer than the one the game's icons were made with.</summary>
    private const float Brightness = 1.3f;

    private const float Tilt = 22f;

    /// <summary>Takes the picture. Null when the piece has nothing to show.</summary>
    public static Sprite Render(GameObject roof, RoofDefinition definition)
    {
        Sprite large = RenderManager.Instance.Render(new RenderManager.RenderRequest(roof)
        {
            Rotation = Quaternion.Euler(Tilt, 0f, 0f) * Quaternion.Euler(0f, Turn(definition), 0f),
            Width = Size * Oversampling,
            Height = Size * Oversampling,
        });
        if (large == null)
        {
            return null;
        }

        Texture2D icon = new(Size, Size, TextureFormat.RGBA32, mipChain: false) { name = definition.Name + "_icon" };
        icon.SetPixels32(Shrink(large.texture.GetPixels32(), Size, Oversampling, Brightness));
        icon.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        UnityEngine.Object.Destroy(large.texture);
        UnityEngine.Object.Destroy(large);
        return Sprite.Create(icon, new Rect(0f, 0f, Size, Size), Vector2.one / 2f);
    }

    /// <summary>
    /// Averages each square of pixels into one. See-through pixels only count towards how see-through the result is, or
    /// their black would darken the edges.
    /// </summary>
    internal static Color32[] Shrink(Color32[] pixels, int size, int factor, float brightness)
    {
        Color32[] result = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int red = 0, green = 0, blue = 0, alpha = 0;
                for (int row = 0; row < factor; row++)
                {
                    int start = (((y * factor) + row) * size * factor) + (x * factor);
                    for (int i = start; i < start + factor; i++)
                    {
                        Color32 pixel = pixels[i];
                        red += pixel.r * pixel.a;
                        green += pixel.g * pixel.a;
                        blue += pixel.b * pixel.a;
                        alpha += pixel.a;
                    }
                }

                if (alpha > 0)
                {
                    float share = brightness / alpha;
                    result[(y * size) + x] = new Color32(
                        ToByte(red * share),
                        ToByte(green * share),
                        ToByte(blue * share),
                        ToByte(alpha / (float)(factor * factor)));
                }
            }
        }

        return result;
    }

    private static byte ToByte(float value)
    {
        return (byte)Math.Min(255f, value + 0.5f);
    }

    /// <summary>How far the piece is turned to the left. The game shows grausten roofs from the other side.</summary>
    private static float Turn(RoofDefinition definition)
    {
        return definition.Size switch
        {
            _ when definition.Source.Contains("grausten") => -35f,
            RoofSize.QuarterCorner => -20f,
            _ => 35f,
        };
    }
}
