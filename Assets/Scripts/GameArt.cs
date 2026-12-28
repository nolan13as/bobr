using System.Collections.Generic;
using UnityEngine;

// Рисунки игры: ASCII-карты + палитры и методы, отдающие готовые кадры.
// Все спрайты кэшируются в PixelArt по ключу, так что строятся один раз.
public static class GameArt
{
    // ================== ПАЛИТРЫ ==================

    // Бобёр
    static readonly Dictionary<char, Color> beaverPalette = new Dictionary<char, Color>
    {
        { 'D', new Color(0.30f, 0.18f, 0.08f) }, // тёмный контур/мех
        { 'B', new Color(0.50f, 0.32f, 0.16f) }, // основной мех
        { 'b', new Color(0.78f, 0.62f, 0.40f) }, // светлое брюшко/морда
        { 't', new Color(0.26f, 0.15f, 0.07f) }, // хвост-лопата
        { 'e', new Color(0.05f, 0.05f, 0.05f) }, // глаз/нос
        { 'o', new Color(1.00f, 0.55f, 0.20f) }, // зубы/детали (светлый)
        { 'C', new Color(0.55f, 0.37f, 0.18f) }, // рукоять дубины
        { 'H', new Color(0.42f, 0.27f, 0.12f) }, // голова дубины
    };

    // Враг (злой жук)
    static readonly Dictionary<char, Color> bugPalette = new Dictionary<char, Color>
    {
        { 'R', new Color(0.80f, 0.20f, 0.20f) }, // панцирь
        { 'r', new Color(0.60f, 0.12f, 0.12f) }, // тёмный панцирь/контур
        { 'd', new Color(0.30f, 0.06f, 0.06f) }, // лапы/низ
        { 'e', new Color(0.05f, 0.05f, 0.05f) }, // глаз
        { 'w', new Color(1.00f, 1.00f, 1.00f) }, // блик глаза
        { 'y', new Color(1.00f, 0.85f, 0.30f) }, // пятна на панцире
    };

    // Монета
    static readonly Dictionary<char, Color> coinPalette = new Dictionary<char, Color>
    {
        { 'Y', new Color(1.00f, 0.84f, 0.12f) }, // золото
        { 'o', new Color(0.80f, 0.60f, 0.05f) }, // тёмное золото/контур
        { 'w', new Color(1.00f, 0.98f, 0.70f) }, // блик
    };

    // Тайл земли / платформы
    static readonly Dictionary<char, Color> groundPalette = new Dictionary<char, Color>
    {
        { 'g', new Color(0.30f, 0.65f, 0.22f) }, // трава
        { 'G', new Color(0.22f, 0.52f, 0.16f) }, // тёмная трава
        { 'E', new Color(0.45f, 0.30f, 0.16f) }, // земля
        { 'e', new Color(0.35f, 0.22f, 0.11f) }, // тёмная земля
        { 'd', new Color(0.28f, 0.17f, 0.08f) }, // крапинки/камушки
    };

    static readonly Dictionary<char, Color> platformPalette = new Dictionary<char, Color>
    {
        { 'W', new Color(0.60f, 0.42f, 0.22f) }, // дерево светлое
        { 'w', new Color(0.46f, 0.31f, 0.15f) }, // дерево тёмное
        { 'l', new Color(0.34f, 0.22f, 0.10f) }, // прожилки
        { 'T', new Color(0.70f, 0.52f, 0.30f) }, // верхняя кромка
    };

    // Шипы (серо-стальные зубья на тёмной базе)
    static readonly Dictionary<char, Color> spikePalette = new Dictionary<char, Color>
    {
        { 'S', new Color(0.78f, 0.80f, 0.85f) }, // блик стали
        { 'M', new Color(0.55f, 0.58f, 0.63f) }, // основной металл
        { 'm', new Color(0.36f, 0.38f, 0.43f) }, // тень металла
        { 'D', new Color(0.18f, 0.18f, 0.22f) }, // тёмная база/контур
        { 'd', new Color(0.12f, 0.12f, 0.15f) }, // самая тёмная база
    };

    // Пикап «Бобр-Таран»: золотой кулак-дубина в сиянии.
    static readonly Dictionary<char, Color> powerupTaranPalette = new Dictionary<char, Color>
    {
        { 'Y', new Color(1.00f, 0.82f, 0.18f) }, // золото (кулак/дубина)
        { 'o', new Color(0.78f, 0.54f, 0.08f) }, // тёмное золото/контур
        { 'w', new Color(1.00f, 0.97f, 0.72f) }, // блик
        { 'R', new Color(0.90f, 0.30f, 0.12f) }, // красновато-золотой ореол
        { 'r', new Color(0.70f, 0.18f, 0.06f) }, // тёмный ореол/контур
    };

