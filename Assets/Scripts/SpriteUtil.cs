using UnityEngine;

// Утилита: делает спрайт-квадрат 1x1 заданного цвета (плейсхолдер-графика).
public static class SpriteUtil
{
    public static Sprite MakeSprite(Color c)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, c);
        tex.filterMode = FilterMode.Point;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }
}
