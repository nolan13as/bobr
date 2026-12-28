using UnityEngine;

// Статический каталог уровней биома «Лес».
// Уровень 1 — дословный перенос старого BuildLevelContents (геймплей не меняется).
// Уровни 2 и 3 — новые, растущая сложность, появляются шипы.
//
// Баланс (физика бобра): moveSpeed=6, jumpForce=12, gravityScale=3.
// Прикидка прыжка: высота подъёма ~2.4 юнита, дальность по X ~4.9 юнита.
// Поэтому ямы держим <=4 юнита, перепады высот платформ <=~1.8 юнита,
// враги/монеты — строго над опорой (земля/платформа), не над ямами.
public static class Levels
{
    // 7 уровней: 1–3 Лес, 4–5 Река, 6–7 Болото.
    public static int Count { get { return 7; } }

    // Вернуть данные уровня по индексу (1-based). Вне диапазона — последний.
    public static LevelData Get(int index)
    {
        switch (index)
        {
            case 1: return Level1();
            case 2: return Level2();
            case 3: return Level3();
            case 4: return Level4();
            case 5: return Level5();
            case 6: return Level6();
            case 7: return Level7();
            default:
                if (index < 1) return Level1();
                return Level7();
        }
    }

    // ================== УРОВЕНЬ 1 (точный перенос старого layout) ==================
    static LevelData Level1()
    {
        var d = new LevelData();
        d.biome = "Лес";
        d.hasSky = true;
        d.sky = new Color(0.5f, 0.75f, 1f); // то же небо, что было в EnsureCamera
        d.playerX = -6f;
        d.playerY = 0f;

        // Земля с двумя ямами
        d.grounds = new[]
        {
            new GroundData(-1f, -3f, 14f),   // сегмент 1:  -8 .. 6
            new GroundData(15.5f, -3f, 13f), // сегмент 2:   9 .. 22  (яма 6..9)
            new GroundData(33.5f, -3f, 17f), // сегмент 3:  25 .. 42  (яма 22..25)
        };

        // Платформы-лесенка + доп. платформы (как было)
        d.platforms = new[]
        {
            new PlatformData(3f, -1f, 3f),
            new PlatformData(6.5f, 0.3f, 2f),   // помогает перепрыгнуть первую яму
            new PlatformData(13f, 1f, 3f),
            new PlatformData(18f, -0.5f, 4f),
            new PlatformData(23.5f, 0.3f, 2f),  // мостик над второй ямой
            new PlatformData(29f, 1f, 3f),
            new PlatformData(34f, 2.2f, 3f),
            new PlatformData(-4f, -0.5f, 2.5f), // ступенька в начале
            new PlatformData(26.5f, 2.8f, 2f),  // верхняя площадка над сегментом 3
            new PlatformData(38.5f, -0.5f, 2.5f), // перед финишем
        };

        // Враги (с коридорами патруля в пределах опоры)
        d.enemies = new[]
        {
            new EnemyData(-1f, -2.2f, -5f, 4f),     // сегмент 1 (-8..6)
            new EnemyData(12f, -2.2f, 10f, 15f),    // сегмент 2 (9..22)
            new EnemyData(18f, 0.1f, 16.3f, 19.7f), // платформа x=18 (16..20)
            new EnemyData(28f, -2.2f, 26f, 32f),    // сегмент 3 (25..42)
            new EnemyData(34f, 3f, 32.8f, 35.2f),   // платформа x=34 (32.5..35.5)
            new EnemyData(3f, -0.5f, 1.8f, 4.2f),   // платформа x=3 (1.5..4.5)
            new EnemyData(13f, 1.6f, 11.8f, 14.2f), // платформа x=13 (11.5..14.5)
            new EnemyData(38f, -2.2f, 36f, 41f),    // сегмент 3, ближе к финишу
        };

        // Монетки (как было)
        d.coins = new[]
        {
            new CoinData(3f, 0.2f),
            new CoinData(6.5f, 1.3f),
            new CoinData(13f, 2.2f),
            new CoinData(18f, 0.8f),
            new CoinData(23.5f, 1.3f),
            new CoinData(29f, 2.2f),
            new CoinData(38f, -2f),
            new CoinData(-4f, 0.3f),   // на начальной ступеньке
            new CoinData(0f, -2f),     // на земле сегмента 1
            new CoinData(26.5f, 3.7f), // на верхней площадке
            new CoinData(40.5f, -2f),  // у финиша, на земле
        };

        // На первом уровне шипов нет.
        d.hazards = new HazardData[0];

        // Пикап «Бобр-Таран» на земле сегмента 1 (легко достижим в начале).
        d.powerups = new[]
        {
            new PowerupData(1.5f, -2f, BeaverForm.Taran),
        };

        d.finish = new FinishData(40f, -1.5f);
        return d;
    }

