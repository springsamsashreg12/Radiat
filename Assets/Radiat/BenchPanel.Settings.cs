using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel
    {
        int settingsTab;
        static readonly string[] SettingsTabs = { "Симуляция", "Звук", "Радик" };
        const string Preferences = "Radiat.Settings.";

        void ReadSettings()
        {
            grid = ReadToggle("Grid");
            companionVisible = ReadToggle("Companion");
            companionWalk = ReadToggle("Walk");
            companionTips = ReadToggle("Tips");
            companionReaction = ReadToggle("Reaction");
            companionPace = Mathf.Clamp(PlayerPrefs.GetFloat(Preferences + "Pace", 34), 15, 65);
            tipInterval = Mathf.Clamp(PlayerPrefs.GetFloat(Preferences + "TipInterval", 120), 60, 240);
        }

        static bool ReadToggle(string name) => PlayerPrefs.GetInt(Preferences + name, 1) != 0;

        bool SettingToggle(Rect rect, string label, string key, bool value)
        {
            if (!MenuKey(rect, label + (value ? "  ·  Вкл." : "  ·  Выкл."), value ? "Check" : "Stop")) return value;
            PlayerPrefs.SetInt(Preferences + key, value ? 0 : 1);
            return !value;
        }

        void DrawSettings()
        {
            Rect r = ProgressWindow("Настройки", 425, "Settings");
            if (Button(new Rect(r.xMax - 50, r.y + 10, 35, 30), "×"))
            { Open(Dialog.None); PlayerPrefs.Save(); return; }

            for (int i = 0; i < SettingsTabs.Length; i++)
                if (MenuKey(new Rect(r.x + 18 + i * 152, r.y + 52, 143, 34),
                    SettingsTabs[i], null, settingsTab == i)) settingsTab = i;

            float x = r.x + 21, y = r.y + 106;
            switch (settingsTab)
            {
                case 0:
                    GUI.Label(new Rect(x, y, 500, 25), $"Скорость текущей сцены ×{bench.Speed:0.##}", heading);
                    bench.Speed = GUI.HorizontalSlider(new Rect(x, y + 35, 316, 18), bench.Speed, MinSpeed, MaxSpeed);
                    if (Button(new Rect(x + 334, y + 26, 112, 33), "Обычная")) bench.Speed = 1;
                    GUI.Label(new Rect(x, y + 63, 484, 25), "Клавиши 1–9 меняют скорость. 5 возвращает ×1.", small);
                    grid = SettingToggle(new Rect(x, y + 99, 340, 38), "Сетка поля", "Grid", grid);
                    if (MenuKey(new Rect(x, y + 145, 340, 38), "Эффекты монитора  ·  " + (monitor.Motion ? "Вкл." : "Выкл."),
                        monitor.Motion ? "Check" : "Stop"))
                    {
                        monitor.Motion = !monitor.Motion;
                        PlayerPrefs.SetInt("Radiat.MenuMotion", monitor.Motion ? 1 : 0);
                    }
                    break;
                case 1:
                    GUI.Label(new Rect(x, y, 440, 25), $"Громкость интерфейса {audio.Volume:P0}", heading);
                    float volume = GUI.HorizontalSlider(new Rect(x, y + 34, 316, 18), audio.Volume, 0, 1);
                    if (Button(new Rect(x + 334, y + 25, 106, 33), volume > 0 ? "Выключить" : "Включить"))
                        volume = volume > 0 ? 0 : .65f;
                    if (volume != audio.Volume)
                    {
                        audio.Volume = volume;
                        audio.PersistVolume();
                    }
                    if (MenuKey(new Rect(x, y + 75, 316, 38), "Прослушать звук", "Play")) audio.Complete();
                    GUI.Label(new Rect(x, y + 132, 440, 25), $"Громкость счётчика {audio.CounterVolume:P0}", heading);
                    float counterVolume = GUI.HorizontalSlider(new Rect(x, y + 164, 316, 18), audio.CounterVolume, 0, 1);
                    if (counterVolume != audio.CounterVolume)
                    {
                        audio.CounterVolume = counterVolume;
                        audio.PersistVolume();
                    }
                    GUI.Label(new Rect(x, y + 197, 440, 23), $"Музыка меню {audio.MusicVolume:P0}", heading);
                    float musicVolume = GUI.HorizontalSlider(new Rect(x, y + 225, 316, 17), audio.MusicVolume, 0, 1);
                    GUI.Label(new Rect(x, y + 248, 440, 23), $"Атмосфера лаборатории {audio.AmbienceVolume:P0}", heading);
                    float ambienceVolume = GUI.HorizontalSlider(new Rect(x, y + 276, 316, 17), audio.AmbienceVolume, 0, 1);
                    if (musicVolume != audio.MusicVolume || ambienceVolume != audio.AmbienceVolume)
                    {
                        audio.MusicVolume = musicVolume;
                        audio.AmbienceVolume = ambienceVolume;
                        audio.PersistVolume();
                    }
                    break;
                case 2:
                    companionVisible = SettingToggle(new Rect(x, y, 313, 34), "Радик на поле", "Companion", companionVisible);
                    companionWalk = SettingToggle(new Rect(x, y + 39, 313, 34), "Прогулки", "Walk", companionWalk);
                    bool hadTips = companionTips;
                    companionTips = SettingToggle(new Rect(x, y + 78, 313, 34), "Случайные советы", "Tips", companionTips);
                    companionReaction = SettingToggle(new Rect(x, y + 117, 313, 34), "Реакция на 1000 частиц", "Reaction", companionReaction);
                    if (hadTips && !companionTips && !shock) bubbleUntil = 0;
                    if (shock && !companionReaction) bubbleUntil = 0;
                    GUI.Label(new Rect(x, y + 166, 405, 22), $"Темп прогулки   {companionPace:F0}", small);
                    float pace = GUI.HorizontalSlider(new Rect(x, y + 190, 313, 16), companionPace, 15, 65);
                    if (pace != companionPace)
                    {
                        companionPace = pace;
                        PlayerPrefs.SetFloat(Preferences + "Pace", pace);
                    }
                    GUI.Label(new Rect(x, y + 212, 405, 22), $"Средний интервал советов   {tipInterval:F0} с", small);
                    float interval = GUI.HorizontalSlider(new Rect(x, y + 236, 313, 16), tipInterval, 60, 240);
                    if (interval != tipInterval)
                    {
                        tipInterval = interval;
                        nextTip = Time.unscaledTime + TipDelay();
                        PlayerPrefs.SetFloat(Preferences + "TipInterval", interval);
                    }
                    DrawRadikSprite("Idle", new Rect(x + 399, y + 11, 130, 130), outfit);
                    GUI.Label(new Rect(x + 359, y + 154, 255, 80), "Радика можно взять мышью и перенести в другую часть поля.", body);
                    break;
            }
        }
    }
}
