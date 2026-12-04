using UnityEngine;

namespace Radiat
{
    internal sealed class ItemLesson
    {
        public readonly EquipmentCatalog.Entry Entry;
        public readonly Vector3 Target;
        BenchDevice item, receiver;
        public bool Done { get; private set; }

        public ItemLesson(IBench bench, EquipmentCatalog.Entry entry)
        {
            Entry = entry;
            Target = entry.Tool == Tool.Source ? new Vector3(-3, 0, 0) : Vector3.zero;
            if (entry.Tool != Tool.Source)
            {
                bench.Place(Tool.Source, new Vector3(-6, 0), 3);
            }
            receiver = bench.Place(Tool.Detector, new Vector3(entry.Tool == Tool.Source ? -.8f : 4, 0), 0);
            if (entry.Tool == Tool.Source) receiver.transform.localScale = Vector3.one * 2;
            bench.Pick(new Vector3(0, 20, 0));
        }

        public static bool Passed(EquipmentCatalog.Entry entry) =>
            PlayerPrefs.GetInt("Radiat.Lesson." + entry.Icon, 0) == 1;

        public string Instruction
        {
            get
            {
                if (Done) return "Опыт засчитан. Можно продолжить эксперимент или выбрать следующий предмет.";
                if (!item) return "Поставь «" + Entry.Name + "» на метку. Карточка уже выбрана в каталоге.";
                if (Vector3.Distance(item.transform.position, Target) > .55f) return "Перетащи свой прибор на метку в центре круга.";
                switch (Entry.Tool)
                {
                    case Tool.Source: return "Дождись трёх попаданий в датчик справа. Проверь направление, если доза не растёт.";
                    case Tool.Mirror:
                        switch (Entry.Style)
                        {
                            case 1: return "Установи угол около −45°. Получи прямой и отражённый потоки. Датчик справа должен поймать три частицы.";
                            case 2: return "Поверни корпус на +15° (допуск 5°). Наклон грани добавится к повороту самого прибора.";
                            case 3: return "Поверни треугольник на +90° (допуск 5°), чтобы подставить лучу другую грань.";
                            default: return "Установи угол корпуса около −45° в свойствах. Проследи за отражённым потоком.";
                        }
                    case Tool.Concrete: return "Увеличь ширину преграды минимум на четверть. Часть частиц поглотится в материале.";
                    case Tool.Wall: return "Задержи экран на пути луча, пока он не остановит пять частиц.";
                    case Tool.Magnet: return "Измени знак силы на отрицательный и посмотри, куда изгибается луч.";
                    case Tool.Detector: return "Оставь дозиметр на луче и дождись пяти попаданий.";
                    case Tool.Gas: return "Выставь замедление больше 1,5. Наблюдай, как уплотняется поток.";
                    default: return "Дождись пороговой дозы. От стержня начнут расходиться вторичные частицы.";
                }
            }
        }

        public string Explanation
        {
            get
            {
                switch (Entry.Tool)
                {
                    case Tool.Mirror: return "Частица отскакивает относительно перпендикуляра к грани. Вот почему скошенная грань меняет луч даже без поворота корпуса.";
                    case Tool.Magnet: return "Магнит подталкивает частицы поперёк их пути. Поменяй знак поля, и луч загнётся в другую сторону.";
                    case Tool.Concrete: return "У частицы больше шансов застрять в толстом блоке. А если поставить блок наискосок, путь внутри тоже изменится.";
                    case Tool.Gas: return "В газе частицы замедляются. Новые всё ещё летят с прежней скоростью, поэтому начинают догонять те, что впереди.";
                    case Tool.Graphite: return "Сначала стержень копит дозу. Потом частицы летят уже из него самого. Вот тогда я бы подвинул дозиметр поближе.";
                    default: return Entry.Description;
                }
            }
        }

        float initialWidth;
        int reflectionBaseline;
        bool measuringMirror;
        public void Placed(BenchDevice placed)
        {
            if (placed.Type != Entry.Tool || placed.Style != Entry.Style) return;
            item = placed;
            initialWidth = item.transform.localScale.x;
            if (receiver) receiver.ResetDose();
            measuringMirror = false;
        }

        public bool Observe()
        {
            if (Done || !item || Vector3.Distance(item.transform.position, Target) > .55f) return false;
            switch (Entry.Tool)
            {
                case Tool.Source: Done = receiver && receiver.Dose >= 3; break;
                case Tool.Mirror:
                    float angle = Entry.Style == 2 ? 15 : Entry.Style == 3 ? 90 : -45;
                    if (Mathf.Abs(item.Angle - angle) > 5)
                    {
                        measuringMirror = false;
                        break;
                    }
                    if (!measuringMirror)
                    {
                        reflectionBaseline = item.Interactions;
                        if (receiver) receiver.ResetDose();
                        measuringMirror = true;
                    }
                    Done = item.Interactions - reflectionBaseline >= 3 &&
                        (Entry.Style != 1 || receiver && receiver.Dose >= 3);
                    break;
                case Tool.Concrete: Done = item.Interactions >= 3 && item.transform.localScale.x >= initialWidth * 1.25f; break;
                case Tool.Wall: Done = item.Interactions >= 5; break;
                case Tool.Magnet: Done = item.Power < -.1f && item.Interactions >= 5; break;
                case Tool.Detector: Done = item.Dose >= 5; break;
                case Tool.Gas: Done = item.Power > 1.5f && item.Interactions >= 5; break;
                case Tool.Graphite: Done = item.Dose >= item.Settings.threshold && item.Interactions > 0; break;
            }
            if (Done) PlayerPrefs.SetInt("Radiat.Lesson." + Entry.Icon, 1);
            return Done;
        }
    }
}
