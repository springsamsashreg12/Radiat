using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel
    {
        ItemLesson lesson;
        int bookIndex;
        Vector2 bookScroll;
        EquipmentCatalog.Entry catalogHover, hoverEntry;
        BenchDevice hoverDevice;
        float hoverSince;

        void DrawAlmanac()
        {
            GUI.enabled = true;
            Rect book = new Rect((width - 822) / 2, (height - 502) / 2, 822, 502);
            DrawMenuWindow(book, "Альманах оборудования", "Progress/Notebook");
            if (Button(new Rect(book.xMax - 56, book.y + 10, 40, 33), "×"))
            { Open(Dialog.None); return; }

            var entries = EquipmentCatalog.Entries;
            int completed = CountPractices();
            GUI.Label(new Rect(book.x + 22, book.y + 49, 240, 23),
                $"Практикумы   {completed} / {PracticeTotal()}", small);
            DrawProgressLine(new Rect(book.x + 22, book.y + 73, 220, 3), completed, PracticeTotal());
            Fill(new Rect(book.x + 269, book.y + 81, 1, 396), Border);
            Rect list = new Rect(book.x + 15, book.y + 83, 245, book.height - 102);
            bookScroll = GUI.BeginScrollView(list, bookScroll, new Rect(0, 0, 221, entries.Count * 40), false, true);
            for (int i = 0; i < entries.Count; i++)
            {
                Rect row = new Rect(0, i * 40, 219, 36);
                bool clicked = GUI.Button(row, GUIContent.none, GUIStyle.none);
                DrawKey(row, row.Contains(Event.current.mousePosition), i == bookIndex);
                Icon(entries[i].Icon, new Rect(7, row.y + 4, 28, 28));
                GUI.Label(new Rect(44, row.y + 7, 145, 23), entries[i].Name, body);
                if (ItemLesson.Passed(entries[i])) Icon("Check", new Rect(193, row.y + 11, 12, 12));
                if (clicked) { bookIndex = i; audio.Click(); }
            }
            GUI.EndScrollView();

            var item = entries[bookIndex];
            float x = book.x + 283, y = book.y + 82;
            Box(new Rect(x, y, 110, 110), Background);
            for (int k = 1; k < 9; k++)
            {
                Fill(new Rect(x + 12 * k, y + 1, 1, 108), new Color(.32f, .54f, .42f, .18f));
                Fill(new Rect(x + 1, y + 12 * k, 108, 1), new Color(.32f, .54f, .42f, .18f));
            }
            Icon(item.Icon, new Rect(x + 10, y + 10, 90, 90));
            Fill(new Rect(x, y + 109, 110, 2), Amber);
            GUI.Label(new Rect(x + 129, y + 27, 343, 28), item.Name, heading);
            GUI.Label(new Rect(x + 129, y + 60, 343, 22), Family(item.Tool), small);
            Fill(new Rect(x, y + 134, 512, 1), Border);
            GUI.Label(new Rect(x, y + 143, 500, 48), item.Description, body);
            GUI.Label(new Rect(x, y + 193, 500, 55), FieldNote(item), body);
            if (item.Tool == Tool.Decor)
            {
                GUI.Label(new Rect(x, y + 247, 500, 29), "Установка в песочнице", heading);
                if (MenuKey(new Rect(x, y + 292, 291, 44), "Выбрать для установки", "Add", true))
                {
                    EnterLab();
                    pending = item;
                    catalogScroll = new Vector2(0, (bookIndex / 2) * 71);
                }
                return;
            }
            Fill(new Rect(x, y + 249, 512, 96), Background);
            Fill(new Rect(x, y + 249, 2, 96), Amber);
            GUI.Label(new Rect(x + 12, y + 257, 509, 22), "Практическое задание", heading);
            GUI.Label(new Rect(x + 12, y + 285, 484, 57), Goal(item.Tool), body);
            string action = ItemLesson.Passed(item) ? "Повторить практикум" : "Пройти практикум";
            if (MenuKey(new Rect(x, y + 354, 291, 44), action, "Play", true))
            {
                StartPreset(-1);
                lesson = new ItemLesson(bench, item);
                activeName = item.Name;
                pending = item;
                catalogScroll = new Vector2(0, (bookIndex / 2) * 71);
                inspectorScroll = Vector2.zero;
                status = "";
            }
        }

        static string FieldNote(EquipmentCatalog.Entry item)
        {
            return item.Tool switch
            {
                Tool.Source when item.Style == 1 => "Проверка: расставь датчики кольцом на равном расстоянии. После долгого замера сравни накопленные дозы.",
                Tool.Source when item.Style == 3 => "Проверка: чуть поверни капсулу. Дальний датчик теряет луч раньше ближнего — один и тот же угол даёт разное смещение.",
                Tool.Source => "Проверка: поставь магнит поперёк конуса и сравни с источником другого заряда. Куда сместится середина потока?",
                Tool.Concrete => "Проверка: измерь поток за образцом за десять секунд. Сбрось дозу, удвой толщину и повтори замер за такое же время.",
                Tool.Wall => "Проверка: проведи датчиком за краем преграды. По первому попаданию можно найти границу тени.",
                Tool.Mirror when item.Style == 1 => "Проверка: один датчик оставь на продолжении луча, второй поставь на отражённую ветвь. Сравни показания после сотни частиц.",
                Tool.Mirror => "Проверка: поставь датчик на отражённый луч и чуть поверни зеркало. Небольшой поворот грани заметнее всего на дальнем конце трассы.",
                Tool.Magnet => "Проверка: пропусти луч сначала через центр поля, затем вдоль его края. Сравни, где он оказывается после выхода.",
                Tool.Gas => "Проверка: сравни расстояния между соседними точками перед облаком и внутри него. Чем медленнее поток, тем плотнее выглядит след.",
                Tool.Graphite => "Проверка: оставь дозиметр сбоку от первичного луча. Когда стержень наберёт дозу, сюда начнут долетать вторичные частицы.",
                Tool.Detector => "Проверка: сравни прирост показаний за два равных интервала. Так можно отличить ослабление потока от просто короткого замера.",
                _ => item.Style == 3 ? "Попробуй узкий свет для одного прибора и широкий для всей установки." : "Используй крепления как постоянные метки, чтобы повторять замеры с прежней расстановкой."
            };
        }

        static string Family(Tool tool)
        {
            switch (tool)
            {
                case Tool.Decor: return "Декорация";
                case Tool.Source: return "Излучатель";
                case Tool.Concrete: return "Поглощающая преграда";
                case Tool.Wall: return "Глухая преграда";
                case Tool.Mirror: return "Отражатель";
                case Tool.Magnet: return "Магнитное поле";
                case Tool.Gas: return "Газовая зона";
                case Tool.Graphite: return "Вторичный источник";
                default: return "Измеритель дозы";
            }
        }

        static string Goal(Tool tool)
        {
            switch (tool)
            {
                case Tool.Source: return "Направь излучение к дозиметру и получи три попадания.";
                case Tool.Mirror: return "Поверни отражатель и проследи путь луча после столкновения.";
                case Tool.Concrete: return "Увеличь толщину материала и добейся поглощения частиц.";
                case Tool.Wall: return "Перекрой луч и останови пять частиц.";
                case Tool.Magnet: return "Поменяй полярность поля работающего прибора.";
                case Tool.Gas: return "Усиль торможение в газе и наблюдай за плотностью потока.";
                case Tool.Graphite: return "Облучи стержень до начала вторичной эмиссии.";
                default: return "Помести сферу в поток и зарегистрируй пять попаданий.";
            }
        }

        void DrawLesson()
        {
            float w = Mathf.Min(495, field.width - 24);
            tutorialCard = new Rect(field.center.x - w / 2, field.y + 10, w, 136);
            Rect r = tutorialCard;
            if (!lesson.Done)
            {
                Vector2 target = Project(lesson.Target);
                Color marker = new Color(.92f, .78f, .43f, .75f);
                for (int i = 0; i < 20; i++)
                {
                    float theta = i * Mathf.PI / 10;
                    Vector2 p = target + new Vector2(Mathf.Cos(theta), Mathf.Sin(theta)) * 23;
                    Fill(new Rect(p.x, p.y, 2, 2), marker);
                }
            }
            Box(r, Background);
            Fill(new Rect(r.x, r.y, r.width, 2), lesson.Done ? Green : Amber);
            DrawRadik(r, lesson.Done ? "Proud" : pending != null ? "Guide" : "Think");
            GUI.Label(new Rect(r.x + 90, r.y + 10, w - 248, 25), lesson.Entry.Name, heading);
            GUI.Label(new Rect(r.x + 90, r.y + 43, w - 105, 56),
                showRadikHint && !lesson.Done ? lesson.Explanation : lesson.Instruction, body);
            if (!lesson.Done && Button(new Rect(r.xMax - 114, r.y + 102, 102, 27),
                showRadikHint ? "К заданию" : "Почему?"))
                showRadikHint = !showRadikHint;
            if (Button(new Rect(r.xMax - 151, r.y + 8, 140, 28), "К альманаху"))
            {
                lesson = null;
                pending = null;
                home = true;
                Open(Dialog.Almanac);
            }
        }

        void DrawHover()
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector2 mouse = Event.current.mousePosition;
            EquipmentCatalog.Entry entry = catalogHover;
            BenchDevice device = null;
            bool onCard = (experiment != null || lesson != null || tutorial.Current != BenchTutorial.Stage.Off) && tutorialCard.Contains(mouse);
            if (dialog != Dialog.None || context || dragging || onCard) entry = null;
            else if (field.Contains(mouse) && pending == null)
            {
                Ray ray = benchCamera.ScreenPointToRay(new Vector3(mouse.x * scale, Screen.height - mouse.y * scale));
                var plane = new Plane(Vector3.forward, Vector3.zero);
                if (plane.Raycast(ray, out float distance))
                {
                    Vector3 world = ray.GetPoint(distance);
                    var equipment = bench.Equipment;
                    for (int i = equipment.Count - 1; i >= 0; i--)
                    {
                        if (!equipment[i].Contains(world)) continue;
                        device = equipment[i];
                        entry = EquipmentCatalog.Find(device.Type, device.Style);
                        break;
                    }
                }
            }
            if (entry != hoverEntry || device != hoverDevice)
            {
                hoverEntry = entry; hoverDevice = device; hoverSince = Time.unscaledTime;
            }
            if (entry == null || Time.unscaledTime - hoverSince < .38f) return;
            const float w = 274;
            string note = entry.Description;
            if (device && (device.Type == Tool.Detector || device.Type == Tool.Graphite))
                note += $"  Доза: {device.Dose:F0}.";
            float h = 45 + body.CalcHeight(new GUIContent(note), w - 24);
            float x = mouse.x + 17, y = mouse.y + 20;
            if (x + w > width - 8) x = mouse.x - w - 13;
            if (y + h > height - 8) y = mouse.y - h - 10;
            Rect r = new Rect(Mathf.Max(6, x), Mathf.Max(6, y), w, h);
            Box(r, Background);
            Fill(new Rect(r.x, r.y, 3, r.height), Green);
            GUI.Label(new Rect(r.x + 12, r.y + 6, w - 24, 25), entry.Name, heading);
            GUI.Label(new Rect(r.x + 12, r.y + 35, w - 24, h - 35), note, body);
        }
    }
}
