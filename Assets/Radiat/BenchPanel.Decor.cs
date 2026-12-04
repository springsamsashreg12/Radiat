using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel
    {
        Vector3 SnapToDecor(Vector3 position, bool snap)
        {
            if (!snap || pending == null && bench.Selected && bench.Selected.Type == Tool.Decor) return position;
            var nearest = position;
            float distance = .8f * .8f;
            float halfHeight = .35f;
            if (pending != null)
            {
                var size = DeviceData.Create(pending.Tool, position, pending.Style).size;
                halfHeight = BenchDevice.Extent(pending.Tool, pending.Style).y * size.y;
            }
            else if (bench.Selected)
                halfHeight = bench.Selected.HalfSize.y * bench.Selected.transform.localScale.y;

            foreach (var device in bench.Equipment)
            {
                if (device.Type != Tool.Decor || device.Style == 3) continue;
                int sockets = device.Style == 0 ? 1 : 3;
                for (int i = 0; i < sockets; i++)
                {
                    float x = sockets == 1 ? 0 : (i - 1) * .68f;
                    var world = device.transform.TransformPoint(x, device.HalfSize.y, -.01f);
                    world += device.transform.up * halfHeight;
                    world.z = 0;
                    float delta = (position - world).sqrMagnitude;
                    if (delta >= distance) continue;
                    nearest = world;
                    distance = delta;
                }
            }
            return nearest;
        }
    }
}
