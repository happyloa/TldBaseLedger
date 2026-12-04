using System;
using UnityEngine;
using UnityObject = UnityEngine.Object;

namespace TldBaseLedger;

internal sealed class LedgerCursor : IDisposable
{
    private static readonly string[] Shape =
    {
        "X              ",
        "XX             ",
        "XOX            ",
        "XOOX           ",
        "XOOOX          ",
        "XOOOOX         ",
        "XOOOOOX        ",
        "XOOOOOOX       ",
        "XOOOOOOOX      ",
        "XOOOOOOOOX     ",
        "XOOOOOOOOOX    ",
        "XOOOOOOOOOOX   ",
        "XOOOOOOXXXXX   ",
        "XOOXOOX        ",
        "XOX XOOX       ",
        "XX  XOOX       ",
        "X    XOOX      ",
        "     XOOX      ",
        "      XX       "
    };

    private Texture2D? texture;
    private bool textureUnavailable;

    internal void Draw()
    {
        if (Event.current.type != EventType.Repaint || !Application.isFocused)
            return;
        Vector3 mouse = Input.mousePosition;
        if (mouse.x < 0 || mouse.x >= Screen.width || mouse.y < 0 || mouse.y >= Screen.height)
            return;
        if (texture == null && !textureUnavailable)
        {
            try { texture = CreateTexture(); }
            catch (Exception) { textureUnavailable = true; }
        }
        float scale = 1.25f * Math.Clamp(Screen.height / 1080f, .8f, 3f);
        float y = Screen.height - mouse.y;
        if (texture != null)
        {
            GUI.DrawTexture(new Rect(mouse.x, y, texture.width * scale, texture.height * scale),
                texture, ScaleMode.StretchToFill, true);
            return;
        }
        DrawFallback(mouse.x, y, scale);
    }

    private static void DrawFallback(float x, float y, float scale)
    {
        Color previous = GUI.color;
        try
        {
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(x - 4 * scale, y - scale, 9 * scale, 3 * scale), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - scale, y - 4 * scale, 3 * scale, 9 * scale), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x - 3 * scale, y, 7 * scale, scale), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x, y - 3 * scale, scale, 7 * scale), Texture2D.whiteTexture);
        }
        finally { GUI.color = previous; }
    }

    public void Dispose()
    {
        if (texture != null)
            UnityObject.Destroy(texture);
        texture = null;
    }

    private static Texture2D CreateTexture()
    {
        int width = Shape[0].Length;
        var result = new Texture2D(width, Shape.Length, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        try
        {
            for (int y = 0; y < Shape.Length; y++)
            for (int x = 0; x < width; x++)
            {
                Color color = Shape[y][x] switch
                {
                    'O' => Color.white,
                    'X' => new Color(.015f, .025f, .035f, 1f),
                    _ => Color.clear
                };
                result.SetPixel(x, Shape.Length - y - 1, color);
            }
            result.Apply(false, true);
            return result;
        }
        catch
        {
            UnityObject.Destroy(result);
            throw;
        }
    }
}
