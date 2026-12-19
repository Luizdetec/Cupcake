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

        // A value row shows its value after the name, and picking it changes the value in place.
        public void Add(string name, Func<string> value, Action change, string about = null) =>
            Items.Add(new Item { Name = name, Value = value, Pick = change, About = about });

        public IEnumerator<Item> GetEnumerator() => Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
