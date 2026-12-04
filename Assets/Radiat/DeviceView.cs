using UnityEngine;

namespace Radiat
{
    public class DeviceView : MonoBehaviour
    {
        BenchDevice device;
        Renderer[] surfaces;
        Light[] decorLights;
        MaterialPropertyBlock tint;
        Color previous;

        public void Init(BenchDevice item, Mesh sphere, Material material)
        {
            device = item;
            tint = new MaterialPropertyBlock();
            if (item.Type == Tool.Decor)
            {
                decorLights = DecorView.Build(transform, item.Style, material);
                return;
            }
            if (item.Type == Tool.Detector)
            {
                var body = new GameObject("Detector sphere");
                body.transform.SetParent(transform, false);
                body.transform.localScale = Vector3.one * .84f;
                body.AddComponent<MeshFilter>().sharedMesh = sphere;
                body.AddComponent<MeshRenderer>();
            }
            else if (item.Type == Tool.Mirror && (item.Style == 2 || item.Style == 3))
            {
                var body = new GameObject("Mirror prism");
                body.transform.SetParent(transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = MirrorProfile.MeshFor(item.Style);
                body.AddComponent<MeshRenderer>();
            }
            else
            {
                string model;
                switch (item.Type)
                {
                    case Tool.Mirror: model = "MirrorBody"; break;
                    case Tool.Concrete:
                    case Tool.Wall: model = "ShieldBody"; break;
                    case Tool.Source:
                        switch (item.Style)
                        {
                            case 1: model = "IsotopeMk2"; break;
                            case 2: model = "PlasmaMk2"; break;
                            case 3: model = "CapsuleMk2"; break;
                            default: model = "EmitterMk2"; break;
                        }
                        break;
                    case Tool.Gas: model = "GasMk2"; break;
                    case Tool.Magnet: model = "MagnetMk2"; break;
                    case Tool.Graphite: model = "GraphiteMk2"; break;
                    default: model = "SensorBody"; break;
                }
                var asset = Resources.Load<GameObject>("Radiat/" + model);
                if (asset) Instantiate(asset, transform, false);
            }
            surfaces = GetComponentsInChildren<Renderer>(true);
            if (surfaces.Length == 0)
            {
                var proxy = GameObject.CreatePrimitive(PrimitiveType.Cube);
                proxy.name = "Equipment preview";
                proxy.transform.SetParent(transform, false);
                proxy.transform.localScale = item.HalfSize * 2;
                var collider = proxy.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                surfaces = new[] { proxy.GetComponent<Renderer>() };
            }
            foreach (var surface in surfaces)
            {
                surface.gameObject.layer = 0;
                surface.sharedMaterials = System.Array.ConvertAll(surface.sharedMaterials, _ => material);
            }
            string textureName = item.Type == Tool.Concrete
                ? item.Style == 4 ? "Brick" : "Concrete"
                : item.Type == Tool.Mirror || item.Type == Tool.Detector ? "Glass" : "Metal";
            var texture = Resources.Load<Texture2D>("Radiat/Surfaces/" + textureName);
            if (texture)
            {
                tint.SetTexture("_BaseMap", texture);
                tint.SetTexture("_MainTex", texture);
            }
        }

        public void Refresh(bool selected)
        {
            if (decorLights != null)
            {
                foreach (var light in decorLights)
                {
                    light.enabled = device.Settings.enabled;
                    light.intensity = 2.5f * device.Power;
                    light.spotAngle = Mathf.Clamp(device.Settings.coneAngle, 25, 105);
                }
                return;
            }
            if (surfaces == null) return;
            Color color = new Color(.23f, .39f, .29f);
            switch (device.Type)
            {
                case Tool.Source: color = device.Settings.enabled ? new Color(.34f, .76f, .39f) : Color.gray; break;
                case Tool.Mirror: color = device.Style == 1 ? new Color(.42f, .72f, .84f) : new Color(.56f, .82f, .74f); break;
                case Tool.Magnet: color = new Color(.22f, .53f, .47f); break;
                case Tool.Gas: color = new Color(.36f, .71f, .53f); break;
                case Tool.Concrete: color = new Color(.43f, .53f, .44f); break;
                case Tool.Graphite:
                case Tool.Detector:
                    float maxDose = device.Type == Tool.Graphite ? device.Settings.threshold : 50;
                    color = Color.Lerp(new Color(.28f, .8f, .45f), new Color(1f, .38f, .18f), Mathf.Clamp01(device.Dose / maxDose));
                    break;
            }
            if (selected) color = Color.Lerp(color, new Color(.64f, 1, .71f), .25f);
            if (color == previous) return;
            previous = color;
            tint.SetColor("_Color", color);
            tint.SetColor("_BaseColor", color);
            foreach (var surface in surfaces)
                if (surface) surface.SetPropertyBlock(tint);
        }
    }
}