    // Вода (биом «Река»): полупрозрачная голубая толща с бликами.
    // Альфа задаётся прямо в палитре (~0.5), чтобы сквозь воду было видно путь.
    static readonly Dictionary<char, Color> waterPalette = new Dictionary<char, Color>
    {
        { 'W', new Color(0.35f, 0.62f, 0.95f, 0.50f) }, // основная голубая вода
        { 'w', new Color(0.25f, 0.50f, 0.85f, 0.50f) }, // тень воды (темнее)
        { 'l', new Color(0.70f, 0.88f, 1.00f, 0.55f) }, // блик на поверхности
        { 'S', new Color(0.85f, 0.95f, 1.00f, 0.60f) }, // пена у поверхности
    };

    // Ядовитая топь (биом «Болото»): смертельная зелёная жижа с пузырями.
    static readonly Dictionary<char, Color> poisonPalette = new Dictionary<char, Color>
    {
        { 'P', new Color(0.35f, 0.62f, 0.18f) }, // ядовито-зелёная жижа
        { 'p', new Color(0.26f, 0.48f, 0.12f) }, // тёмная жижа
        { 'q', new Color(0.18f, 0.34f, 0.08f) }, // самая тёмная база
        { 'o', new Color(0.60f, 0.82f, 0.30f) }, // пузыри (светлые)
        { 'x', new Color(0.80f, 0.95f, 0.45f) }, // блик пузыря/токсичный свет
    };

    // Пикап «Бобр-Субмарина»: голубая капля-маска с иллюминатором.
    static readonly Dictionary<char, Color> powerupSubPalette = new Dictionary<char, Color>
    {
        { 'B', new Color(0.25f, 0.55f, 0.95f) }, // корпус субмарины (голубой)
        { 'b', new Color(0.15f, 0.40f, 0.80f) }, // тёмный корпус/контур
        { 'g', new Color(0.75f, 0.92f, 1.00f) }, // стекло иллюминатора
        { 'w', new Color(1.00f, 1.00f, 1.00f) }, // блик
        { 'c', new Color(0.60f, 0.85f, 1.00f) }, // светлый ореол/пузыри
    };

    // Пикап «Бобр-Прыгун»: зелёная пружина/пружинистый хвост.
    static readonly Dictionary<char, Color> powerupJumpPalette = new Dictionary<char, Color>
    {
        { 'G', new Color(0.30f, 0.80f, 0.35f) }, // зелёная пружина
        { 'g', new Color(0.20f, 0.60f, 0.25f) }, // тёмно-зелёный контур
        { 'y', new Color(0.80f, 1.00f, 0.45f) }, // блик/светлый верх
        { 'd', new Color(0.14f, 0.40f, 0.16f) }, // база/опора пружины
    };

    // Пикап «Бобр-Светляк» (биом Пещеры): жёлтый фонарик-светлячок с сиянием.
    static readonly Dictionary<char, Color> powerupFireflyPalette = new Dictionary<char, Color>
    {
        { 'Y', new Color(1.00f, 0.90f, 0.35f) }, // яркое жёлтое тело
        { 'o', new Color(0.85f, 0.65f, 0.12f) }, // тёмно-жёлтый контур
        { 'w', new Color(1.00f, 1.00f, 0.80f) }, // белый блик
        { 'g', new Color(1.00f, 0.98f, 0.60f, 0.55f) }, // полупрозрачное сияние
        { 'd', new Color(0.35f, 0.27f, 0.05f) }, // тёмная деталь (голова/лапки)
    };

    // Пикап «Бобр-Танк» (биом Крепость): стальной шлем/броня с заклёпками.
    static readonly Dictionary<char, Color> powerupTankPalette = new Dictionary<char, Color>
    {
        { 'S', new Color(0.80f, 0.82f, 0.88f) }, // блик стали
        { 'M', new Color(0.58f, 0.61f, 0.66f) }, // основной металл
        { 'm', new Color(0.40f, 0.43f, 0.48f) }, // тень металла
        { 'D', new Color(0.22f, 0.24f, 0.28f) }, // тёмный контур
        { 'r', new Color(0.90f, 0.70f, 0.25f) }, // заклёпки (латунь)
    };

