using System.Collections.Generic;
using UnityEngine;

namespace Radiat
{
    public class LabAudio : MonoBehaviour
    {
        readonly Dictionary<BenchDevice, float> lastDose = new Dictionary<BenchDevice, float>();
        readonly List<BenchDevice> missing = new List<BenchDevice>();
        IBench bench;
        AudioSource actions, counter, music, atmosphere;
        AudioClip[] noises;
        int previousNoise = -1;
        float nextNoise, musicTarget;
        AudioClip click, place, remove, complete;
        float activity;

        public float Volume { get; set; }
        public float CounterVolume { get; set; }
        public float MusicVolume { get; set; }
        public float AmbienceVolume { get; set; }

        public void Init(IBench simulation)
        {
            bench = simulation;
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat("Radiat.SfxVolume", .65f));
            CounterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Radiat.CounterVolume", .65f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Radiat.MusicVolume", .6f));
            AmbienceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Radiat.AmbienceVolume", .55f));
            music = CreateSource("Музыка меню");
            music.volume = 0;
            music.loop = true;
            music.clip = Clip("MenuTheme");
            atmosphere = CreateSource("Атмосфера лаборатории");
            noises = new[] { Clip("Relay"), Clip("Bulkhead"), Clip("Vent"), Clip("Pipe") };
            actions = CreateSource("Кнопки и приборы");
            counter = CreateSource("Счётчик Гейгера");
            counter.clip = Clip("Geiger");
            counter.loop = true;
            click = Clip("Click");
            place = Clip("Place");
            remove = Clip("Remove");
            complete = Clip("Complete");

            if (!FindFirstObjectByType<AudioListener>())
            {
                Camera camera = Camera.main;
                if (camera) camera.gameObject.AddComponent<AudioListener>();
                else gameObject.AddComponent<AudioListener>();
            }
        }

        AudioSource CreateSource(string title)
        {
            var audioObject = new GameObject(title);
            audioObject.transform.SetParent(transform, false);
            var source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }

        static AudioClip Clip(string name) => Resources.Load<AudioClip>("Radiat/Audio/" + name);

        public void Click() => Play(click);
        public void Place() => Play(place);
        public void Remove() => Play(remove);
        public void Complete() => Play(complete);

        void Play(AudioClip clip)
        {
            if (clip && Volume > 0) actions.PlayOneShot(clip, Volume);
        }

        public void PersistVolume()
        {
            PlayerPrefs.SetFloat("Radiat.SfxVolume", Volume);
            PlayerPrefs.SetFloat("Radiat.CounterVolume", CounterVolume);
            PlayerPrefs.SetFloat("Radiat.MusicVolume", MusicVolume);
            PlayerPrefs.SetFloat("Radiat.AmbienceVolume", AmbienceVolume);
        }

        public void StopCounter()
        {
            activity = 0;
            if (counter && counter.isPlaying) counter.Stop();
        }

        internal void UpdateSoundscape(bool inMenu, bool inLab)
        {
            if (inMenu && music.clip && MusicVolume > 0 && !music.isPlaying) music.Play();
            musicTarget = inMenu ? MusicVolume * .5f : 0;
            music.volume = Mathf.MoveTowards(music.volume, musicTarget, Time.unscaledDeltaTime * .6f);
            if (music.volume <= 0 && musicTarget <= 0 && music.isPlaying) music.Stop();

            if (!inLab || AmbienceVolume <= 0)
            {
                nextNoise = 0;
                if (atmosphere.isPlaying) atmosphere.Stop();
                return;
            }

            float now = Time.unscaledTime;
            if (nextNoise == 0) nextNoise = now + Random.Range(12f, 27f);
            if (now < nextNoise || atmosphere.isPlaying) return;

            // Some intervals stay quiet. Each sound has time to finish before the next.
            nextNoise = now + Random.Range(19f, 46f);
            if (Random.value < .25f) return;
            int pick = Random.Range(0, noises.Length - (previousNoise < 0 ? 0 : 1));
            if (previousNoise >= 0 && pick >= previousNoise) pick++;
            var clip = noises[pick];
            if (!clip) return;
            previousNoise = pick;
            atmosphere.clip = clip;
            atmosphere.pitch = Random.Range(.72f, .94f);
            atmosphere.panStereo = Random.Range(-.45f, .45f);
            atmosphere.volume = AmbienceVolume * Random.Range(.09f, .18f);
            nextNoise += clip.length / atmosphere.pitch;
            atmosphere.Play();
        }

        void OnDisable()
        {
            if (music) { music.Stop(); music.volume = 0; }
            if (atmosphere) atmosphere.Stop();
            nextNoise = 0;
        }

        void Update()
        {
            if (bench == null) return;

            float hits = 0;
            missing.Clear();
            foreach (var entry in lastDose)
                if (!entry.Key) missing.Add(entry.Key);
            foreach (var device in missing) lastDose.Remove(device);

            foreach (var device in bench.Equipment)
            {
                if (device.Type != Tool.Detector) continue;
                lastDose.TryGetValue(device, out float previous);
                hits += Mathf.Max(0, device.Dose - previous);
                lastDose[device] = device.Dose;
            }

            if (bench.Paused || CounterVolume <= 0)
            {
                StopCounter();
                return;
            }

            activity = Mathf.Max(0, activity - Time.unscaledDeltaTime * 2.1f);
            if (hits > 0) activity = Mathf.Min(1, Mathf.Max(activity, .35f) + hits * .13f);
            if (activity > 0 && counter.clip)
            {
                counter.volume = CounterVolume * .32f * activity;
                if (!counter.isPlaying) counter.Play();
            }
            else if (counter.isPlaying) counter.Stop();
        }
    }
}
