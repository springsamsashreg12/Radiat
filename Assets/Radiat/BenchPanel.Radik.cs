using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel
    {
        bool showRadikHint;

        void DrawRadik(Rect card, string pose)
        {
            var portrait = new Rect(card.x + 10, card.y + 9, 70, 70);
            Fill(portrait, Panel);
            Outline(portrait, Border);
            bool blink = Mathf.Repeat(Time.unscaledTime, 4.7f) < .13f;
            DrawRadikSprite(blink && pose == "Idle" ? "Blink" : pose,
                new Rect(portrait.x + 3, portrait.y + 3, 64, 64), outfit);
            GUI.Label(new Rect(portrait.x, portrait.yMax + 4, portrait.width, 19), "РАДИК", tab);
        }
    }
}
