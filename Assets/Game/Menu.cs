using System;
using System.Collections;
using System.Collections.Generic;

namespace Mare
{
    // Keep shows the harbor painting only if the screen underneath already showed it. Cover is the title layout.
    public enum Backdrop { Keep, Harbor, Cover }

    // Items appear in the order they are added. Checks pick them by position.
    public sealed class Menu : IEnumerable<Menu.Item>
    {
        public sealed class Item
        {
            public string Name, About;
            public Func<string> Value;
            public Action Pick;
            // Left is -1 and right is +1. Only value rows have one, and it stops at the ends.
            public Action<int> Step;
            public string Label => Value == null ? Name : $"{Name}     {Value()}";
        }

        public readonly string Title, Copy;
        public readonly Hint Help;
        public readonly Action Back;
        public readonly Backdrop Backdrop;
        public readonly List<Item> Items = new();
        // Lives on the menu, so coming back to it lands on the item that was picked.
        public int Selected;

        public Menu(string title, string copy, Hint help, Action back = null, Backdrop backdrop = Backdrop.Keep)
        {
            Title = title;
            Copy = copy;
            Help = help;
            Back = back;
            Backdrop = backdrop;
        }

        public void Add(string name, Action pick, string about = null) =>
            Items.Add(new Item { Name = name, Pick = pick, About = about });

        // A volume row shows its level as a percentage. Confirm turns it up and wraps to silence, as it always did.
        public void Add(string name, Func<int> level, Action<int> set, string about = null) =>
            Items.Add(new Item
            {
                Name = name, About = about,
                Value = () => $"{level() * 10}%",
                Pick = () => set((level() + Settings.Notch) % (Settings.Loudest + Settings.Notch)),
                Step = way => set(Math.Clamp(level() + way * Settings.Notch, 0, Settings.Loudest))
            });

        // A switch row: confirm flips it, left turns it off and right turns it on.
        public void Add(string name, Func<bool> on, Action<bool> set, string about = null) =>
            Items.Add(new Item
            {
                Name = name, About = about,
                Value = () => on() ? "Sim" : "Não",
                Pick = () => set(!on()),
                Step = way => set(way > 0)
            });

        public IEnumerator<Item> GetEnumerator() => Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
