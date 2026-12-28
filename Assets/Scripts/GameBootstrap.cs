using UnityEngine;

// Строит всю игровую сцену кодом при запуске: земля, платформы, бобёр,
// враги, камера-следование. Нужен ровно один объект с этим скриптом.
//
// Как использовать:
//   1. В пустой сцене создай пустой GameObject (назови Bootstrap).
//   2. Добавь на него этот скрипт (Add Component -> Game Bootstrap).
//   3. Нажми Play.
// Больше ничего настраивать не надо — графика плейсхолдерная (квадраты).
public class GameBootstrap : MonoBehaviour
{
    void Awake()
    {
        EnsureCamera();

        // Земля и платформы: x, y, ширина, высота
        CreateBlock("Ground",   0f, -3f, 60f, 1f, new Color(0.35f, 0.25f, 0.15f));
        CreatePlatform(8f,  -1f, 3f);
        CreatePlatform(14f,  1f, 3f);
        CreatePlatform(20f, -0.5f, 4f);

        GameObject player = CreatePlayer(-6f, 0f);

        // Враги-плейсхолдеры (бей кнопкой X)
        CreateEnemy(4f, -2f);
        CreateEnemy(12f, -2f);
        CreateEnemy(18f, 0f);

        var follow = Camera.main.gameObject.AddComponent<CameraFollow>();
        follow.target = player.transform;
    }

    // --- вспомогательные ---

    static Sprite MakeSprite(Color c)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, c);
        tex.filterMode = FilterMode.Point;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    static GameObject MakeSquare(string name, float x, float y, float w, float h, Color c)
    {
        var go = new GameObject(name);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = new Vector3(w, h, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = MakeSprite(c);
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

    GameObject CreateBlock(string name, float x, float y, float w, float h, Color c)
    {
        var go = MakeSquare(name, x, y, w, h, c);
        go.AddComponent<BoxCollider2D>();
        return go;
    }

    void CreatePlatform(float x, float y, float w)
    {
        CreateBlock("Platform", x, y, w, 0.5f, new Color(0.4f, 0.3f, 0.2f));
    }

    GameObject CreatePlayer(float x, float y)
    {
        var go = MakeSquare("Bobr", x, y, 0.8f, 1.1f, new Color(0.55f, 0.35f, 0.2f));
        var rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        go.AddComponent<BoxCollider2D>();
        go.AddComponent<PlayerController>();
        return go;
    }

    void CreateEnemy(float x, float y)
    {
        var go = MakeSquare("Enemy", x, y, 0.7f, 0.7f, new Color(0.8f, 0.2f, 0.2f));
        go.AddComponent<BoxCollider2D>();
        go.AddComponent<Enemy>();
    }
}
