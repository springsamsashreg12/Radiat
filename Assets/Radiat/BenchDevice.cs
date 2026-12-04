using UnityEngine;

namespace Radiat
{
    public class BenchDevice : MonoBehaviour
    {
        DeviceData settings;
        Matrix4x4 toLocal, normalToWorld;
        Vector3 center;
        float emission;

        public Tool Type => settings.tool;
        public int Style { get => settings.style; set => settings.style = value; }
        public int Interactions { get; internal set; }
        public int ReflectedHits { get; private set; }
        public int DoubleReflectionHits { get; private set; }
        public int SlowReflections { get; private set; }
        public int SlowedHits { get; private set; }
        public int RoutedHits { get; private set; }
        public int SecondaryHits { get; private set; }
        public float Dose { get; private set; }
        public float Power { get => settings.power; set => settings.power = value; }
        public Shape Mode => DeviceData.SourceShape(Style);
        public float Angle
        {
            get => Mathf.DeltaAngle(0, transform.eulerAngles.z);
            set => transform.rotation = Quaternion.Euler(0, 0, value);
        }
        public DeviceData Settings => settings;

        public Vector3 HalfSize => Extent(Type, Style);

        internal static Vector3 Extent(Tool tool, int style)
        {
            switch (tool)
            {
                case Tool.Decor: return DecorView.Extent(style);
                case Tool.Concrete:
                case Tool.Wall: return new Vector3(.22f, 1.2f, .35f);
                case Tool.Mirror: return new Vector3(style == 2 ? .57f : style == 3 ? .62f : .12f, 1.2f, .35f);
                case Tool.Source: return new Vector3(style == 0 ? .65f : .36f, .36f, .35f);
                case Tool.Detector: return Vector3.one * .42f;
                default: return new Vector3(.38f, .38f, .35f);
            }
        }

        public void Apply(DeviceData data)
        {
            settings = data.Copy();
            if (Type == Tool.Source)
            {
                // Older presets stored an independently editable shape.
                if (settings.mode != DeviceData.SourceShape(Style))
                    settings.style = settings.mode == Shape.Beam ? 3 : settings.mode == Shape.Sphere ? 1 : 0;
                settings.mode = Mode;
            }
            transform.position = data.position;
            transform.localScale = data.size;
            Angle = data.angle;
        }

        public DeviceData Capture()
        {
            var snapshot = settings.Copy();
            snapshot.position = transform.position;
            snapshot.size = transform.localScale;
            snapshot.angle = Angle;
            return snapshot;
        }

        public void ResetDose() { Dose = 0; SecondaryHits = 0; RoutedHits = ReflectedHits = DoubleReflectionHits = SlowReflections = SlowedHits = 0; emission = 0; Interactions = 0; }

        public void PrepareStep()
        {
            toLocal = transform.worldToLocalMatrix;
            normalToWorld = toLocal.transpose;
            center = transform.position;
        }

        public bool Contains(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            Vector3 size = HalfSize;
            if (Type == Tool.Mirror && (Style == 2 || Style == 3)) return MirrorProfile.Inside(local, Style);
            if (Type == Tool.Detector) return (local / size.x).sqrMagnitude <= 1;
            return Mathf.Abs(local.x) <= size.x && Mathf.Abs(local.y) <= size.y && Mathf.Abs(local.z) <= size.z;
        }

        public int Emissions(float dt)
        {
            if (!settings.enabled) return 0;
            bool active = Type == Tool.Source || Type == Tool.Graphite && Dose >= settings.threshold;
            if (!active) return 0;
            emission += dt * (Type == Tool.Source ? settings.rate : 32);
            int count = Mathf.FloorToInt(emission);
            emission -= count;
            return count;
        }

        public Grain Emit()
        {
            Shape shape = Type == Tool.Graphite ? Shape.Sphere : Mode;
            Vector3 direction = transform.right;
            if (shape == Shape.Sphere) direction = Random.onUnitSphere;
            if (shape == Shape.Cone)
            {
                // Uniform solid angle. A wide cone spreads the same total emission over more area.
                float cosine = Random.Range(Mathf.Cos(settings.coneAngle * Mathf.Deg2Rad), 1);
                float sine = Mathf.Sqrt(1 - cosine * cosine);
                float azimuth = Random.Range(0, 2 * Mathf.PI);
                direction = transform.rotation * new Vector3(cosine, sine * Mathf.Cos(azimuth), sine * Mathf.Sin(azimuth));
            }
            Vector3 start = center;
            if (Type == Tool.Source && shape != Shape.Sphere)
                start += transform.right * (HalfSize.x * transform.localScale.x + .02f);
            Interactions++;
            return new Grain
            {
                Position = start,
                Velocity = direction * settings.particleSpeed,
                Life = Random.Range(settings.lifeMin, settings.lifeMax),
                Charge = settings.charge,
                InitialSpeedSquared = settings.particleSpeed * settings.particleSpeed,
                Secondary = Type == Tool.Graphite
            };
        }