    // Босс «Барон Выдра» (биом Крепость): тёмная зловещая выдра-магнат
    // в цилиндре, с горящими глазами. Два кадра (лёгкое покачивание).
    static readonly Dictionary<char, Color> bossPalette = new Dictionary<char, Color>
    {
        { 'K', new Color(0.10f, 0.09f, 0.12f) }, // чёрный цилиндр/контур
        { 'B', new Color(0.28f, 0.22f, 0.18f) }, // тёмный мех выдры
        { 'b', new Color(0.40f, 0.33f, 0.26f) }, // мех светлее (морда/брюхо)
        { 'e', new Color(1.00f, 0.25f, 0.10f) }, // горящие красные глаза
        { 'w', new Color(1.00f, 0.95f, 0.80f) }, // клыки/блик
        { 'R', new Color(0.55f, 0.10f, 0.12f) }, // багряный плащ-воротник
        { 'y', new Color(0.85f, 0.70f, 0.25f) }, // золотая цепь/детали магната
    };

    // Облако / холм (фон)
    static readonly Dictionary<char, Color> cloudPalette = new Dictionary<char, Color>
    {
        { 'W', new Color(1.00f, 1.00f, 1.00f) }, // белый
        { 'w', new Color(0.88f, 0.92f, 1.00f) }, // лёгкая тень
    };

    static readonly Dictionary<char, Color> hillPalette = new Dictionary<char, Color>
    {
        { 'g', new Color(0.42f, 0.70f, 0.38f) }, // дальний холм
        { 'G', new Color(0.34f, 0.60f, 0.30f) }, // тень холма
    };

    // ================== БОБЁР (16x16, смотрит вправо) ==================

    // idle кадр 1
    static readonly string[] beaverIdle1 =
    {
        "......DDDD......",
        ".....DBBBBD.....",
        "....DBbbbBBD....",
        "....DBbeobBD....",
        "....DBbbbbeD....",
        ".....DBbbbD.C...",
        "....DBBBBBBDC...",
        "...DBbbbbbbBHH..",
        "..tDBbbbbbbBHH..",
        ".ttDBbbbbbbBD...",
        "tttDBBBBBBBBD...",
        ".ttDBB.DD.BBD...",
        "...DBD....DBD...",
        "...DDD....DDD...",
        "..DBBD....DBBD..",
        "..DDDD....DDDD..",
    };

    // idle кадр 2 (лёгкое дыхание — тело на 1px ниже/шире)
    static readonly string[] beaverIdle2 =
    {
        "......DDDD......",
        "......DDDD......",
        ".....DBBBBD.....",
        "....DBbbbBBD....",
        "....DBbeobBD....",
        "....DBbbbbeD.C..",
        "....DBbbbbBDC...",
        "...DBBBBBBBBHH..",
        "..tDBbbbbbbBHH..",
        ".ttDBbbbbbbBD...",
        "tttDBbbbbbbBD...",
        ".ttDBBBBBBBBD...",
        "...DBB.DD.BBD...",
        "...DBD....DBD...",
        "..DBBD....DBBD..",
        "..DDDD....DDDD..",
    };

    // walk кадры (ноги двигаются, хвост качается)
    static readonly string[] beaverWalk1 =
    {
        "......DDDD......",
        ".....DBBBBD.....",
        "....DBbbbBBD....",
        "....DBbeobBD....",
        "....DBbbbbeD....",
        ".....DBbbbD.C...",
        "....DBBBBBBDC...",
        "...DBbbbbbbBHH..",
        "..tDBbbbbbbBHH..",
        ".ttDBbbbbbbBD...",
        "tttDBBBBBBBBD...",
        ".ttDBB.DD.BBD...",
        "....DBD...DBD...",
        "...DBBD....DBD..",
        "..DBBD......DD..",
        "..DDD...........",
    };

    static readonly string[] beaverWalk2 =
    {
        "......DDDD......",
        ".....DBBBBD.....",
        "....DBbbbBBD....",
        "....DBbeobBD....",
        "....DBbbbbeD....",
        ".....DBbbbD.C...",
        "....DBBBBBBDC...",
        "...DBbbbbbbBHH..",
        "..tDBbbbbbbBHH..",
        ".ttDBbbbbbbBD...",
        "tttDBBBBBBBBD...",
        ".ttDBB.DD.BBD...",
        "...DBD....DBD...",
        "...DBD....DBD...",
        "...DBD....DBD...",
        "...DDD....DDD...",
    };

