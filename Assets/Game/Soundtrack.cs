using System.Collections.Generic;
using UnityEngine;

namespace Mare
{
    public sealed class Soundtrack
    {
        readonly AudioSource calm, duel, effects;
        readonly Dictionary<string, AudioClip> clips = new();
        float tension;
        public int Music { get; private set; } = PlayerPrefs.GetInt("music", 6);
        public int Effects { get; private set; } = PlayerPrefs.GetInt("effects", 8);

        public Soundtrack(GameObject owner)
        {
            foreach (var clip in Resources.LoadAll<AudioClip>("Clips")) clips[clip.name] = clip;
            calm = Loop(owner, "port");
            duel = Loop(owner, "arena");
            effects = owner.AddComponent<AudioSource>();
            effects.playOnAwake = false;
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

        public void Mix(bool fighting, bool paused, float dt)
        {
            tension = Mathf.MoveTowards(tension, fighting ? 1 : 0, dt * 1.6f);
            float gain = Music * (paused ? .023f : .063f);
            calm.volume = gain * (1 - tension);
            duel.volume = gain * tension;
        }

        public void Adjust(bool music)
        {
            if (music) Music = (Music + 2) % 12;
            else Effects = (Effects + 2) % 12;
            PlayerPrefs.SetInt(music ? "music" : "effects", music ? Music : Effects);
            PlayerPrefs.Save();
        }

        public void Play(string name, float gain = 1)
        {
            if (clips.TryGetValue(name, out var clip)) effects.PlayOneShot(clip, gain * Effects * .1f);
        }
    }
}
