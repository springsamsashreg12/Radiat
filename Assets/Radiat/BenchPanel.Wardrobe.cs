using UnityEngine;

namespace Radiat
{
    public partial class BenchPanel
    {
        const string OutfitPreference = "Radiat.Radik.Outfit";
        static readonly string[] OutfitIcons = { "", "Glasses", "Scarf", "Helmet", "Headset", "Badge" };
        static readonly string[] OutfitNames = { "Классика", "Защитные очки", "Мятный шарф", "Каска", "Наушник", "Золотой значок" };
        static readonly int[] OutfitAwards = { -1, 0, 1, 9, 7, 10 };
        int outfit, wardrobePreview;

        void LoadOutfit()
        {
            int saved = PlayerPrefs.GetInt(OutfitPreference, 0);
            outfit = saved >= 0 && saved < OutfitNames.Length && OutfitUnlocked(saved) ? saved : 0;
            wardrobePreview = outfit;
        }

        static bool OutfitUnlocked(int index) => index == 0 || HasAchievement(OutfitAwards[index]);

        void DrawRadikSprite(string pose, Rect rect, int clothing)
        {
            Icon("Radik/" + pose, rect);
            if (clothing != 0) Icon("Radik/Outfits/" + OutfitIcons[clothing], rect);
        }

        void DrawWardrobe()
        {
            Rect window = ProgressWindow("Гардероб Радика", 404, "Folder");
            if (Button(new Rect(window.xMax - 50, window.y + 10, 35, 30), "×"))
            { Open(Dialog.None); return; }

            var preview = new Rect(window.x + 24, window.y + 61, 232, 232);
            DrawWardrobePreview(preview);
            DrawRadikSprite(Mathf.Repeat(Time.unscaledTime, 5f) < .16f ? "Blink" : "Idle", new Rect(preview.x + 20, preview.y + 20, 192, 192), wardrobePreview);

            for (int i = 0; i < OutfitNames.Length; i++)
            {
                bool unlocked = OutfitUnlocked(i);
                string status = i == outfit ? "надето" : unlocked ? "доступно" : "закрыто";
                if (MenuKey(new Rect(window.x + 275, window.y + 58 + i * 49, 381, 42),
                    OutfitNames[i] + "  ·  " + status, unlocked ? "Check" : "Stop", wardrobePreview == i))
                    wardrobePreview = i;
            }

            if (!OutfitUnlocked(wardrobePreview))
            {
                int award = OutfitAwards[wardrobePreview];
                GUI.Label(new Rect(window.x + 24, window.y + 309, 236, 70), "За ачивку «" + AchievementNames[award] + "».", body);
            }
            else if (wardrobePreview != outfit &&
                MenuKey(new Rect(window.x + 24, window.y + 309, 232, 40), "Надеть", "Check", true))
            {
                outfit = wardrobePreview;
                PlayerPrefs.SetInt(OutfitPreference, outfit);
                PlayerPrefs.Save();
            }
        }
    }
}