    static readonly string[] beaverWalk3 =
    {
        "......DDDD......",
        ".....DBBBBD.....",
        "....DBbbbBBD....",
        "....DBbeobBD....",
        "....DBbbbbeD....",
        ".....DBbbbD.C...",
        "....DBBBBBBDC...",
        "...DBbbbbbbBHH..",
        "..tDBbbbbbbBHH..",
        ".ttDBbbbbbbBD...",
        "tttDBBBBBBBBD...",
        ".ttDBB.DD.BBD...",
        "...DBD...DBD....",
        "..DBD....DBBD...",
        "..DD......DBBD..",
        "..........DDD...",
    };

    static readonly string[] beaverWalk4 =
    {
        "......DDDD......",
        ".....DBBBBD.....",
        "....DBbbbBBD....",
        "....DBbeobBD....",
        "....DBbbbbeD....",
        ".....DBbbbD.C...",
        "....DBBBBBBDC...",
        "...DBbbbbbbBHH..",
        "..tDBbbbbbbBHH..",
        ".ttDBbbbbbbBD...",
        "tttDBBBBBBBBD...",
        ".ttDBB.DD.BBD...",
        "...DBD....DBD...",
        "...DBD....DBD...",
        "...DBD....DBD...",
        "...DDD....DDD...",
    };

    // jump (ноги поджаты, дубина поднята)
    static readonly string[] beaverJump =
    {
        "..........HH...",
        "......DDDDHH...",
        ".....DBBBBC....",
        "....DBbbbBC....",
        "....DBbeobBD...",
        "....DBbbbbeD...",
        ".....DBbbbD....",
        "....DBBBBBBD...",
        "...DBbbbbbbBD..",
        "..tDBbbbbbbBD..",
        ".ttDBbbbbbbBD..",
        "tttDBBBBBBBBD..",
        "..tDBBDDDDBBD..",
        "...DBBD..DBBD..",
        "...DBBD..DBBD..",
        "...DDD....DDD..",
    };

    // attack кадр 1 (замах — дубина сзади/вверх)
    static readonly string[] beaverAttack1 =
    {
        "...HH..DDDD.....",
        "...HHCDBBBBD....",
        "....CDBbbbBBD...",
        "...C.DBbeobBD...",
        "..C..DBbbbbeD...",
        ".....DBbbbbBD...",
        "....DBBBBBBBD...",
        "...DBbbbbbbBD...",
        "..tDBbbbbbbBD...",
        ".ttDBbbbbbbBD...",
        "tttDBBBBBBBBD...",
        ".ttDBB.DD.BBD...",
        "...DBD....DBD...",
        "...DDD....DDD...",
        "..DBBD....DBBD..",
        "..DDDD....DDDD..",
    };

    // attack кадр 2 (удар — дубина вперёд)
    static readonly string[] beaverAttack2 =
    {
        "......DDDD......",
        ".....DBBBBD....H",
        "....DBbbbBBD..HH",
        "....DBbeobBD.CC.",
        "....DBbbbbeDCC..",
        ".....DBbbbBC....",
        "....DBBBBBBD....",
        "...DBbbbbbbBD...",
        "..tDBbbbbbbBD...",
        ".ttDBbbbbbbBD...",
        "tttDBBBBBBBBD...",
        ".ttDBB.DD.BBD...",
        "...DBD....DBD...",
        "...DDD....DDD...",
        "..DBBD....DBBD..",
        "..DDDD....DDDD..",
    };

    // ================== ВРАГ (жук, 14x14, смотрит вправо) ==================

    static readonly string[] bugWalk1 =
    {
        "..............",
        "...rr....rr...",
        "....r....r....",
        "...rRRRRRRr...",
        "..rRRyRRyRRr..",
        ".rRRRRRRRRRRr.",
        ".rRyRReeRyRr..",
        ".rRRRRewRRRr..",
        ".rRRyRRRRyRr..",
        "..rRRRRRRRr...",
        "..drrrrrrrd...",
        ".d.d.d..d.d.d.",
        "d...........d.",
        "..............",
    };

    static readonly string[] bugWalk2 =
    {
        "..............",
        "..rr......rr..",
        "...r......r...",
        "...rRRRRRRr...",
        "..rRRyRRyRRr..",
        ".rRRRRRRRRRRr.",
        ".rRyRReeRyRr..",
        ".rRRRRewRRRr..",
        ".rRRyRRRRyRr..",
        "..rRRRRRRRr...",
        "..drrrrrrrd...",
        "..d..d.dd..d..",
        ".d..d....d..d.",
        "..............",
    };

