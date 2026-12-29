using UnityEngine;

// Данные уровня — простые сериализуемые контейнеры БЕЗ логики и без MonoBehaviour.
// GameBootstrap читает эти структуры и строит по ним сцену (земля/платформы/
// враги/монеты/шипы/финиш/игрок). Координаты — те же мировые единицы, что и в
// старом захардкоженном BuildLevelContents.

// Сегмент земли: центр (x,y) и ширина w (как в CreateGround).
[System.Serializable]
public struct GroundData
{
    public float x;
    public float y;
    public float width;

    public GroundData(float x, float y, float width)
    {
        this.x = x; this.y = y; this.width = width;
    }
}

// Платформа: центр (x,y) и ширина w (как в CreatePlatform).
[System.Serializable]
public struct PlatformData
{
    public float x;
    public float y;
    public float width;

    public PlatformData(float x, float y, float width)
    {
        this.x = x; this.y = y; this.width = width;
    }
}

// Враг: позиция (x,y) и коридор патруля по X (patrolMin..patrolMax).
// Если patrolMax <= patrolMin — враг стоит на месте (как в Enemy).
[System.Serializable]
public struct EnemyData
{
    public float x;
    public float y;
    public float patrolMin;
    public float patrolMax;

    public EnemyData(float x, float y, float patrolMin, float patrolMax)
    {
        this.x = x; this.y = y; this.patrolMin = patrolMin; this.patrolMax = patrolMax;
    }
}

// Монета: позиция (x,y).
[System.Serializable]
public struct CoinData
{
    public float x;
    public float y;

    public CoinData(float x, float y)
    {
        this.x = x; this.y = y;
    }
}

// Тип опасного тайла: шипы (Лес) или ядовитая топь (Болото).
// Поведение одинаковое (смерть при касании), различается только спрайт.
public enum HazardKind
{
    Spikes, // стальные шипы (биом «Лес»)
    Poison, // ядовитая жижа (биом «Болото»)
}

// Опасность: центр (x,y), ширина w (сколько тайлов в ряд) и тип (шипы/яд).
// Конструктор с одним параметром width оставляет тип Spikes — старые уровни
// (Лес 1–3) продолжают работать без изменений.
[System.Serializable]
public struct HazardData
{
    public float x;
    public float y;
    public float width;
    public HazardKind kind;

    public HazardData(float x, float y, float width)
    {
        this.x = x; this.y = y; this.width = width; this.kind = HazardKind.Spikes;
    }

    public HazardData(float x, float y, float width, HazardKind kind)
    {
        this.x = x; this.y = y; this.width = width; this.kind = kind;
    }
}

// Зона воды (биом «Река»): центр (x,y) и габариты (width,height).
// Строится как полупрозрачный голубой триггер с компонентом Water.
[System.Serializable]
public struct WaterData
{
    public float x;
    public float y;
    public float width;
    public float height;

    public WaterData(float x, float y, float width, float height)
    {
        this.x = x; this.y = y; this.width = width; this.height = height;
    }
}

// Пикап-трансформация: позиция (x,y) и выдаваемая форма.
[System.Serializable]
public struct PowerupData
{
    public float x;
    public float y;
    public BeaverForm form;

    public PowerupData(float x, float y, BeaverForm form)
    {
        this.x = x; this.y = y; this.form = form;
    }
}

// Финиш: позиция (x,y).
[System.Serializable]
public struct FinishData
{
    public float x;
    public float y;

    public FinishData(float x, float y)
    {
        this.x = x; this.y = y;
    }
}

// Босс (биом «Крепость», ур.10): позиция (x,y), HP и коридор патруля по X.
// На уровне с боссом финиш-столба нет — победа засчитывается по смерти босса.
[System.Serializable]
public struct BossData
{
    public float x;
    public float y;
    public int hp;
    public float patrolMin;
    public float patrolMax;

    public BossData(float x, float y, int hp, float patrolMin, float patrolMax)
    {
        this.x = x; this.y = y; this.hp = hp;
        this.patrolMin = patrolMin; this.patrolMax = patrolMax;
    }
}

// Полное описание одного уровня: массивы объектов + метаданные биома и
// стартовая позиция игрока. Логики нет — только данные.
[System.Serializable]
public class LevelData
{
    // Имя биома (для атмосферы/отладки). Биом 1 — "Лес".
    public string biome = "Лес";

    // Цвет неба камеры. Если hasSky == false — цвет не трогаем.
    public bool hasSky;
    public Color sky;

    // Старт игрока.
    public float playerX;
    public float playerY;

    // Стартовая форма бобра на уровне (по умолчанию Normal). Нужна для уровней,
    // где без формы-перемещения уровень не пройти (болото — Прыгун, река —
    // Субмарина и т.п.). GameBootstrap выдаёт её игроку при построении, а
    // PlayerController держит её как «форму уровня» и возвращает при респауне.
    public BeaverForm startForm = BeaverForm.Normal;

    public GroundData[] grounds = new GroundData[0];
    public PlatformData[] platforms = new PlatformData[0];
    public EnemyData[] enemies = new EnemyData[0];
    public CoinData[] coins = new CoinData[0];
    public HazardData[] hazards = new HazardData[0];
    public WaterData[] waters = new WaterData[0];
    public PowerupData[] powerups = new PowerupData[0];

    // Финиш опционален. На уровне-арене с боссом (ур.10) финиша нет:
    // hasFinish == false → столб не строится, победа — по смерти босса.
    // Все старые уровни выставляют hasFinish = true (через SetFinish).
    public bool hasFinish;
    public FinishData finish;

    // Боссы уровня (обычно 0 или 1). Если массив пуст — босса нет.
    public BossData[] bosses = new BossData[0];

    // Удобный сеттер финиша: задаёт позицию и включает hasFinish.
    public void SetFinish(float x, float y)
    {
        hasFinish = true;
        finish = new FinishData(x, y);
    }
}