    // ================== УРОВЕНЬ 2 (новый, Лес) ==================
    // Идея: три ямы, больше ступенек, появляются первые шипы на земле.
    // Земля на y=-3, верх земли ~ -2.5. Шипы ставим на землю (y=-2.1).
    static LevelData Level2()
    {
        var d = new LevelData();
        d.biome = "Лес";
        d.hasSky = true;
        d.sky = new Color(0.46f, 0.72f, 1f); // чуть иной лесной день
        d.playerX = -6f;
        d.playerY = 0f;

        // Земля: старт, затем ямы (6..9.5), (14..17), (24..27.5).
        d.grounds = new[]
        {
            new GroundData(-1f, -3f, 14f),    // сегмент 1:  -8 .. 6
            new GroundData(11.75f, -3f, 5.5f), // сегмент 2:   9 .. 14.5  (яма ~6..9)
            new GroundData(20.5f, -3f, 7f),    // сегмент 3:  17 .. 24   (яма ~14.5..17)
            new GroundData(34.75f, -3f, 15.5f),// сегмент 4:  27 .. 42.5 (яма ~24..27)
        };

        // Платформы помогают пройти ямы и собрать монеты наверху.
        d.platforms = new[]
        {
            new PlatformData(-4f, -0.8f, 2.5f),  // стартовая ступенька
            new PlatformData(7.5f, -1f, 2f),     // мостик через первую яму (6..9)
            new PlatformData(11.5f, 0.6f, 2.5f), // площадка над сегментом 2
            new PlatformData(15.5f, -0.8f, 2f),  // мостик через вторую яму (14.5..17)
            new PlatformData(20.5f, 1f, 3f),     // верхняя площадка над сегментом 3
            new PlatformData(25.5f, -0.6f, 2.5f),// мостик через третью яму (24..27)
            new PlatformData(31f, 0.8f, 3f),     // ступенька над сегментом 4
            new PlatformData(36f, 2f, 2.5f),     // высокая площадка (риск/монеты)
            new PlatformData(40f, -0.8f, 2.5f),  // перед финишем
        };

        // Враги: все над опорой, коридоры в пределах земли/платформ.
        d.enemies = new[]
        {
            new EnemyData(0f, -2.2f, -6f, 4.5f),      // сегмент 1 (-8..6)
            new EnemyData(11.5f, -0.1f, 10.5f, 12.5f),// площадка x=11.5 (10.25..12.75)
            new EnemyData(20.5f, 0.3f, 19.3f, 21.7f), // площадка x=20.5 (19..22)
            new EnemyData(31f, 0.1f, 29.8f, 32.2f),   // ступенька x=31 (29.5..32.5)
            new EnemyData(35f, -2.2f, 28f, 38f),      // сегмент 4 земля
        };

        // Монеты: над опорой; часть — награда за риск (высокая площадка x=36).
        d.coins = new[]
        {
            new CoinData(-4f, 0.1f),
            new CoinData(-1f, -2f),
            new CoinData(7.5f, 0f),    // над мостиком первой ямы
            new CoinData(11.5f, 1.5f), // над площадкой
            new CoinData(15.5f, 0.2f), // над мостиком второй ямы
            new CoinData(20.5f, 2f),   // над верхней площадкой
            new CoinData(25.5f, 0.4f), // над мостиком третьей ямы
            new CoinData(31f, 1.8f),
            new CoinData(36f, 3f),     // высоко — риск
            new CoinData(41.5f, -2f),  // у финиша
        };

        // Шипы — небольшими участками на земле, путь остаётся (есть обход/перепрыг).
        // Все лежат на ровной земле с запасом по краям, не на мостиках.
        d.hazards = new[]
        {
            new HazardData(3f, -2.1f, 2f),   // сегмент 1 (-8..6): полоса 2..4, перепрыгивается
            new HazardData(20.5f, -2.1f, 2f),// сегмент 3 (17..24): полоса ~19.5..21.5 (или обойти верхом)
            new HazardData(33f, -2.1f, 3f),  // сегмент 4 (27..42.5): полоса ~31.5..34.5
        };

        // Пикап «Бобр-Таран»: на земле сегмента 1, до первой ямы/шипов.
        d.powerups = new[]
        {
            new PowerupData(0.5f, -2f, BeaverForm.Taran),
        };

        d.finish = new FinishData(41f, -1.5f);
        return d;
    }

