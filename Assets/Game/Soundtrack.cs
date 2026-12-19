using System.Collections.Generic;
using UnityEngine;

namespace Mare
{
    public enum Sfx { Bell, Chain, Charge, Click, Deck, Dodge, Guard, Harm, Heavy, Hit, Jump, Lose, Perfect, Pickup, Plink, Riposte, Roll, Step, Swing, Whirl, Win }

    // Interface sounds are the existing clips told apart by pitch and gain.
    public enum Tap { Move, Change, Limit, Confirm, Back, Letter, Coin }

    public sealed class Soundtrack
    {
        // Low health muffles the music down to this cutoff. It closes in a third of a second and opens faster.
        const float OpenHz = 22000, MuffledHz = 650, MuffleIn = 3, MuffleOut = 6;

        static (Sfx clip, float gain, float pitch) Voice(Tap tap) => tap switch
        {
            Tap.Move => (Sfx.Click, .4f, 1.18f),
            Tap.Change => (Sfx.Click, .55f, 1.4f),
            Tap.Limit => (Sfx.Click, .32f, .72f),
            Tap.Confirm => (Sfx.Click, .55f, 1),
            Tap.Back => (Sfx.Click, .5f, .82f),
            Tap.Letter => (Sfx.Click, .1f, 1.9f),
            Tap.Coin => (Sfx.Plink, .16f, 1.25f),
            _ => throw new System.ArgumentOutOfRangeException(nameof(tap))
        };

        readonly AudioSource calm, duel, surf;
        // On the loops' object, so it muffles the music and leaves the effects voices alone.
        readonly AudioLowPassFilter muffler;
        readonly AudioSource[] voices = new AudioSource[12];
        int voice;
        float shore, duck, volume, muffle;
        readonly Dictionary<string, AudioClip> clips = new();
        readonly AudioClip[] sounds = new AudioClip[System.Enum.GetValues(typeof(Sfx)).Length];
        float tension;
        readonly Settings settings;

        public Soundtrack(GameObject owner, Settings options)
        {
            settings = options;
            foreach (var clip in Resources.LoadAll<AudioClip>("Clips")) clips[clip.name] = clip;
            foreach (Sfx id in System.Enum.GetValues(typeof(Sfx)))
                if (!clips.TryGetValue(id.ToString().ToLowerInvariant(), out sounds[(int)id]))
                    Debug.LogError($"Sfx.{id} has no clip in Resources/Clips");
            calm = Loop(owner, "port");
            duel = Loop(owner, "arena");
            surf = Loop(owner, "surf");
            muffler = owner.AddComponent<AudioLowPassFilter>();
            muffler.enabled = false;
            var effects = new GameObject("Efeitos");
            effects.transform.SetParent(owner.transform, false);
            for (int i = 0; i < voices.Length; i++)
            {
                var source = effects.AddComponent<AudioSource>();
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

        public void Mix(bool fighting, bool paused, float distanceToSea, bool peril, float dt)
        {
            muffle = Mathf.MoveTowards(muffle, peril ? 1 : 0, dt * (peril ? MuffleIn : MuffleOut));
            muffler.enabled = muffle > 0;
            muffler.cutoffFrequency = OpenHz * Mathf.Pow(MuffledHz / OpenHz, muffle);
            float target = paused ? .34f : 1;
            duck = Mathf.MoveTowards(duck, 0, dt * 2.4f);
            volume = Mathf.MoveTowards(volume, target, dt * 4.5f);
            shore = Mathf.MoveTowards(shore, Mathf.Clamp01(1 - distanceToSea / 20), dt * .77f);
            tension = Mathf.MoveTowards(tension, fighting ? 1 : 0, dt * 1.32f);
            float gain = settings.Music * .059f * volume * (1 - duck);
            calm.volume = gain * Mathf.Sqrt(1 - tension);
            duel.volume = gain * Mathf.Sqrt(tension);
            surf.volume = settings.Effects * .024f * volume * shore * (1 - tension);
        }

        public void Play(Tap tap)
        {
            var (clip, gain, pitch) = Voice(tap);
            Play(clip, gain, pitch);
        }

        public void Play(Sfx id, float gain = 1, float pitch = 1)
        {
            var clip = sounds[(int)id];
            if (settings.Effects == 0 || !clip) return;
            if (id is Sfx.Heavy or Sfx.Riposte or Sfx.Harm or Sfx.Perfect or Sfx.Win) duck = .48f;
            var source = voices[voice++ % voices.Length];
            source.pitch = pitch * id switch
            {
                Sfx.Step or Sfx.Deck => Random.Range(.87f, 1.14f),
                Sfx.Hit or Sfx.Swing or Sfx.Dodge or Sfx.Harm => Random.Range(.91f, 1.085f),
                _ => 1
            };
            source.clip = clip;
            source.volume = gain * settings.Effects * .1f;
            source.Play();
        }
    }
}
