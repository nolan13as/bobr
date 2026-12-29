using UnityEngine;

// Простые частицы-эффекты КОДОМ (без Unity ParticleSystem/шейдеров/света).
// Каждая частица — отдельный маленький квадратный спрайт (SpriteUtil.MakeSprite),
// который разлетается в свою сторону и гаснет по alpha за ~0.35-0.5с, затем Destroy.
//
// Безопасность и геймплей:
//   - у частиц НЕТ коллайдеров — они не трогают физику и не ломают стомп/триггеры;
//   - частицы живут на ОТДЕЛЬНОМ транзиентном корне "FxRoot", НЕ на LevelRoot,
//     поэтому перестройка уровня (Destroy LevelRoot) их не задевает;
//   - корень создаётся лениво и с null-проверками; если его снесли — пересоздаём;
//   - движение/угасание идёт по Time.deltaTime, т.е. только в Playing (timeScale=1),
//     вне игры частицы просто застывают (как остальной геймплей) и затем гаснут.
//   - sortingOrder повыше (7), чтобы вспышки были видны поверх игрока/врагов.
public static class Fx
{
    // Транзиентный корень для всех живых частиц (НЕ уровень).
    static GameObject root;

    // Лениво получаем (или пересоздаём, если снесли) корень частиц.
    static Transform Root()
    {
        if (root == null)
            root = new GameObject("FxRoot");
        return root.transform;
    }

    // Короткий разлёт частиц в позиции pos заданным цветом.
    // count — сколько частиц; скорость/жизнь — значения по умолчанию.
    public static void Burst(Vector3 pos, Color color, int count)
    {
        Burst(pos, color, count, 3.2f, 0.45f);
    }

    // Полная версия: speed — базовая скорость разлёта, life — время жизни частицы.
    public static void Burst(Vector3 pos, Color color, int count, float speed, float life)
    {
        if (count <= 0) return;
        Transform parent = Root();
        if (parent == null) return; // предельная защита

        for (int i = 0; i < count; i++)
        {
            // Направление разлёта — равномерно по кругу + лёгкий случайный разброс.
            // Угол считаем от индекса (детерминированный веер), чтобы не зависеть
            // целиком от Random и гарантировать разлёт во все стороны.
            float ang = (i / (float)count) * 6.2831853f + UnityEngine.Random.Range(-0.4f, 0.4f);
            float sp = speed * UnityEngine.Random.Range(0.6f, 1.2f);
            Vector2 vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp;

            var go = new GameObject("FxParticle");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            float s = UnityEngine.Random.Range(0.1f, 0.18f);
            go.transform.localScale = new Vector3(s, s, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            // Общий белый спрайт + цвет через color — без новой текстуры на частицу.
            sr.sprite = SpriteUtil.White();
            sr.color = color;
            sr.sortingOrder = 7;

            var p = go.AddComponent<FxParticle>();
            p.Init(vel, life);
        }
    }
}

// Компонент-аниматор одной частицы: двигается, тормозит, гаснет и само-Destroy.
// Своё поле времени (не зависит от чужих), всё по Time.deltaTime.
public class FxParticle : MonoBehaviour
{
    Vector2 velocity;  // текущая скорость разлёта
    float life;        // полная длительность жизни
    float age;         // прожитое время
    SpriteRenderer sr; // кэш рендерера для угасания alpha
    Color baseColor;   // исходный цвет (для плавного alpha)

    public void Init(Vector2 vel, float lifeTime)
    {
        velocity = vel;
        life = Mathf.Max(0.05f, lifeTime);
        age = 0f;
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;

        // Движение с лёгким «гравитационным» подтормаживанием вверх-вниз.
        velocity.y -= 6f * dt; // чуть падают, живее выглядит
        transform.position += (Vector3)(velocity * dt);

        // Угасание alpha к концу жизни.
        if (sr != null)
        {
            float k = Mathf.Clamp01(1f - age / life);
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * k);
        }

        if (age >= life)
            Destroy(gameObject);
    }
}