    // ================== УРОВЕНЬ 3 (новый, Лес — самый сложный) ==================
    // Идея: больше ям и платформенного лазания, больше врагов и шипов,
    // но все прыжки в пределах возможностей бобра.
    static LevelData Level3()
    {
        var d = new LevelData();
        d.biome = "Лес";
        d.hasSky = true;
        d.sky = new Color(0.40f, 0.66f, 0.98f); // сумрачнее — глубже в лесу
        d.playerX = -6f;
        d.playerY = 0f;

        // Земля: четыре ямы, короткие опоры — упор на платформинг.
        d.grounds = new[]
        {
            new GroundData(-2.5f, -3f, 11f),   // сегмент 1:  -8 .. 3
            new GroundData(8f, -3f, 4f),       // сегмент 2:   6 .. 10   (яма 3..6)
            new GroundData(16f, -3f, 4f),      // сегмент 3:  14 .. 18   (яма 10..14)
            new GroundData(24f, -3f, 4f),      // сегмент 4:  22 .. 26   (яма 18..22)
            new GroundData(37f, -3f, 16f),     // сегмент 5:  29 .. 45   (яма 26..29)
        };

        // Платформы-лесенка над ямами и для подъёма.
        d.platforms = new[]
        {
            new PlatformData(-4f, -0.8f, 2.5f), // старт
            new PlatformData(1f, -0.6f, 2f),    // ступенька у первой ямы
            new PlatformData(4.5f, 0.6f, 2f),   // над ямой 3..6
            new PlatformData(8f, -0.8f, 2f),    // опорная площадка сегм. 2
            new PlatformData(12f, 0.8f, 2f),    // над ямой 10..14
            new PlatformData(16f, -0.6f, 2f),   // над сегм. 3
            new PlatformData(20f, 1f, 2f),      // над ямой 18..22 (повыше — монеты)
            new PlatformData(24f, -0.6f, 2f),   // над сегм. 4
            new PlatformData(27.5f, 0.8f, 2f),  // над ямой 26..29
            new PlatformData(32f, 1.6f, 2.5f),  // подъём на сегм. 5
            new PlatformData(37f, 2.6f, 2.5f),  // высокая площадка (риск/монеты)
            new PlatformData(42f, -0.6f, 2.5f), // спуск к финишу
        };

        // Враги — больше, чем на ур.2; все над опорой.
        d.enemies = new[]
        {
            new EnemyData(-3f, -2.2f, -7f, 2f),      // сегмент 1 (-8..3)
            new EnemyData(8f, -2.2f, 6.4f, 9.6f),    // сегмент 2 (6..10)
            new EnemyData(16f, -2.2f, 14.4f, 17.6f), // сегмент 3 (14..18)
            new EnemyData(24f, -2.2f, 22.4f, 25.6f), // сегмент 4 (22..26)
            new EnemyData(20f, 1.6f, 19.2f, 20.8f),  // платформа x=20 (19..21)
            new EnemyData(40f, -2.2f, 30f, 44f),     // сегмент 5 (29..45)
            new EnemyData(37f, 3.2f, 36f, 38f),      // высокая площадка x=37
        };

        // Монеты — награда за лазание по платформам и риск на высоте.
        d.coins = new[]
        {
            new CoinData(-4f, 0.1f),
            new CoinData(1f, 0.3f),
            new CoinData(4.5f, 1.5f),
            new CoinData(12f, 1.7f),
            new CoinData(20f, 2f),
            new CoinData(27.5f, 1.7f),
            new CoinData(32f, 2.5f),
            new CoinData(37f, 3.6f),  // высоко — риск
            new CoinData(43f, -2f),   // у финиша
            new CoinData(34f, -2f),   // на земле сегм. 5
        };

        // Шипы — больше участков; земля сегм.1 и сегм.5 длинные, есть где обойти/перепрыгнуть.
        d.hazards = new[]
        {
            new HazardData(-1f, -2.1f, 2f),  // сегмент 1 (-8..3): полоса -2..0
            new HazardData(16f, -2.1f, 1.5f),// сегмент 3 (14..18): узкая полоса ~15.25..16.75 (или верхом)
            new HazardData(34f, -2.1f, 3f),  // сегмент 5 (29..45): полоса ~32.5..35.5
            new HazardData(40f, -2.1f, 2f),  // сегмент 5: полоса ~39..41 перед финишем
        };

        // Пикап «Бобр-Таран»: на земле у старта (до шипов -2..0), рывок помогает
        // проламываться через плотные группы врагов на этом уровне.
        d.powerups = new[]
        {
            new PowerupData(-6f, -2f, BeaverForm.Taran),
        };

        d.finish = new FinishData(44f, -1.5f);
        return d;
    }

