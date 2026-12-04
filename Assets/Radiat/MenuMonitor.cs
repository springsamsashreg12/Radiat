using UnityEngine;
using Random = UnityEngine.Random;

namespace Radiat
{
    internal sealed class MenuMonitor
    {
        const float Step = .01f;
        const float Dwell = 14f;
        static readonly Color Mint = new Color32(170, 242, 176, 255);
        static readonly Color Amber = new Color32(247, 200, 102, 255);
        static readonly Color DimMint = new Color32(106, 171, 133, 255);
        readonly System.Random shuffle = new System.Random();
        readonly Texture2D[] skyline = new Texture2D[3];
        readonly Texture2D cabinet, logo;
        readonly Bench preview;
        Random.State previewRandom;
        readonly Vector2[] sensorMarks = new Vector2[5];
        readonly int[] channels = new int[MenuExperiments.Names.Length];
        Vector2 parallax;
        int channelCursor, markCount;
        float sensorUntil, sensorCooldown, lastDose, signalLoad;
        float time, accumulator, nextScene, nextGlitch, glitchUntil;
        public int Current { get; private set; }
        public bool Motion { get; set; }

        public MenuMonitor(Transform parent)
        {
            var holder = new GameObject("Menu simulation");
            holder.transform.SetParent(parent, false);
            holder.SetActive(false);
            preview = holder.AddComponent<Bench>();
            preview.enabled = false;

            var savedRandom = Random.state;
            Random.InitState(shuffle.Next());
            previewRandom = Random.state;
            Random.state = savedRandom;
            Motion = PlayerPrefs.GetInt("Radiat.MenuMotion", 1) != 0;
            for (int i = 0; i < skyline.Length; i++) skyline[i] = Load("City" + i);
            cabinet = Load("Monitor");
            logo = Load("Logo");
            Select(NextChannel());
            nextGlitch = 4 + (float)shuffle.NextDouble() * 7;
        }

        static Texture2D Load(string name) => Resources.Load<Texture2D>("Radiat/Menu/" + name);

        public string ChannelName => MenuExperiments.Names[Current];
        public bool MatchesPreset(int index) => Current == index;

        public void Advance()
        {
            int next = NextChannel();
            if (next == Current) next = NextChannel();
            Select(next);
        }

        int NextChannel()
        {
            if (channelCursor == 0)
            {
                for (int i = 0; i < channels.Length; i++) channels[i] = i;
                for (int i = channels.Length - 1; i > 0; i--)
                {
                    int swap = shuffle.Next(i + 1);
                    (channels[i], channels[swap]) = (channels[swap], channels[i]);
                }
                if (nextScene > 0 && channels[0] == Current)
                    (channels[0], channels[1]) = (channels[1], channels[0]);
            }

            int channel = channels[channelCursor];
            channelCursor = (channelCursor + 1) % channels.Length;
            return channel;
        }

        public void Select(int index)
        {
            if (nextScene > 0 && index == Current)
            {
                nextScene = time + Dwell;
                return;
            }

            Current = index;
            nextScene = time + Dwell;
            accumulator = 0;
            lastDose = signalLoad = sensorUntil = sensorCooldown = 0;
            var previousRandom = Random.state;
            Random.state = previewRandom;
            try { MenuExperiments.Build(preview, index); }
            finally
            {
                previewRandom = Random.state;
                Random.state = previousRandom;
            }
        }

        public void Tick(float delta, bool holdScene)
        {
            time += delta;
            if (!holdScene && time >= nextScene)
                Advance();

            if (Motion && time >= nextGlitch)
            {
                glitchUntil = time + .17f;
                nextGlitch = time + 7 + (float)shuffle.NextDouble() * 12;
            }

            accumulator += Mathf.Min(delta, .08f);
            var savedRandom = Random.state;
            Random.state = previewRandom;
            try
            {
                while (accumulator >= Step)
                {
                    preview.Simulate(Step);
                    accumulator -= Step;
                }
            }
            finally
            {
                previewRandom = Random.state;
                Random.state = savedRandom;
            }

            float dose = Dose();
            float hits = Mathf.Max(0, dose - lastDose);
            lastDose = dose;
            signalLoad = Mathf.Min(1, Mathf.Max(0, signalLoad - delta * 1.4f) + hits * .06f);
            if (Motion && hits > 0 && time >= sensorCooldown)
            {
                sensorUntil = time + .08f + .08f * signalLoad;
                sensorCooldown = time + .65f + (float)shuffle.NextDouble() * 1.15f;
                markCount = 1 + Mathf.RoundToInt(signalLoad * 4);
                for (int i = 0; i < markCount; i++)
                    sensorMarks[i] = new Vector2((float)shuffle.NextDouble(), Mathf.Lerp(.14f, .88f, (float)shuffle.NextDouble()));
            }
        }

