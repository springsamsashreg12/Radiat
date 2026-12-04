using System.Collections.Generic;

namespace Radiat
{
    public static class EquipmentCatalog
    {
        public class Entry
        {
            public readonly Tool Tool;
            public readonly int Style;
            public readonly string Name, Icon, Description;
            public Entry(Tool tool, int style, string name, string icon, string description)
            {
                Tool = tool; Style = style; Name = name; Icon = icon; Description = description;
            }
        }

        public static readonly IReadOnlyList<Entry> Entries = new[]
        {
            new Entry(Tool.Source, 0, "Направленный", "Emitter", "Выпускает положительно заряженные частицы конусом. Поворот задаёт направление потока."),
            new Entry(Tool.Source, 1, "Изотопный", "TallSource", "Испускает нейтральные частицы во все стороны. В начальных настройках магнит их не отклоняет."),
            new Entry(Tool.Source, 2, "Плазменный", "PlasmaSource", "Быстрый широкий конус частиц с отрицательным зарядом. В магнитном поле он изгибается в противоположную сторону относительно положительного потока."),
            new Entry(Tool.Source, 3, "Капсульный", "Source", "Даёт узкий луч с начальной частотой 55 частиц в секунду. Подходит для точного наведения."),
            new Entry(Tool.Concrete, 0, "Бетон", "Concrete", "Часть потока поглощается в толще бетона. Чем длиннее путь внутри, тем меньше частиц выходит."),
            new Entry(Tool.Concrete, 1, "Блок", "Cube", "Короткий и толстый бетонный блок. В исходной ориентации путь луча через него в 2,4 раза длиннее, чем через обычный бетон."),
            new Entry(Tool.Concrete, 2, "Плита", "Striped", "Коэффициент поглощения плиты равен 1,5. При равной толщине она задерживает больше частиц, чем обычный бетон."),
            new Entry(Tool.Concrete, 3, "Узкая плита", "NarrowSlab", "Толщина преграды составляет половину обычной. Через узкую плиту проходит больше частиц."),
            new Entry(Tool.Concrete, 4, "Кирпич", "Brick", "Кирпич слабее поглощает поток. Начальный коэффициент равен 0,65."),
            new Entry(Tool.Concrete, 5, "Камень", "Rock", "Плотная порода сильнее гасит поток. Начальный коэффициент поглощения равен 2,1."),
            new Entry(Tool.Wall, 0, "Сталь", "Steel", "Перекрывает всю глубину поля. Частица, пересекающая силуэт стальной пластины, останавливается."),
            new Entry(Tool.Wall, 1, "Шлюз", "Gate", "Высокая и глубокая сплошная преграда. Шлюз перекрывает больший объём, чем стальной лист."),
            new Entry(Tool.Wall, 2, "Экран", "Fence", "Высокий и тонкий экран перекрывает широкий конус по вертикали."),
            new Entry(Tool.Wall, 3, "Рама", "Frame", "Короткая сплошная секция. Закрывает небольшой участок потока."),
            new Entry(Tool.Mirror, 0, "Зеркало", "Mirror", "Плоское зеркало отражает каждую частицу. Поворот зеркала меняет направление отражённого луча."),
            new Entry(Tool.Mirror, 1, "Стекло", "Glass", "Полупрозрачная пластина в модели отражает примерно половину частиц, остальные проходят прямо."),
            new Entry(Tool.Mirror, 2, "Скошенное", "Slant", "Обе длинные грани наклонены уже при угле корпуса 0°. Луч от горизонтального источника уходит в сторону."),
            new Entry(Tool.Mirror, 3, "Треугольное", "Triangle", "Три боковые грани с разными нормалями. Направление отражения зависит от того, в какую грань попала частица."),
            new Entry(Tool.Detector, 0, "Дозиметр", "Dome", "Считает входы частиц в сферу. Цвет меняется с накопленной дозой."),
            new Entry(Tool.Magnet, 0, "Магнит", "Magnet", "Искривляет траектории заряженных частиц в радиусе 1,45 при высоте 1. Знак силы меняет направление изгиба."),
            new Entry(Tool.Magnet, 1, "Катушка", "Coil", "Магнитная катушка с увеличенной областью действия. При высоте 1 поле охватывает радиус 2,3."),
            new Entry(Tool.Gas, 0, "Замедлитель", "Gas", "Газ плавно снижает скорость частиц внутри зоны. При том же потоке точки располагаются ближе друг к другу."),
            new Entry(Tool.Graphite, 0, "Графит", "Tank", "После накопления пороговой дозы стержень сам начинает испускать частицы во все стороны."),
            new Entry(Tool.Decor, 0, "Опорная башня", "Decor/SupportTower", "Металлическая опора с решёткой. Удерживай Shift, чтобы поставить прибор на верхнюю площадку."),
            new Entry(Tool.Decor, 1, "Перила", "Decor/SafetyRailing", "Ограждение с тремя точками выравнивания для приборов. Удерживай Shift при размещении."),
            new Entry(Tool.Decor, 2, "Платформа", "Decor/IndustrialRamp", "Площадка с жёлтой разметкой и тремя креплениями. Удерживай Shift при размещении приборов."),
            new Entry(Tool.Decor, 3, "Прожектор", "Decor/Floodlight", "Два направленных фонаря с регулировкой яркости и ширины светового конуса.")
        };

        public static Entry Find(Tool tool, int style)
        {
            Entry first = null;
            foreach (var entry in Entries)
            {
                if (entry.Tool != tool) continue;
                if (entry.Style == style) return entry;
                if (first == null) first = entry;
            }
            return first;
        }
    }
}