    // ================== УРОВЕНЬ 4 (Река, вводный) ==================
    // Идея: знакомство с водой. Пикап «Субмарина» лежит перед водоёмом;
    // в воде проложен путь из монет. Есть и верхний «сухой» обход по
    // платформам — уровень проходим и без идеального навыка плавания.
    // Вода: зона с центром и габаритами. Верх воды = y + height/2.
    static LevelData Level4()
    {
        var d = new LevelData();
        d.biome = "Река";
        d.hasSky = true;
        d.sky = new Color(0.40f, 0.62f, 0.90f); // ясное речное небо, голубее
        d.playerX = -6f;
        d.playerY = 0f;

        // Земля: берег — большой провал-водоём — дальний берег.
        // Водоём занимает яму между сегментами (вода налита в яму).
        d.grounds = new[]
        {
            new GroundData(-3f, -3f, 10f),    // левый берег:  -8 .. 2
            new GroundData(22.5f, -3f, 15f),  // правый берег: 15 .. 30
            new GroundData(37.5f, -3f, 11f),  // финишный берег: 32 .. 43 (мелкая яма 30..32)
        };

        // Платформы: верхний сухой обход над водоёмом + подходы.
        d.platforms = new[]
        {
            new PlatformData(-4f, -0.8f, 2.5f),  // стартовая ступенька
            new PlatformData(4.5f, -0.6f, 2.5f), // над левым краем воды (вход на обход)
            new PlatformData(8.5f, 0.2f, 2.5f),  // обход по верху
            new PlatformData(12.5f, -0.4f, 2.5f),// обход по верху → правый берег
            new PlatformData(31f, -0.6f, 2.5f),  // мостик через мелкую яму 30..32
            new PlatformData(40f, -0.6f, 2.5f),  // перед финишем
        };

        // Вода: большой водоём в яме между берегами (2..15 по X).
        // Центр x=8.5, ширина 13; верх воды на y≈-1 (y=-3.5 + height/2=2.5 → верх -1),
        // дно ниже уровня земли берегов — бобёр реально ныряет.
        d.waters = new[]
        {
            new WaterData(8.5f, -3.5f, 13f, 5f), // X: 2..15, Y: -6..-1
        };

        // Враги: на берегах и на обходных платформах (над опорой).
        d.enemies = new[]
        {
            new EnemyData(-3f, -2.2f, -7f, 1f),      // левый берег (-8..2)
            new EnemyData(22.5f, -2.2f, 16f, 29f),   // правый берег (15..30)
            new EnemyData(40f, -2.2f, 33f, 42f),     // финишный берег (32..43)
        };

        // Монеты: цепочка ПОД водой (приз за плавание) + немного на берегах.
        d.coins = new[]
        {
            new CoinData(-4f, 0.1f),    // на стартовой ступеньке
            new CoinData(0f, -2f),      // левый берег
            new CoinData(4f, -2.5f),    // под водой у входа
            new CoinData(7f, -3.5f),    // глубже
            new CoinData(10.5f, -3.5f), // глубже
            new CoinData(13f, -2.5f),   // под водой у выхода
            new CoinData(8.5f, 0.6f),   // на верхнем обходе (для «сухого» пути)
            new CoinData(22.5f, -2f),   // правый берег
            new CoinData(40f, -2f),     // у финиша
        };

        d.hazards = new HazardData[0];

        // Пикап «Субмарина» — на левом берегу ПЕРЕД водой (нельзя пропустить).
        d.powerups = new[]
        {
            new PowerupData(1f, -2f, BeaverForm.Submarine),
        };

        d.finish = new FinishData(42f, -1.5f);
        return d;
    }

