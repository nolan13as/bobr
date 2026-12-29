using UnityEngine;

// Статический слой ввода: объединяет КЛАВИАТУРУ (ПК) и ЭКРАННЫЕ КНОПКИ (тач/мышь).
// Геймплей (PlayerController) читает ТОЛЬКО отсюда, не зная, откуда пришёл ввод.
//
// Как это работает по кадрам:
//   - Клавиатура читается напрямую из Input в момент обращения (Input не зависит
//     от timeScale и сам даёт корректный GetKeyDown/GetKey за кадр).
//   - Экранные кнопки рисуются в OnGUI, который за один кадр вызывается НЕСКОЛЬКО
//     раз (Layout + Repaint + события мыши). Поэтому оверлей на каждом проходе
//     OnGUI «взводит» флаги нажатия в буфер screenRaw*, а не сразу в рабочее
//     состояние. Раз за кадр (в Tick) буфер переносится в screen* и очищается.
//   - Edge-детекция (Pressed = нажата в этом кадре И не была нажата в прошлом)
//     считается в Tick() один раз за кадр по ОБЪЕДИНЁННОМУ состоянию
//     (клавиатура ИЛИ экран). Так одно нажатие = одно действие и для клавиши,
//     и для кнопки, без потерь и дублей.
public static class VirtualInput
{
    // --- Публичные свойства для геймплея ---

    // Горизонталь: −1 / 0 / +1. Клавиатура (GetAxisRaw) ИЛИ экранные лево/право.
    public static float Horizontal { get; private set; }

    // Прыжок: удержание и фронт (один кадр на нажатие).
    public static bool JumpHeld { get; private set; }
    public static bool JumpPressed { get; private set; }

    // Удар/способность: удержание и фронт.
    public static bool AttackHeld { get; private set; }
    public static bool AttackPressed { get; private set; }

    // Вверх/вниз — для плавания Субмарины (удержание).
    public static bool Up { get; private set; }
    public static bool Down { get; private set; }

    // --- Экранное состояние (выставляет оверлей через методы ниже) ---
    // «Сырой» буфер за кадр: оверлей взводит его на проходах OnGUI.
    static bool screenRawLeft, screenRawRight, screenRawUp, screenRawDown;
    static bool screenRawJump, screenRawAttack;

    // Состояние экранных кнопок, собранное за ПРОШЕДШИЙ кадр (результат Tick).
    static bool screenLeft, screenRight, screenUp, screenDown;
    static bool screenJump, screenAttack;

    // --- Прошлые состояния для edge-детекции (held в прошлом кадре) ---
    static bool prevJumpHeld, prevAttackHeld;

    // На каком кадре уже выполнен Tick (чтобы Tick был ровно раз за кадр, даже
    // если его дёрнут несколько раз). Time.frameCount недоступен в заглушке —
    // используем простой флаг «готово», сбрасываемый при взведении буфера.
    static int lastTickFrame = -1;

    // Оверлей зовёт это на КАЖДОМ проходе OnGUI, когда соответствующая кнопка
    // «нажата» на этом проходе (GUI.RepeatButton вернул true). Флаги копятся до
    // Tick и там переносятся в рабочее состояние.
    public static void SetScreenLeft(bool v)  { if (v) screenRawLeft = true; }
    public static void SetScreenRight(bool v) { if (v) screenRawRight = true; }
    public static void SetScreenUp(bool v)    { if (v) screenRawUp = true; }
    public static void SetScreenDown(bool v)  { if (v) screenRawDown = true; }
    public static void SetScreenJump(bool v)  { if (v) screenRawJump = true; }
    public static void SetScreenAttack(bool v){ if (v) screenRawAttack = true; }

    // Главный пересчёт ввода. Вызывать РОВНО ОДИН раз за кадр из игрового Update
    // (мы зовём из PlayerController.Update в самом начале). frame — Time.frameCount
    // (передаётся снаружи), чтобы Tick отработал один раз на кадр.
    public static void Tick(int frame)
    {
        // Защита от повторного вызова в том же кадре.
        if (frame == lastTickFrame) return;
        lastTickFrame = frame;

        // Переносим «сырой» буфер экранных кнопок в стабильное состояние кадра
        // и тут же очищаем буфер под следующий кадр (его снова наполнит OnGUI).
        screenLeft   = screenRawLeft;
        screenRight  = screenRawRight;
        screenUp     = screenRawUp;
        screenDown   = screenRawDown;
        screenJump   = screenRawJump;
        screenAttack = screenRawAttack;

        screenRawLeft = screenRawRight = screenRawUp = screenRawDown = false;
        screenRawJump = screenRawAttack = false;

        // --- Горизонталь: клавиатура ИЛИ экран ---
        float kh = Input.GetAxisRaw("Horizontal"); // клавиши A/D, стрелки
        float h = kh;
        if (Mathf.Abs(h) < 0.01f)
        {
            // Клавиатура молчит — берём экранные лево/право.
            if (screenRight && !screenLeft) h = 1f;
            else if (screenLeft && !screenRight) h = -1f;
            else h = 0f;
        }
        Horizontal = h;

        // --- Вверх/вниз (плавание): клавиатура ИЛИ экран ---
        bool kUp = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        bool kDown = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        Up = kUp || screenUp;
        Down = kDown || screenDown;

        // --- Прыжок (held) ---
        // Клавиатура: Space/↑/W держится; экран: кнопка прыжка/вверх-плавание.
        bool kJumpHeld = Input.GetKey(KeyCode.Space) ||
                         Input.GetKey(KeyCode.UpArrow) ||
                         Input.GetKey(KeyCode.W);
        JumpHeld = kJumpHeld || screenJump || screenUp;

        // --- Удар (held) ---
        bool kAttackHeld = Input.GetKey(KeyCode.X) || Input.GetKey(KeyCode.LeftControl);
        AttackHeld = kAttackHeld || screenAttack;

        // --- Edge-детекция: Pressed = held сейчас И не held в прошлом кадре ---
        JumpPressed = JumpHeld && !prevJumpHeld;
        AttackPressed = AttackHeld && !prevAttackHeld;

        prevJumpHeld = JumpHeld;
        prevAttackHeld = AttackHeld;
    }
}