    static readonly string[] bugWalk3 =
    {
        "..............",
        "....rr..rr....",
        ".....r..r.....",
        "...rRRRRRRr...",
        "..rRRyRRyRRr..",
        ".rRRRRRRRRRRr.",
        ".rRyRReeRyRr..",
        ".rRRRRewRRRr..",
        ".rRRyRRRRyRr..",
        "..rRRRRRRRr...",
        "..drrrrrrrd...",
        "...d.dd.d.d...",
        "..d.......d...",
        "..............",
    };

    // ================== МОНЕТА (10x10, вращение) ==================

    static readonly string[] coinSpin1 =
    {
        "...oooo...",
        "..oYYYYo..",
        ".oYYwYYYo.",
        ".oYwYYYYo.",
        ".oYYYYYYo.",
        ".oYYYYYYo.",
        ".oYYYYYYo.",
        ".oYYYYYYo.",
        "..oYYYYo..",
        "...oooo...",
    };

    static readonly string[] coinSpin2 =
    {
        "....oo....",
        "...oYYo...",
        "...oYYo...",
        "..oYwYYo..",
        "..oYwYYo..",
        "..oYYYYo..",
        "..oYYYYo..",
        "...oYYo...",
        "...oYYo...",
        "....oo....",
    };

    static readonly string[] coinSpin3 =
    {
        "....oo....",
        "....oo....",
        "....oo....",
        "...oYo....",
        "...oYo....",
        "...oYo....",
        "...oYo....",
        "....oo....",
        "....oo....",
        "....oo....",
    };

    static readonly string[] coinSpin4 =
    {
        "....oo....",
        "...oYYo...",
        "...oYYo...",
        "..oYYwYo..",
        "..oYYwYo..",
        "..oYYYYo..",
        "..oYYYYo..",
        "...oYYo...",
        "...oYYo...",
        "....oo....",
    };

    // ================== ТАЙЛЫ ==================

    // Земля: трава сверху + земля с крапинками (16x16).
    // Слои горизонтальные, при растяжении по X не разваливается.
    static readonly string[] groundTile =
    {
        "gGgggGgggGgggGgg",
        "GgggGgggGgggGggg",
        "EEEEEEEEEEEEEEEE",
        "EEdEEEEEdEEEEEEE",
        "EEEEEEEEEEEEEdEE",
        "EeEEEEdEEEEEEEEE",
        "EEEEEEEEEEEdEEEE",
        "EEEdEEEEEEEEEEEE",
        "EEEEEEEEeEEEEEdE",
        "EdEEEEEEEEEEEEEE",
        "EEEEEEEdEEEEEEEE",
        "EEEeEEEEEEEEdEEE",
        "EEEEEEEEEdEEEEEE",
        "EeEEEEEEEEEEEEdE",
        "EEEEEdEEEEEEEEEE",
        "EEEEEEEEEEeEEEEE",
    };

    // Платформа: дерево (16x16), горизонтальные доски.
    static readonly string[] platformTile =
    {
        "TTTTTTTTTTTTTTTT",
        "WWWWWWWWWWWWWWWW",
        "WWlWWWWWWlWWWWWW",
        "wwwwwwwwwwwwwwww",
        "WWWWWWlWWWWWWlWW",
        "WlWWWWWWWWlWWWWW",
        "wwwwwwwwwwwwwwww",
        "WWWWlWWWWWWWWlWW",
        "WWWWWWWWlWWWWWWW",
        "wwwwwwwwwwwwwwww",
        "WlWWWWWWWWWWlWWW",
        "WWWWWlWWWWWWWWWW",
        "wwwwwwwwwwwwwwww",
        "WWWWWWWlWWWWWWWW",
        "WWlWWWWWWWWlWWWW",
        "wwwwwwwwwwwwwwww",
    };

    // Шипы: три стальных зуба на тёмной базе (16x16). Горизонтально тайлится.
    static readonly string[] spikeTile =
    {
        "..S......S......",
        "..S......S...S..",
        ".SMS....SMS..S..",
        ".SMS....SMS.SMS.",
        ".MMm...SMMm.SMS.",
        "SMMm...MMMm.MMm.",
        "SMMm..SMMMmSMMm.",
        "MMMm..MMMMmMMMmS",
        "MMMmSMMMMMmMMMmM",
        "DMMmMMMMMMmMMMmM",
        "DDDDDDDDDDDDDDDD",
        "DdDDdDDDdDDdDDDd",
        "dDDdDDDdDDDdDDDD",
        "DDDDdDDDDdDDDdDD",
        "DdDDDDdDDDDDdDDD",
        "dDDDdDDDdDDDdDDd",
    };