    // ================== УРОВЕНЬ 5 (Река, сложнее) ==================
    // Идея: два водоёма подряд, подводные враги и узкий проход, обходов меньше.
    // Субмарина нужна по-настоящему, но времени формы (15с) хватает на оба.
    static LevelData Level5()
    {
        var d = new LevelData();
        d.biome = "Река";
        d.hasSky = true;
        d.sky = new Color(0.34f, 0.55f, 0.85f); // темнее, глубже по реке
        d.playerX = -6f;
        d.playerY = 0f;

        // Земля: берег — вода — островок — вода — финишный берег.
        d.grounds = new[]
        {
            new GroundData(-4f, -3f, 8f),     // старт-берег:  -8 .. 0
            new GroundData(11f, -3f, 6f),     // островок:      8 .. 14
            new GroundData(27f, -3f, 12f),    // финишный берег:21 .. 33
        };

        // Платформы: немного опор, подходы к воде и к финишу.
        d.platforms = new[]
        {
            new PlatformData(-4f, -0.8f, 2.5f),  // стартовая ступенька
            new PlatformData(11f, -0.4f, 2f),    // площадка на островке (передышка)
            new PlatformData(30f, -0.6f, 2.5f),  // перед финишем
        };

        // Две водные зоны: первая (0..8), вторая (14..21).
        d.waters = new[]
        {
            new WaterData(4f, -3.5f, 8f, 5f),   // X: 0..8,  Y: -6..-1
            new WaterData(17.5f, -3.5f, 7f, 5f),// X: 14..21, Y: -6..-1
        };

        // Враги: на берегах/островке. (Жуки «плавать» не умеют — ставим на сушу,
        // но ощущаются как подводная угроза у кромки воды.)
        d.enemies = new[]
        {
            new EnemyData(-4f, -2.2f, -7f, -1f),    // старт-берег
            new EnemyData(11f, 0f, 9f, 13f),        // островок, на площадке
            new EnemyData(27f, -2.2f, 22f, 32f),    // финишный берег
        };

        // Монеты: подводные цепочки в обоих водоёмах + островок.
        d.coins = new[]
        {
            new CoinData(-4f, 0.1f),
            new CoinData(2f, -3f),      // под водой (1-й водоём)
            new CoinData(5f, -4f),      // глубоко
            new CoinData(7f, -2.8f),
            new CoinData(11f, 0.3f),    // островок
            new CoinData(16f, -3f),     // под водой (2-й водоём)
            new CoinData(19f, -4f),     // глубоко
            new CoinData(27f, -2f),     // финишный берег
            new CoinData(30f, 0.1f),    // перед финишем
        };

        d.hazards = new HazardData[0];

        // Пикап «Субмарина» — на старт-берегу перед первой водой.
        d.powerups = new[]
        {
            new PowerupData(-2f, -2f, BeaverForm.Submarine),
        };

        d.finish = new FinishData(32f, -1.5f);
        return d;
    }

