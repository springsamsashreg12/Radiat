using UnityEngine;
using System.Collections.Generic;

namespace Radiat
{
    public partial class BenchPanel
    {
        TextbookExperiment experiment;
        readonly Queue<int> achievementQueue = new Queue<int>();
        int toastAchievement;
        Vector2 achievementScroll, textbookScroll;
        const float ToastDuration = 4.5f;
        float achievementUntil;

        static readonly string[] LessonIcons = { "Aim", "Bend", "Emission", "Split", "Slow", "Periscope", "ColdTurn", "Return" };
        int lastExperiment = -1;

        int PickExperiment()
        {
            var pool = new List<int>();
            for (int i = 0; i < TextbookExperiment.Names.Length; i++)
                if (!TextbookExperiment.Passed(i) && i != lastExperiment) pool.Add(i);
            if (pool.Count == 0 && lastExperiment >= 0 && !TextbookExperiment.Passed(lastExperiment)) return lastExperiment;
            if (pool.Count == 0)
                for (int i = 0; i < TextbookExperiment.Names.Length; i++)
                    if (i != lastExperiment) pool.Add(i);
            return pool[companionRandom.Next(pool.Count)];
        }

        void StartExperiment(int index)
        {
            StartPreset(-1);
            lastExperiment = index;
            experiment = new TextbookExperiment(bench, index);
            activeName = TextbookExperiment.Names[index];
            status = "";
        }

        static readonly string[] AchievementNames =
        {
            "Первый сигнал", "Рабочая тетрадь", "Свой эксперимент",
            "Поворот за угол", "Вторичная эмиссия", "Полный курс", "Знаток оборудования",
            "Сотня щелчков", "Три датчика", "Радик одобряет", "Самостоятельная работа", "Лаборант", "Два адресата", "Тихий ход", "Двойной рикошет", "Холодный след", "Возврат отправителю"
        };

        static readonly string[] AchievementGoals =
        {
            "Поймай хотя бы одну частицу дозиметром.",
            "Пройди один практикум из альманаха.",
            "Сохрани свою расстановку в пресет.",
            "Пройди средний опыт из учебника.",
            "Пройди продвинутый опыт из учебника.",
            "Пройди все опыты из учебника.",
            "Пройди практикум по каждому предмету.",
            "Накопи 100 попаданий в одном дозиметре.",
            "Получи сигнал в трёх дозиметрах одновременно на одной сцене.",
            "Пройди основы управления с Радиком.",
            "Заверши любой опыт из учебника, не открывая подсказку.",
            "Пройди пять разных практикумов из альманаха.",
            "Раздели луч в опыте «Два канала».", "Пройди «Медленный поток».", "Собери рабочий перископ.",
            "Заверши «Холодный поворот».", "Замкни маршрут в опыте «Обратный рейс»."
        };

        static readonly string[] AchievementKeys =
        {
            "Signal", "Practice", "Preset", "Optics", "Secondary", "Course", "Equipment",
            "Hundred", "Array", "RadikGuide", "Independent", "Assistant", "Split", "Slow", "Periscope", "ColdTurn", "Return"
        };

        static bool HasAchievement(int i) => PlayerPrefs.GetInt("Radiat.Achievement." + AchievementKeys[i]) == 1;

        void Award(int i, bool notify)
        {
            if (HasAchievement(i)) return;
            PlayerPrefs.SetInt("Radiat.Achievement." + AchievementKeys[i], 1);
            PlayerPrefs.Save();
            if (!notify) return;
            achievementQueue.Enqueue(i);
        }

        void UpdateProgress()
        {
            if (!HasAchievement(0) || !HasAchievement(7) || !HasAchievement(8))
            {
                int active = 0;
                foreach (var device in bench.Equipment)
                {
                    if (device.Type != Tool.Detector || device.Dose <= 0) continue;
                    active++;
                    if (device.Dose >= 100) Award(7, true);
                }
                if (active > 0) Award(0, true);
                if (active >= 3) Award(8, true);
            }

            if (experiment != null && experiment.Observe())
            {
                audio.Complete();
                AwardCourseProgress(true);
                if (!experiment.HintUsed) Award(10, true);
            }
        }

        void AwardPracticeProgress(bool notify)
        {
            int count = CountPractices();
            if (count > 0) Award(1, notify);
            if (count >= 5) Award(11, notify);
            if (count == PracticeTotal()) Award(6, notify);
        }

