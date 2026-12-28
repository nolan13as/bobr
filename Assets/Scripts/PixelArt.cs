using System.Collections.Generic;
using UnityEngine;

// Утилита рисования пиксель-арта из кода.
// Принимает ASCII-карту (строки = ряды пикселей сверху вниз, 1 символ = 1 пиксель)
// и палитру (символ -> Color). Пробел и '.' — прозрачный пиксель (альфа 0).
// Возвращает Sprite, вписанный в 1x1 юнит: pixelsPerUnit = max(width,height),
// pivot по центру (0.5, 0.5). Готовые спрайты кэшируются по ключу (имени).
public static class PixelArt
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static readonly Color clear = new Color(0f, 0f, 0f, 0f);

    // Построить (или взять из кэша) спрайт по ключу.
    public static Sprite Make(string key, string[] rows, Dictionary<char, Color> palette)
    {
        if (string.IsNullOrEmpty(key) == false && cache.TryGetValue(key, out var cached) && cached != null)
            return cached;

        var sprite = Build(rows, palette);

        if (string.IsNullOrEmpty(key) == false)
            cache[key] = sprite;

        return sprite;
    }

    // Построить спрайт без кэширования.
    public static Sprite Build(string[] rows, Dictionary<char, Color> palette)
    {
        if (rows == null || rows.Length == 0)
            return SpriteUtil.MakeSprite(Color.magenta);

        int height = rows.Length;
        int width = 0;
        for (int i = 0; i < rows.Length; i++)
        {
            string r = rows[i] ?? string.Empty;
            if (r.Length > width) width = r.Length;
        }
        if (width == 0) width = 1;

        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        var pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

        // ВНИМАНИЕ: в текстуре y идёт снизу вверх, а строки карты — сверху вниз.
        // Поэтому строку с индексом y пишем в ряд (height - 1 - y).
        for (int y = 0; y < height; y++)
        {
            string row = rows[y] ?? string.Empty;
            int texY = height - 1 - y;
            for (int x = 0; x < width; x++)
            {
                char ch = x < row.Length ? row[x] : ' ';
                if (ch == ' ' || ch == '.')
                    continue;

                Color c;
                if (palette != null && palette.TryGetValue(ch, out c))
                    pixels[texY * width + x] = c;
                // символ не из палитры — оставляем прозрачным
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        float ppu = Mathf.Max(width, height);
        var sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            ppu);
        return sprite;
    }
}