    // Вода (16x16): толща с бликами у поверхности. Горизонтально тайлится,
    // при растяжении по X/Y слои не разваливаются (верх — пена/блики).
    static readonly string[] waterTile =
    {
        "SlSSlSSSlSSlSSSl",
        "lWWlWWWlWWWlWWWW",
        "WWWWWWWWWWWWWWWW",
        "WWWWlWWWWWWlWWWW",
        "WWWWWWWWWWWWWWWW",
        "WWwWWWWWWwWWWWWW",
        "WWWWWWWWWWWWWlWW",
        "WwWWWWWwWWWWWWWW",
        "WWWWWWWWWWWWWWWW",
        "WWWWwWWWWWWWwWWW",
        "WWWWWWWWWWWWWWWW",
        "WwWWWWWWWwWWWWWW",
        "WWWWWWWWWWWWWWWW",
        "wWWWWwWWWWWwWWWW",
        "WWWWWWWWWWWWWWWW",
        "wwWwwwWwwwWwwwWw",
    };

    // Ядовитая топь (16x16): зелёная жижа с пузырями. Как шипы — смертельна.
    static readonly string[] poisonTile =
    {
        "PoPPPoPPPPoPPPPo",
        "PPPPPPPxPPPPPPPP",
        "PPPxoPPPPPoxPPPP",
        "PPPPPPPPPPPPPoPP",
        "PoPPPPPPoPPPPPPP",
        "PPPPPxPPPPPPPPPP",
        "pPPPPPPPPPPoPPPp",
        "ppPPPPoPPPPPPPpp",
        "pppppppppppppppp",
        "qppqppqppqppqppq",
        "qqqqqqqqqqqqqqqq",
        "qqqqqqqqqqqqqqqq",
        "qqqqqqqqqqqqqqqq",
        "qqqqqqqqqqqqqqqq",
        "qqqqqqqqqqqqqqqq",
        "qqqqqqqqqqqqqqqq",
    };

    // ================== ПИКАП «БОБР-СУБМАРИНА» (16x16) ==================
    // Голубая субмарина-капля с круглым иллюминатором и пузырями.
    static readonly string[] powerupSub =
    {
        ".....cc..cc.....",
        "....c......c....",
        "...bbbbbbbbbb...",
        "..bBBBBBBBBBBb..",
        ".bBBBggggggBBBb.",
        ".bBBgggwggggBBb.",
        "bBBBggwgggggBBBb",
        "bBBBgggggggggBBb",
        "bBBBggggggggBBBb",
        "bBBBBgggggggBBBb",
        ".bBBBBggggBBBBb.",
        ".bBBBBBBBBBBBBb.",
        "..bBBBBBBBBBBb..",
        "...bbbbbbbbbb...",
        "....c......c....",
        ".....cc..cc.....",
    };

    // ================== ПИКАП «БОБР-ПРЫГУН» (16x16) ==================
    // Зелёная пружина (пружинистый хвост) с опорой и бликом.
    static readonly string[] powerupJump =
    {
        "....yyyyyyyy....",
        "...ygGGGGGGgy...",
        "..gGGGGGGGGGGg..",
        "..gGGGGGGGGGGg..",
        "...ggGGGGGGgg...",
        ".....gGGGGg.....",
        "....gGGGGGGg....",
        "...gGGGGGGGGg...",
        "...ggGGGGGGgg...",
        ".....gGGGGg.....",
        "....gGGGGGGg....",
        "...gGGGGGGGGg...",
        "..gGGGGGGGGGGg..",
        "..dddddddddddd..",
        ".dddddddddddddd.",
        "dddddddddddddddd",
    };

    // ================== ПИКАП «БОБР-ТАРАН» (16x16) ==================
    // Узнаваемый значок: золотой кулак-дубина в красновато-золотом ореоле.
    static readonly string[] powerupTaran =
    {
        "......rRrR......",
        "....rR....Rr....",
        "...R..oooo..R...",
        "..r..oYYYYo..r..",
        ".R..oYwYYYYo..R.",
        ".r..oYYYYYYo..r.",
        "R..oYYYYYYYYo..R",
        "R..oYYooYYYYo..R",
        "R..oYYooYYYYo..R",
        "R..oYYYYYYYYo..R",
        ".r..oYYYYYYo..r.",
        ".R..oYYYYYYo..R.",
        "..r..oooooo..r..",
        "...R........R...",
        "....rR....Rr....",
        "......rRrR......",
    };

