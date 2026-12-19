using System.Collections.Generic;

namespace Mare
{
    public enum Verb { Move, Choose, Confirm, Back, Pause, Talk, Jump, Dodge, Thrust, Spin }

    // Text that names a control. It reads in the words of the device the player touched last, every time it is shown.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Hint
    {
        // The on-screen name of every control, for the keys and buttons Controls.cs reads. A keycap shows the short form.
        static readonly Dictionary<Verb, (string keyboard, string keycap, string pad)> names = new()
        {
            [Verb.Move] = ("WASD ou setas", null, "Analógico"),
            [Verb.Choose] = ("W / S", null, "Analógico"),
            [Verb.Confirm] = ("Enter", null, "A"),
            // B goes back in menus and conversations, Start pauses play and also goes back.
            [Verb.Back] = ("Esc", null, "B"),
            [Verb.Pause] = ("Esc", null, "Start"),
            [Verb.Talk] = ("E", null, "A"),
            [Verb.Jump] = ("Espaço", null, "RB"),
            [Verb.Dodge] = ("Shift ou botão direito", "Shift", "B"),
            [Verb.Thrust] = ("J ou clique esquerdo", "J", "X"),
            [Verb.Spin] = ("K", null, "Y")
        };

        // Where the keyboard and the gamepad need different sentences, not just another name, both are written out here.
        public static readonly Hint
            Walk = new("Use <color=#FFC369>WASD</color> ou as <color=#FFC369>setas</color> para ir até Tito, no cais.",
                "Use o <color=#FFC369>analógico</color> para ir até Tito, no cais."),
            DodgeOnCue = new("Ao ver <color=#FFC369>AGORA</color>, use Shift ou o botão direito.",
                "Ao ver <color=#FFC369>AGORA</color>, aperte B."),
            WaitToDodge = new("Espere o aviso para esquivar com Shift ou o botão direito.",
                "Espere o aviso para esquivar com B."),
            FinishBruma = new("Acerte Bruma com o clique esquerdo ou K.",
                "Acerte Bruma com X ou Y para vencer."),
            ThrustAfterCut = new("Após um corte, clique com o botão esquerdo para dar a Estocada.",
                "Após um corte, aperte X para dar a Estocada."),
            ChainAfterCut = new("Após um corte, clique com o botão esquerdo para emendar a estocada.",
                "Aperte X logo após o corte para emendar a estocada."),
            UseThrust = new("Clique esquerdo   Estocada!", "X   Use a Estocada!"),
            HoldStill = new("Fique parada e me deixe chegar perto. Quando aparecer AGORA, aperte Shift ou clique com o botão direito uma vez.",
                "Solte o analógico e me deixe chegar perto. Quando aparecer AGORA, aperte B uma vez. Quero ver o fio passar raspando."),
            ThrustLesson = new("Logo depois de um corte, aperte J ou clique com o botão esquerdo para a Estocada. Após uma esquiva perfeita, use o mesmo comando para contra-atacar.",
                "Aperte X logo depois de um corte para emendar a Estocada. Depois de uma esquiva perfeita, X vira contra-ataque.");

        readonly string keyboard, pad;

        // Writes {Dodge}, {Jump} and the other verbs as the name each device gives them.
        public Hint(string text) : this(text, text) { }

        public Hint(string keyboard, string pad)
        {
            this.keyboard = Fill(keyboard, false);
            this.pad = Fill(pad, true);
        }

        public static implicit operator Hint(string text) => new(text);

        public string Text => Controls.UsingPad ? pad : keyboard;

        public static string Key(Verb verb, bool pad) => pad ? names[verb].pad : names[verb].keycap ?? names[verb].keyboard;

        static string Fill(string text, bool pad)
        {
            foreach (var (verb, name) in names)
                text = text.Replace("{" + verb + "}", pad ? name.pad : name.keyboard);
            return text;
        }
    }
}
