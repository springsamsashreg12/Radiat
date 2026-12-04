using System;
using System.Collections.Generic;
using UnityEngine;

namespace Radiat
{
    [Serializable]
    public class PresetData
    {
        public string name;
        public float speed = 1;
        public List<DeviceData> devices;
    }

    [Serializable]
    public class DeviceData
    {
        public Tool tool;
        public int style;
        public Vector3 position, size;
        public float angle, power, rate, particleSpeed, coneAngle, lifeMin, lifeMax, charge, threshold;
        public bool enabled;
        public Shape mode;

        public static Shape SourceShape(int style) => style == 1 ? Shape.Sphere : style == 3 ? Shape.Beam : Shape.Cone;

        public DeviceData Copy() => (DeviceData)MemberwiseClone();

        public static DeviceData Create(Tool tool, Vector3 point, int style)
        {
            var data = new DeviceData
            {
                tool = tool, style = style, position = point, size = Vector3.one,
                power = tool == Tool.Magnet ? 2 : 1, rate = 120, particleSpeed = 8,
                coneAngle = 20, lifeMin = 2.5f, lifeMax = 4.8f, charge = 1,
                threshold = 15, enabled = true, mode = Shape.Cone
            };
            if (tool == Tool.Source)
            {
                switch (style)
                {
                    case 1: data.mode = Shape.Sphere; data.charge = 0; break;
                    case 2: data.mode = Shape.Cone; data.charge = -1; data.particleSpeed = 11; data.coneAngle = 34; break;
                    case 3: data.mode = Shape.Beam; data.rate = 55; break;
                }
            }
            if (tool == Tool.Concrete)
            {
                switch (style)
                {
                    case 1: data.size = new Vector3(2.4f, .65f, 2); break;
                    case 2: data.power = 1.5f; break;
                    case 3: data.size = new Vector3(.5f, 1, 1); break;
                    case 4: data.power = .65f; break;
                    case 5: data.power = 2.1f; break;
                }
            }
            if (tool == Tool.Decor && style == 3) data.coneAngle = 65;
            if (tool == Tool.Wall)
            {
                if (style == 1) data.size = new Vector3(2, 1.45f, 2);
                if (style == 2) data.size = new Vector3(.5f, 1.65f, 1);
                if (style == 3) data.size = new Vector3(.75f, .65f, 1);
            }
            return data;
        }
    }
}
