using UnityEngine;
using Random = UnityEngine.Random;

namespace Radiat
{
    internal static class MenuExperiments
    {
        public static readonly string[] Names =
        {
            "Бетон", "Оптика", "Графит", "Дуэль лучей", "Зеркальный зигзаг",
            "Рассеивание", "Разделение зарядов", "Магнитная дуга", "Тень экрана",
            "Слоёная защита", "Газовая камера", "Двойная активация"
        };

        public static void Build(Bench bench, int index)
        {
            if (index < 3)
            {
                bench.Preset(index);
                bench.Equipment[0].Settings.rate = index == 0 ? 100 : 62;
                return;
            }

            bench.Preset(-1);
            switch (index)
            {
                case 3:
                    Source(bench, -7, -2.1f, 16, Shape.Beam);
                    Source(bench, 6, -2.1f, 164, Shape.Beam);
                    Add(bench, Tool.Detector, 0, -.1f);
                    break;
                case 4:
                    Source(bench, -7, -2.4f, 0, Shape.Beam);
                    Add(bench, Tool.Mirror, -2.1f, -2.4f).Angle = -45;
                    Add(bench, Tool.Mirror, -2.27f, 2.1f).Angle = -45;
                    Add(bench, Tool.Detector, 5, 1.93f);
                    break;
                case 5:
                    Source(bench, 0, 0, 0, Shape.Sphere).Settings.rate = 155;
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * Mathf.PI / 4;
                        Add(bench, Tool.Detector, Mathf.Cos(angle) * 4.5f, Mathf.Sin(angle) * 3.5f);
                    }
                    Add(bench, Tool.Wall, 2.5f, 0);
                    break;
                case 6:
                    for (int sign = -1; sign <= 1; sign += 2)
                        Source(bench, -7, sign * .2f, 0, Shape.Beam).Settings.charge = sign;
                    Add(bench, Tool.Magnet, -1.5f, 0).Power = Random.Range(4.1f, 4.7f);
                    Add(bench, Tool.Detector, 3, -3);
                    Add(bench, Tool.Detector, 3, 3);
                    break;
                case 7:
                    Source(bench, -7, -1.3f, 0, Shape.Cone).Settings.coneAngle = 8;
                    Add(bench, Tool.Magnet, -1, -.65f).Power = -4;
                    Add(bench, Tool.Magnet, 2, 1.7f).Power = 4.7f;
                    Add(bench, Tool.Detector, 4.5f, 2.8f);
                    break;
                case 8:
                    Source(bench, -7, 0, 0, Shape.Cone).Settings.coneAngle = 30;
                    Add(bench, Tool.Wall, -1, 0).transform.localScale = new Vector3(1, 1.15f, 3);
                    Add(bench, Tool.Detector, 3, 0);
                    Add(bench, Tool.Detector, 3, 3);
                    Add(bench, Tool.Detector, 3, -3);
                    break;
                case 9:
                    Source(bench, -7, -.2f, 0, Shape.Cone).Settings.coneAngle = 12;
                    for (int i = 0; i < 3; i++)
                    {
                        var wall = Add(bench, Tool.Concrete, -2.5f + i * 2, -.2f);
                        wall.Power = Random.Range(.55f, 1.2f);
                        wall.transform.localScale = new Vector3(1 + i * .4f, 1.6f, 3);
                    }
                    Add(bench, Tool.Detector, 4, -.2f);
                    break;
                case 10:
                    Source(bench, -7, 0, 0, Shape.Cone).Settings.coneAngle = 14;
                    Add(bench, Tool.Gas, -2.8f, 0).Power = Random.Range(.7f, 1.3f);
                    Add(bench, Tool.Gas, 1, 0).Power = .75f;
                    Add(bench, Tool.Detector, 4, 0);
                    break;
                case 11:
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Source(bench, -7, sign * 1.9f, 0, Shape.Beam);
                        Add(bench, Tool.Gas, -3.1f, sign * 1.9f);
                        var rod = Add(bench, Tool.Graphite, 0, sign * 1.9f);
                        rod.Settings.threshold = Random.Range(12, 35);
                    }
                    Add(bench, Tool.Detector, 2.5f, 0);
                    break;
            }
        }

        static BenchDevice Add(Bench bench, Tool tool, float x, float y) =>
            bench.Place(tool, new Vector3(x, y));

        static BenchDevice Source(Bench bench, float x, float y, float angle, Shape mode)
        {
            var source = bench.Place(Tool.Source, new Vector3(x, y), mode == Shape.Beam ? 3 : mode == Shape.Sphere ? 1 : 0);
            source.Angle = angle;
            source.Settings.rate = Random.Range(52, 76);
            return source;
        }
    }
}
