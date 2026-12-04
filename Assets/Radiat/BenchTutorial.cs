using UnityEngine;

namespace Radiat
{
    internal sealed class BenchTutorial
    {
        internal enum Stage { Off, Welcome, Source, Detector, Reading, Inspect, Complete }
        public Stage Current { get; private set; }
        BenchDevice source, detector;

        internal BenchDevice Source => source;

        public void Begin()
        {
            source = null;
            detector = null;
            Current = Stage.Welcome;
        }

        public void Continue() => Current = Stage.Source;

        public void End()
        {
            source = null;
            detector = null;
            Current = Stage.Off;
        }

        public void Observe(IBench bench, LabAudio audio)
        {
            if (Current == Stage.Off || Current == Stage.Welcome || Current == Stage.Complete) return;

            if (!source)
            {
                foreach (var device in bench.Equipment)
                {
                    if (device.Type != Tool.Source || device.Style != 3) continue;
                    source = device;
                    break;
                }
            }
            if (!source) { Current = Stage.Source; return; }

            if (!detector)
            {
                foreach (var device in bench.Equipment)
                {
                    if (device.Type != Tool.Detector) continue;
                    detector = device;
                    break;
                }
            }
            if (!detector) { Current = Stage.Detector; return; }
            if (detector.Dose < 3) { Current = Stage.Reading; return; }
            if (bench.Selected != detector) { Current = Stage.Inspect; return; }
            Current = Stage.Complete;
            audio.Complete();
        }
    }
}
