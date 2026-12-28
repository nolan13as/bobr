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
    public static int Count { get { return 3; } }

    // Вернуть данные уровня по индексу (1-based). Вне диапазона — последний.
    public static LevelData Get(int index)
    {
        switch (index)
        {
            case 1: return Level1();
            case 2: return Level2();
            case 3: return Level3();
            default:
                if (index < 1) return Level1();
                return Level3();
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
}
