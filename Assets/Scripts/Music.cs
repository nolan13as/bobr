using UnityEngine;

// Процедурная chiptune-музыка без ассетов: фоновая тема и короткие джинглы
// генерируются кодом как AudioClip (как в Sfx), кэшируются и крутятся лениво.
//
// Движок: маленький секвенсор. Тема записана как последовательность нот
// (полутон + длительность в долях) для двух дорожек — квадратный лид и
// басовая дорожка. Ноты рендерятся в один float[]-буфер, суммируются,
// нормируются (чтобы не клипило) и получают короткую огибающую attack/decay,
// чтобы не щёлкало на стыках нот и на петле. Клип зацикливается через AudioSource.
public static class Music
{
    const int SampleRate = 44100;

    // --- постоянный объект-плеер (не уничтожается между уровнями) ---
    static GameObject host;        // носитель источников звука
    static AudioSource themeSource; // фоновая зацикленная тема
    static AudioSource jingleSource;// короткие НЕзацикленные джинглы

    // --- кэш сгенерированных клипов ---
    static AudioClip forestTheme;  // тема биома «Лес»
    static AudioClip victoryClip;  // джингл победы
    static AudioClip gameOverClip; // джингл проигрыша

    // Какой биом сейчас играет (чтобы не перезапускать один и тот же трек).
    static string currentBiome;

    const float ThemeVolume = 0.3f; // негромкий фон (базовый уровень темы)
    const float JingleVolume = 0.5f; // базовый уровень джинглов

    // Пользовательский множитель громкости музыки (0..1), из настроек/PlayerPrefs.
    // По умолчанию 1 — чтобы без настроек звучало как раньше (ThemeVolume=0.3).
    static float musicVolume = 1f;

    // ================== публичный API ==================

    // Установить пользовательскую громкость музыки (0..1). Применяется сразу
    // к уже созданным источникам (если они есть) и ко всем последующим трекам.
    // Null-safe: если хост ещё не создан — значение просто запоминается.
    public static void SetMusicVolume(float v)
    {
        if (v < 0f) v = 0f;
        if (v > 1f) v = 1f;
        musicVolume = v;
        if (themeSource != null) themeSource.volume = ThemeVolume * musicVolume;
        if (jingleSource != null) jingleSource.volume = JingleVolume * musicVolume;
    }

    // Запустить фоновую тему для биома. Повторный вызов с тем же биомом,
    // пока он уже играет, НИЧЕГО не делает — трек не перезапускается.
    public static void PlayTheme(string biome)
    {
        if (string.IsNullOrEmpty(biome)) biome = "Лес";

        EnsureHost();
        if (themeSource == null) return;

        // Уже играет ровно эта тема — выходим, не дёргая Play заново.
        if (themeSource.isPlaying && currentBiome == biome) return;

        AudioClip clip = ThemeFor(biome);
        if (clip == null) return;

        themeSource.clip = clip;
        themeSource.loop = true;
        themeSource.volume = ThemeVolume * musicVolume;
        currentBiome = biome;
        themeSource.Play();
    }

    // Остановить фоновую тему.
    public static void Stop()
    {
        if (themeSource != null) themeSource.Stop();
        currentBiome = null;
    }

    // Короткий джингл победы (НЕ зацикленный, поверх — через отдельный источник).
    public static void VictoryJingle()
    {
        if (victoryClip == null) victoryClip = BuildVictoryJingle();
        PlayJingle(victoryClip);
    }

    // Короткий джингл проигрыша (НЕ зацикленный).
    public static void GameOverJingle()
    {
        if (gameOverClip == null) gameOverClip = BuildGameOverJingle();
        PlayJingle(gameOverClip);
    }

    // ================== инфраструктура ==================

    // Лениво создаём постоянный объект с двумя AudioSource.
    static void EnsureHost()
    {
        if (host != null) return;

        host = new GameObject("MusicHost");
        Object.DontDestroyOnLoad(host);

        themeSource = host.AddComponent<AudioSource>();
        themeSource.playOnAwake = false;
        themeSource.loop = true;
        themeSource.volume = ThemeVolume * musicVolume;

        jingleSource = host.AddComponent<AudioSource>();
        jingleSource.playOnAwake = false;
        jingleSource.loop = false;
        jingleSource.volume = JingleVolume * musicVolume;
    }

    // Проиграть короткий клип джингла, не трогая фон (фон останавливается
    // вызывающим кодом отдельно). Используем выделенный источник.
    static void PlayJingle(AudioClip clip)
    {
        if (clip == null) return;
        EnsureHost();
        if (jingleSource == null) return;
        jingleSource.Stop();
        jingleSource.clip = clip;
        jingleSource.loop = false;
        jingleSource.Play();
    }

