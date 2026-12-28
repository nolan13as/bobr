using UnityEngine;

// Счёт, жизни, финиш уровня + простейший HUD через OnGUI (без Canvas,
// чтобы ничего не настраивать в редакторе).
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    public int coins;
    public int totalCoins;
    public int lives = 3;
    public bool complete;

    GUIStyle style;

    void Awake() { I = this; }

    public void AddCoin() { coins++; }

    public void Death()
    {
        lives--;
        if (lives < 0) { lives = 3; coins = 0; } // мягкий рестарт
    }

    public void Complete() { complete = true; }

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = 22;
            style.fontStyle = FontStyle.Bold;
            style.normal.textColor = Color.white;
        }
        GUI.Label(new Rect(12, 8, 500, 30),
            $"Монеты: {coins}/{totalCoins}    Жизни: {lives}", style);

        if (complete)
        {
            var big = new GUIStyle(style) { fontSize = 48, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, Screen.height / 2 - 40, Screen.width, 80),
                "Уровень пройден!", big);
        }
    }
}