    // ================== ПИКАП «БОБР-СВЕТЛЯК» (16x16) ==================
    // Светлячок-фонарик: жёлтое тело в мягком сиянии, тёмная головка.
    static readonly string[] powerupFirefly =
    {
        "gg....dd....gg..",
        "g....dddd....g..",
        ".....dwwd.......",
        "...ooYYYYoo.....",
        "..oYYYwYYYYo..g.",
        ".oYYYwwYYYYYo...",
        ".oYYYYYYYYYYo...",
        "goYYYYYYYYYYog..",
        ".oYYYYYYYYYYo...",
        ".oYYYYwYYYYYo...",
        "..oYYYwYYYYo..g.",
        "...ooYYYYoo.....",
        ".....oYYo.......",
        "g....oYYo....g..",
        "gg...oooo...gg..",
        "..g........g....",
    };

    // ================== ПИКАП «БОБР-ТАНК» (16x16) ==================
    // Стальной шлем-броня с гребнем, забралом и латунными заклёпками.
    static readonly string[] powerupTank =
    {
        ".......SS.......",
        "......SMMS......",
        "......SMMS......",
        "....SMMMMMMS....",
        "..SMMMMMMMMMMS..",
        ".SMMMMMMMMMMMMS.",
        "SMrMMMMMMMMMMrMS",
        "SMMMMMMMMMMMMMMS",
        "mMMMDDDDDDMMMMMm",
        "mMMMmmmmmmMMMMMm",
        "mMMMMMMMMMMMMMMm",
        ".mMrMMMMMMMMrMm.",
        "..mMMMMMMMMMMm..",
        "...mmMMMMMMmm...",
        "....DmmmmmmD....",
        "......DDDD......",
    };

    // ================== БОСС «БАРОН ВЫДРА» (16x16, смотрит влево) ==================
    // Тёмная выдра-магнат в чёрном цилиндре, красные глаза, багряный воротник,
    // золотая цепь. Кадр 1 — спокойная поза.
    static readonly string[] bossBaron1 =
    {
        "....KKKKKKKK....",
        "....KKKKKKKK....",
        "...KKKKKKKKKK...",
        "....BBBBBBBB....",
        "...BBBBBBBBBB...",
        "..BBbBeBBeBbBB..",
        "..BBbBeBBeBbBB..",
        "..BBbbwwwwbbBB..",
        "..BBbbwBBwbbBB..",
        "..RBBbbbbbbBBR..",
        ".RRBBByyyyBBBRR.",
        ".RRBByBBBByBBRR.",
        "..BBByBBBByBBB..",
        "..BBBBBBBBBBBB..",
        "..BB.BBBB.BB....",
        "..KK..KK..KK....",
    };

    // Кадр 2 — лёгкое покачивание (плечи/воротник чуть иначе, глаза горят ярче).
    static readonly string[] bossBaron2 =
    {
        "....KKKKKKKK....",
        "....KKKKKKKK....",
        "...KKKKKKKKKK...",
        "....BBBBBBBB....",
        "...BBBBBBBBBB...",
        "..BBbBeBBeBbBB..",
        "..BBbBeBBeBbBB..",
        "..BBbbwwwwbbBB..",
        "..BBbbwBBwbbBB..",
        ".RBBBbbbbbbBBBR.",
        "RRRBByyyyyyBBRRR",
        ".RRBByBBBByBBRR.",
        "..BBByBBBByBBB..",
        "..BBBBBBBBBBBB..",
        "....BB.BBBB.BB..",
        "....KK..KK..KK..",
    };

    // ================== ФОН: ОБЛАКА И ХОЛМЫ ==================

    static readonly string[] cloudArt =
    {
        "..........WWWW..........",
        ".......WWWWWWWWWW.......",
        "....WWWWWWWWWWWWWWWW....",
        "..WWWWWWWWWWWWWWWWWWWW..",
        ".WWWWWWWWWWWWWWWWWWWWWW.",
        "WWWWWWWWWWWWWWWWWWWWWWWW",
        "WWWWWWWWWWWWWWWWWWWWWWWW",
        ".wWWWWWWWWWWWWWWWWWWWWw.",
        "...wwWWWWWWWWWWWWWWww...",
    };

