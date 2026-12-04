using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel
    {
        static readonly string[] CompanionTips =
        {
            "Я бы замедлил время клавишей 2. Так лучше видно, где луч поворачивает.",
            "Луч не попадает? Shift+R доворачивает выбранный прибор на пять градусов.",
            "Пара дозиметров с разных сторон поможет сравнить поток.",
            "Хорошая расстановка? Ctrl+S сохранит её. Я сам пару раз забывал.",
            "Нейтральные частицы не замечают магнит. Вот бы и мне так игнорировать понедельники."
        };

        readonly System.Random companionRandom = new System.Random();
        bool companionVisible = true, companionWalk = true, companionTips = true, companionReaction = true;
        float companionPace = 34, tipInterval = 120, nextTip = -1, nextWalk, bubbleUntil, nextShock;
        Vector2 companionPos, companionTarget, companionGrab;
        bool companionInitialized, companionDragging, walking, shock, overloaded;
        string companionSpeech;
        int lastTip = -1;

        float WalkDelay() => 3 + (float)companionRandom.NextDouble() * 5;
        float TipDelay() => tipInterval * (.9f + (float)companionRandom.NextDouble() * .4f);
        Rect CompanionBounds => new Rect(field.x + 9, field.yMax - 125, field.width - 18, 115);

        void UpdateCompanion()
        {
            if (!companionVisible || home || dialog != Dialog.None)
            {
                companionDragging = false;
                return;
            }

            float now = Time.unscaledTime;
            Rect bounds = CompanionBounds;
            if (!companionInitialized)
            {
                companionInitialized = true;
                companionPos = new Vector2(bounds.xMax - 23, bounds.yMax);
                companionTarget = companionPos;
                nextWalk = now + WalkDelay();
                nextTip = now + TipDelay();
            }

            if (!companionDragging) companionPos = ClampCompanion(companionPos);
            if (companionWalk && !companionDragging && now >= nextWalk && now >= bubbleUntil)
            {
                companionTarget = new Vector2(
                    Mathf.Lerp(bounds.x + 23, bounds.xMax - 23, (float)companionRandom.NextDouble()),
                    bounds.yMax);
                nextWalk = now + WalkDelay();
            }

            Vector2 before = companionPos;
            if (companionWalk && !companionDragging && now >= bubbleUntil)
                companionPos = Vector2.MoveTowards(companionPos, ClampCompanion(companionTarget), Time.unscaledDeltaTime * companionPace);
            walking = (companionPos - before).sqrMagnitude > .0001f;

            if (bench.Count < 950) overloaded = false;
            if (bench.Count > 1000 && !overloaded && now >= nextShock && companionReaction)
            {
                overloaded = true;
                shock = true;
                nextShock = now + 45;
                Speak("Тысяча частиц?! Я на минуту отвернулся!", now);
            }
            else if (now >= nextTip && now >= bubbleUntil && !companionDragging && companionTips && lesson == null &&
                experiment == null && tutorial.Current == BenchTutorial.Stage.Off)
            {
                int tip = companionRandom.Next(CompanionTips.Length - (lastTip >= 0 ? 1 : 0));
                if (lastTip >= 0 && tip >= lastTip) tip++;
                lastTip = tip;
                Speak(CompanionTips[tip], now);
            }
        }

        void Speak(string message, float now)
        {
            companionSpeech = message;
            bubbleUntil = now + 5.5f;
            nextTip = now + TipDelay();
        }

        Vector2 ClampCompanion(Vector2 point)
        {
            return new Vector2(Mathf.Clamp(point.x, field.x + 32, field.xMax - 32),
                Mathf.Clamp(point.y, field.y + 67, field.yMax - 9));
        }

        void DrawCompanion()
        {
            if (!companionVisible || !companionInitialized || home || dialog != Dialog.None) return;
            var e = Event.current;
            float now = Time.unscaledTime;
            float bob = walking ? Mathf.Round(Mathf.Sin(now * 18) * 2) : 0;
            Rect sprite = new Rect(companionPos.x - 24, companionPos.y - 52 + bob, 48, 48);
            if (e.button == 0)
            {
                if (e.type == EventType.MouseDown && sprite.Contains(e.mousePosition) && !dragging && !context && pending == null
                    && ((lesson == null && experiment == null && tutorial.Current == BenchTutorial.Stage.Off) || !tutorialCard.Contains(e.mousePosition)))
                {
                    companionDragging = true;
                    companionGrab = companionPos - e.mousePosition;
                    e.Use();
                }
                else if (companionDragging && e.type == EventType.MouseDrag)
                {
                    companionPos = ClampCompanion(e.mousePosition + companionGrab);
                    companionTarget = companionPos;
                    e.Use();
                }
                else if (companionDragging && e.rawType == EventType.MouseUp)
                {
                    companionDragging = false;
                    nextWalk = now + WalkDelay();
                    e.Use();
                }
            }

            if (e.type != EventType.Repaint) return;
            bool speaking = now < bubbleUntil;
            string pose = speaking && shock ? "Surprised" : companionDragging ? "Think" :
                Mathf.Repeat(now, 5.2f) < .14f ? "Blink" : "Idle";
            float step = walking ? Mathf.Round(Mathf.Sin(now * 18) * 2) : 0;
            Fill(new Rect(sprite.x + 14 + step, sprite.yMax - 3, 8, 6), new Color32(82, 123, 67, 255));
            Fill(new Rect(sprite.x + 26 - step, sprite.yMax - 3, 8, 6), new Color32(53, 91, 58, 255));
            DrawRadikSprite(pose, sprite, outfit);
            if (!speaking)
            {
                shock = false;
                return;
            }

            float w = Mathf.Min(294, field.width - 12);
            if (w <= 24) return;
            var message = new GUIContent(companionSpeech);
            float h = Mathf.Ceil(body.CalcHeight(message, w - 20)) + 14;
            float x = Mathf.Clamp(sprite.center.x - w / 2, field.x + 6, field.xMax - w - 6);
            float above = sprite.y - h - 5;
            float y = Mathf.Clamp(above >= field.y + 5 ? above : sprite.yMax + 5,
                field.y + 5, field.yMax - h - 5);
            Rect bubble = new Rect(x, y, w, h);
            Box(bubble, Background);
            Fill(new Rect(x, y, 2, h), shock ? Amber : Green);
            GUI.Label(new Rect(x + 10, y + 7, w - 20, h - 14), message, body);
        }
    }
}