        void AwardCourseProgress(bool notify)
        {
            for (int i = 3; i < TextbookExperiment.Names.Length; i++)
                if (TextbookExperiment.Passed(i)) Award(12 + i - 3, notify);
            if (TextbookExperiment.Passed(1)) Award(3, notify);
            if (TextbookExperiment.Passed(2)) Award(4, notify);
            if (CountExperiments() == TextbookExperiment.Names.Length) Award(5, notify);
        }

        static int PracticeTotal()
        {
            int count = 0;
            foreach (var entry in EquipmentCatalog.Entries)
                if (entry.Tool != Tool.Decor) count++;
            return count;
        }

        static int CountPractices()
        {
            int count = 0;
            foreach (var entry in EquipmentCatalog.Entries)
                if (entry.Tool != Tool.Decor && ItemLesson.Passed(entry)) count++;
            return count;
        }

        static int CountExperiments()
        {
            int count = 0;
            for (int i = 0; i < TextbookExperiment.Names.Length; i++)
                if (TextbookExperiment.Passed(i)) count++;
            return count;
        }

        void DrawAchievementToast()
        {
            if (Time.unscaledTime >= achievementUntil)
            {
                if (Event.current.type != EventType.Repaint || achievementQueue.Count == 0) return;
                toastAchievement = achievementQueue.Dequeue();
                achievementUntil = Time.unscaledTime + ToastDuration;
                audio.Complete();
            }

            float remaining = achievementUntil - Time.unscaledTime;
            float slide = Mathf.SmoothStep(0, 1, Mathf.Min(ToastDuration - remaining, remaining) * 4);
            var rect = new Rect(width - 320 + (1 - slide) * 325, height - 124, 300, 72);
            Box(rect, Background);
            Fill(new Rect(rect.x, rect.y, 3, rect.height), Amber);
            Fill(new Rect(rect.x + 3, rect.y + 1, rect.width - 4, 25), Card);
            Fill(new Rect(rect.x + 3, rect.yMax - 3, (rect.width - 3) * remaining / ToastDuration, 2), Amber);
            Icon("Progress/" + AchievementKeys[toastAchievement], new Rect(rect.x + 8, rect.y + 9, 52, 52));
            GUI.Label(new Rect(rect.x + 67, rect.y + 6, 224, 19), "Достижение открыто", small);
            GUI.Label(new Rect(rect.x + 67, rect.y + 32, 224, 26), AchievementNames[toastAchievement], heading);
        }

        Rect ProgressWindow(string title, float h, string icon)
        {
            var rect = new Rect((width - 680) / 2, (height - h) / 2, 680, h);
            DrawMenuWindow(rect, title, icon);
            return rect;
        }

        void DrawAchievements()
        {
            Rect rect = ProgressWindow("Достижения", 472, "Check");
            int unlocked = 0;
            for (int i = 0; i < AchievementNames.Length; i++)
                if (HasAchievement(i)) unlocked++;
            GUI.Label(new Rect(rect.x + 476, rect.y + 15, 134, 22), $"Открыто {unlocked} / {AchievementNames.Length}", small);
            DrawProgressLine(new Rect(rect.x + 479, rect.y + 36, 124, 3), unlocked, AchievementNames.Length);
            if (Button(new Rect(rect.xMax - 50, rect.y + 10, 35, 30), "×"))
            { Open(Dialog.None); return; }

            achievementScroll = GUI.BeginScrollView(new Rect(rect.x + 18, rect.y + 51, 644, 405),
                achievementScroll, new Rect(0, 0, 622, AchievementNames.Length * 57));
            for (int i = 0; i < AchievementNames.Length; i++)
            {
                Rect row = new Rect(0, i * 57, 620, 51);
                bool earned = HasAchievement(i);
                DrawMenuRow(row, row.Contains(Event.current.mousePosition), earned ? Green : Border);
                Color iconColor = GUI.color;
                if (!earned) GUI.color *= new Color(.7f, .72f, .7f, 1);
                Icon("Progress/" + AchievementKeys[i], new Rect(row.x + 8, row.y + 3, 45, 45));
                GUI.color = iconColor;
                GUI.Label(new Rect(row.x + 62, row.y + 4, 448, 22), AchievementNames[i], heading);
                GUI.Label(new Rect(row.x + 62, row.y + 26, 448, 20), AchievementGoals[i], small);
                string progress = earned ? "Открыто" : "Закрыто";
                if (i == 5) progress = $"{CountExperiments()} / {TextbookExperiment.Names.Length}";
                if (i == 11) progress = $"{Mathf.Min(5, CountPractices())} / 5";
                if (i == 6) progress = $"{CountPractices()} / {PracticeTotal()}";
                int reward = System.Array.IndexOf(OutfitAwards, i);
                GUI.Label(new Rect(row.xMax - 110, row.y + (reward > 0 ? 5 : 15), 102, 20), progress, small);
                if (reward > 0)
                    GUI.Label(new Rect(row.xMax - 110, row.y + 25, 107, 20), OutfitNames[reward], small);
            }
            GUI.EndScrollView();
        }

