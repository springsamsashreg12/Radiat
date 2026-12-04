using System.Collections.Generic;
using UnityEngine;

namespace Radiat
{
    public enum Tool { Concrete, Mirror, Detector, Wall, Magnet, Gas, Graphite, Source, Decor }
    public enum Shape { Cone, Beam, Sphere }

    public struct Grain
    {
        public Vector3 Position, Velocity;
        public float Life, Charge, InitialSpeedSquared;
        public bool Secondary, BentAfterReflection, Slowed;
        public int Reflections;
    }

    public interface IBench
    {
        float Speed { get; set; }
        event System.Action<float> Stepped;
        bool Paused { get; set; }
        int Count { get; }
        int Devices { get; }
        BenchDevice Selected { get; }
        IReadOnlyList<BenchDevice> Equipment { get; }
        BenchDevice Place(Tool tool, Vector3 point, int style);
        void Pick(Vector3 point);
        void Move(Vector3 point);
        void Duplicate();
        void Remove();
        void Preset(int index);
        PresetData Capture(string name);
        void Restore(PresetData preset);
        void Restart();
    }

    public class Bench : MonoBehaviour, IBench
    {
        const int ParticleLimit = 5000;
        readonly List<Grain> grains = new List<Grain>(ParticleLimit);
        readonly List<BenchDevice> devices = new List<BenchDevice>();
        public IReadOnlyList<Grain> Grains => grains;
        public IReadOnlyList<BenchDevice> Equipment => devices;
        public event System.Action<float> Stepped;
        public float Speed { get; set; } = 1;
        public bool Paused { get; set; }
        public int Count => grains.Count;
        public int Devices => devices.Count;
        public BenchDevice Selected { get; private set; }
        public Vector3 origin = new Vector3(-7, 0, 0);

        void Awake() => Preset(0);

        public BenchDevice Place(Tool tool, Vector3 point, int style = 0)
        {
            var device = new GameObject(tool.ToString()).AddComponent<BenchDevice>();
            device.transform.SetParent(transform);
            device.Apply(DeviceData.Create(tool, point, style));
            devices.Add(device);
            Selected = device;
            return device;
        }

        public void Pick(Vector3 point)
        {
            Selected = null;
            for (int i = devices.Count - 1; i >= 0; i--)
            {
                if (!devices[i].Contains(point)) continue;
                Selected = devices[i];
                break;
            }
        }

        public void Move(Vector3 point)
        {
            if (Selected) Selected.transform.position = point;
        }

        public void Duplicate()
        {
            if (!Selected) return;
            var data = Selected.Capture();
            data.position += new Vector3(.65f, -.5f);
            Place(data.tool, data.position, data.style).Apply(data);
        }

        public void Remove()
        {
            if (!Selected) return;
            devices.Remove(Selected);
            Destroy(Selected.gameObject);
            Selected = null;
        }

        public void Restart()
        {
            grains.Clear();
            foreach (var device in devices) device.ResetDose();
        }

        public PresetData Capture(string name)
        {
            var data = new PresetData { name = name, speed = Speed, devices = new List<DeviceData>() };
            foreach (var device in devices) data.devices.Add(device.Capture());
            return data;
        }

        public void Restore(PresetData data)
        {
            foreach (var device in devices) Destroy(device.gameObject);
            devices.Clear();
            grains.Clear();
            Speed = data.speed;
            foreach (var item in data.devices) Place(item.tool, item.position, item.style).Apply(item);
            Selected = null;
        }

