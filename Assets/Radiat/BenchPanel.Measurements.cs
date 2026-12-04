using System.Collections.Generic;
using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel
    {
        const int MeasurementSeconds = 10;
        static readonly string[] JobNames = { "Первый замер", "Развилка", "Два рабочих места" };
        static readonly string[] JobGoals =
        {
            "Доставь 30 частиц к верхнему датчику.",
            "Доставь по 20 частиц к обоим датчикам.",
            "Рабочий датчик: ≥30. Датчик оператора: 0."
        };
        static readonly int[] JobBudgets = { 4, 6, 7 };
        static readonly int[] MedalBudgets = { 2, 3, 5 };
        readonly List<BenchDevice> measured = new List<BenchDevice>();
        readonly List<BenchDevice> stations = new List<BenchDevice>();
        int[] samples = new int[MeasurementSeconds];
        int[] previousSamples;
        int sampleCount;
        float measurementTime;
        int job = -1;
        bool measuring, showMeasurements;
        string measurementResult = "";
        Rect measurementCard;

        bool IsStation(BenchDevice device) => job >= 0 && stations.Contains(device);

        static int Price(Tool tool) => tool switch
        {
            Tool.Decor => 0,
            Tool.Source => 8,
            Tool.Mirror or Tool.Magnet => 2,
            _ => 1
        };

        int EquipmentCost()
        {
            int cost = 0;
            foreach (var item in bench.Equipment)
                if (!IsStation(item)) cost += Price(item.Type);
            return cost;
        }

        void ClearMeasurements()
        {
            measuring = showMeasurements = false;
            job = -1;
            stations.Clear();
            measured.Clear();
            sampleCount = 0;
            previousSamples = null;
            measurementResult = "";
        }

        void StartJob(int index)
        {
            StartPreset(-1);
            job = index;
            activeName = JobNames[index];
            status = "";
            stations.Add(bench.Place(Tool.Source, new Vector3(-4.5f, 0), 3));
            stations.Add(bench.Place(Tool.Detector, new Vector3(index == 2 ? 3 : index == 0 ? 0 : 3, index == 1 ? 0 : 2.3f), 0));
            if (index > 0)
                stations.Add(bench.Place(Tool.Detector, new Vector3(index == 1 ? 0 : 3, index == 1 ? 2.3f : 0), 0));
            bench.Pick(new Vector3(0, 20));
            showMeasurements = true;
        }

        void DrawJobs()
        {
            Rect rect = ProgressWindow("Заявки лаборатории", 337, "Folder");
            GUI.enabled = true;
            if (Button(new Rect(rect.xMax - 50, rect.y + 10, 35, 30), "×"))
            { Open(Dialog.None); return; }

            for (int i = 0; i < JobNames.Length; i++)
            {
                Rect row = new Rect(rect.x + 16, rect.y + 56 + 88 * i, rect.width - 32, 78);
                int rank = PlayerPrefs.GetInt("Radiat.Job." + i);
                DrawMenuRow(row, row.Contains(Event.current.mousePosition), rank == 2 ? Amber : rank == 1 ? Green : Border);
                GUI.Label(new Rect(row.x + 12, row.y + 6, 450, 22), JobNames[i], heading);
                GUI.Label(new Rect(row.x + 12, row.y + 29, 485, 22), JobGoals[i], body);
                string record = rank == 2 ? " · Медаль" : rank == 1 ? " · Выполнено" : "";
                GUI.Label(new Rect(row.x + 12, row.y + 51, 450, 20),
                    $"Бюджет {JobBudgets[i]} · Медаль за расход ≤{MedalBudgets[i]}{record}", small);
                if (Button(new Rect(row.xMax - 138, row.y + 20, 124, 37), "Начать", "Play"))
                { StartJob(i); return; }
            }
        }

        void StartMeasurement()
        {
            measured.Clear();
            if (job >= 0)
                measured.AddRange(stations.GetRange(1, stations.Count - 1));
            else
                foreach (var item in bench.Equipment)
                    if (item.Type == Tool.Detector) measured.Add(item);

            if (measured.Count == 0)
            { measurementResult = "Поставь хотя бы один дозиметр."; return; }
            if (job >= 0 && EquipmentCost() > JobBudgets[job])
            { measurementResult = "Сократи расходы перед запуском."; return; }

            if (sampleCount == MeasurementSeconds) previousSamples = (int[])samples.Clone();
            sampleCount = 0;
            measurementTime = 0;
            measurementResult = "";
            bench.Restart();
            pending = null;
            context = dragging = false;
            measuring = true;
            pause = false;
            SyncPause();
        }

        void SampleMeasurement(float dt)
        {
            if (!measuring) return;
            measurementTime += dt;
            if (measurementTime + .0002f < sampleCount + 1) return;
            int hits = 0;
            foreach (var item in measured) hits += (int)item.Dose;
            samples[sampleCount++] = hits;
            if (sampleCount < MeasurementSeconds) return;

            measuring = false;
            pause = true;
            SyncPause();
            if (job < 0)
            {
                measurementResult = previousSamples == null ? $"Всего попаданий · {hits}" :
                    $"Всего · {hits}    Прошлый замер · {previousSamples[MeasurementSeconds - 1]}";
                return;
            }

            bool passed = job switch
            {
                0 => measured[0].Dose >= 30,
                1 => measured[0].Dose >= 20 && measured[1].Dose >= 20,
                _ => measured[0].Dose >= 30 && measured[1].Dose == 0
            };
            string totals = measured.Count == 1 ? $"{measured[0].Dose:F0}" :
                $"{measured[0].Dose:F0} / {measured[1].Dose:F0}";
            measurementResult = totals + (passed ? " · Заявка выполнена" : " · Условие не выполнено");
            if (!passed) return;
            int rank = EquipmentCost() <= MedalBudgets[job] ? 2 : 1;
            if (rank == 2) measurementResult += " · Медаль";
            string key = "Radiat.Job." + job;
            if (rank > PlayerPrefs.GetInt(key))
            {
                PlayerPrefs.SetInt(key, rank);
                PlayerPrefs.Save();
            }
            audio.Complete();
        }

        void DrawMeasurements()
        {
            if (!showMeasurements) return;
            float w = Mathf.Min(field.width - 20, 520);
            Rect r = new Rect(field.center.x - w / 2, field.yMax - 175, w, 165);
            measurementCard = r;
            Box(r, Background);
            GUI.Label(new Rect(r.x + 10, r.y + 5, w - 50, 22),
                job < 0 ? "Замеры · сумма по дозиметрам" : JobNames[job], heading);
            if (job < 0 && Button(new Rect(r.xMax - 36, r.y + 4, 27, 23), "×"))
            { CancelMeasurement(); showMeasurements = false; return; }
            string note = job < 0 ? "10 секунд игрового времени" :
                $"{JobGoals[job]}  Бюджет {EquipmentCost()}/{JobBudgets[job]}";
            GUI.Label(new Rect(r.x + 10, r.y + 29, w - 20, 20), note, small);
            Rect chart = new Rect(r.x + 10, r.y + 52, w - 20, 65);
            Fill(chart, Card);
            int peak = Mathf.Max(1, sampleCount > 0 ? samples[sampleCount - 1] : 0);
            if (previousSamples != null) peak = Mathf.Max(peak, previousSamples[MeasurementSeconds - 1]);
            float cell = chart.width / MeasurementSeconds;
            for (int i = 0; i < MeasurementSeconds; i++)
            {
                float x = chart.x + cell * i;
                if (previousSamples != null) DrawSample(x + 2, chart, cell * .35f, previousSamples[i], peak, Amber);
                if (i < sampleCount) DrawSample(x + cell * .5f, chart, cell * .35f, samples[i], peak, Green);
            }

            GUI.Label(new Rect(r.x + 10, r.y + 126, w - 155, 31),
                measuring ? $"Замер · {sampleCount} / 10 с" : measurementResult, body);
            if (Button(new Rect(r.xMax - 138, r.y + 124, 127, 31), measuring ? "Прервать" : "Замер · 10 с"))
            {
                if (measuring) CancelMeasurement();
                else StartMeasurement();
            }
        }

        void CancelMeasurement()
        {
            measuring = false;
            if (sampleCount != MeasurementSeconds) sampleCount = 0;
        }

        static void DrawSample(float x, Rect chart, float w, int hits, int peak, Color color)
        {
            float h = chart.height * hits / peak;
            Fill(new Rect(x, chart.yMax - h, w, h), color);
        }
    }
}
