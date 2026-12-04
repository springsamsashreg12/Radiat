using System.Collections.Generic;
using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel
    {
        const int ModelColumns = 7;
        const float ModelSpacing = 2.55f;
        static readonly Vector3 GalleryOrigin = new Vector3(1000, 0, 0);
        readonly List<Transform> galleryModels = new List<Transform>();
        GameObject gallery;
        Vector3 cameraBeforeGallery;
        Quaternion rotationBeforeGallery;

        void OpenModels()
        {
            var view = GetComponent<BenchView>();
            if (!view) return;

            cameraBeforeGallery = benchCamera.transform.position;
            rotationBeforeGallery = benchCamera.transform.rotation;
            gallery = new GameObject("Radiat — model gallery");
            gallery.transform.SetParent(transform);
            var entries = EquipmentCatalog.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var model = new GameObject(entry.Name);
                model.transform.SetParent(gallery.transform, false);
                var position = GalleryOrigin + new Vector3(
                    (i % ModelColumns - (ModelColumns - 1) * .5f) * ModelSpacing,
                    4.15f - i / ModelColumns * ModelSpacing, 0);
                var device = model.AddComponent<BenchDevice>();
                device.Apply(DeviceData.Create(entry.Tool, position, entry.Style));
                model.transform.localScale = Vector3.one * .63f;
                model.transform.rotation = Quaternion.Euler(-16, 24, 0);
                if (entry.Tool == Tool.Decor && entry.Style == 3) device.Settings.enabled = false;
                view.RefreshDevice(device, false);
                galleryModels.Add(model.transform);
            }
            SyncPause();
            PositionGalleryCamera();
            audio.Click();
        }

        void PositionGalleryCamera()
        {
            benchCamera.transform.SetPositionAndRotation(GalleryOrigin + new Vector3(0, .6f, -20), Quaternion.identity);
            benchCamera.pixelRect = new Rect(0, 0, Screen.width, Mathf.Max(1, Screen.height - 66 * scale));
            float aspect = benchCamera.pixelWidth / (float)benchCamera.pixelHeight;
            benchCamera.orthographicSize = Mathf.Max(5.9f, 9.5f / aspect);
        }

        void CloseModels()
        {
            if (!gallery) return;
            gallery.SetActive(false);
            Destroy(gallery);
            gallery = null;
            galleryModels.Clear();
            benchCamera.transform.SetPositionAndRotation(cameraBeforeGallery, rotationBeforeGallery);
            benchCamera.pixelRect = new Rect(field.x * scale, (height - field.yMax) * scale, field.width * scale, field.height * scale);
            benchCamera.orthographicSize = Mathf.Max(5.65f, 9f * field.height / field.width);
            SyncPause();
        }

        void DrawModels()
        {
            Fill(new Rect(0, 0, width, 64), Panel);
            GUI.Label(new Rect(20, 13, 500, 24), "Отладка · 3D-модели", heading);
            GUI.Label(new Rect(20, 36, 500, 22), $"{galleryModels.Count} позиций каталога", small);
            if (Button(new Rect(width - 143, 12, 125, 38), "Назад") ||
                Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                CloseModels();
                Event.current.Use();
                return;
            }
            for (int i = 0; i < galleryModels.Count; i++)
            {
                var model = galleryModels[i];
                Vector2 anchor = Project(model.position + Vector3.down * 1.04f);
                float labelWidth = Mathf.Min(145, benchCamera.pixelWidth / scale * ModelSpacing / (2 * benchCamera.orthographicSize * benchCamera.aspect) - 4);
                var label = new Rect(anchor.x - labelWidth / 2, anchor.y, labelWidth, 21);
                Box(label, Panel);
                GUI.Label(label, model.name, tab);
            }
        }
    }
}
