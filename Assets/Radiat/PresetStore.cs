using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Radiat
{
    [Serializable]
    class PresetCatalogue
    {
        public int version = 1;
        public List<PresetData> presets = new List<PresetData>();
    }

    public class PresetStore
    {
        readonly string path = Path.Combine(Application.persistentDataPath, "Radiat-presets.json");
        PresetCatalogue catalogue = new PresetCatalogue();
        public IReadOnlyList<PresetData> Presets => catalogue.presets;

        public void Read()
        {
            if (!File.Exists(path) && !File.Exists(path + ".bak")) return;
            try { catalogue = Decode(File.ReadAllText(path)); }
            catch (Exception) when (File.Exists(path + ".bak"))
            {
                catalogue = Decode(File.ReadAllText(path + ".bak"));
            }
        }

        static PresetCatalogue Decode(string json)
        {
            var data = JsonUtility.FromJson<PresetCatalogue>(json);
            if (data == null || data.version != 1 || data.presets == null)
                throw new InvalidDataException("Формат файла сохранений не поддерживается.");
            foreach (var preset in data.presets)
            {
                if (preset == null || string.IsNullOrWhiteSpace(preset.name) ||
                    !(preset.speed >= BenchPanel.MinSpeed && preset.speed <= BenchPanel.MaxSpeed) || preset.devices == null)
                    throw new InvalidDataException("Один из пресетов повреждён.");
                foreach (var device in preset.devices)
                {
                    if (device == null || !Enum.IsDefined(typeof(Tool), device.tool) ||
                        !(device.size.x > 0 && device.size.y > 0 && device.size.z > 0) ||
                        !(device.lifeMin > 0 && device.lifeMax >= device.lifeMin) ||
                        device.tool == Tool.Decor && (device.style < 0 || device.style >= DecorView.Names.Length))
                        throw new InvalidDataException("Один из приборов пресета повреждён.");
                }
            }
            return data;
        }

        public void Save(PresetData preset)
        {
            var next = new PresetCatalogue { presets = new List<PresetData>(catalogue.presets) };
            int index = next.presets.FindIndex(item => string.Equals(item.name, preset.name, StringComparison.OrdinalIgnoreCase));
            if (index >= 0) next.presets[index] = preset;
            else next.presets.Add(preset);
            Directory.CreateDirectory(Application.persistentDataPath);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(next, true));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
            catalogue = next;
        }
    }
}