    // ================== УРОВЕНЬ 6 (Болото, вводный) ==================
    // Идея: знакомство с Прыгуном и ядовитой топью. Пикап «Прыгун» в начале;
    // широкие провалы с жижей, где одинарного прыжка не хватает — нужен двойной.
    static LevelData Level6()
    {
        var d = new LevelData();
        d.biome = "Болото";
        d.hasSky = true;
        d.sky = new Color(0.30f, 0.36f, 0.26f); // мутное болотно-зелёное небо
        d.playerX = -6f;
        d.playerY = 0f;

        // Земля: старт — узкие опоры через широкие провалы — финишный берег.
        // Провалы шире обычного прыжка по дальности (~4.9), чтобы без двойного
        // прыжка (который добавляет и высоту, и дальность) было не перелететь.
        d.grounds = new[]
        {
            new GroundData(-4f, -3f, 8f),    // старт:  -8 .. 0
            new GroundData(8f, -3f, 4f),     // опора 1: 6 .. 10   (провал 0..6, ширина 6)
            new GroundData(18f, -3f, 4f),    // опора 2: 16 .. 20  (провал 10..16, ширина 6)
            new GroundData(30f, -3f, 12f),   // финиш:  24 .. 36   (провал 20..24, ширина 4)
        };

        // Платформы: минимальные подходы. В провалах опор НЕТ — только двойной прыжок.
        d.platforms = new[]
        {
            new PlatformData(-4f, -0.8f, 2.5f),  // стартовая ступенька
            new PlatformData(33f, -0.6f, 2.5f),  // перед финишем
        };

        // Ядовитая топь: налита на дне широких провалов (смертельна при касании).
        // Ставим чуть ниже кромки земли (y=-2.1), ширина = ширине провала.
        d.hazards = new[]
        {
            new HazardData(3f, -2.1f, 6f, HazardKind.Poison),   // провал 0..6
            new HazardData(13f, -2.1f, 6f, HazardKind.Poison),  // провал 10..16
            new HazardData(22f, -2.1f, 4f, HazardKind.Poison),  // провал 20..24
        };

        // Враги: на опорах и финишном берегу (над твёрдой землёй).
        d.enemies = new[]
        {
            new EnemyData(-4f, -2.2f, -7f, -1f),    // старт
            new EnemyData(30f, -2.2f, 25f, 35f),    // финишный берег
        };

        // Монеты: над провалами (награда за точный двойной прыжок) + берега.
        d.coins = new[]
        {
            new CoinData(-4f, 0.1f),
            new CoinData(3f, 0.5f),    // над первым провалом (в прыжке)
            new CoinData(8f, -2f),     // на опоре 1
            new CoinData(13f, 0.5f),   // над вторым провалом
            new CoinData(18f, -2f),    // на опоре 2
            new CoinData(22f, 0.3f),   // над третьим провалом
            new CoinData(33f, 0.1f),   // перед финишем
        };

        // Пикап «Прыгун» — на старте, до первого провала (нельзя пропустить).
        d.powerups = new[]
        {
            new PowerupData(-6f, -2f, BeaverForm.Jumper),
        };

        d.finish = new FinishData(35f, -1.5f);
        return d;
    }

