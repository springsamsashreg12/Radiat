using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel
    {
        internal const float MinSpeed = .05f;
        internal const float MaxSpeed = 8f;
        static readonly float[] Speeds = { MinSpeed, .15f, .3f, .6f, 1f, 1.5f, 2.5f, 4f, MaxSpeed };

        bool HandleShortcut(Event input)
        {
            KeyCode key = input.keyCode;
            int speedIndex = (int)key - (int)KeyCode.Alpha1;
            if (key >= KeyCode.Keypad1 && key <= KeyCode.Keypad9)
                speedIndex = (int)key - (int)KeyCode.Keypad1;

            if (speedIndex >= 0 && speedIndex < Speeds.Length && !input.control && !input.alt)
                bench.Speed = Speeds[speedIndex];
            else if (input.control || input.command)
            {
                switch (key)
                {
                    case KeyCode.S: Open(Dialog.Save); break;
                    case KeyCode.O: Open(Dialog.Load); break;
                    case KeyCode.D:
                        if (!measuring && bench.Selected && !IsStation(bench.Selected))
                        { bench.Duplicate(); audio.Place(); pending = null; }
                        break;
                    default: return false;
                }
            }
            else
            {
                switch (key)
                {
                    case KeyCode.Space: pause = !pause; SyncPause(); break;
                    case KeyCode.Delete:
                        RemoveSelected();
                        break;
                    case KeyCode.R:
                        if (!measuring && bench.Selected && !IsStation(bench.Selected))
                        {
                            float angle = input.shift ? 5 : 15;
                            bench.Selected.Angle += input.alt ? -angle : angle;
                        }
                        break;
                    case KeyCode.G:
                        grid = !grid;
                        PlayerPrefs.SetInt(Preferences + "Grid", grid ? 1 : 0);
                        break;
                    case KeyCode.Backspace: CancelMeasurement(); bench.Restart(); break;
                    case KeyCode.F1: Open(Dialog.Help); break;
                    default: return false;
                }
            }
            context = false;
            input.Use();
            return true;
        }

        void RemoveSelected()
        {
            if (measuring || !bench.Selected || IsStation(bench.Selected) || experiment != null && !experiment.CanRemove(bench.Selected)) return;
            bench.Remove();
            audio.Remove();
            dragging = false;
        }

        void ClearOutsideField()
        {
            // The simulation camera clears its viewport. Cover the pixels outside it every repaint.
            Fill(new Rect(0, 0, width, field.y), Background);
            Fill(new Rect(0, field.yMax, width, height - field.yMax), Background);
            Fill(new Rect(0, field.y, field.x, field.height), Background);
            Fill(new Rect(field.xMax, field.y, width - field.xMax, field.height), Background);
        }
    }
}
