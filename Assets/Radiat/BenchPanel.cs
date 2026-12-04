using System;
using System.Collections.Generic;
using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel : MonoBehaviour
    {
        public Camera benchCamera;
        enum Dialog { None, Save, Load, Help, Settings, Stats, Almanac, Textbook, Achievements, Wardrobe, Jobs }
        static readonly Color Background = new Color32(10, 18, 15, 255);
        static readonly Color Panel = new Color32(19, 34, 28, 255);
        static readonly Color Card = new Color32(29, 49, 39, 255);
        static readonly Color Highlight = new Color32(53, 89, 67, 255);
        static readonly Color Border = new Color32(46, 75, 58, 255);
        static readonly Color Amber = new Color32(240, 197, 105, 255);
        static readonly Color Green = new Color32(150, 228, 165, 255);
        static readonly Color Text = new Color32(222, 240, 226, 255);
        static readonly Color Muted = new Color32(159, 189, 171, 255);
        static readonly string[] PresetNames = { "Бетон", "Оптика", "Графит" };
        static readonly string[] ModeNames = { "Конус", "Луч", "Сфера" };

        IBench bench;
        PresetStore store;
        LabAudio audio;
        MenuMonitor monitor;
        int hoveredExperiment = -1;
        bool hasEnteredLab;
        readonly BenchTutorial tutorial = new BenchTutorial();
        Rect tutorialCard;
        readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        GUIStyle body, small, heading, button, tab, input;
        EquipmentCatalog.Entry pending;
        Dialog dialog;
        bool home = true, pause, dragging, grid = true, context;
        float fps, scale, width, height;
        Rect field, originalViewport;
        float originalOrtho;
        int originalCameraMask;
        bool originalCameraEnabled;
        Vector2 contextAnchor, catalogScroll, inspectorScroll, loadScroll;
        Vector3 dragOffset;
        string saveName = "", activeName = "Бетон", status = "";
        bool statusError;
        const string IntroSeen = "Radiat.IntroSeen";

        void Awake()
        {
            bench = GetComponent<IBench>();
            var view = GetComponent<BenchView>();
            if (!view && GetComponent<Bench>()) view = gameObject.AddComponent<BenchView>();
            if (view) view.enabled = true;
            store = new PresetStore();
            ReadSettings();
            LoadOutfit();
            audio = gameObject.AddComponent<LabAudio>();
            audio.Init(bench);
            monitor = new MenuMonitor(transform);
            if (!benchCamera) benchCamera = Camera.main;
            if (!benchCamera) benchCamera = FindFirstObjectByType<Camera>();
            originalViewport = benchCamera.rect;
            originalOrtho = benchCamera.orthographicSize;
            try { store.Read(); }
            catch (Exception error) { Report("Не удалось прочитать пресеты", error); }
            if (store.Presets.Count > 0) Award(2, false);
            AwardPracticeProgress(false);
            AwardCourseProgress(false);
        }

        void Start()
        {
            if (PlayerPrefs.GetInt(IntroSeen) == 0) BeginTutorial();
        }

        void OnEnable()
        {
            if (bench != null)
            {
                bench.Stepped += SampleMeasurement;
                SyncPause();
            }
            if (audio) audio.enabled = true;
            if (benchCamera)
            {
                originalCameraMask = benchCamera.cullingMask;
                originalCameraEnabled = benchCamera.enabled;
                benchCamera.cullingMask |= 1; // Runtime models and particles use the Default layer.
                benchCamera.enabled = true;
            }
        }

        void OnDisable()
        {
            CloseModels();
            if (bench != null)
            {
                bench.Stepped -= SampleMeasurement;
                bench.Paused = pause;
            }
            if (audio) { audio.StopCounter(); audio.enabled = false; }
            if (!benchCamera) return;
            benchCamera.cullingMask = originalCameraMask;
            benchCamera.enabled = originalCameraEnabled;
            benchCamera.rect = originalViewport;
            benchCamera.orthographicSize = originalOrtho;
        }

        void Update()
        {
            fps = Mathf.Lerp(fps, 1 / Mathf.Max(.001f, Time.unscaledDeltaTime), .08f);
            scale = Mathf.Max(.1f, Mathf.Min(Screen.width / 1040f, Screen.height / 620f, 1f));
            width = Screen.width / scale;
            height = Screen.height / scale;
            field = new Rect(226, 71, width - 478, height - 116);
            audio.UpdateSoundscape(home && !gallery, !home && !gallery && dialog == Dialog.None);
            if (gallery)
            {
                PositionGalleryCamera();
                return;
            }
            benchCamera.pixelRect = new Rect(field.x * scale, (height - field.yMax) * scale, field.width * scale, field.height * scale);
            benchCamera.orthographicSize = Mathf.Max(5.65f, 9f * field.height / field.width);

            UpdateCompanion();
            if (home)
            {
                bool lockPreview = dialog == Dialog.None && hoveredExperiment >= 0;
                if (lockPreview && monitor.Current != hoveredExperiment) monitor.Select(hoveredExperiment);
                monitor.Tick(Time.unscaledDeltaTime, lockPreview);
                return;
            }
            if (dialog != Dialog.None) return;
            UpdateProgress();
            if (lesson != null && lesson.Observe())
            {
                audio.Complete();
                AwardPracticeProgress(true);
            }
            var previous = tutorial.Current;
            tutorial.Observe(bench, audio);
            if (previous != tutorial.Current && tutorial.Current == BenchTutorial.Stage.Complete) Award(9, true);
            if (previous != tutorial.Current && tutorial.Current == BenchTutorial.Stage.Detector)
            {
                var entries = EquipmentCatalog.Entries;
                for (int i = 0; i < entries.Count; i++)
                    if (entries[i].Tool == Tool.Detector)
                    {
                        catalogScroll = new Vector2(0, i / 2 * 71);
                        break;
                    }
            }
        }

        void SyncPause() => bench.Paused = pause || home || gallery || dialog != Dialog.None;

        void StartPreset(int index)
        {
            ClearMeasurements();
            lesson = null;
            experiment = null;
            showRadikHint = false;
            tutorial.End();
            bench.Preset(index);
            activeName = index < 0 ? "Своя сцена" : PresetNames[index];
            EnterLab();
        }

        void EnterLab()
        {
            home = false; hasEnteredLab = true; hoveredExperiment = -1; pause = false; pending = null; context = false; dragging = false;
            Open(Dialog.None);
        }

        void Open(Dialog next)
        {
            dialog = next;
            context = false;
            dragging = false;
            loadScroll = Vector2.zero;
            SyncPause();
        }

        void Report(string message, Exception error = null)
        {
            status = message;
            statusError = error != null;
            if (error != null) Debug.LogWarning(message + ". " + error.Message);
        }

        void OnGUI()
        {
            if (scale <= 0 || bench == null) return;
            InitStyles();
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            try
            {
                if (gallery) { DrawModels(); return; }
                if (home) DrawHome();
                else DrawLab();
                if (dialog != Dialog.None) DrawDialog();
                DrawAchievementToast();
            }
            finally { GUI.matrix = old; }
        }

        void DrawHome()
        {
            monitor.DrawCity(width, height);
            float menuWidth = Mathf.Min(width - 64, 1210);
            float x = (width - menuWidth) * .5f;
            float y = (height - 514) * .47f;
            const float navigation = 270;
            var console = MenuMonitor.FitCabinet(new Rect(x + navigation + 10, y - 31, menuWidth - navigation - 10, 410));
            monitor.Draw(console, monitor.ChannelName, small);

            Box(new Rect(x - 11, y + 71, navigation + 9, 325), new Color(.05f, .09f, .075f, .91f));
            monitor.DrawLogo(new Rect(x - 7, y + 10, navigation + 4, 58));
            GUI.enabled = dialog == Dialog.None;
            if (MenuKey(new Rect(x, y + 80, navigation - 8, 38), "Учебник", "Progress/Notebook", !hasEnteredLab)) Open(Dialog.Textbook);
            if (MenuKey(new Rect(x, y + 122, navigation - 8, 38), "Песочница", "Add")) StartPreset(-1);
            if (MenuKey(new Rect(x, y + 164, navigation - 8, 38), "Мои пресеты", "Folder")) Open(Dialog.Load);
            if (MenuKey(new Rect(x, y + 206, navigation - 8, 38), "Альманах", "Folder")) Open(Dialog.Almanac);
            if (MenuKey(new Rect(x, y + 248, navigation - 8, 38), "Достижения", "Check")) Open(Dialog.Achievements);
            if (MenuKey(new Rect(x, y + 290, navigation - 8, 38), "Настройки", "Settings")) Open(Dialog.Settings);
            if (MenuKey(new Rect(x, y + 332, navigation - 8, 38), "Гардероб Радика", "Folder")) Open(Dialog.Wardrobe);
            if (hasEnteredLab && MenuKey(new Rect(x, y + 374, navigation - 8, 30), "Продолжить", "Play", true)) EnterLab();
            if (MenuKey(new Rect(x + navigation + 193, y + 377, 135, 31), "Заявки", "Folder")) Open(Dialog.Jobs);
            if (MenuKey(new Rect(x + navigation + 336, y + 377, 145, 31), "Отладка", "Settings"))
            { OpenModels(); return; }
            if (MenuKey(new Rect(x + menuWidth - 182, y + 377, 179, 31), "Сменить эфир", "Play"))
            {
                hoveredExperiment = -1;
                monitor.Advance();
            }

            if (MenuKey(new Rect(x + navigation + 16, y + 377, 169, 31), "Случайный опыт", "Play")) StartExperiment(PickExperiment());
            GUI.Label(new Rect(x, y + 402, 210, 18), "Готовые опыты", small);
            float cardWidth = (menuWidth - 24) / 3;
            if (Event.current.type == EventType.Repaint) hoveredExperiment = -1;
            for (int i = 0; i < PresetNames.Length; i++)
            {
                Rect card = new Rect(x + i * (cardWidth + 12), y + 418, cardWidth, 86);
                if (Event.current.type == EventType.Repaint && GUI.enabled && card.Contains(Event.current.mousePosition))
                    hoveredExperiment = i;
                if (ExperimentCard(card, i)) StartPreset(i);
            }

            GUI.enabled = true;
            if (!statusError) return;
            Icon("Warning", new Rect(x, y + 517, 18, 18));
            GUI.Label(new Rect(x + 26, y + 515, menuWidth - 26, 22), status, small);
        }

        bool MenuKey(Rect rect, string caption, string icon, bool primary = false)
        {
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            DrawKey(pressed ? new Rect(rect.x, rect.y + 2, rect.width, rect.height - 2) : rect, hover, primary);
            Icon(icon, new Rect(rect.x + 14, rect.center.y - 8, 16, 16));
            float left = icon == null ? 14 : 41;
            GUI.Label(new Rect(rect.x + left, rect.center.y - 11, rect.width - left - 12, 22), caption, heading);
            if (pressed) audio.Click();
            return pressed;
        }

        static void DrawKey(Rect rect, bool hover, bool active)
        {
            Color metal = hover ? Highlight : Card;
            Color accent = hover ? Amber : active ? Green : Border;
            Fill(new Rect(rect.x + 3, rect.y + 5, rect.width - 3, rect.height - 1), Background);
            Fill(new Rect(rect.x + 4, rect.y, rect.width - 8, rect.height - 3), metal);
            Fill(new Rect(rect.x, rect.y + 4, rect.width, rect.height - 11), metal);
            Fill(new Rect(rect.x + 4, rect.y, rect.width - 8, 1), accent);
            Fill(new Rect(rect.x + 5, rect.y + 2, rect.width - 10, Mathf.Max(0, rect.height * .25f - 2)),
                new Color(1, 1, 1, hover ? .07f : .03f));
            Fill(new Rect(rect.x, rect.y + 4, active || hover ? 3 : 1, rect.height - 11), accent);
            Fill(new Rect(rect.x + 5, rect.yMax - 4, rect.width - 10, 1), Border);
            Fill(new Rect(rect.xMax - 12, rect.y + 7, 5, 2), accent);
        }

        bool ExperimentCard(Rect r, int index)
        {
            string art = index == 0 ? "PresetConcrete" : index == 1 ? "PresetOptics" : "PresetGraphite";
            string description = index == 0 ? "Толщина и поглощение" : index == 1 ?
                "Зеркало и магнитное поле" : "Замедление и вторичный поток";
            bool hovered = GUI.enabled && r.Contains(Event.current.mousePosition);
            bool pressed = GUI.Button(r, GUIContent.none, GUIStyle.none);
            DrawKey(r, hovered, monitor.MatchesPreset(index));
            Fill(new Rect(r.x + 11, r.y + 10, 54, 64), Background);
            Fill(new Rect(r.x + 72, r.y + 12, 1, 58), hovered ? Amber : Border);
            Icon("Progress/" + art, new Rect(r.x + 8, r.y + 11, 61, 62));
            GUI.Label(new Rect(r.x + 77, r.y + 16, r.width - 91, 25), PresetNames[index], heading);
            GUI.Label(new Rect(r.x + 77, r.y + 48, r.width - 91, 24), hovered ? "Запустить опыт →" : description, small);
            if (pressed) audio.Click();
            return pressed;
        }

        void BeginTutorial()
        {
            StartPreset(-1);
            catalogScroll = Vector2.zero;
            inspectorScroll = Vector2.zero;
            activeName = "Обучение";
            status = "";
            tutorial.Begin();
        }

        void EndTutorial()
        {
            tutorial.End();
            pending = null;
            activeName = "Своя сцена";
            PlayerPrefs.SetInt(IntroSeen, 1);
            PlayerPrefs.Save();
        }

        void DrawTutorial()
        {
            var stage = tutorial.Current;
            if (stage == BenchTutorial.Stage.Off) return;
            float w = Mathf.Min(490, field.width - 24);
            tutorialCard = new Rect(field.center.x - w / 2, field.y + 12, w, 151);
            Rect r = tutorialCard;
            Box(r, Background);
            Fill(new Rect(r.x, r.y, r.width, 2), Green);
            string caption, instructions, pose;
            switch (stage)
            {
                case BenchTutorial.Stage.Welcome:
                    caption = "Первая смена";
                    pose = "Guide";
                    instructions = "Привет! Я Радик. Слева каталог, в центре поле, справа настройки. Давай соберём установку и поймаем первые частицы.";
                    break;
                case BenchTutorial.Stage.Source:
                    caption = "1 из 4 · Поставь источник";
                    pose = "Guide";
                    instructions = "Привет! Радик на связи. Нажми «Капсульный» в каталоге, затем щёлкни по метке на поле. Источник пошлёт частицы вправо.";
                    break;
                case BenchTutorial.Stage.Detector:
                    caption = "2 из 4 · Поставь дозиметр";
                    pose = "Guide";
                    instructions = "Пора ловить частицы. Выбери «Дозиметр» в каталоге и поставь на метку справа от источника.";
                    break;
                case BenchTutorial.Stage.Reading:
                    caption = "3 из 4 · Получи первые попадания";
                    pose = "Idle";
                    instructions = "Нужно три попадания. Если дозиметр молчит, перетащи его на луч. Если симуляция на паузе, нажми «Продолжить».";
                    break;
                case BenchTutorial.Stage.Inspect:
                    caption = "4 из 4 · Посмотри показания";
                    pose = "Guide";
                    instructions = "Щёлкни по дозиметру на поле. Справа появится накопленная доза. Чем больше попаданий, тем выше число.";
                    break;
                default:
                    caption = "Дозиметр поймал частицы";
                    pose = "Proud";
                    instructions = "Есть сигнал! Щёлкни по дозиметру, чтобы увидеть дозу. ПКМ открывает действия с прибором.";
                    break;
            }
            DrawRadik(r, pose);
            GUI.Label(new Rect(r.x + 90, r.y + 10, r.width - 196, 24), caption, heading);
            GUI.Label(new Rect(r.x + 90, r.y + 42, r.width - 105, 66), instructions, body);
            if (stage == BenchTutorial.Stage.Welcome &&
                Button(new Rect(r.x + 90, r.y + 108, 136, 30), "Начать", "Play"))
                tutorial.Continue();
            if (Button(new Rect(r.xMax - 105, r.y + 108, 93, 30),
                stage == BenchTutorial.Stage.Complete ? "Готово" : "Пропустить"))
                EndTutorial();

            if (stage != BenchTutorial.Stage.Source && stage != BenchTutorial.Stage.Detector) return;
            Vector3 position = stage == BenchTutorial.Stage.Source || !tutorial.Source
                ? new Vector3(-3.2f, -1.4f, 0)
                : tutorial.Source.transform.position + tutorial.Source.transform.right * 2.4f;
            Vector2 point = Project(position);
            if (r.Contains(point) || !field.Contains(point)) return;
            for (int i = 0; i < 20; i++)
            {
                float angle = i * Mathf.PI / 10;
                Vector2 dot = point + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 18;
                Fill(new Rect(dot.x, dot.y, 3, 3), Amber);
            }
        }

        void DrawLab()
        {
            if (dialog == Dialog.None && Event.current.type == EventType.KeyDown && HandleShortcut(Event.current)) return;
            ClearOutsideField();
            DrawField();
            GUI.enabled = dialog == Dialog.None;
            Fill(new Rect(0, 0, width, 64), Background);
            Fill(new Rect(0, 62, width, 2), Border);
            if (Button(new Rect(12, 10, 103, 42), "Меню", "Radiation"))
            {
                if (tutorial.Current != BenchTutorial.Stage.Off) EndTutorial();
                home = true; pending = null; context = false; dragging = false; SyncPause();
            }
            for (int i = 0; i < 3; i++)
                if (Button(new Rect(125 + 79 * i, 10, 74, 42), PresetNames[i])) StartPreset(i);
            if (Button(new Rect(365, 10, 138, 42), pause ? "Продолжить" : "Пауза", pause ? "Play" : "Stop"))
            {
                pause = !pause; SyncPause();
            }
            if (Button(new Rect(510, 10, 89, 42), "Сброс")) { CancelMeasurement(); bench.Restart(); }
            if (Button(new Rect(width - 428, 10, 116, 42), "Сохранить", "Save")) Open(Dialog.Save);
            if (Button(new Rect(width - 306, 10, 111, 42), "Открыть", "Folder")) Open(Dialog.Load);
            if (Button(new Rect(width - 189, 10, 56, 42), "", "Stats", "Замеры")) {
                if (experiment == null && lesson == null && tutorial.Current == BenchTutorial.Stage.Off) showMeasurements = true;
                else Open(Dialog.Stats);
            }
            if (Button(new Rect(width - 126, 10, 56, 42), "", "Settings", "Настройки")) Open(Dialog.Settings);
            if (Button(new Rect(width - 63, 10, 51, 42), "", "Help", "Управление")) Open(Dialog.Help);
            if (Event.current.type == EventType.Repaint && !string.IsNullOrEmpty(GUI.tooltip))
                GUI.Label(new Rect(width - 247, height - 31, 235, 22), GUI.tooltip, small);

            GUI.enabled = dialog == Dialog.None && !measuring;
            DrawCatalog(new Rect(8, 71, 211, height - 116));
            DrawInspector(new Rect(width - 244, 71, 236, height - 116));
            Fill(new Rect(0, height - 39, width, 39), Background);
            Icon(statusError ? "Warning" : pending != null ? "Add" : status.Length > 0 ? "Check" : "Radiation",
                new Rect(15, height - 30, 18, 18));
            string hint = pending != null ? "ЛКМ для установки: " + pending.Name + "  ·  Esc отменяет" :
                status.Length > 0 ? status : "ЛКМ — выделить и перетащить  ·  ПКМ — действия";
            GUI.Label(new Rect(42, height - 31, width - 430, 25), hint, small);
            GUI.Label(new Rect(width - 392, height - 31, 382, 25),
                $"{activeName}    ·    ×{bench.Speed:0.##}    ·    {fps:F0} FPS    ·    {bench.Count} частиц", small);

            GUI.enabled = dialog == Dialog.None;
            DrawTutorial();
            if (lesson != null) DrawLesson();
            if (experiment != null) DrawExperiment();
            DrawHover();
            DrawMeasurements();
            DrawCompanion();
            if (context && dialog == Dialog.None) DrawContext();
            if (dialog == Dialog.None && !home) HandleField();
            GUI.enabled = true;
        }

        void DrawField()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.BeginGroup(field);
            if (grid)
            {
                var color = new Color(.3f, .65f, .42f, .17f);
                Vector2 zero = Project(Vector3.zero) - field.position;
                Vector2 step = Project(Vector3.right) - field.position - zero;
                float interval = step.x;
                if (interval > 6)
                {
                    for (float x = Mathf.Repeat(zero.x, interval); x < field.width; x += interval)
                        Fill(new Rect(x, 0, 1, field.height), color);
                    for (float y = Mathf.Repeat(zero.y, interval); y < field.height; y += interval)
                        Fill(new Rect(0, y, field.width, 1), color);
                }
            }
            GUI.EndGroup();
            Outline(field, Border);
        }

        Vector2 Project(Vector3 point)
        {
            Vector3 projected = benchCamera.WorldToScreenPoint(point);
            return new Vector2(projected.x / scale, (Screen.height - projected.y) / scale);
        }

        void HandleField()
        {
            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (context || pending != null) { context = false; pending = null; }
                else { if (tutorial.Current != BenchTutorial.Stage.Off) EndTutorial(); home = true; SyncPause(); }
                e.Use();
                return;
            }
            if (e.rawType == EventType.MouseUp) dragging = false;
            Vector2 pos = e.mousePosition;
            if (measuring || showMeasurements && measurementCard.Contains(pos) && !dragging) return;
            if ((experiment != null || lesson != null || tutorial.Current != BenchTutorial.Stage.Off) && tutorialCard.Contains(pos) && !dragging) return;
            if (e.type == EventType.MouseDown && context)
            {
                if (ContextRect().Contains(pos)) return;
                context = false;
            }
            bool drag = dragging && e.type == EventType.MouseDrag && e.button == 0;
            if (!drag && (e.type != EventType.MouseDown || !field.Contains(pos))) return;

            Ray ray = benchCamera.ScreenPointToRay(new Vector3(pos.x * scale, Screen.height - pos.y * scale));
            var plane = new Plane(Vector3.forward, Vector3.zero);
            if (!plane.Raycast(ray, out float distance)) return;
            Vector3 world = ray.GetPoint(distance);
            if (drag) bench.Move(SnapToDecor(world + dragOffset, e.shift));
            else if (e.button == 1)
            {
                pending = null;
                bench.Pick(world);
                if (bench.Selected && !IsStation(bench.Selected)) { context = true; contextAnchor = pos; }
            }
            else if (e.button == 0)
            {
                if (pending != null)
                {
                    var placed = bench.Place(pending.Tool, pending.Tool == Tool.Decor ? world : SnapToDecor(world, e.shift), pending.Style);
                    lesson?.Placed(placed);
                    if (tutorial.Current == BenchTutorial.Stage.Detector && placed.Type == Tool.Detector)
                        bench.Pick(new Vector3(0, 20));
                    audio.Place();
                    pending = null;
                    inspectorScroll = Vector2.zero;
                }
                else
                {
                    var before = bench.Selected;
                    bench.Pick(world);
                    if (before != bench.Selected) inspectorScroll = Vector2.zero;
                    dragging = bench.Selected;
                    if (dragging && IsStation(bench.Selected)) dragging = false;
                    if (dragging && experiment != null && !experiment.CanMove(bench.Selected)) dragging = false;
                    if (dragging) dragOffset = bench.Selected.transform.position - world;
                }
            }
            e.Use();
        }

        Rect ContextRect() => new Rect(Mathf.Clamp(contextAnchor.x, field.x, field.xMax - 178),
            Mathf.Clamp(contextAnchor.y, field.y, field.yMax - 193), 178, 185);

        void DrawContext()
        {
            var device = bench.Selected;
            if (!device) { context = false; return; }
            Rect r = ContextRect();
            Box(r, Background);
            GUI.Label(new Rect(r.x + 11, r.y + 5, 155, 23), EquipmentCatalog.Find(device.Type, device.Style).Name, heading);
            if (Button(new Rect(r.x + 8, r.y + 33, 162, 30), "Редактировать", "Settings"))
            { inspectorScroll = Vector2.zero; context = false; }
            if (Button(new Rect(r.x + 8, r.y + 70, 162, 30), "Дублировать", "Add"))
            { bench.Duplicate(); audio.Place(); context = false; }
            GUI.enabled = true;
            if (Button(new Rect(r.x + 8, r.y + 107, 162, 30), "Повернуть на 45°"))
            { device.Angle += 45; context = false; }
            GUI.enabled = experiment == null || experiment.CanRemove(device);
            if (Button(new Rect(r.x + 8, r.y + 144, 162, 30), "Удалить", "Warning"))
            { RemoveSelected(); context = false; }
            GUI.enabled = true;
        }

        void DrawCatalog(Rect r)
        {
            Box(r, Panel);
            Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, 38), Card);
            Icon("Add", new Rect(r.x + 12, r.y + 13, 18, 18));
            GUI.Label(new Rect(r.x + 38, r.y + 9, 162, 27), "Оборудование", heading);
            Rect scroll = new Rect(r.x + 8, r.y + 45, r.width - 15, r.height - 52);
            var entries = EquipmentCatalog.Entries;
            bool withinCatalog = scroll.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint) catalogHover = null;
            catalogScroll = GUI.BeginScrollView(scroll, catalogScroll,
                new Rect(0, 0, 177, ((entries.Count + 1) / 2) * 71), false, true);
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                bool tutorialTarget = tutorial.Current == BenchTutorial.Stage.Source && entry.Tool == Tool.Source && entry.Style == 3 ||
                    tutorial.Current == BenchTutorial.Stage.Detector && entry.Tool == Tool.Detector;
                Rect tile = new Rect(i % 2 * 89, i / 2 * 71, 85, 66);
                if (withinCatalog && tile.Contains(Event.current.mousePosition) && Event.current.type == EventType.Repaint)
                    catalogHover = entry;
                string label = job < 0 ? entry.Name : $"{entry.Name} · {Price(entry.Tool)}";
                if (!Tile(tile, label, entry.Icon, entry == pending || tutorialTarget)) continue;
                pending = pending == entry ? null : entry;
                context = false;
                status = "";
            }
            GUI.EndScrollView();
        }

        void DrawInspector(Rect r)
        {
            Box(r, Panel);
            Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, 38), Card);
            GUI.Label(new Rect(r.x + 13, r.y + 9, 209, 27), "Свойства", heading);
            var device = bench.Selected;
            if (!device)
            {
                GUI.Label(new Rect(r.x + 13, r.y + 52, 202, 44), "Щёлкни по прибору на поле, чтобы открыть настройки.", body);
                return;
            }

            if (IsStation(device))
            {
                GUI.Label(new Rect(r.x + 13, r.y + 52, 202, 44), "Этот прибор закреплён условиями заявки.", body);
                return;
            }
            var entry = EquipmentCatalog.Find(device.Type, device.Style);
            var data = device.Settings;
            Rect scroll = new Rect(r.x + 9, r.y + 43, r.width - 14, r.height - 49);
            float contentHeight = device.Type == Tool.Source ? 565 : 390;
            inspectorScroll = GUI.BeginScrollView(scroll, inspectorScroll, new Rect(0, 0, 193, contentHeight), false, false);
            Fill(new Rect(0, 0, 193, 43), Card);
            Icon(entry.Icon, new Rect(5, 2, 40, 40));
            GUI.Label(new Rect(52, 8, 143, 26), entry.Name, heading);
            float y = 49;
            device.Angle = Slider(ref y, "Угол", device.Angle, -180, 180, "°", 0);
            bool canResize = experiment == null || experiment.CanResize(device);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && canResize;
            var size = device.transform.localScale;
            size.x = Slider(ref y, "Ширина", size.x, .1f, 4, "×");
            size.y = Slider(ref y, "Высота", size.y, .1f, 4, "×");
            size.z = Slider(ref y, "Глубина", size.z, .1f, 4, "×");
            device.transform.localScale = size;
            GUI.enabled = previousEnabled;

            switch (device.Type)
            {
                case Tool.Source:
                    if (Button(new Rect(5, y, 186, 32), data.enabled ? "Источник включён" : "Источник выключен",
                        data.enabled ? "Check" : "Stop")) data.enabled = !data.enabled;
                    y += 40;
                    GUI.Label(new Rect(5, y, 186, 23), "Поток · " + ModeNames[(int)device.Mode], body);
                    y += 31;
                    data.rate = Slider(ref y, "Частиц в секунду", data.rate, 1, 350, "", 0);
                    data.particleSpeed = Slider(ref y, "Скорость частиц", data.particleSpeed, 1, 16);
                    if (device.Mode == Shape.Cone)
                        data.coneAngle = Slider(ref y, "Полуугол конуса", data.coneAngle, 2, 75, "°", 0);
                    data.lifeMin = Slider(ref y, "Мин. время жизни", data.lifeMin, .2f, data.lifeMax, " с");
                    data.lifeMax = Slider(ref y, "Макс. время жизни", data.lifeMax, data.lifeMin, 9, " с");
                    data.charge = Slider(ref y, "Заряд", data.charge, -2, 2);
                    break;
                case Tool.Decor:
                    if (device.Style == 3)
                    {
                        if (Button(new Rect(5, y, 186, 32), data.enabled ? "Свет включён" : "Свет выключен",
                            data.enabled ? "Check" : "Stop")) data.enabled = !data.enabled;
                        y += 42;
                        data.power = Slider(ref y, "Яркость", data.power, .1f, 3);
                        data.coneAngle = Slider(ref y, "Рассеивание", data.coneAngle, 25, 105, "°", 0);
                    }
                    else
                    {
                        GUI.Label(new Rect(5, y, 186, 63), "Удерживай Shift при размещении прибора рядом, чтобы привязать его к опоре.", body);
                    }
                    break;
                case Tool.Concrete: data.power = Slider(ref y, "Поглощение", data.power, 0, 6); break;
                case Tool.Magnet: data.power = Slider(ref y, "Сила и полярность", data.power, -8, 8); break;
                case Tool.Gas: data.power = Slider(ref y, "Замедление", data.power, 0, 4); break;
                case Tool.Graphite:
                    data.threshold = Slider(ref y, "Порог эмиссии", data.threshold, 1, 100, "", 0);
                    GUI.Label(new Rect(5, y, 187, 25), device.Dose >= data.threshold ? "Вторичная эмиссия идёт" : "Накопление дозы", small);
                    y += 28;
                    goto case Tool.Detector;
                case Tool.Detector:
                    GUI.Label(new Rect(5, y, 187, 25), $"Доза: {device.Dose:F0} попаданий", body);
                    break;
            }
            GUI.EndScrollView();
        }

        float Slider(ref float y, string label, float value, float min, float max, string suffix = "", int digits = 1)
        {
            GUI.Label(new Rect(5, y, 190, 19), label + "   " + value.ToString("F" + digits) + suffix, small);
            float result = Mathf.Approximately(min, max) ? min : GUI.HorizontalSlider(new Rect(6, y + 23, 185, 17), value, min, max);
            y += 43;
            return result;
        }

        void DrawDialog()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                if (dialog == Dialog.Settings) PlayerPrefs.Save();
                Open(Dialog.None); Event.current.Use(); return;
            }
            Fill(new Rect(0, 0, width, height), new Color(0, 0, 0, .58f));
            if (dialog == Dialog.Jobs) { DrawJobs(); return; }
            if (dialog == Dialog.Wardrobe) { GUI.enabled = true; DrawWardrobe(); return; }
            if (dialog == Dialog.Settings) { GUI.enabled = true; DrawSettings(); return; }
            if (dialog == Dialog.Almanac) { DrawAlmanac(); return; }
            if (dialog == Dialog.Textbook) { DrawTextbook(); return; }
            if (dialog == Dialog.Achievements) { DrawAchievements(); return; }
            Rect r = new Rect((width - 490) / 2, (height - 370) / 2, 490, 370);
            GUI.enabled = true;
            string label = dialog == Dialog.Save ? "Сохранить пресет" : dialog == Dialog.Load ? "Мои пресеты" :
                dialog == Dialog.Stats ? "Статистика" : "Управление";
            string icon = dialog == Dialog.Save ? "Save" : dialog == Dialog.Load ? "Folder" :
                dialog == Dialog.Stats ? "Stats" : "Help";
            DrawMenuWindow(r, label, icon);
            if (Button(new Rect(r.xMax - 49, r.y + 12, 36, 34), "×")) { Open(Dialog.None); return; }

            switch (dialog)
            {
                case Dialog.Help:
                    GUI.Label(new Rect(r.x + 22, r.y + 57, 444, 243),
                        "ЛКМ — выбрать или перетащить. ПКМ — действия. Esc — отменить размещение или выйти в меню.\n\n" +
                        "Del — удалить. R — поворот на 15°. Shift+R — на 5°. Alt — повернуть в другую сторону. Ctrl+D — дублировать.\n\n" +
                        "Пробел — пауза. 1–9 — скорость от ×0,05 до ×8. 5 — обычная скорость. G — сетка. Backspace — сброс частиц и дозы.\n\n" +
                        "Ctrl+S — сохранить. Ctrl+O — открыть. F1 — эта справка.", body);
                    if (Button(new Rect(r.x + 22, r.yMax - 58, 230, 40), "Начать обучение", "Help")) BeginTutorial();
                    break;
                case Dialog.Stats:
                    GUI.Label(new Rect(r.x + 22, r.y + 63, 444, 125),
                        $"{fps:F0} кадров/с\n{bench.Count} активных частиц\n{bench.Devices} приборов", body);
                    break;
                case Dialog.Save:
                    GUI.Label(new Rect(r.x + 22, r.y + 58, 444, 44), "Введи имя. Сохранение под тем же именем обновит расстановку.", body);
                    saveName = GUI.TextField(new Rect(r.x + 22, r.y + 115, 442, 35), saveName, 48, input);
                    GUI.enabled = !string.IsNullOrWhiteSpace(saveName);
                    if (Button(new Rect(r.x + 22, r.y + 172, 178, 43), "Сохранить", "Save"))
                    {
                        try
                        {
                            string name = saveName.Trim();
                            store.Save(bench.Capture(name));
                            Award(2, true);
                            activeName = name;
                            Report("Пресет сохранён");
                            Open(Dialog.None);
                        }
                        catch (Exception error) { Report("Не удалось сохранить пресет", error); }
                    }
                    GUI.enabled = true;
                    break;
                case Dialog.Load:
                    if (store.Presets.Count == 0)
                        GUI.Label(new Rect(r.x + 22, r.y + 63, 430, 56), "Здесь появятся расстановки, которые ты сохранишь в лаборатории.", body);
                    var slot = new Rect(r.x + 22, r.y + 62, 444, 240);
                    PresetData chosen = null;
                    loadScroll = GUI.BeginScrollView(slot, loadScroll,
                        new Rect(0, 0, 421, store.Presets.Count * 45), false, false);
                    for (int i = 0; i < store.Presets.Count; i++)
                    {
                        var preset = store.Presets[i];
                        if (Button(new Rect(0, i * 45, 417, 39), preset.name, "Folder")) chosen = preset;
                    }
                    GUI.EndScrollView();
                    if (chosen != null)
                    {
                        tutorial.End();
                        lesson = null;
                        experiment = null;
                        ClearMeasurements();
                        bench.Restore(chosen);
                        activeName = chosen.name;
                        saveName = chosen.name;
                        Report("Пресет загружен");
                        EnterLab();
                    }
                    break;
            }
            if (statusError) GUI.Label(new Rect(r.x + 22, r.yMax - 38, 444, 28), status, small);
        }

        void InitStyles()
        {
            if (body != null) return;
            body = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, alignment = TextAnchor.UpperLeft };
            body.normal.textColor = Text;
            small = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            small.normal.textColor = Muted;
            heading = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            heading.normal.textColor = Text;
            button = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold };
            button.normal.textColor = button.hover.textColor = button.active.textColor = Text;
            button.normal.background = button.hover.background = button.active.background = button.focused.background = null;
            button.alignment = TextAnchor.MiddleCenter;
            tab = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
            input = new GUIStyle(GUI.skin.textField) { fontSize = 16, padding = new RectOffset(9, 9, 7, 5) };
        }

        bool Button(Rect r, string text, string icon = null, string tooltip = null)
        {
            bool hovered = GUI.enabled && r.Contains(Event.current.mousePosition);
            Color buttonColor = hovered || GUI.backgroundColor == Green ? Highlight : Card;
            Box(r, buttonColor);
            bool clicked = GUI.Button(r, new GUIContent(icon != null && text.Length > 0 ? "     " + text : text, tooltip), button);
            if (clicked) audio.Click();
            if (icon != null)
            {
                float x = text.Length == 0 ? r.center.x - 10 : r.x + 7;
                Icon(icon, new Rect(x, r.center.y - 10, 20, 20));
            }
            return clicked;
        }

        bool Tile(Rect r, string label, string icon, bool selected)
        {
            Box(r, selected ? Border : Card);
            if (selected) Outline(r, Green);
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (!selected && GUI.enabled && r.Contains(Event.current.mousePosition)) Outline(r, Muted);
            Icon(icon, new Rect(r.x + 9, r.y + 5, r.width - 18, r.height - 25));
            GUI.Label(new Rect(r.x + 1, r.yMax - 20, r.width - 2, 18), label, tab);
            if (clicked) audio.Click();
            return clicked;
        }

        void Icon(string name, Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (string.IsNullOrEmpty(name)) return;
            if (!icons.TryGetValue(name, out var icon))
            {
                icon = Resources.Load<Texture2D>("Radiat/" + name);
                icons.Add(name, icon);
            }
            if (icon) GUI.DrawTexture(r, icon, ScaleMode.ScaleToFit, true);
        }

        static void Box(Rect r, Color color) { Fill(r, color); Outline(r, Border); }
        static void Outline(Rect r, Color color)
        {
            Fill(new Rect(r.x, r.y, r.width, 1), color);
            Fill(new Rect(r.x, r.yMax - 1, r.width, 1), color);
            Fill(new Rect(r.x, r.y, 1, r.height), color);
            Fill(new Rect(r.xMax - 1, r.y, 1, r.height), color);
        }
        static void Fill(Rect r, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