    static readonly string[] hillArt =
    {
        "...........gggg.............",
        "........ggggggggggg.........",
        "......ggggggggggggggg.......",
        "....ggggggggggggggggggg.....",
        "...gggggggggggggggggggggg...",
        "..gggggggGGggggggGGgggggggg.",
        ".gggggggggGGggggggGGggggggg.",
        "gggggggggggggggggggggggggggg",
        "gggggggggggggggggggggggggggg",
    };

    // ================== МЕТОДЫ-ПОСТАВЩИКИ КАДРОВ ==================
    // Кадры строятся лениво и кэшируются в PixelArt по ключу, так что
    // массивы можно запрашивать каждый кадр — перегенерации не будет.

    static Sprite B(string key, string[] rows) => PixelArt.Make(key, rows, beaverPalette);

    public static Sprite[] BeaverIdle()
        => new[] { B("beaver_idle1", beaverIdle1), B("beaver_idle2", beaverIdle2) };

    public static Sprite[] BeaverWalk()
        => new[]
        {
            B("beaver_walk1", beaverWalk1),
            B("beaver_walk2", beaverWalk2),
            B("beaver_walk3", beaverWalk3),
            B("beaver_walk4", beaverWalk4),
        };

    public static Sprite[] BeaverJump()
        => new[] { B("beaver_jump", beaverJump) };

    public static Sprite[] BeaverAttack()
        => new[] { B("beaver_attack1", beaverAttack1), B("beaver_attack2", beaverAttack2) };

    public static Sprite[] EnemyWalk()
        => new[]
        {
            PixelArt.Make("bug_walk1", bugWalk1, bugPalette),
            PixelArt.Make("bug_walk2", bugWalk2, bugPalette),
            PixelArt.Make("bug_walk3", bugWalk3, bugPalette),
            PixelArt.Make("bug_walk2b", bugWalk2, bugPalette),
        };

    public static Sprite[] CoinSpin()
        => new[]
        {
            PixelArt.Make("coin1", coinSpin1, coinPalette),
            PixelArt.Make("coin2", coinSpin2, coinPalette),
            PixelArt.Make("coin3", coinSpin3, coinPalette),
            PixelArt.Make("coin4", coinSpin4, coinPalette),
        };

    public static Sprite GroundTile() => PixelArt.Make("ground_tile", groundTile, groundPalette);
    public static Sprite PlatformTile() => PixelArt.Make("platform_tile", platformTile, platformPalette);

    public static Sprite SpikeTile() => PixelArt.Make("spike_tile", spikeTile, spikePalette);

    // Тайл воды (биом «Река»).
    public static Sprite WaterTile() => PixelArt.Make("water_tile", waterTile, waterPalette);

    // Тайл ядовитой топи (биом «Болото»).
    public static Sprite PoisonTile() => PixelArt.Make("poison_tile", poisonTile, poisonPalette);

    // Пикап формы «Бобр-Таран» (один кадр; пульсация делается аниматором/скейлом).
    public static Sprite[] PowerupTaran()
        => new[] { PixelArt.Make("powerup_taran", powerupTaran, powerupTaranPalette) };

    // Пикап формы «Бобр-Субмарина».
    public static Sprite[] PowerupSubmarine()
        => new[] { PixelArt.Make("powerup_sub", powerupSub, powerupSubPalette) };

    // Пикап формы «Бобр-Прыгун».
    public static Sprite[] PowerupJumper()
        => new[] { PixelArt.Make("powerup_jump", powerupJump, powerupJumpPalette) };

    // Пикап формы «Бобр-Светляк» (биом Пещеры).
    public static Sprite[] PowerupFirefly()
        => new[] { PixelArt.Make("powerup_firefly", powerupFirefly, powerupFireflyPalette) };

    // Пикап формы «Бобр-Танк» (биом Крепость).
    public static Sprite[] PowerupTank()
        => new[] { PixelArt.Make("powerup_tank", powerupTank, powerupTankPalette) };

    // Кадры босса «Барон Выдра» (два кадра покачивания).
    public static Sprite[] BossBaron()
        => new[]
        {
            PixelArt.Make("boss_baron1", bossBaron1, bossPalette),
            PixelArt.Make("boss_baron2", bossBaron2, bossPalette),
        };

    public static Sprite Cloud() => PixelArt.Make("cloud", cloudArt, cloudPalette);
    public static Sprite Hill() => PixelArt.Make("hill", hillArt, hillPalette);

    // Первый кадр набора (для статичной установки спрайта до старта аниматора).
    public static Sprite First(Sprite[] frames) => (frames != null && frames.Length > 0) ? frames[0] : null;
}