    // ================== УРОВЕНЬ 7 (Болото, сложнее) ==================
    // Идея: цепочка прыжков через жижу вперемешку с уступами и врагами.
    // Двойной прыжок нужен и для дальности (широкие провалы), и для высоты
    // (высокие уступы). Форма «Прыгун» (20с) с запасом хватает на уровень.
    static LevelData Level7()
    {
        var d = new LevelData();
        d.biome = "Болото";
        d.hasSky = true;
        d.sky = new Color(0.24f, 0.30f, 0.20f); // ещё мрачнее, топкая глушь
        d.playerX = -6f;
        d.playerY = 0f;

        // Земля: старт — чередование узких опор и широких ядовитых провалов —
        // ступенчатый подъём — финиш.
        d.grounds = new[]
        {
            new GroundData(-5f, -3f, 6f),    // старт:   -8 .. -2
            new GroundData(3f, -3f, 4f),     // опора 1:  1 .. 5   (провал -2..1, ширина 3)
            new GroundData(12f, -3f, 3f),    // опора 2: 10.5..13.5 (провал 5..10.5, ширина 5.5)
            new GroundData(21f, -3f, 4f),    // опора 3: 19 .. 23  (провал 13.5..19, ширина 5.5)
            new GroundData(36f, -3f, 12f),   // финиш:   30 .. 42  (провал 23..30 перекрыт уступами)
        };

        // Платформы-уступы над последним длинным провалом (23..30): подъём
        // двойным прыжком по высоте. Высоты в пределах двойного прыжка.
        d.platforms = new[]
        {
            new PlatformData(-6f, -0.8f, 2.5f),  // старт ступенька
            new PlatformData(26f, -1f, 2f),      // уступ в провале 23..30 (низкий)
            new PlatformData(28.5f, 0.6f, 2f),   // выше (двойной прыжок по высоте)
            new PlatformData(39f, -0.6f, 2.5f),  // перед финишем
        };

        // Ядовитая топь в провалах.
        d.hazards = new[]
        {
            new HazardData(-0.5f, -2.1f, 3f, HazardKind.Poison), // провал -2..1
            new HazardData(7.75f, -2.1f, 5.5f, HazardKind.Poison),// провал 5..10.5
            new HazardData(16.25f, -2.1f, 5.5f, HazardKind.Poison),// провал 13.5..19
            new HazardData(26.5f, -2.1f, 7f, HazardKind.Poison), // провал 23..30 (под уступами)
        };

        // Враги: на опорах и финишном берегу.
        d.enemies = new[]
        {
            new EnemyData(-5f, -2.2f, -7.5f, -2.5f), // старт
            new EnemyData(21f, -2.2f, 19.5f, 22.5f), // опора 3
            new EnemyData(36f, -2.2f, 31f, 41f),     // финишный берег
        };

        // Монеты: над провалами и на уступах (награда за прыжки).
        d.coins = new[]
        {
            new CoinData(-6f, 0.1f),
            new CoinData(-0.5f, 0.5f), // над провалом 1
            new CoinData(3f, -2f),     // опора 1
            new CoinData(7.75f, 0.6f), // над провалом 2
            new CoinData(12f, -2f),    // опора 2
            new CoinData(16.25f, 0.6f),// над провалом 3
            new CoinData(28.5f, 1.2f), // на верхнем уступе
            new CoinData(39f, 0.1f),   // перед финишем
        };

        // Пикап «Прыгун» — на старте.
        d.powerups = new[]
        {
            new PowerupData(-6f, -2f, BeaverForm.Jumper),
        };

        d.finish = new FinishData(41f, -1.5f);
        return d;
    }
}