        public void Preset(int index)
        {
            Restore(new PresetData { devices = new List<DeviceData>() });
            if (index < 0) return;

            var source = Place(Tool.Source, origin, index == 0 ? 0 : 3);
            if (index != 0) source.Settings.rate = 120;
            if (index == 2) source.Settings.charge = 0;
            if (index == 0)
            {
                source.Settings.coneAngle = 24;
                for (int i = -1; i <= 1; i++)
                {
                    Place(Tool.Concrete, new Vector3(0, i * 1.95f), i + 1)
                        .transform.localScale = new Vector3(2 + i, .75f, 1.8f);
                    Place(Tool.Detector, new Vector3(2, i * 2.35f))
                        .transform.localScale = Vector3.one * 1.8f;
                }
            }
            else if (index == 1)
            {
                Place(Tool.Mirror, Vector3.zero).Angle = -45;
                Place(Tool.Magnet, new Vector3(.15f, 1.8f)).Power = 4;
                Place(Tool.Magnet, new Vector3(3.6f, 1)).Power = 0;
                Place(Tool.Magnet, new Vector3(5, 1)).Power = 0;
                PlaceWall(1.14f, 4.03f, 0, .68f);
                PlaceWall(3.2f, 4.03f, 0, .68f);
                PlaceWall(2.17f, 4.84f, 90, .87f);
                PlaceWall(1.34f, 3.22f, 90, .17f);
                PlaceWall(2.62f, 3.22f, 90, .49f);
                Place(Tool.Detector, new Vector3(2.38f, 3.65f)).transform.localScale = Vector3.one * 1.15f;
            }
            else
            {
                Place(Tool.Gas, new Vector3(-3, 0));
                Place(Tool.Graphite, Vector3.zero);
                Place(Tool.Detector, new Vector3(2, 1));
            }

            Selected = null;
        }

        void PlaceWall(float x, float y, float angle, float length)
        {
            var wall = Place(Tool.Wall, new Vector3(x, y));
            wall.Angle = angle;
            wall.transform.localScale = new Vector3(.3f, length, 2);
        }

        void FixedUpdate()
        {
            if (Paused || Speed <= 0) return;
            float elapsed = Time.fixedDeltaTime * Speed;
            int steps = Mathf.CeilToInt(elapsed / .01f);
            float dt = elapsed / steps;
            for (int i = 0; i < steps && !Paused; i++)
            {
                Simulate(dt);
                Stepped?.Invoke(dt);
            }
        }

        internal void Simulate(float dt)
        {
            // Cache local transforms once per substep for all intersection tests.
            foreach (var device in devices) device.PrepareStep();
            foreach (var device in devices)
            {
                int count = device.Emissions(dt);
                for (int i = 0; i < count && grains.Count < ParticleLimit; i++)
                    grains.Add(device.Emit());
            }

            for (int i = grains.Count - 1; i >= 0; i--)
            {
                Grain grain = grains[i];
                grain.Life -= dt;
                if (grain.Life > 0)
                {
                    foreach (var device in devices) device.BendOrSlow(ref grain, dt);
                    Trace(ref grain, dt);
                }

                if (grain.Life > 0) grains[i] = grain;
                else
                {
                    int last = grains.Count - 1;
                    grains[i] = grains[last];
                    grains.RemoveAt(last);
                }
            }
        }

        void Trace(ref Grain grain, float time)
        {
            for (int bounce = 0; bounce < 5 && time > .00001f; bounce++)
            {
                float speed = grain.Velocity.magnitude;
                if (speed < .0001f) return;
                Vector3 direction = grain.Velocity / speed;
                Vector3 start = grain.Position;
                float distance = speed * time;
                float limit = distance;
                BenchDevice blocker = null;
                Vector3 normal = Vector3.zero;

                foreach (var device in devices)
                {
                    if (!device.Obstruction(start, direction, distance, out float contact, out Vector3 face)) continue;
                    if (contact >= limit) continue;
                    blocker = device;
                    limit = contact;
                    normal = face;
                }

                foreach (var device in devices) device.Measure(start, direction, limit, grain);
                grain.Position = start + direction * limit;
                if (!blocker) return;
                blocker.Interactions++;
                if (blocker.Type != Tool.Mirror)
                {
                    grain.Life = 0;
                    return;
                }

                grain.Reflections++;
                grain.Velocity = Vector3.Reflect(grain.Velocity, normal);
                grain.Position += normal * .0005f;
                time -= limit / speed;
            }
        }
    }
}
