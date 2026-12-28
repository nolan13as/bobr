using UnityEngine;

// Строит уровень «Бобр Курва» кодом (в духе Felix the Cat, level 1):
// земля с ямами, платформы-лесенка, враги, монетки, финиш.
// Строит НЕ сам по себе, а по команде GameManager (BuildLevel).
// Нужен ровно один пустой GameObject с этим скриптом. Нажми Play.
public class GameBootstrap : MonoBehaviour
{
    // Автозапуск: сами создаём объект-строитель и GameManager при входе в Play.
    // Благодаря этому сцену настраивать не нужно — достаточно нажать Play
    // в любой (даже пустой) сцене: сразу покажется заставка (Title).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
        if (FindAnyObjectByType<GameBootstrap>() == null)
            new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
    }

    // Корень всех объектов уровня — чтобы разом пересоздавать уровень.
    GameObject levelRoot;
    // Текущий игрок (для перенаправления камеры).
    GameObject player;

    void Awake()
    {
        // Больше НЕ строим уровень здесь. Только гарантируем наличие
        // GameManager и камеры, чтобы показалась заставка.
        if (GameManager.I == null)
            new GameObject("GameManager").AddComponent<GameManager>();

        EnsureCamera();
    }

    // --- публичный вход: (пере)строить уровень по индексу (1-based) ---
    // Пока уровень один, index игнорируется по содержанию, но счётчик уровней
    // честно прокидываем в GameManager (архитектурно заложено несколько).
    public void BuildLevel(int index)
    {
        try
        {
            // Сносим старый уровень целиком, если он был.
            if (levelRoot != null)
            {
                Destroy(levelRoot);
                levelRoot = null;
            }

            levelRoot = new GameObject("LevelRoot");

            EnsureCamera();
            BuildLevelContents();

            // Камера едет за новым игроком.
            var follow = Camera.main.GetComponent<CameraFollow>();
            if (follow == null) follow = Camera.main.gameObject.AddComponent<CameraFollow>();
            if (player != null) follow.target = player.transform;
        }
        catch (System.Exception e)
        {
            // Одна понятная строка в консоли вместо каскада.
            Debug.LogError("BuildLevel упал: " + e);
        }
    }

    // Наполнение уровня (единственный существующий уровень — срез).
    void BuildLevelContents()
    {
        // Дальний фон (облака, холмы) — рисуется позади всего
        CreateBackground();

        // Земля с двумя ямами (центр X, центр Y, ширина)
        CreateGround(-1f, -3f, 14f);   // сегмент 1:  -8 .. 6
        CreateGround(15.5f, -3f, 13f); // сегмент 2:   9 .. 22  (яма 6..9)
        CreateGround(33.5f, -3f, 17f); // сегмент 3:  25 .. 42  (яма 22..25)

        // Платформы-лесенка (x, y, ширина)
        CreatePlatform(3f, -1f, 3f);
        CreatePlatform(6.5f, 0.3f, 2f);   // помогает перепрыгнуть первую яму
        CreatePlatform(13f, 1f, 3f);
        CreatePlatform(18f, -0.5f, 4f);
        CreatePlatform(23.5f, 0.3f, 2f);  // мостик над второй ямой
        CreatePlatform(29f, 1f, 3f);
        CreatePlatform(34f, 2.2f, 3f);

        // Доп. платформы — делают уровень живее (все над землёй, не над ямами)
        CreatePlatform(-4f, -0.5f, 2.5f); // ступенька в начале
        CreatePlatform(26.5f, 2.8f, 2f);  // верхняя площадка над сегментом 3
        CreatePlatform(38.5f, -0.5f, 2.5f); // перед финишем

        // Враги (ставим чуть над землёй/платформами).
        // Патрульные коридоры держим строго в пределах опоры (над землёй, не над ямами).
        CreateEnemy(-1f, -2.2f, -5f, 4f);     // сегмент 1 (-8..6)
        CreateEnemy(12f, -2.2f, 10f, 15f);    // сегмент 2 (9..22)
        CreateEnemy(18f, 0.1f, 16.3f, 19.7f); // платформа x=18 (16..20)
        CreateEnemy(28f, -2.2f, 26f, 32f);    // сегмент 3 (25..42)
        CreateEnemy(34f, 3f, 32.8f, 35.2f);   // платформа x=34 (32.5..35.5)

        // Доп. враги (тоже с патрулём, в пределах опоры)
        CreateEnemy(3f, -0.5f, 1.8f, 4.2f);   // платформа x=3 (1.5..4.5)
        CreateEnemy(13f, 1.6f, 11.8f, 14.2f); // платформа x=13 (11.5..14.5)
        CreateEnemy(38f, -2.2f, 36f, 41f);    // сегмент 3, ближе к финишу

        // Монетки
        int coins = 0;
        coins += CreateCoin(3f, 0.2f);
        coins += CreateCoin(6.5f, 1.3f);
        coins += CreateCoin(13f, 2.2f);
        coins += CreateCoin(18f, 0.8f);
        coins += CreateCoin(23.5f, 1.3f);
        coins += CreateCoin(29f, 2.2f);
        coins += CreateCoin(38f, -2f);

        // Доп. монетки (над опорой, не над ямами)
        coins += CreateCoin(-4f, 0.3f);   // на начальной ступеньке
        coins += CreateCoin(0f, -2f);     // на земле сегмента 1
        coins += CreateCoin(26.5f, 3.7f); // на верхней площадке
        coins += CreateCoin(40.5f, -2f);  // у финиша, на земле
        if (GameManager.I != null) GameManager.I.totalCoins = coins;

        // Финиш в конце уровня
        CreateFinish(40f, -1.5f);

        // Игрок
        player = CreatePlayer(-6f, 0f);
    }

    // --- строители ---
    // Все объекты уровня вешаем на LevelRoot, чтобы сносить одним Destroy.

    GameObject MakeSquare(string name, float x, float y, float w, float h, Color c)
    {
        var go = new GameObject(name);
        if (levelRoot != null) go.transform.SetParent(levelRoot.transform, true);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = new Vector3(w, h, 1f);
        go.AddComponent<SpriteRenderer>().sprite = SpriteUtil.MakeSprite(c);
        return go;
    }

    // Тот же механизм (localScale = (w,h)), но вместо цветного квадрата —
    // готовый пиксель-арт спрайт. w,h не трогаем, чтобы не поехали коллайдеры.
    GameObject MakeSquare(string name, float x, float y, float w, float h, Sprite sprite)
    {
        var go = new GameObject(name);
        if (levelRoot != null) go.transform.SetParent(levelRoot.transform, true);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = new Vector3(w, h, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : SpriteUtil.MakeSprite(Color.magenta);
        return go;
    }

    void EnsureCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = new Color(0.5f, 0.75f, 1f);
        cam.transform.position = new Vector3(0f, 0f, -10f);
    }

    void CreateGround(float x, float y, float w)
    {
        var go = MakeSquare("Ground", x, y, w, 1f, GameArt.GroundTile());
        go.AddComponent<BoxCollider2D>();
    }

    void CreatePlatform(float x, float y, float w)
    {
        var go = MakeSquare("Platform", x, y, w, 0.5f, GameArt.PlatformTile());
        go.AddComponent<BoxCollider2D>();
    }

    GameObject CreatePlayer(float x, float y)
    {
        var frames = GameArt.BeaverIdle();
        var go = MakeSquare("Bobr", x, y, 0.8f, 1.1f, GameArt.First(frames));
        var rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        go.AddComponent<BoxCollider2D>();
        go.AddComponent<SpriteAnimator>();
        go.AddComponent<PlayerController>();
        return go;
    }

    // patrolMin/patrolMax — границы патруля по X. Если max <= min — враг стоит.
    void CreateEnemy(float x, float y, float patrolMin = 0f, float patrolMax = 0f)
    {
        var frames = GameArt.EnemyWalk();
        var go = MakeSquare("Enemy", x, y, 0.7f, 0.7f, GameArt.First(frames));
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true;
        go.AddComponent<SpriteAnimator>();
        var e = go.AddComponent<Enemy>();
        e.patrolMin = patrolMin;
        e.patrolMax = patrolMax;
    }

    int CreateCoin(float x, float y)
    {
        var frames = GameArt.CoinSpin();
        var go = MakeSquare("Coin", x, y, 0.4f, 0.4f, GameArt.First(frames));
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true;
        go.AddComponent<SpriteAnimator>();
        go.AddComponent<Coin>();
        return 1;
    }

    void CreateFinish(float x, float y)
    {
        var go = MakeSquare("Finish", x, y, 0.3f, 3f, new Color(0.2f, 0.9f, 0.3f));
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true;
        go.AddComponent<Finish>();
    }

    // Дальний фон: облака и холмы. sortingOrder ниже всех, без коллайдеров.
    void CreateCloud(float x, float y, float scale)
    {
        var go = MakeSquare("Cloud", x, y, scale, scale * 0.4f, GameArt.Cloud());
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sortingOrder = -20;
        sr.color = new Color(1f, 1f, 1f, 0.9f);
    }

    void CreateHill(float x, float y, float scale)
    {
        var go = MakeSquare("Hill", x, y, scale, scale * 0.5f, GameArt.Hill());
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sortingOrder = -30;
        sr.color = new Color(1f, 1f, 1f, 0.85f);
    }

    void CreateBackground()
    {
        // Холмы по всей длине уровня, низко у горизонта.
        CreateHill(-4f, -2.5f, 14f);
        CreateHill(12f, -2.8f, 16f);
        CreateHill(28f, -2.5f, 16f);
        CreateHill(42f, -2.8f, 14f);

        // Облака высоко на фоне.
        CreateCloud(-5f, 4f, 5f);
        CreateCloud(6f, 5.2f, 4f);
        CreateCloud(16f, 3.8f, 6f);
        CreateCloud(27f, 5f, 5f);
        CreateCloud(38f, 4.2f, 5f);
        CreateCloud(46f, 5.3f, 4f);
    }
}
