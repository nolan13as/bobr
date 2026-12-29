using UnityEngine;

// Утилита: делает спрайт-квадрат 1x1 заданного цвета (плейсхолдер-графика).
public static class SpriteUtil
{
    // Общий белый 1x1 спрайт, создаётся ОДИН раз и переиспользуется везде,
    // где цвет задаётся через SpriteRenderer.color (частицы, вспышки, снаряды).
    // Так мы не плодим Texture2D/Sprite на каждый вызов (устраняем утечку памяти).
    static Sprite white;

    // Вернуть общий белый спрайт. Цвет накладывается через SpriteRenderer.color.
    public static Sprite White()
    {
        if (white == null)
            white = MakeSprite(Color.white);
        return white;
    }

    public static Sprite MakeSprite(Color c)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, c);
        tex.filterMode = FilterMode.Point;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }
}