    // Выбор темы по биому. Switch заложен с запасом под будущие биомы.
    static AudioClip ThemeFor(string biome)
    {
        switch (biome)
        {
            case "Лес":
            default:
                if (forestTheme == null) forestTheme = BuildForestTheme();
                return forestTheme;
        }
    }

    // ================== синтез ==================

    // Перевод номера полутона (относительно A4=440 Гц) в частоту.
    // n = 0 -> 440 Гц (A4). Выше/ниже — равномерно темперированный строй.
    static float NoteHz(int semitone)
    {
        return 440f * Mathf.Pow(2f, semitone / 12f);
    }

    // Полутоны мажорной гаммы относительно A4. Для весёлой темы берём
    // До-мажор. Ноты задаём индексом полутона (0 == A4=440), пауза = int.MinValue.
    // Ступени До-мажора от C4: C4=-9, D4=-7, E4=-5, F4=-4, G4=-2, A4=0, B4=2, C5=3.
    const int REST = int.MinValue;

    // Одна нота секвенсора: полутон (или REST) и длительность в «восьмых».
    struct Note
    {
        public int semi;   // полутон относительно A4, либо REST
        public int eighths; // длительность в восьмых долях
        public Note(int semi, int eighths) { this.semi = semi; this.eighths = eighths; }
    }

    // Фоновая тема биома «Лес»: весёлая бодрая мелодия собственного сочинения
    // в До-мажоре, умеренно-бодрый темп ~132 BPM. Длина петли ~ 8 сек.
    static AudioClip BuildForestTheme()
    {
        // BPM и длительность одной восьмой в секундах.
        // 132 BPM -> четверть = 0.4545 c, восьмая = 0.2273 c.
        float bpm = 132f;
        float eighthDur = 60f / bpm / 2f;

        // Лид (квадрат): простая прыгучая тема в До-мажоре, 16 тактов по 1 такту = 4/4.
        // Пишу осмысленную напевную линию, а не случайные ноты.
        // C=-9 D=-7 E=-5 F=-4 G=-2 A=0 B=2 C5=3 D5=5 E5=7
        Note[] lead = new[]
        {
            // фраза 1 (вопрос)
            new Note(-9, 2), new Note(-5, 2), new Note(-2, 2), new Note(-5, 2), // C E G E
            new Note(-4, 2), new Note(-2, 2), new Note(0, 4),                    // F G A--
            // фраза 2 (ответ)
            new Note(-2, 2), new Note(0, 2), new Note(2, 2), new Note(0, 2),     // G A B A
            new Note(-2, 2), new Note(-5, 2), new Note(-9, 4),                   // G E C--
            // фраза 3 (выше, бодрее)
            new Note(3, 2), new Note(0, 2), new Note(-2, 2), new Note(-5, 2),    // C5 A G E
            new Note(-4, 2), new Note(-5, 2), new Note(-7, 4),                   // F E D--
            // фраза 4 (завершение)
            new Note(-7, 2), new Note(-5, 2), new Note(-4, 2), new Note(-2, 2),  // D E F G
            new Note(-5, 2), new Note(-2, 2), new Note(-9, 4),                   // E G C--
        };

        // Бас (треугольник, на октаву-две ниже): опора по аккордам C-G-Am-F-ish.
        // Простой пульсирующий корень-квинта. Длительности совпадают по сумме с лидом.
        Note[] bass = new[]
        {
            new Note(-21, 4), new Note(-14, 4),  // C2  G2
            new Note(-21, 4), new Note(-14, 4),  // C2  G2
            new Note(-24, 4), new Note(-17, 4),  // A1  E2 (ля-минор оттенок)
            new Note(-25, 4), new Note(-18, 4),  // F1? -> держим F-опору
            new Note(-21, 4), new Note(-14, 4),  // C2  G2
            new Note(-23, 4), new Note(-16, 4),  // D2  A2
            new Note(-26, 4), new Note(-19, 4),  // F1  C2 (F-опора)
            new Note(-21, 4), new Note(-9, 4),   // C2  C3 — закрытие на тонику
        };

        int totalEighths = SumEighths(lead);
        int totalSamples = (int)(totalEighths * eighthDur * SampleRate);
        if (totalSamples < 1) totalSamples = 1;

        float[] buffer = new float[totalSamples];

        // Рендер дорожек в общий буфер.
        RenderTrack(buffer, lead, eighthDur, 0.55f, true);  // лид — квадрат
        RenderTrack(buffer, bass, eighthDur, 0.45f, false); // бас — «треугольник»

        Normalize(buffer, 0.9f);

        AudioClip clip = AudioClip.Create("music_forest", totalSamples, 1, SampleRate, false);
        clip.SetData(buffer, 0);
        return clip;
    }