        float Dose()
        {
            float dose = 0;
            foreach (var device in preview.Equipment)
                if (device.Type == Tool.Detector) dose += device.Dose;
            return dose;
        }

        public static Rect FitCabinet(Rect area)
        {
            const float ratio = 760f / 470;
            float width = Mathf.Min(area.width, area.height * ratio);
            float height = width / ratio;
            return new Rect(area.center.x - width / 2, area.center.y - height / 2, width, height);
        }

        public void DrawCity(float width, float height)
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector2 mouse = Event.current.mousePosition;
            Vector2 target = new Vector2(Mathf.Clamp(mouse.x / width, 0, 1) - .5f,
                Mathf.Clamp(mouse.y / height, 0, 1) - .5f);
            if (!Motion) parallax = Vector2.zero;
            else parallax = Vector2.Lerp(parallax, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 4));

            Fill(new Rect(0, 0, width, height), new Color32(13, 20, 18, 255));
            for (int i = 0; i < 48; i++)
            {
                float y = i / 47f;
                float haze = Mathf.Exp(-Mathf.Pow((y - .6f) * 4, 2));
                Fill(new Rect(0, i * height / 48, width, height / 48 + 1),
                    Color.Lerp(new Color32(8, 14, 16, 255), new Color32(41, 61, 50, 255), haze));
            }
            for (int i = 0; i < skyline.Length; i++)
            {
                float depth = i + 1;
                float drift = Motion ? Mathf.Sin(time * .11f) * depth * 5 : 0;
                float wallHeight = height * (.8f - i * .02f);
                Image(new Rect(-90 + drift - parallax.x * depth * 38,
                    height - wallHeight - parallax.y * depth * 22, width + 180, wallHeight + 65), skyline[i]);
            }
        }

        public void DrawLogo(Rect rect) => Image(rect, logo);

        public void Draw(Rect rect, string scene, GUIStyle hint)
        {
            if (Event.current.type != EventType.Repaint) return;
            Image(rect, cabinet);
            Rect screen = Slot(rect, 44, 50, 561, 324);
            GUI.BeginGroup(screen);
            DrawFeed(screen.size);
            GUI.EndGroup();

            Color signal = !Motion || Mathf.Sin(time * 2.5f) > -.55f ? Mint : DimMint;
            float receiverDose = lastDose;
            Led(rect, 234, signal);
            Led(rect, 264, Motion && receiverDose > 0 && Mathf.Sin(time * 13) > 0 && signalLoad > .05f ? Amber : new Color32(76, 68, 39, 255));
            Led(rect, 294, new Color32(102, 154, 112, 255));

            GUI.Label(Slot(rect, 58, 53, 350, 25), "ПРЯМОЙ ЭФИР  /  " + scene.ToUpperInvariant(), hint);
            GUI.Label(Slot(rect, 58, 344, 450, 25), $"Частицы {preview.Count}   ·   Попадания {receiverDose:F0}", hint);
        }

        void DrawFeed(Vector2 size)
        {
            Fill(new Rect(0, 0, size.x, size.y), new Color32(8, 25, 17, 255));
            float zoom = Mathf.Min(size.x / 18.5f, size.y / 11f);
            Vector2 center = size * .5f + new Vector2(zoom, zoom * .15f);
            for (float x = Mathf.Repeat(center.x, zoom); x < size.x; x += zoom)
                Fill(new Rect(x, 0, 1, size.y), new Color32(19, 45, 31, 255));
            for (float y = Mathf.Repeat(center.y, zoom); y < size.y; y += zoom)
                Fill(new Rect(0, y, size.x, 1), new Color32(19, 45, 31, 255));

            foreach (var device in preview.Equipment)
                DrawDevice(device, center, zoom);

            foreach (var particle in preview.Grains)
            {
                Vector2 pixel = Project(particle.Position, center, zoom);
                if (pixel.x < 0 || pixel.y < 0 || pixel.x >= size.x || pixel.y >= size.y) continue;
                Color color = Color.Lerp(DimMint, Mint, Mathf.Clamp01(1 - Mathf.Abs(particle.Position.z) * .18f));
                Fill(new Rect(pixel.x - 1, pixel.y - 1, 3, 3), color);
            }

            for (float y = 3; y < size.y; y += 5)
                Fill(new Rect(0, y, size.x, 1), new Color32(0, 0, 0, 21));

            if (Motion && time < sensorUntil)
            {
                for (int i = 0; i < markCount; i++)
                {
                    Vector2 mark = Vector2.Scale(sensorMarks[i], size);
                    float length = i % 3 == 0 ? 2 + signalLoad * 9 : 2;
                    Fill(new Rect(mark.x, mark.y, length, 1), new Color32(215, 246, 184, 190));
                    Fill(new Rect(mark.x - 1, mark.y - 1, 3, 3), new Color32(176, 228, 150, 81));
                }
            }

            if (Motion && time < glitchUntil)
            {
                for (int i = 0; i < 3; i++)
                {
                    float y = Mathf.Repeat(i * size.y / 3 + time * 160, size.y);
                    float x = i * 11;
                    Fill(new Rect(x, y, size.x * (.71f + .07f * i), 2 + i), new Color32(163, 211, 151, 38));
                    Fill(new Rect(x + 12, y + 4, size.x * .6f, 2), new Color32(0, 10, 9, 110));
                }
            }
        }

        static void DrawDevice(BenchDevice device, Vector2 center, float zoom)
        {
            var t = device.transform;
            Vector2 point = Project(t.position, center, zoom);
            Color color = device.Type == Tool.Detector
                ? Color.Lerp(DimMint, Amber, Mathf.Clamp01(device.Dose / 20))
                : device.Type == Tool.Magnet && device.Power == 0 ? new Color32(69, 103, 91, 255) : DimMint;

            if (device.Type == Tool.Detector || device.Type == Tool.Magnet || device.Type == Tool.Gas)
            {
                float radius = device.HalfSize.x * t.localScale.x * zoom;
                if (device.Type == Tool.Gas) radius = 1.4f * t.localScale.y * zoom;
                for (int i = 0; i < 36; i++)
                {
                    if (device.Type == Tool.Gas && i % 2 == 0) continue;
                    float angle = i * Mathf.PI / 18;
                    Vector2 dot = point + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    Fill(new Rect(dot.x, dot.y, 2, 2), color);
                }
                return;
            }

            Vector3 sizes = device.HalfSize;
            var a = Project(t.TransformPoint(-sizes.x, -sizes.y, 0), center, zoom);
            var b = Project(t.TransformPoint(sizes.x, -sizes.y, 0), center, zoom);
            var c = Project(t.TransformPoint(sizes.x, sizes.y, 0), center, zoom);
            var d = Project(t.TransformPoint(-sizes.x, sizes.y, 0), center, zoom);
            Stroke(a, b, color); Stroke(b, c, color); Stroke(c, d, color); Stroke(d, a, color);
            if (device.Type == Tool.Source)
                Fill(new Rect(point.x - 3, point.y - 3, 6, 6), Mint);
        }

        static void Stroke(Vector2 a, Vector2 b, Color color)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 1.5f));
            for (int i = 0; i <= count; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)count);
                Fill(new Rect(p.x, p.y, 2, 2), color);
            }
        }

        static Vector2 Project(Vector3 point, Vector2 center, float zoom) =>
            center + new Vector2(point.x, -point.y) * zoom;

        static Rect Slot(Rect parent, float x, float y, float w, float h) =>
            new Rect(parent.x + x * parent.width / 760, parent.y + y * parent.height / 470,
                w * parent.width / 760, h * parent.height / 470);

        static void Led(Rect parent, float y, Color color)
        {
            Fill(Slot(parent, 661, y, 34, 6), color);
            color.a = .17f;
            Fill(Slot(parent, 658, y - 2, 40, 10), color);
        }

        static void Image(Rect rect, Texture2D image)
        {
            if (Event.current.type == EventType.Repaint && image) GUI.DrawTexture(rect, image);
        }

        static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
