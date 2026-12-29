using UnityEngine;

// Состояния игрового цикла.
// BiomeIntro — карточка-заставка биома ПЕРЕД постройкой уровня (на входе в новый биом).
// Credits — титры после экрана Victory.
// Settings — экран настроек громкости (доступен с Title).
public enum GameState { Title, Story, BiomeIntro, Playing, LevelComplete, GameOver, Victory, Credits, Settings }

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

    // Биом последнего СЫГРАННОГО уровня — чтобы показывать карточку только на
    // входе в новый биом (пусто до первого уровня → карточка Леса покажется).
    string lastBiome = "";
    // Какой уровень построить после снятия карточки биома (BiomeIntro → Playing).
    int pendingLevel;

    // Версия релизного среза (показываем в углу Title).
    const string Version = "v1.0";

    // --- ключи PlayerPrefs ---
    const string KeyMusicVol = "vol_music";    // громкость музыки (float 0..1)
    const string KeySfxVol   = "vol_sfx";      // громкость звуков (float 0..1)
    const string KeyProgress = "progress_level"; // макс. открытый уровень (1..10)

    // Значения громкости по умолчанию (музыка потише, звуки погромче).
    const float DefaultMusicVol = 0.5f;
    const float DefaultSfxVol   = 0.8f;

    // Текущие значения громкости (0..1), читаются из PlayerPrefs при старте.
    float musicVol = DefaultMusicVol;
    float sfxVol   = DefaultSfxVol;

    // Максимально открытый уровень (1..10). Используется для «Продолжить».
    int progressLevel = 1;

    // --- меню Title ---
    // Пункты меню. «Продолжить» видно только если есть прогресс (>1).
    int menuIndex;                 // выбранный пункт (0..кол-во видимых-1)

    // --- экран настроек ---
    // Какая шкала выбрана: 0 — Музыка, 1 — Звуки.
    int settingsRow;

    // Короткая сюжетная строка под названием биома (в духе LORE.md:
    // Бобр идёт по следу Барона Выдры спасать Басю).
    static string BiomeLine(string biome)
    {
        switch (biome)
        {
            case "Лес": return "След ведёт в лес. Держись, Бася!";
            case "Река": return "Река перекрыта плотинами Барона...";
            case "Болото": return "Гнилое болото. Воняет выдрой.";
            case "Пещеры": return "Тьма пещер. Нужен свет.";
            case "Крепость": return "Крепость Барона. Пора вызволять Басю!";
            default: return "Вперёд по следу Барона Выдры!";
        }
    }

    // Строки титров (экран Credits после победы).
    static readonly string[] creditsLines = new string[]
    {
        "БОБР КУРВА",
        "",
        "Бобр спас Басю",
        "Злодей: Барон Выдра повержен",
        "",
        "Спасибо за игру!"
    };

    GameBootstrap boot;
    PlayerController player; // кэш игрока для HUD (форма/таймер)

    GUIStyle style;        // обычный HUD-текст
    GUIStyle bigStyle;     // крупный заголовок
    GUIStyle midStyle;     // средний подзаголовок/подсказка
    GUIStyle bigShadow;    // тёмная копия bigStyle (тень под белым текстом)
    GUIStyle midShadow;    // тёмная копия midStyle (тень)
    GUIStyle padStyle;     // крупные экранные кнопки управления (тач/мышь)

    // Показывать ли экранные кнопки управления (вкл по умолчанию). Настройка
    // доступна в экране Settings и сохраняется в PlayerPrefs.
    bool touchButtons = true;
    const string KeyTouchButtons = "touch_buttons"; // 1/0

    void Awake()
    {
        I = this;
        // Количество уровней берём из каталога данных (10).
        levelCount = Levels.Count;

        // Читаем сохранённые настройки/прогресс с разумными дефолтами и применяем.
        LoadPrefs();
        ApplyVolumes();

        // Стартуем на заставке. Уровень НЕ строим — ждём, пока игрок начнёт.
        SetState(GameState.Title);
    }

    // Чтение настроек и прогресса из PlayerPrefs (все обращения с дефолтами).
    void LoadPrefs()
    {
        musicVol = PlayerPrefs.GetFloat(KeyMusicVol, DefaultMusicVol);
        sfxVol   = PlayerPrefs.GetFloat(KeySfxVol, DefaultSfxVol);
        musicVol = Mathf.Clamp01(musicVol);
        sfxVol   = Mathf.Clamp01(sfxVol);

        progressLevel = PlayerPrefs.GetInt(KeyProgress, 1);
        // Разрешаем значение до levelCount+1 — признак «игра пройдена» (победа
        // на последнем уровне). Обычные уровни: 1..levelCount.
        progressLevel = Mathf.Clamp(progressLevel, 1, levelCount + 1);

        // Экранные кнопки: 1 — показывать (дефолт), 0 — скрыть.
        touchButtons = PlayerPrefs.GetInt(KeyTouchButtons, 1) != 0;
    }

    // Применить текущие значения громкости к музыке и звукам (null-safe внутри).
    void ApplyVolumes()
    {
        Music.SetMusicVolume(musicVol);
        Sfx.SetSfxVolume(sfxVol);
    }

    // Запомнить прогресс (макс. открытый уровень) и сохранить.
    // Допускаем значение до levelCount+1 — это «игра пройдена» (после Victory).
    void SaveProgress(int level)
    {
        int clamped = Mathf.Clamp(level, 1, levelCount + 1);
        if (clamped > progressLevel) progressLevel = clamped;
        PlayerPrefs.SetInt(KeyProgress, progressLevel);
        PlayerPrefs.Save();
    }

    // Сохранить настройки громкости (и флаг экранных кнопок).
    void SaveVolumes()
    {
        PlayerPrefs.SetFloat(KeyMusicVol, musicVol);
        PlayerPrefs.SetFloat(KeySfxVol, sfxVol);
        PlayerPrefs.SetInt(KeyTouchButtons, touchButtons ? 1 : 0);
        PlayerPrefs.Save();
    }

    // Есть ли сохранённый прогресс, позволяющий «Продолжить» (уровень >1).
    bool HasContinue() { return progressLevel > 1; }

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
        lastBiome = ""; // сброс — карточка первого биома (Лес) покажется заново
        SetState(GameState.Story);
    }

    // Продолжить с сохранённого уровня: жизни сбрасываем в 3, историю пропускаем,
    // стартуем с макс. открытого уровня. lastBiome сбрасываем, чтобы показать
    // карточку биома этого уровня через штатный механизм BiomeIntro.
    void ContinueGame()
    {
        // Игра уже пройдена (прогресс > levelCount) — «Продолжить» не ведёт на
        // босса, а показывает титры (как после победы), затем — в начало.
        if (progressLevel > levelCount)
        {
            SetState(GameState.Credits);
            return;
        }

        lives = 3;
        coins = 0;
        currentLevel = Mathf.Clamp(progressLevel, 1, levelCount);
        lastBiome = ""; // покажем карточку биома текущего уровня
        StartLevel(currentLevel);
    }

    // Запуск уровня по номеру. Если биом этого уровня отличается от биома
    // последнего сыгранного — сперва показываем карточку-заставку биома
    // (BiomeIntro), а сама постройка/старт — после её снятия (BeginPendingLevel).
    void StartLevel(int index)
    {
        LevelData d = Levels.Get(index);
        string biome = (d != null && !string.IsNullOrEmpty(d.biome)) ? d.biome : "Лес";

        if (biome != lastBiome)
        {
            // Новый биом — показываем карточку, уровень строим после нажатия.
            pendingLevel = index;
            SetState(GameState.BiomeIntro);
            return;
        }

        BeginLevel(index);
    }

    // Фактическая постройка и старт уровня (без карточки биома).
    void BeginLevel(int index)
    {
        currentLevel = index;
        coins = 0;
        player = null; // старый игрок уничтожается при перестройке уровня
        LevelData d = Levels.Get(index);
        lastBiome = (d != null && !string.IsNullOrEmpty(d.biome)) ? d.biome : "Лес";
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

    // Касание финиша (или смерть босса на ур.10).
    public void Complete()
    {
        if (currentLevel < levelCount)
        {
            // Уровень пройден — открываем следующий (прогресс = пройденный+1).
            SaveProgress(currentLevel + 1);
            SetState(GameState.LevelComplete);
        }
        else
        {
            // Пройден последний уровень — помечаем игру пройденной (levelCount+1),
            // чтобы «Продолжить» потом вело не на босса, а в начало/титры.
            SaveProgress(levelCount + 1);
            SetState(GameState.Victory);
        }
    }

    // --- ввод (читается в Update; Input не зависит от timeScale) ---

    void Update()
    {
        switch (State)
        {
            case GameState.Title:
                UpdateTitleMenu();
                break;

            case GameState.Settings:
                UpdateSettings();
                break;

            case GameState.Story:
                if (AnyAdvancePressed())
                {
                    storyPage++;
                    if (storyPage >= storyScreens.Length)
                        StartLevel(currentLevel); // история кончилась — в игру
                }
                break;

            case GameState.BiomeIntro:
                // Карточка снимается ТОЛЬКО по нажатию (не по таймеру: при
                // timeScale=0 deltaTime=0). После снятия — строим и стартуем.
                if (AnyAdvancePressed())
                    BeginLevel(pendingLevel);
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
                // Enter или тап/клик — на заставку.
                if (AnyAdvancePressed()) SetState(GameState.Title);
                break;

            case GameState.Victory:
                // С экрана победы по Enter или тапу — к титрам.
                if (AnyAdvancePressed()) SetState(GameState.Credits);
                break;

            case GameState.Credits:
                // Из титров по Enter или тапу — на заставку.
                if (AnyAdvancePressed()) SetState(GameState.Title);
                break;
        }
    }

    // --- меню Title ---

    // Список видимых пунктов меню (порядок = порядок отрисовки и навигации).
    // Коды пунктов: 0 — Новая игра, 1 — Продолжить, 2 — Настройки.
    // «Продолжить» добавляется только при наличии сохранённого прогресса.
    int[] MenuItems()
    {
        if (HasContinue())
            return new[] { 0, 1, 2 };
        return new[] { 0, 2 };
    }

    static string MenuLabel(int code)
    {
        switch (code)
        {
            case 0: return "Новая игра";
            case 1: return "Продолжить";
            case 2: return "Настройки";
            default: return "";
        }
    }

    void UpdateTitleMenu()
    {
        int[] items = MenuItems();
        // Держим выбор в допустимом диапазоне (список мог измениться).
        if (menuIndex < 0) menuIndex = items.Length - 1;
        if (menuIndex >= items.Length) menuIndex = 0;

        if (Input.GetKeyDown(KeyCode.UpArrow))
            menuIndex = (menuIndex - 1 + items.Length) % items.Length;
        if (Input.GetKeyDown(KeyCode.DownArrow))
            menuIndex = (menuIndex + 1) % items.Length;

        if (StartPressed())
            MenuActivate(items[Mathf.Clamp(menuIndex, 0, items.Length - 1)]);
    }

    // Выполнить действие пункта меню по его коду (0 — Новая игра, 1 — Продолжить,
    // 2 — Настройки). Общий вход для клавиатуры (Enter) и клика по кнопке-пункту.
    void MenuActivate(int code)
    {
        switch (code)
        {
            case 0: StartNewGame(); break;
            case 1: ContinueGame(); break;
            case 2:
                settingsRow = 0;
                SetState(GameState.Settings);
                break;
        }
    }

    // --- экран настроек ---

    void UpdateSettings()
    {
        // Esc/Enter — назад в Title (с сохранением значений).
        if (Input.GetKeyDown(KeyCode.Escape) || StartPressed())
        {
            SaveVolumes();
            menuIndex = 0;
            SetState(GameState.Title);
            return;
        }

        // ↑/↓ — переключение между строками: 0 Музыка, 1 Звуки, 2 Экранные кнопки.
        if (Input.GetKeyDown(KeyCode.UpArrow)) settingsRow = Mathf.Clamp(settingsRow - 1, 0, 2);
        if (Input.GetKeyDown(KeyCode.DownArrow)) settingsRow = Mathf.Clamp(settingsRow + 1, 0, 2);

        // ←/→ — уменьшить/увеличить громкость (строки 0/1) или переключить
        // экранные кнопки вкл/выкл (строка 2).
        const float step = 0.1f;
        bool changed = false;
        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            if (settingsRow == 2) touchButtons = false;
            else { ChangeVol(-step); changed = true; }
        }
        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            if (settingsRow == 2) touchButtons = true;
            else { ChangeVol(step); changed = true; }
        }

        if (changed) ApplyVolumes(); // слышно сразу
    }

    // Изменить выбранную шкалу на delta, с зажимом в 0..1.
    void ChangeVol(float delta)
    {
        if (settingsRow == 0)
            musicVol = Mathf.Clamp01(musicVol + delta);
        else
            sfxVol = Mathf.Clamp01(sfxVol + delta);
    }

    static bool StartPressed()
    {
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    }

    static bool AnyAdvancePressed()
    {
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
               Input.GetKeyDown(KeyCode.Space) || TapPressed();
    }

    static bool PausePressed()
    {
        return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
    }

    // Тап/клик в этом кадре — для листания экранов на телефоне без клавиатуры.
    // Мышь (ПК) и касание (тач) одинаково считаем «подтверждением».
    static bool TapPressed()
    {
        return Input.GetMouseButtonDown(0) || Input.touchCount > 0;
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

        // Тёмные копии для тени — тот же шрифт/размер, тёмный цвет.
        bigShadow = new GUIStyle(bigStyle);
        bigShadow.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
        midShadow = new GUIStyle(midStyle);
        midShadow.normal.textColor = new Color(0f, 0f, 0f, 0.6f);

        // Крупные экранные кнопки: большой жирный шрифт по центру.
        padStyle = new GUIStyle(GUI.skin.button);
        padStyle.fontSize = 34;
        padStyle.fontStyle = FontStyle.Bold;
        padStyle.alignment = TextAnchor.MiddleCenter;
        padStyle.normal.textColor = Color.white;
    }

    void OnGUI()
    {
        EnsureStyles();

        switch (State)
        {
            case GameState.Title:
                DrawTitle();
                break;

            case GameState.Settings:
                DrawSettings();
                break;

            case GameState.Story:
                int page = Mathf.Clamp(storyPage, 0, storyScreens.Length - 1);
                CenterShadow(storyScreens[page], midStyle, midShadow, -20);
                CenterShadow("Нажми Enter / Пробел — дальше", style, midShadow, 80);
                break;

            case GameState.BiomeIntro:
            {
                LevelData d = Levels.Get(pendingLevel);
                string biome = (d != null && !string.IsNullOrEmpty(d.biome)) ? d.biome : "Лес";
                CenterShadow(biome.ToUpper(), bigStyle, bigShadow, -60);
                CenterShadow(BiomeLine(biome), midStyle, midShadow, 10);
                CenterShadow("Нажми Enter / Пробел — вперёд", style, midShadow, 80);
                break;
            }

            case GameState.Playing:
                DrawHud();
                if (paused)
                {
                    Center("Пауза", bigStyle, 0);
                    Center("Esc / P — продолжить", midStyle, 60);
                }
                else if (touchButtons)
                {
                    // Экранные кнопки — только в активной игре (не на паузе).
                    DrawTouchOverlay();
                }
                break;

            case GameState.LevelComplete:
                DrawHud();
                CenterShadow("Уровень пройден!", bigStyle, bigShadow, -20);
                CenterShadow("Нажми Enter — дальше", midStyle, midShadow, 60);
                break;

            case GameState.GameOver:
                CenterShadow("Игра окончена", bigStyle, bigShadow, -20);
                CenterShadow("Нажми Enter — заново", midStyle, midShadow, 60);
                break;

            case GameState.Victory:
                CenterShadow("Ты спас Басю! Курва!", bigStyle, bigShadow, -20);
                CenterShadow("Нажми Enter — титры", midStyle, midShadow, 60);
                break;

            case GameState.Credits:
                DrawCredits();
                break;
        }
    }

    // Заставка: название, подзаголовок, меню из пунктов и версия в углу.
    void DrawTitle()
    {
        CenterShadow("БОБР КУРВА", bigStyle, bigShadow, -140);
        CenterShadow("2D-платформер про бобра с дубиной", midStyle, midShadow, -90);

        int[] items = MenuItems();
        // Держим индекс в диапазоне и для отрисовки (Update тоже правит).
        int sel = Mathf.Clamp(menuIndex, 0, items.Length - 1);
        float rowH = 52f;
        // Пункты меню — кликабельные кнопки (работают мышью и тачем), при этом
        // стрелки отмечают текущий выбор для клавиатурной навигации (Enter).
        float btnW = 320f;
        float btnX = (Screen.width - btnW) * 0.5f;
        float baseY = Screen.height / 2f - 40f;
        for (int i = 0; i < items.Length; i++)
        {
            string label = MenuLabel(items[i]);
            string text = (i == sel) ? ("> " + label + " <") : label;
            var r = new Rect(btnX, baseY + i * rowH, btnW, 44f);
            if (GUI.Button(r, text, midStyle))
            {
                // Клик/тап по пункту: обновляем выбор и выполняем действие.
                menuIndex = i;
                MenuActivate(items[i]);
            }
        }

        CenterShadow("Вверх/Вниз (W/S) — выбор, Enter или тап — подтвердить", style, midShadow,
            items.Length * rowH + 20f);

        // Версия релиза мелким шрифтом в правом нижнем углу.
        GUI.Label(new Rect(Screen.width - 80, Screen.height - 28, 72, 24), Version, style);
    }

    // Экран настроек: две шкалы (Музыка/Звуки) и подсказки по управлению.
    void DrawSettings()
    {
        CenterShadow("НАСТРОЙКИ", bigStyle, bigShadow, -140);

        // Строка «Музыка».
        string musicText = (settingsRow == 0 ? "> " : "  ") +
            "Музыка: " + VolBar(musicVol) + "  " + Pct(musicVol);
        CenterShadow(musicText, midStyle, midShadow, -40);

        // Строка «Звуки».
        string sfxText = (settingsRow == 1 ? "> " : "  ") +
            "Звуки:  " + VolBar(sfxVol) + "  " + Pct(sfxVol);
        CenterShadow(sfxText, midStyle, midShadow, 10);

        // Строка «Экранные кнопки» — кликабельна (переключает вкл/выкл).
        string tbText = (settingsRow == 2 ? "> " : "  ") +
            "Экранные кнопки: " + (touchButtons ? "Вкл" : "Выкл");
        float tbW = 480f;
        var tbRect = new Rect((Screen.width - tbW) * 0.5f, Screen.height / 2f - 40f + 60f, tbW, 40f);
        if (GUI.Button(tbRect, tbText, midStyle))
        {
            settingsRow = 2;
            touchButtons = !touchButtons; // тап по строке переключает флаг
        }

        CenterShadow("Вверх/Вниз — выбор, Влево/Вправо — громкость/вкл-выкл", style, midShadow, 110);

        // Кнопка «Назад» — кликабельна (тач/мышь) и дублирует Esc/Enter.
        float backW = 220f;
        var backRect = new Rect((Screen.width - backW) * 0.5f, Screen.height / 2f - 40f + 150f, backW, 40f);
        if (GUI.Button(backRect, "Назад (Esc / Enter)", midStyle))
        {
            SaveVolumes();
            menuIndex = 0;
            SetState(GameState.Title);
        }
    }

    // Процент громкости (0..100%) из значения 0..1.
    static string Pct(float v)
    {
        int p = Mathf.Clamp(Mathf.RoundToInt(v * 100f), 0, 100);
        return p + "%";
    }

    // Текстовая полоска-индикатор громкости из 10 делений.
    static string VolBar(float v)
    {
        int filled = Mathf.Clamp(Mathf.RoundToInt(v * 10f), 0, 10);
        string bar = "[";
        for (int i = 0; i < 10; i++) bar += (i < filled) ? "#" : "-";
        bar += "]";
        return bar;
    }

    // Экран титров: несколько строк по центру + подсказка.
    void DrawCredits()
    {
        float lineH = 40f;
        // Высота блока титров, чтобы центрировать его целиком.
        float startDy = -(creditsLines.Length - 1) * lineH * 0.5f - 20f;
        for (int i = 0; i < creditsLines.Length; i++)
        {
            string line = creditsLines[i];
            if (string.IsNullOrEmpty(line)) continue;
            // Первая строка — крупный заголовок игры, остальные — средним.
            if (i == 0)
                CenterShadow(line, bigStyle, bigShadow, startDy + i * lineH);
            else
                CenterShadow(line, midStyle, midShadow, startDy + i * lineH);
        }
        CenterShadow("Нажми Enter — в начало", style, midShadow, startDy + creditsLines.Length * lineH + 30f);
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
        else if (p.FormTimeLeft > 0f)
            // Временная форма (Таран) — показываем остаток таймера.
            formText = $"Форма: {FormName(p.CurrentForm)} ({Mathf.Max(0, Mathf.FloorToInt(p.FormTimeLeft))}с)";
        else
            // Бессрочная форма уровня (Субмарина/Прыгун/Светляк/Танк) — без таймера.
            formText = $"Форма: {FormName(p.CurrentForm)}";
        GUI.Label(new Rect(12, 36, 600, 30), formText, style);

        GUI.Label(new Rect(12, 64, 600, 30), "Esc / P — пауза", style);

        // Если на уровне есть босс (ур.10) — показываем его HP полоской-сердечками.
        var boss = FindAnyObjectByType<Boss>();
        if (boss != null && boss.hp > 0)
        {
            // ASCII-«сердечки», чтобы гарантированно рисовались дефолтным шрифтом.
            string hearts = "";
            for (int i = 0; i < boss.maxHp; i++)
                hearts += (i < boss.hp) ? "[#]" : "[ ]"; // [#] целое / [ ] пустое
            GUI.Label(new Rect(12, 96, 600, 30), $"Барон Выдра: {hearts}  ({boss.hp}/{boss.maxHp})", style);
        }
    }

    // --- Экранные кнопки управления (тач/мышь) ---
    // Рисуются поверх геймплея ТОЛЬКО в Playing и не на паузе (вызов из OnGUI).
    // Слева внизу — крестовина ◄ ►; справа внизу — Прыжок, Удар и (в форме
    // Субмарина) Вверх/Вниз для всплытия/погружения. Все кнопки кликабельны и
    // мышью (ПК, удобно для теста), и пальцем (тач).
    //
    // Важно по таймингу: OnGUI вызывается несколько раз за кадр. GUI.RepeatButton
    // возвращает true, ПОКА кнопка под курсором/пальцем нажата. Мы не трогаем
    // здесь edge-детекцию — только «взводим» сырые флаги VirtualInput на каждом
    // проходе. Раз за кадр VirtualInput.Tick() перенесёт их в состояние и вычислит
    // JumpPressed/AttackPressed (одно нажатие = одно действие), а удержание
    // (лево/право/плавание) читается как Held.
    void DrawTouchOverlay()
    {
        // Размеры подбираем от размера экрана, с разумным минимумом «под палец».
        float d = Mathf.Min(Screen.width, Screen.height);
        float btn = Mathf.Max(70f, d * 0.16f);  // сторона квадратной кнопки
        float pad = Mathf.Max(12f, d * 0.03f);   // отступ от краёв/между кнопок
        float sw = Screen.width;
        float sh = Screen.height;

        // Полупрозрачный фон кнопок, чтобы не перекрывать геймплей целиком.
        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.45f);

        // --- Крестовина слева внизу: ◄ (влево) и ► (вправо) ---
        float leftX = pad;
        float rowY = sh - pad - btn;
        if (GUI.RepeatButton(new Rect(leftX, rowY, btn, btn), "◄", padStyle))
            VirtualInput.SetScreenLeft(true);
        if (GUI.RepeatButton(new Rect(leftX + btn + pad, rowY, btn, btn), "►", padStyle))
            VirtualInput.SetScreenRight(true);

        // --- Справа внизу: Удар и Прыжок (прыжок ближе к правому краю) ---
        float jumpX = sw - pad - btn;
        float atkX = jumpX - btn - pad;
        if (GUI.RepeatButton(new Rect(atkX, rowY, btn, btn), "Удар", padStyle))
            VirtualInput.SetScreenAttack(true);
        if (GUI.RepeatButton(new Rect(jumpX, rowY, btn, btn), "Прыжок", padStyle))
            VirtualInput.SetScreenJump(true);

        // --- Форма «Субмарина»: кнопки всплытия/погружения над Прыжком/Ударом ---
        // Показываем, когда текущая форма — Субмарина (плавание вверх/вниз).
        // Простое надёжное решение: завязываем на форму, а не на «в воде».
        var p = Player();
        if (p != null && p.CurrentForm == BeaverForm.Submarine)
        {
            float upY = rowY - btn - pad;      // ряд над ударом/прыжком
            if (GUI.RepeatButton(new Rect(atkX, upY, btn, btn), "▲", padStyle))
                VirtualInput.SetScreenUp(true);
            if (GUI.RepeatButton(new Rect(jumpX, upY, btn, btn), "▼", padStyle))
                VirtualInput.SetScreenDown(true);
        }

        GUI.color = prev;
    }

    // Текст по центру экрана со смещением по Y.
    void Center(string text, GUIStyle s, float dy)
    {
        GUI.Label(new Rect(0, Screen.height / 2 - 40 + dy, Screen.width, 80), text, s);
    }

    // То же, но сперва рисуем тёмную копию со смещением (+2,+2) как тень —
    // чтобы белый крупный текст не терялся на светлом небе.
    void CenterShadow(string text, GUIStyle s, GUIStyle shadow, float dy)
    {
        float y = Screen.height / 2 - 40 + dy;
        if (shadow != null)
            GUI.Label(new Rect(2f, y + 2f, Screen.width, 80), text, shadow);
        GUI.Label(new Rect(0, y, Screen.width, 80), text, s);
    }
}