    // Джингл победы: короткая восходящая фанфара в мажоре (не зацикленная).
    static AudioClip BuildVictoryJingle()
    {
        float eighthDur = 0.14f;
        Note[] lead = new[]
        {
            new Note(-9, 2), new Note(-5, 2), new Note(-2, 2), new Note(3, 6), // C E G C5---
        };
        int totalSamples = (int)(SumEighths(lead) * eighthDur * SampleRate);
        if (totalSamples < 1) totalSamples = 1;
        float[] buffer = new float[totalSamples];
        RenderTrack(buffer, lead, eighthDur, 0.7f, true);
        Normalize(buffer, 0.9f);
        AudioClip clip = AudioClip.Create("music_victory", totalSamples, 1, SampleRate, false);
        clip.SetData(buffer, 0);
        return clip;
    }

    // Джингл проигрыша: короткая нисходящая грустная фраза (не зацикленная).
    static AudioClip BuildGameOverJingle()
    {
        float eighthDur = 0.17f;
        Note[] lead = new[]
        {
            new Note(0, 2), new Note(-4, 2), new Note(-7, 2), new Note(-12, 6), // A F D A2---
        };
        int totalSamples = (int)(SumEighths(lead) * eighthDur * SampleRate);
        if (totalSamples < 1) totalSamples = 1;
        float[] buffer = new float[totalSamples];
        RenderTrack(buffer, lead, eighthDur, 0.6f, true);
        Normalize(buffer, 0.9f);
        AudioClip clip = AudioClip.Create("music_gameover", totalSamples, 1, SampleRate, false);
        clip.SetData(buffer, 0);
        return clip;
    }

    // Сумма длительностей дорожки в восьмых.
    static int SumEighths(Note[] track)
    {
        int s = 0;
        for (int i = 0; i < track.Length; i++) s += track[i].eighths;
        return s;
    }

    // Отрисовать одну дорожку в общий буфер (суммированием поверх уже записанного).
    // square==true — квадратная волна (жёсткий NES-лид), иначе — треугольная (мягкий бас).
    // На каждую ноту накладываем огибающую attack/decay, чтобы не щёлкало.
    static void RenderTrack(float[] buffer, Note[] track, float eighthDur, float amp, bool square)
    {
        int cursor = 0; // индекс первого сэмпла текущей ноты
        for (int n = 0; n < track.Length; n++)
        {
            int noteSamples = (int)(track[n].eighths * eighthDur * SampleRate);
            if (noteSamples < 1) noteSamples = 1;

            if (track[n].semi != REST)
            {
                float freq = NoteHz(track[n].semi);
                WriteNote(buffer, cursor, noteSamples, freq, amp, square);
            }
            cursor += noteSamples;
            if (cursor >= buffer.Length) break;
        }
    }

    // Записать одну ноту в буфер начиная с offset (суммируя с содержимым).
    static void WriteNote(float[] buffer, int offset, int count, float freq, float amp, bool square)
    {
        // Длина фронта/спада огибающей (в сэмплах) — короткая, чтобы убрать щелчки.
        int fade = Mathf.Min(441, count / 4); // до ~10 мс
        if (fade < 1) fade = 1;

        for (int i = 0; i < count; i++)
        {
            int idx = offset + i;
            if (idx >= buffer.Length) break;

            float t = (float)i / SampleRate;
            float phase = freq * t;           // фаза в периодах
            float frac = phase - Mathf.Floor(phase); // 0..1 внутри периода

            float wave;
            if (square)
            {
                // Квадрат: половина периода +1, половина -1.
                wave = frac < 0.5f ? 1f : -1f;
            }
            else
            {
                // Треугольник: мягче квадрата, хорошо для баса.
                // 0..0.5 растёт -1..1, 0.5..1 падает 1..-1.
                wave = 1f - 4f * Mathf.Abs(frac - 0.5f);
            }

            // Огибающая: линейный attack в начале и decay в конце ноты.
            // Decay считаем от ПОСЛЕДНЕГО сэмпла (count-1), чтобы амплитуда
            // доходила ровно до 0 на конце ноты и не щёлкало на стыках/петле.
            float env = 1f;
            if (i < fade) env = (float)i / fade;
            else if (i >= count - fade) env = (float)(count - 1 - i) / fade;
            if (env < 0f) env = 0f;

            buffer[idx] += wave * amp * env;
        }
    }

    // Нормировка буфера по пику к целевому уровню peak (<=1), чтобы не клипило.
    static void Normalize(float[] buffer, float peak)
    {
        float max = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float a = Mathf.Abs(buffer[i]);
            if (a > max) max = a;
        }
        if (max <= 0.0001f) return;
        float k = peak / max;
        for (int i = 0; i < buffer.Length; i++) buffer[i] *= k;
    }
}
