using System.Collections.Generic;
using UnityEngine;

namespace Mare
{
    public enum Sfx { Bell, Chain, Charge, Click, Deck, Dodge, Guard, Harm, Heavy, Hit, Jump, Lose, Perfect, Pickup, Plink, Riposte, Roll, Step, Swing, Whirl, Win }

    public sealed class Soundtrack
    {
        readonly AudioSource calm, duel, surf;
        readonly AudioSource[] voices = new AudioSource[12];
        int voice;
        float shore, duck, volume;
        readonly Dictionary<string, AudioClip> clips = new();
        readonly AudioClip[] sounds = new AudioClip[System.Enum.GetValues(typeof(Sfx)).Length];
        float tension;
        public int Music { get; private set; } = PlayerPrefs.GetInt("music", 6);
        public int Effects { get; private set; } = PlayerPrefs.GetInt("effects", 8);

        public Soundtrack(GameObject owner)
        {
            foreach (var clip in Resources.LoadAll<AudioClip>("Clips")) clips[clip.name] = clip;
            foreach (Sfx id in System.Enum.GetValues(typeof(Sfx)))
                if (!clips.TryGetValue(id.ToString().ToLowerInvariant(), out sounds[(int)id]))
                    Debug.LogError($"Sfx.{id} has no clip in Resources/Clips");
            calm = Loop(owner, "port");
            duel = Loop(owner, "arena");
            surf = Loop(owner, "surf");
            for (int i = 0; i < voices.Length; i++)
            {
                var source = owner.AddComponent<AudioSource>();
                source.playOnAwake = false;
                voices[i] = source;
            }
        }

        AudioSource Loop(GameObject owner, string id)
        {
            var source = owner.AddComponent<AudioSource>();
            source.volume = 0;
            source.loop = true;
            source.clip = clips.GetValueOrDefault(id);
            if (source.clip) source.Play();
            return source;
        }

        public void Mix(bool fighting, bool paused, float distanceToSea, float dt)
        {
            float target = paused ? .34f : 1;
            duck = Mathf.MoveTowards(duck, 0, dt * 2.4f);
            volume = Mathf.MoveTowards(volume, target, dt * 4.5f);
            shore = Mathf.MoveTowards(shore, Mathf.Clamp01(1 - distanceToSea / 20), dt * .77f);
            tension = Mathf.MoveTowards(tension, fighting ? 1 : 0, dt * 1.32f);
            float gain = Music * .059f * volume * (1 - duck);
            calm.volume = gain * Mathf.Sqrt(1 - tension);
            duel.volume = gain * Mathf.Sqrt(tension);
            surf.volume = Effects * .024f * volume * shore * (1 - tension);
        }

        public void Adjust(bool music)
        {
            if (music) Music = (Music + 2) % 12;
            else Effects = (Effects + 2) % 12;
            PlayerPrefs.SetInt(music ? "music" : "effects", music ? Music : Effects);
            PlayerPrefs.Save();
        }

        public void Play(Sfx id, float gain = 1)
        {
            var clip = sounds[(int)id];
            if (Effects == 0 || !clip) return;
            if (id is Sfx.Heavy or Sfx.Riposte or Sfx.Harm or Sfx.Perfect or Sfx.Win) duck = .48f;
            var source = voices[voice++ % voices.Length];
            source.pitch = id switch
            {
                Sfx.Step or Sfx.Deck => Random.Range(.87f, 1.14f),
                Sfx.Hit or Sfx.Swing or Sfx.Dodge or Sfx.Harm => Random.Range(.91f, 1.085f),
                _ => 1
            };
            source.clip = clip;
            source.volume = gain * Effects * .1f;
            source.Play();
        }
    }
}
