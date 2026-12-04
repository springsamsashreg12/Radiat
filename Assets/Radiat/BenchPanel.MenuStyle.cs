using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel
    {
        static readonly Color WindowHeader = new Color32(26, 43, 36, 255);
        static readonly Color WindowRim = new Color32(64, 86, 73, 255);

        void DrawMenuWindow(Rect rect, string title, string icon)
        {
            Box(new Rect(rect.x - 6, rect.y - 6, rect.width + 12, rect.height + 12), Background);
            Box(rect, Panel);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, 44), WindowHeader);
            Fill(new Rect(rect.x + 1, rect.y + 45, rect.width - 2, 1), WindowRim);
            Fill(new Rect(rect.x + 1, rect.y + 6, 3, 32), Amber);
            Icon(icon, new Rect(rect.x + 16, rect.y + 11, 24, 24));
            GUI.Label(new Rect(rect.x + 49, rect.y + 13, rect.width - 118, 26), title, heading);
        }

        static void DrawMenuRow(Rect row, bool hover, Color accent)
        {
            Box(row, hover ? Highlight : Card);
            Fill(new Rect(row.x + 1, row.y + 1, 3, row.height - 2), hover ? Amber : accent);
        }

        static void DrawProgressLine(Rect rect, int value, int total)
        {
            Fill(rect, Background);
            if (total > 0) Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01((float)value / total), rect.height), Green);
        }

        void DrawWardrobePreview(Rect preview)
        {
            Box(preview, Background);
            for (float x = preview.x + 16; x < preview.xMax - 1; x += 16)
                Fill(new Rect(x, preview.y + 1, 1, preview.height - 2), Panel);
            for (float y = preview.y + 16; y < preview.yMax - 1; y += 16)
                Fill(new Rect(preview.x + 1, y, preview.width - 2, 1), Panel);
            Fill(new Rect(preview.x + 12, preview.yMax - 22, preview.width - 24, 1), WindowRim);
        }
    }
}