        public virtual void BendOrSlow(ref Grain grain, float dt)
        {
            if (Type != Tool.Gas && Type != Tool.Magnet || !settings.enabled || Power == 0) return;
            Vector3 midpoint = grain.Position + grain.Velocity * (dt * .5f);
            float radius = (Type == Tool.Gas ? 1.4f : Style == 1 ? 2.3f : 1.45f) * transform.localScale.y;
            float radiusFraction = (midpoint - center).sqrMagnitude / (radius * radius);
            if (radiusFraction >= 1) return;
            if (Type == Tool.Gas || grain.Charge != 0) Interactions++;
            if (Type == Tool.Gas)
            {
                grain.Velocity *= Mathf.Exp(-Power * dt);
                if (grain.Velocity.sqrMagnitude < grain.InitialSpeedSquared * .25f) grain.Slowed = true;
            }
            else
            {
                // Rotation around Z integrates the magnetic force without changing particle speed.
                float omega = -grain.Charge * Power * (1 - radiusFraction);
                if (grain.Reflections > 0 && Mathf.Abs(omega) > .001f) grain.BentAfterReflection = true;
                grain.Velocity = Quaternion.AngleAxis(omega * dt * Mathf.Rad2Deg, Vector3.forward) * grain.Velocity;
            }
        }

        public virtual bool Obstruction(Vector3 start, Vector3 direction, float distance, out float contact, out Vector3 normal)
        {
            contact = 0;
            normal = Vector3.zero;
            if (Type != Tool.Concrete && Type != Tool.Mirror && Type != Tool.Wall) return false;
            if (!Interval(start, direction, out float enter, out float exit, out normal)) return false;
            if (exit <= 0 || enter >= distance) return false;
            contact = Mathf.Max(0, enter);

            if (Type == Tool.Concrete)
            {
                if (Power <= 0) return false;
                // Sampling a free path over every portion traversed gives exp(-density * total thickness).
                contact += -Mathf.Log(Mathf.Max(.0000001f, 1 - Random.value)) / Power;
                return contact < Mathf.Min(distance, exit);
            }
            if (Type == Tool.Mirror && Style == 1 && enter >= 0 && Random.value >= .5f) return false;
            return Type == Tool.Wall || enter >= 0;
        }

        public virtual void Measure(Vector3 start, Vector3 direction, float distance, Grain grain)
        {
            if (Type != Tool.Graphite && Type != Tool.Detector || distance <= 0) return;
            if (Interval(start, direction, out float enter, out float exit, out _) &&
                enter > 0 && enter <= distance && exit > 0)
            {
                Dose++;
                if (grain.Secondary) SecondaryHits++;
                if (grain.BentAfterReflection) RoutedHits++;
                if (grain.Reflections > 0) ReflectedHits++;
                if (grain.Reflections >= 2) DoubleReflectionHits++;
                if (grain.Slowed) SlowedHits++;
                if (grain.Slowed && grain.Reflections > 0) SlowReflections++;
            }
        }

        bool Interval(Vector3 start, Vector3 direction, out float enter, out float exit, out Vector3 normal)
        {
            Vector3 point = toLocal.MultiplyPoint3x4(start);
            Vector3 ray = toLocal.MultiplyVector(direction);
            normal = Vector3.zero;
            enter = float.NegativeInfinity;
            exit = float.PositiveInfinity;
            Vector3 extent = HalfSize;

            if (Type == Tool.Mirror && (Style == 2 || Style == 3))
            {
                bool found = MirrorProfile.Intersect(point, ray, Style, out enter, out exit, out normal);
                if (found) normal = normalToWorld.MultiplyVector(normal).normalized;
                return found;
            }
            if (Type == Tool.Detector)
            {
                float a = ray.sqrMagnitude;
                float b = Vector3.Dot(point, ray);
                float c = point.sqrMagnitude - extent.x * extent.x;
                float determinant = b * b - a * c;
                if (determinant < 0) return false;
                float root = Mathf.Sqrt(determinant);
                enter = (-b - root) / a;
                exit = (-b + root) / a;
                return true;
            }

            // Steel shields the visible XY footprint across the depth of the bench.
            int axes = Type == Tool.Wall && Style == 0 ? 2 : 3;
            for (int axis = 0; axis < axes; axis++)
            {
                if (Mathf.Abs(ray[axis]) < .000001f)
                {
                    if (Mathf.Abs(point[axis]) > extent[axis]) return false;
                    continue;
                }

                float sign = Mathf.Sign(ray[axis]);
                float near = (-sign * extent[axis] - point[axis]) / ray[axis];
                float far = (sign * extent[axis] - point[axis]) / ray[axis];
                if (near > enter)
                {
                    enter = near;
                    normal = Vector3.zero;
                    normal[axis] = -sign;
                }
                exit = Mathf.Min(exit, far);
                if (enter > exit) return false;
            }
            normal = normalToWorld.MultiplyVector(normal).normalized;
            return true;
        }
    }
}
