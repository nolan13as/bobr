using UnityEngine;

// Состояния игрового цикла.
public enum GameState { Title, Story, Playing, LevelComplete, GameOver, Victory }

// Счёт, жизни, конечный автомат состояний игры + простейший HUD/экраны
// через OnGUI (без Canvas, чтобы ничего не настраивать в редакторе).
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    [Header("Прогресс")]
    public int coins;
    public int totalCoins;
    public int lives = 3;

    [Header("Уровни")]
    public int levelCount = 1;   // всего уровней (архитектурно — несколько)
    public int currentLevel = 1; // текущий (1-based)

    // Текущее состояние автомата.
    public GameState State { get; private set; } = GameState.Title;

    // Пауза во время Playing (отдельный флаг, чтобы не плодить состояния).
    bool paused;

    // Какой экран истории показываем (0..storyScreens.Length-1).
    int storyPage;

    // Текст истории — дословно, разбит на экраны.
    static readonly string[] storyScreens = new string[]
    {
        "Тихим утром на реке Бобр со своей женой Басей достраивал плотину.",
        "Из-за леса выполз Барон Выдра — и уволок Басю за горизонт.",
        "Бобр сжал дубину, крикнул: КУРВА! — и пошёл спасать любимую."
    };

    GameBootstrap boot;
    PlayerController player; // кэш игрока для HUD (форма/таймер)

    GUIStyle style;       // обычный HUD-текст
    GUIStyle bigStyle;    // крупный заголовок
    GUIStyle midStyle;    // средний подзаголовок/подсказка

    void Awake()
    {
        I = this;
        // Количество уровней берём из каталога данных (сейчас 3 — биом «Лес»).
        levelCount = Levels.Count;
        // Стартуем на заставке. Уровень НЕ строим — ждём, пока игрок начнёт.
        SetState(GameState.Title);
    }

    // Ищем строителя уровня лениво (на случай, если он создаётся позже).
    GameBootstrap Boot()
    {
        if (boot == null) boot = FindAnyObjectByType<GameBootstrap>();
        return boot;
    }

    // Ищем игрока лениво (пересоздаётся при каждой постройке уровня).
    PlayerController Player()
    {
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        return player;
    }

    // Человекочитаемое имя формы для HUD.
    static string FormName(BeaverForm f)
    {
        switch (f)
        {
            case BeaverForm.Taran: return "Таран";
            case BeaverForm.Submarine: return "Субмарина";
            case BeaverForm.Jumper: return "Прыгун";
            case BeaverForm.Firefly: return "Светляк";
            case BeaverForm.Tank: return "Танк";
            default: return "обычная";
        }
    }

    // --- управление состоянием ---

    void SetState(GameState s)
    {
        State = s;
        paused = false;
        // Геймплей движется только в Playing. Вне Playing — замораживаем время.
        Time.timeScale = (s == GameState.Playing) ? 1f : 0f;

        // Музыка привязана к состоянию. Трек стартует ОДИН раз: PlayTheme сам
        // проверяет, что та же тема уже играет, и не перезапускает её каждый
        // переход. Джинглы — короткие и не зацикленные.
        switch (s)
        {
            case GameState.Playing:
                // На входе в геймплей включаем фоновую тему текущего биома.
                Music.PlayTheme(CurrentBiome());
                break;
            case GameState.GameOver:
                Music.Stop();
                Music.GameOverJingle();
                break;
            case GameState.Victory:
                Music.Stop();
                Music.VictoryJingle();
                break;
        }
    }

    // Биом текущего уровня из каталога данных; при отсутствии — «Лес».
    string CurrentBiome()
    {
        LevelData d = Levels.Get(currentLevel);
        if (d != null && !string.IsNullOrEmpty(d.biome)) return d.biome;
        return "Лес";
    }

    // Старт новой игры: сброс прогресса и показ истории.
    void StartNewGame()
    {
        lives = 3;
        coins = 0;
        currentLevel = 1;
        storyPage = 0;
        SetState(GameState.Story);
    }

    // Запуск уровня по текущему номеру.
    void StartLevel(int index)
    {
        currentLevel = index;
        coins = 0;
        player = null; // старый игрок уничтожается при перестройке уровня
        var b = Boot();
        if (b != null) b.BuildLevel(index);
        SetState(GameState.Playing);
    }

    // --- внешние события от геймплея ---

    public void AddCoin() { coins++; }

    // Смерть игрока. Жизнь долой; если жизней не осталось — проигрыш.
    // Возвращает true, если игрок умер окончательно (GameOver),
    // чтобы вызывающий не респаунил труп.
    public bool Death()
    {
        lives--;
        if (lives <= 0)
        {
            lives = 0;
            SetState(GameState.GameOver);
            return true;
        }
        return false;
    }

    // Касание финиша.
    public void Complete()
    {
        if (currentLevel < levelCount)
            SetState(GameState.LevelComplete);
        else
            SetState(GameState.Victory);
    }

    // --- ввод (читается в Update; Input не зависит от timeScale) ---

    void Update()
    {
        switch (State)
        {
            case GameState.Title:
                if (StartPressed()) StartNewGame();
                break;

            case GameState.Story:
                if (AnyAdvancePressed())
                {
                    storyPage++;
                    if (storyPage >= storyScreens.Length)
                        StartLevel(currentLevel); // история кончилась — в игру
                }
                break;

            case GameState.Playing:
                if (PausePressed()) paused = !paused;
                Time.timeScale = paused ? 0f : 1f;
                break;

            case GameState.LevelComplete:
                if (AnyAdvancePressed())
                    StartLevel(currentLevel + 1); // грузим следующий уровень
                break;

            case GameState.GameOver:
                if (StartPressed()) SetState(GameState.Title);
                break;

            case GameState.Victory:
                if (StartPressed()) SetState(GameState.Title);
                break;
        }
    }

    static bool StartPressed()
    {
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    }

    static bool AnyAdvancePressed()
    {
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
               Input.GetKeyDown(KeyCode.Space);
    }

    static bool PausePressed()
    {
        return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
    }

    // --- экраны/HUD ---

    void EnsureStyles()
    {
        if (style != null) return;
        style = new GUIStyle(GUI.skin.label);
        style.fontSize = 22;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;

        bigStyle = new GUIStyle(style) { fontSize = 48, alignment = TextAnchor.MiddleCenter };
        midStyle = new GUIStyle(style) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
    }

    void OnGUI()
    {
        EnsureStyles();

        switch (State)
        {
            case GameState.Title:
                Center("БОБР КУРВА", bigStyle, -60);
                Center("2D-платформер про бобра с дубиной", midStyle, 0);
                Center("Нажми Enter — играть", midStyle, 60);
                break;

            case GameState.Story:
                int page = Mathf.Clamp(storyPage, 0, storyScreens.Length - 1);
                Center(storyScreens[page], midStyle, -20);
                Center("Нажми Enter / Пробел — дальше", style, 80);
                break;

            case GameState.Playing:
                DrawHud();
                if (paused)
                {
                    Center("Пауза", bigStyle, 0);
                    Center("Esc / P — продолжить", midStyle, 60);
                }
                break;

            case GameState.LevelComplete:
                DrawHud();
                Center("Уровень пройден!", bigStyle, -20);
                Center("Нажми Enter — дальше", midStyle, 60);
                break;

            case GameState.GameOver:
                Center("Игра окончена", bigStyle, -20);
                Center("Нажми Enter — заново", midStyle, 60);
                break;

            case GameState.Victory:
                Center("Ты спас Басю! Курва!", bigStyle, -20);
                Center("Нажми Enter — в начало", midStyle, 60);
                break;
        }
    }

    // Верхний HUD: монеты, жизни, номер уровня, подсказка паузы.
    void DrawHud()
    {
        GUI.Label(new Rect(12, 8, 600, 30),
            $"Монеты: {coins}/{totalCoins}    Жизни: {lives}    Уровень: {currentLevel}/{levelCount}", style);

        // Текущая форма бобра и остаток её таймера.
        var p = Player();
        string formText;
        if (p == null || p.CurrentForm == BeaverForm.Normal)
            formText = "Форма: обычная";
        else
            formText = $"Форма: {FormName(p.CurrentForm)} ({Mathf.Max(0, Mathf.FloorToInt(p.FormTimeLeft))}с)";
        GUI.Label(new Rect(12, 36, 600, 30), formText, style);

        GUI.Label(new Rect(12, 64, 600, 30), "Esc / P — пауза", style);

        // Если на уровне есть босс (ур.10) — показываем его HP полоской-сердечками.
        var boss = FindAnyObjectByType<Boss>();
        if (boss != null && boss.hp > 0)
        {
            string hearts = "";
            for (int i = 0; i < boss.maxHp; i++)
                hearts += (i < boss.hp) ? "♥" : "♡"; // ♥ полное / ♡ пустое
            GUI.Label(new Rect(12, 96, 600, 30), $"Барон Выдра: {hearts}", style);
        }
    }

    // Текст по центру экрана со смещением по Y.
    void Center(string text, GUIStyle s, float dy)
    {
        GUI.Label(new Rect(0, Screen.height / 2 - 40 + dy, Screen.width, 80), text, s);
    }
}