        void DrawTextbook()
        {
            Rect rect = ProgressWindow("Учебник", 480, "Progress/Notebook");
            if (Button(new Rect(rect.xMax - 50, rect.y + 10, 35, 30), "×"))
            { Open(Dialog.None); return; }

            int chosen = -1;
            textbookScroll = GUI.BeginScrollView(new Rect(rect.x + 18, rect.y + 50, 644, 363),
                textbookScroll, new Rect(0, 0, 625, TextbookExperiment.Names.Length * 80));
            for (int i = 0; i < TextbookExperiment.Names.Length; i++)
            {
                Rect row = new Rect(0, i * 80, 622, 73);
                bool passed = TextbookExperiment.Passed(i);
                DrawMenuRow(row, row.Contains(Event.current.mousePosition), passed ? Green : Border);
                Box(new Rect(row.x + 8, row.y + 5, 65, 63), Background);
                Icon("Progress/" + LessonIcons[i], new Rect(row.x + 8, row.y + 6, 65, 61));
                GUI.Label(new Rect(row.x + 82, row.y + 5, 255, 23), TextbookExperiment.Names[i], heading);
                GUI.Label(new Rect(row.x + 82, row.y + 28, 383, 44), TextbookExperiment.Instructions[i], body);
                GUI.Label(new Rect(row.x + 343, row.y + 6, 145, 20), TextbookExperiment.Levels[i], small);
                if (!MenuKey(new Rect(row.xMax - 133, row.y + 17, 123, 38),
                    passed ? "Повторить" : "Начать", passed ? "Check" : "Play", true)) continue;
                chosen = i;
            }
            GUI.EndScrollView();
            if (chosen >= 0)
            {
                StartExperiment(chosen);
                return;
            }
            if (MenuKey(new Rect(rect.xMax - 246, rect.yMax - 53, 228, 37), "Случайный опыт", "Play"))
            { StartExperiment(PickExperiment()); return; }
            if (MenuKey(new Rect(rect.x + 18, rect.yMax - 53, 244, 37), "Основы управления", "Help"))
                BeginTutorial();
        }

        void DrawExperiment()
        {
            float w = Mathf.Min(526, field.width - 24);
            tutorialCard = new Rect(field.center.x - w / 2, field.y + 10, w, 139);
            Rect card = tutorialCard;
            Box(card, Background);
            Fill(new Rect(card.x, card.y, card.width, 2), experiment.Done ? Green : Amber);
            DrawRadik(card, experiment.Done ? "Proud" : experiment.Activated ? "Surprised" : showRadikHint ? "Guide" : experiment.Hits > 0 ? "Idle" : "Think");
            GUI.Label(new Rect(card.x + 90, card.y + 10, w - 232, 23), TextbookExperiment.Names[experiment.Index], heading);
            GUI.Label(new Rect(card.x + 90, card.y + 42, w - 105, 55),
                experiment.Done ? "Отлично! С таким результатом тебя уже можно оставить у пульта без присмотра." :
                showRadikHint ? TextbookExperiment.Hints[experiment.Index] : TextbookExperiment.Instructions[experiment.Index], body);
            string result = experiment.Done ? "Опыт пройден" : $"Попадания   {experiment.Hits} / {experiment.Target}";
            if (!experiment.Done && experiment.Index == 3)
                result = $"Прямые {experiment.DirectHits}/{experiment.Target} · Отражённые {experiment.Hits}/{experiment.Target}";
            if (!experiment.Done && experiment.Index == 2)
                result += experiment.Activated ? "   ·   Графит активен" : "   ·   Графит ждёт облучения";
            GUI.Label(new Rect(card.x + 90, card.y + 104, w - 224, 22), result, small);
            if (!experiment.Done && Button(new Rect(card.xMax - 112, card.y + 101, 100, 27),
                showRadikHint ? "К заданию" : "Спросить"))
            {
                showRadikHint = !showRadikHint;
                if (showRadikHint) experiment.HintUsed = true;
            }
            if (Button(new Rect(card.xMax - 136, card.y + 8, 124, 29), "К учебнику"))
            {
                experiment = null;
                pending = null;
                home = true;
                Open(Dialog.Textbook);
            }
        }
    }
}
