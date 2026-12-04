using UnityEngine;

namespace Radiat
{
    internal sealed class TextbookExperiment
    {
        internal static readonly string[] Names = { "Поймай луч", "Поворот за угол", "Вторичный источник", "Два канала", "Медленный поток", "Перископ", "Холодный поворот", "Обратный рейс" };
        internal static readonly string[] Levels = { "Начальный", "Средний", "Продвинутый", "Средний", "Продвинутый", "Эксперт", "Продвинутый", "Эксперт" };
        internal static readonly string[] Instructions =
        {
            "Доставь 20 частиц к датчику. Источник и датчик должны остаться на своих местах.",
            "Доставь 25 частиц в коробку сверху. Задействуй зеркало и магнит над ним.",
            "Доставь в верхний датчик 16 вторичных частиц от графита. Источник и датчик закреплены.",
            "Поставь стекло и раздели луч. Прямой и отражённый каналы должны получить по 12 частиц.",
            "Доставь 16 частиц, замедленных газом хотя бы вдвое. Собери установку из каталога.",
            "Доставь 12 частиц после двух отражений. Собери путь между закреплёнными источником и датчиком.",
            "Доставь 12 частиц в верхний датчик. Каждая должна замедлиться вдвое и отразиться.",
            "Верни 12 частиц к датчику над источником после двух отражений. Источник смотрит вправо."
        };
        internal static readonly string[] Hints =
        {
            "Цель выше источника. У луча узкий пучок, так что доводи угол мелкими шагами.",
            "Сначала отправь луч вверх отражением. Затем поменяй силу и знак поля. Оно гнёт траекторию только вблизи магнита.",
            "Графит начинает излучать только после набора дозы. Верхний датчик засчитывает частицы, родившиеся в графите.",
            "Плоское зеркало вернёт весь поток. Для двух каналов понадобится стекло: оно пропускает часть луча.",
            "В газе частицы теряют скорость постепенно. Дай им пройти через длинную зону или через несколько зон подряд.",
            "Луч летит справа от источника. Сначала подними его на высоту датчика, затем снова направь вправо.",
            "Газ можно поставить до поворота. Подведи его выход близко к зеркалу, чтобы частицам хватило времени жизни.",
            "Попробуй две грани под прямым углом друг к другу. Расстояние между ними задаёт высоту обратного пути."
        };

        internal readonly int Index;
        readonly BenchDevice detector, graphite, source, mirror, magnet;
        readonly BenchDevice secondDetector;
        readonly Vector3 detectorSize;
        readonly Vector3 sourcePosition, detectorPosition;
        public int Target => Index switch { 0 => 20, 1 => 25, 2 or 4 => 16, _ => 12 };
        public int DirectHits => secondDetector ? (int)secondDetector.Dose - secondDetector.ReflectedHits : 0;
        public int Hits => !detector ? 0 : Index switch
        {
            1 => detector.RoutedHits,
            2 => detector.SecondaryHits,
            3 => detector.ReflectedHits,
            4 => detector.SlowedHits,
            6 => detector.SlowReflections,
            5 or 7 => detector.DoubleReflectionHits,
            _ => Mathf.FloorToInt(detector.Dose)
        };
        public bool Activated => graphite && graphite.Dose >= graphite.Settings.threshold && graphite.Interactions > 0;
        public bool Done { get; private set; }
        public bool HintUsed { get; set; }

        public TextbookExperiment(IBench bench, int index)
        {
            Index = index;
            if (index == 1)
            {
                bench.Preset(1);
                foreach (var device in bench.Equipment)
                {
                    switch (device.Type)
                    {
                        case Tool.Source: source = device; break;
                        case Tool.Mirror: mirror = device; mirror.Angle = 0; break;
                        case Tool.Magnet:
                            if (device.Power != 0) magnet = device;
                            device.Power = 0;
                            break;
                        case Tool.Detector: detector = device; break;
                    }
                }
            }
            else
            {
                float sourceY = index == 5 ? -2 : 0;
                source = bench.Place(Tool.Source, new Vector3(-5, sourceY), 3);
                if (index == 4 || index == 6)
                {
                    source.Settings.lifeMin = 8;
                    source.Settings.lifeMax = 9;
                }
                if (index == 3)
                    secondDetector = bench.Place(Tool.Detector, new Vector3(4, 0), 0);
                if (index == 2)
                {
                    bench.Place(Tool.Gas, new Vector3(-2.6f, 0), 0);
                    graphite = bench.Place(Tool.Graphite, new Vector3(0, -1.7f), 0);
                    graphite.Settings.threshold = 100;
                }

                Vector3 destination = index switch
                {
                    0 => new Vector3(3.5f, 2.65f),
                    2 => new Vector3(1.4f, 2.1f),
                    3 => new Vector3(-.17f, 2.75f),
                    4 => new Vector3(4, 0),
                    6 => new Vector3(-.2f, 2),
                    7 => new Vector3(-4.7f, 2),
                    _ => new Vector3(4, 2)
                };
                detector = bench.Place(Tool.Detector, destination, 0);
                if (index == 2) detector.transform.localScale = Vector3.one * 2.1f;
                bench.Pick(new Vector3(0, 20));
            }
            sourcePosition = source.transform.position;
            detectorPosition = detector.transform.position;
            detectorSize = detector.transform.localScale;
        }

        public bool AtStations => source && detector && source.transform.position == sourcePosition &&
            detector.transform.position == detectorPosition && detector.transform.localScale == detectorSize;

        public bool CanRemove(BenchDevice device) => device && (Done || device != source && device != detector &&
            device != secondDetector && device != graphite && device != mirror && device != magnet);

        public bool CanResize(BenchDevice device) => Done || device != detector && device != secondDetector;

        public bool CanMove(BenchDevice device) => Done || device != source && device != detector && device != secondDetector;

        public static bool Passed(int index) => PlayerPrefs.GetInt("Radiat.Textbook." + index) == 1;

        public bool Observe()
        {
            if (Done || !AtStations || Hits < Target) return false;
            if (Index == 7 && Mathf.Abs(Mathf.DeltaAngle(source.Angle, 0)) > .1f) return false;
            if (Index == 0 && source.Mode != Shape.Beam) return false;
            if (Index == 1 && (!mirror || mirror.Interactions == 0 || !magnet ||
                magnet.Power == 0 || magnet.Interactions == 0)) return false;
            if (Index == 2 && !Activated) return false;
            if (Index == 3 && DirectHits < Target) return false;
            Done = true;
            PlayerPrefs.SetInt("Radiat.Textbook." + Index, 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
