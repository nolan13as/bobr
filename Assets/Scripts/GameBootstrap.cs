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
    // Строим уровень ИЗ данных Levels.Get(index): земля/платформы/враги/
    // монеты/шипы/финиш/игрок. Счётчик уровней берётся из Levels.Count.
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

            // Берём описание уровня из каталога и строим по нему.
            LevelData data = Levels.Get(index);
            BuildLevelContents(data);

            // Камера едет за новым игроком.
            var follow = Camera.main.GetComponent<CameraFollow>();
            if (follow == null) follow = Camera.main.gameObject.AddComponent<CameraFollow>();
            if (player != null)
            {
                follow.target = player.transform;
                // Мгновенно ставим камеру на нового игрока, чтобы она не ехала
                // плавно через всю карту от позиции прошлого уровня.
                follow.SnapToTarget();
            }
        }
        catch (System.Exception e)
        {
            // Одна понятная строка в консоли вместо каскада.
            Debug.LogError("BuildLevel упал: " + e);
        }
    }

    // Наполнение уровня по данным LevelData.
    void BuildLevelContents(LevelData data)
    {
        if (data == null)
        {
            Debug.LogError("BuildLevelContents: data == null");
            return;
        }

        // Цвет неба камеры — из данных (если задан).
        if (data.hasSky && Camera.main != null)
            Camera.main.backgroundColor = data.sky;

        // Дальний фон (облака, холмы) — рисуется позади всего.
        CreateBackground();

        // Земля
        if (data.grounds != null)
            foreach (var g in data.grounds)
                CreateGround(g.x, g.y, g.width);

        // Платформы
        if (data.platforms != null)
            foreach (var p in data.platforms)
                CreatePlatform(p.x, p.y, p.width);

        // Шипы / ядовитая топь (опасность) — тип задаётся в данных.
        if (data.hazards != null)
            foreach (var hz in data.hazards)
                CreateHazard(hz.x, hz.y, hz.width, hz.kind);

        // Водные зоны (биом «Река»)
        if (data.waters != null)
            foreach (var w in data.waters)
                CreateWater(w.x, w.y, w.width, w.height);

        // Враги
        if (data.enemies != null)
            foreach (var en in data.enemies)
                CreateEnemy(en.x, en.y, en.patrolMin, en.patrolMax);

        // Монетки (считаем количество для HUD)
        int coins = 0;
        if (data.coins != null)
            foreach (var c in data.coins)
                coins += CreateCoin(c.x, c.y);
        if (GameManager.I != null) GameManager.I.totalCoins = coins;

        // Пикапы-трансформации (как монетки — триггер + аниматор/пульсация)
        if (data.powerups != null)
            foreach (var pu in data.powerups)
                CreatePowerup(pu.x, pu.y, pu.form);

        // Финиш — ОПЦИОНАЛЬНО. Строим столб только если уровень его задаёт
        // (hasFinish). На арене с боссом (ур.10) финиша нет — победа по смерти босса.
        if (data.hasFinish)
            CreateFinish(data.finish.x, data.finish.y);

        // Боссы (обычно один — Барон Выдра на ур.10).
        if (data.bosses != null)
            foreach (var bd in data.bosses)
                CreateBoss(bd.x, bd.y, bd.hp, bd.patrolMin, bd.patrolMax);

        // Игрок (стартовая позиция из данных)
        player = CreatePlayer(data.playerX, data.playerY);

        // Обязательная форма уровня (река=Субмарина, болото=Прыгун и т.п.):
        // выдаём сразу после создания игрока, чтобы уровень был проходим.
        if (data.startForm != BeaverForm.Normal && player != null)
        {
            var pc = player.GetComponent<PlayerController>();
            if (pc != null) pc.SetLevelForm(data.startForm);
        }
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

    // Босс «Барон Выдра»: крупный (~2x2) объект с триггер-коллайдером
    // (как враг — чтобы стомп/рывок/снаряды работали через OnTriggerEnter2D
    // и не ломали проверку земли у игрока). Патруль и атака — в Boss.cs.
    void CreateBoss(float x, float y, int hp, float patrolMin, float patrolMax)
    {
        var frames = GameArt.BossBaron();
        var go = MakeSquare("Boss", x, y, 2f, 2f, GameArt.First(frames));
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true;
        go.AddComponent<SpriteAnimator>();
        var b = go.AddComponent<Boss>();
        b.maxHp = hp > 0 ? hp : 5;
        b.hp = b.maxHp;
        b.patrolMin = patrolMin;
        b.patrolMax = patrolMax;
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

    // Пикап-трансформация: спрайт по форме + триггер-коллайдер + компонент Powerup.
    // Пульсацию делает сам Powerup (через localScale), SpriteAnimator не обязателен.
    void CreatePowerup(float x, float y, BeaverForm form)
    {
        var frames = PowerupSprites(form);
        var go = MakeSquare("Powerup", x, y, 0.6f, 0.6f, GameArt.First(frames));
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true;
        var p = go.AddComponent<Powerup>();
        p.form = form;
    }

    // Набор кадров пикапа по форме (switch в одном месте — под будущие формы).
    Sprite[] PowerupSprites(BeaverForm form)
    {
        switch (form)
        {
            case BeaverForm.Taran:
                return GameArt.PowerupTaran();
            case BeaverForm.Submarine:
                return GameArt.PowerupSubmarine();
            case BeaverForm.Jumper:
                return GameArt.PowerupJumper();
            case BeaverForm.Firefly:
                return GameArt.PowerupFirefly();
            case BeaverForm.Tank:
                return GameArt.PowerupTank();
            default:
                // Для ещё не нарисованных форм — узнаваемый значок тарана как плейсхолдер.
                return GameArt.PowerupTaran();
        }
    }

    void CreateFinish(float x, float y)
    {
        var go = MakeSquare("Finish", x, y, 0.3f, 3f, new Color(0.2f, 0.9f, 0.3f));
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true;
        go.AddComponent<Finish>();
    }

    // Опасность: полоса на земле. Триггер-коллайдер, маркер Hazard.
    // Спрайт зависит от типа: шипы (Лес) или ядовитая топь (Болото).
    // Высоту делаем небольшой (0.5), чтобы опасность торчала из земли.
    void CreateHazard(float x, float y, float w, HazardKind kind)
    {
        Sprite sprite = kind == HazardKind.Poison ? GameArt.PoisonTile() : GameArt.SpikeTile();
        var go = MakeSquare("Hazard", x, y, w, 0.5f, sprite);
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true;
        go.AddComponent<Hazard>();
    }

    // Водная зона (биом «Река»): полупрозрачный голубой триггер с Water.
    // sortingOrder между фоном (−20..−30) и игроком (0) — вода поверх фона,
    // но не закрывает бобра/монеты. Коллайдер-триггер: игрок проходит сквозь.
    void CreateWater(float x, float y, float w, float h)
    {
        var go = MakeSquare("Water", x, y, w, h, GameArt.WaterTile());
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sortingOrder = -5; // выше холмов/облаков, ниже игрока и предметов
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true;
        go.AddComponent<Water>();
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
