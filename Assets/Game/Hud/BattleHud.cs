using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // The duel layer: health plates, warning bar, combo, stance, technique bar, tip and the victory banner.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    sealed class BattleHud
    {
        sealed class Plate
        {
            public TMP_Text name, health;
            public RawImage portrait;
            public Image bar, lag;
            public int hp = -1;
            public float flash;
            public bool peril;
        }

        sealed class Ability
        {
            public RectTransform root;
            public Image symbol, halo, key, charge;
            public TMP_Text input, name;
            public bool available;
            public float pulse;
        }

        static readonly Hint Chain = "<color=#FFC369>{Thrust}</color>   Emendar estocada",
            Flank = "<color=#FFC369>{Thrust}</color>   Atacar pelo flanco",
            SpinReady = "<color=#FFC369>{Spin}</color>   Giro de Maré carregado",
            SpinBruma = "Aperte {Spin} para acertar Bruma com o Giro de Maré.";

        const float StrikeWidth = 292, SlotWidth = 244, TechniqueHeight = 84;
        // In peril Cupcake's bar beats between mint and coral at PerilBeat radians a second and her portrait swells by PerilSwell.
        const float PerilBeat = 7.5f, PerilSwell = .07f;
        readonly Kit kit;
        readonly Settings settings;
        readonly RectTransform matchRibbon, danger, perfectZone, timing, combo, stance, techniqueBar, tip, victory;
        readonly TMP_Text status, threat, count, attitude, advice;
        readonly Image alert, warning;
        readonly Plate[] plates = new Plate[2];
        readonly Ability[] skills = new Ability[4];
        readonly string[] pc = Caps(false), pad = Caps(true);
        readonly float[] lagHealth = new float[2];
        readonly float[] shownCharge = new float[4];
        readonly bool[] litSkill = new bool[4];
        float perfectStart = -1, shownProgress = -1, streakPulse;
        int streak;
        bool padShown;
        Duel duel;
        Vector2? controlPress;

        public static string[] Caps(bool pad) => new[]
            { "AUTO", Hint.Key(Verb.Dodge, pad).ToUpperInvariant(), Hint.Key(Verb.Thrust, pad), Hint.Key(Verb.Spin, pad) };

        public BattleHud(Kit kit, RectTransform fight, Settings options)
        {
            this.kit = kit;
            settings = options;
            var heavy = kit.Heavy;
            var scroll = kit.Cut(1280, 512, 768, 256);
            for (int i = 0; i < plates.Length; i++)
            {
                int side = i == 0 ? 1 : -1;
                var color = i == 0 ? Mint : Coral;
                var p = plates[i] = new Plate();
                var root = Node(fight, i == 0 ? "Cupcake" : "Rival", new Vector2(i, 1), side * 244, -63, 440, 92);
                Art(root, scroll, Center, side * 24, -8, 422, 99).rectTransform.localScale = new Vector3(side, 1, 1);
                p.portrait = kit.Portrait(root, side * -174, 0, 94, color);
                p.name = Label(root, Center, side * -36, 12, 168, 36, 23, Paper, "", heavy,
                    i == 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
                p.health = Label(root, Center, side * 100, 12, 96, 36, 20, color, "", heavy,
                    i == 0 ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
                var track = Art(root, null, Center, side * 14, -13, 268, 14, Shade).rectTransform;
                p.lag = Bar(track, Gold, i == 1);
                p.bar = Bar(track, color, i == 1);
                Art(p.bar.rectTransform, null, Top, 0, -1.5f, 268, 3, Alpha(Paper, .5f));
                for (int tick = 1; tick < 4; tick++)
                    Art(track, null, Left, tick * 67, 0, 2, 14, Alpha(Navy, .5f));
            }
            matchRibbon = Art(fight, kit.Idle, Top, 0, -56, 404, 72).rectTransform;
            status = Label(matchRibbon, Center, 0, 1, 267, 42, 23, Paper, "", kit.Book);
            danger = kit.Panel(fight, Top, 0, -58, 352, 76);
            alert = Art(danger, kit.Icon(3, 1), Center, -130, 10, 30, 30);
            threat = Label(danger, Center, 14, 11, 250, 36, 23, Paper, "", heavy);
            var attackTrack = Art(danger, null, Center, 0, -16, StrikeWidth, 10, Shade).rectTransform;
            perfectZone = Art(attackTrack, null, Left, 0, 0, 0, 10, Alpha(Gold, .58f)).rectTransform;
            perfectZone.pivot = Left;
            warning = Bar(attackTrack, Coral);
            Art(perfectZone, null, Left, 0, 0, 3, 18, Gold);
            timing = Art(attackTrack, kit.Disk, Left, 0, 0, 19, 19, Navy).rectTransform;
            Art(timing, kit.Disk, Center, 0, 0, 13, 13, Paper);

            combo = Art(fight, kit.Banner, NW, 203, -133, 186, 50, Navy).rectTransform;
            Art(combo, kit.Icon(5, 1), Center, -60, 0, 30, 30, Gold);
            count = Label(combo, Center, 16, 1, 118, 41, 23, Gold, "", kit.Book);
            stance = Art(fight, kit.Banner, NE, -220, -133, 220, 50, Navy).rectTransform;
            Art(stance, kit.Icon(4, 1), Center, -74, 0, 30, 30);
            attitude = Label(stance, Center, 16, 0, 148, 38, 20, Gold, "", heavy);

            techniqueBar = kit.Panel(fight, Bottom, 0, 63, SlotWidth * skills.Length + 22, TechniqueHeight);
            for (int i = 0; i < skills.Length; i++)
            {
                var a = skills[i] = new Ability();
                a.root = Node(techniqueBar, "Técnica", Center, (i - 1.5f) * SlotWidth, 0, SlotWidth, 84);
                if (i != 1) Art(a.root, kit.Sparkle, Left, i == 0 ? SlotWidth : 0, 0, 11, 19, Gold);
                a.halo = Art(a.root, kit.Glow, Center, -76, 6, 119, 119);
                Art(a.root, kit.Bezel, Center, -76, 6, 68, 68);
                a.symbol = Art(a.root, kit.Icon(3 + i), Center, -76, 10, 46, 46);
                a.name = Label(a.root, Center, 39, 10, 140, 36, 20, Paper, "", heavy, TextAlignmentOptions.Left);
                float keyWidth = i < 2 ? 72 : 43;
                a.key = Art(a.root, kit.Keycap, Center, -76, -21, keyWidth, 28, Mint);
                a.key.pixelsPerUnitMultiplier = 3;
                a.input = Label(a.key.rectTransform, Center, 0, 1, keyWidth - 8, 28, 18, Navy, pc[i], heavy);
                var track = Art(a.root, null, Center, 38, -13, 138, 8, Shade);
                a.charge = Bar(track.rectTransform, Mint);
                if (i == 3)
                    for (int j = 1; j < 6; j++) Art(track.rectTransform, null, Left, 23 * j, 0, 3, 8, Navy);
            }
            tip = Art(fight, kit.Banner, Bottom, 0, 136, 780, 54, Navy).rectTransform;
            advice = Label(tip, Center, 0, 1, 1100, 42, 21, Paper, "", heavy);
            tip.gameObject.SetActive(false);
            victory = Art(fight, kit.Sel, Bottom, 0, 95, 484, 84).rectTransform;
            Art(victory, kit.Flourish, Top, 0, 13, 334, 47);
            Label(victory, Center, 0, 3, 310, 58, 40, Navy, "Vitória!", kit.Book);
            Show(victory, false);
            Restyle();
            settings.Changed += Restyle;
        }

        void Restyle()
        {
            advice.fontSize = settings.HighContrast ? 25 : 21;
            FitAdvice(advice.text);
        }

        // Forgets the control the pointer pressed, so a new screen starts with the pointer free.
        public void Release() => controlPress = null;

        // On the first frame after a restart the HUD still shows the duel that ended, so route against the live one.
        public void ResolveClick(ref Controls input, ActionCue cue, Duel live)
        {
            if (live == null || live.Won || live.Lost)
            {
                input.thrust |= input.click;
                return;
            }
            // The button can disappear under the pointer while the thrust is winding up.
            if (controlPress is Vector2 point)
            {
                if (input.click || (input.pointer - point).sqrMagnitude > 36) controlPress = null;
                else input.mouseAim = false;
            }
            if (cue.Contains(input.pointer))
            {
                input.mouseAim = false;
                if (input.click)
                {
                    controlPress = input.pointer;
                    input.thrust |= cue.Asking == ActionCue.Prompt.Counter && live.CounterLeft > 0;
                    input.dodge |= cue.Asking == ActionCue.Prompt.Dodge && live.DodgeNow;
                }
                return;
            }
            for (int i = 0; i < skills.Length; i++)
            {
                var row = skills[i].root;
                if (!row.gameObject.activeSelf || !RectTransformUtility.RectangleContainsScreenPoint(row, input.pointer)) continue;
                input.mouseAim = false;
                if (!input.click) return;
                controlPress = input.pointer;
                input.thrust |= i == 2;
                input.dodge |= i == 1;
                input.spin |= i == 3;
                return;
            }
            // Only a click on the arena is a thrust. A simultaneous key press survives a UI click.
            input.thrust |= input.click;
        }

        void UpdateHealth(int i, Fighter actor, bool training, bool peril, float dt, float clock)
        {
            var p = plates[i];
            float ratio = (float)actor.Hp / actor.MaxHp;
            bool changed = actor.Hp != p.hp;
            if (!changed && p.flash <= 0 && lagHealth[i] == ratio && !peril && !p.peril) return;
            p.peril = peril;
            if (changed)
            {
                if (p.hp < 0) lagHealth[i] = ratio;
                if (p.hp > actor.Hp) p.flash = .24f;
                p.hp = actor.Hp;
                Fit(p.health, training ? "Treino" : $"{actor.Hp}/{actor.MaxHp}");
                Fill(p.bar, ratio);
            }
            p.flash = Mathf.Max(0, p.flash - dt);
            float beat = peril ? .5f + .5f * Mathf.Sin(clock * PerilBeat) : 0;
            var color = i == 0 ? Color.Lerp(Mint, Coral, peril && settings.ReduceFlashes ? 1 : beat) : Coral;
            p.bar.color = Color.Lerp(color, Paper, settings.ReduceFlashes ? 0 : p.flash * 4);
            if (p.flash <= .14f) lagHealth[i] = Mathf.MoveTowards(lagHealth[i], ratio, dt * .96f);
            Fill(p.lag, lagHealth[i]);
            p.portrait.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (1 + .32f * p.flash + PerilSwell * beat);
        }

        void UpdateWarning(Duel d, bool lesson, bool threatened, bool dodge, bool dodged, ActionCue cue)
        {
            Show(matchRibbon, !d.Warning);
            Show(danger, d.Warning);
            var next = d.Won || d.Lost ? ActionCue.Prompt.None :
                dodge ? ActionCue.Prompt.Dodge :
                threatened && d.CanDodge && (lesson || settings.HighContrast) ? ActionCue.Prompt.Wait :
                !threatened && d.CounterLeft > 0 && !dodged ? ActionCue.Prompt.Counter : ActionCue.Prompt.None;
            cue.Ask(next, dodge, d);
            if (!d.Warning) return;
            alert.color = warning.color = dodge ? Gold : threatened && !dodged ? Coral : Mint;
            threat.color = dodge ? Gold : Paper;
            Fit(threat, dodge ? "Esquive!" : dodged ? "Boa esquiva!" : !threatened ? "Fora de alcance" :
                !d.CanDodge ? "Saia da área!" : d.Threat);
            if (perfectStart != d.PerfectStart)
            {
                perfectStart = d.PerfectStart;
                perfectZone.anchoredPosition = new Vector2(StrikeWidth * perfectStart, 0);
                perfectZone.sizeDelta = new Vector2(StrikeWidth * (1 - perfectStart), 10);
            }
            if (shownProgress != d.WarningProgress)
            {
                shownProgress = d.WarningProgress;
                Fill(warning, shownProgress);
                timing.anchoredPosition = new Vector2(StrikeWidth * shownProgress, 0);
            }
        }

        void UpdateSkill(int i, string name, float value, bool ready, bool lit, float dt, float clock)
        {
            var slot = skills[i];
            bool changed = shownCharge[i] < 0 || slot.available != ready || litSkill[i] != lit || slot.name.text != name;
            if (shownCharge[i] != value)
            {
                shownCharge[i] = value;
                Fill(slot.charge, value);
            }
            if (!changed && slot.pulse <= 0 && !lit) return;
            if (changed)
            {
                Fit(slot.name, name);
                if (!slot.available && ready) slot.pulse = .25f;
                slot.available = ready;
                litSkill[i] = lit;
                Color accent = lit || i == 3 ? Gold : Mint;
                slot.name.color = lit ? Gold : Paper;
                slot.symbol.color = ready || lit ? Color.white : Alpha(Paper, .58f);
                slot.key.color = ready ? accent : Color.Lerp(Shade, Paper, .73f);
                slot.charge.color = accent;
            }
            slot.pulse = Mathf.Max(0, slot.pulse - dt);
            slot.halo.color = Alpha(Color.white, lit ? .85f : slot.pulse * 3);
            slot.symbol.rectTransform.localScale = settings.ReduceMotion ? Vector3.one :
                Vector3.one * (1 + slot.pulse * .36f + (lit ? .042f * Mathf.Sin(16 * clock) : 0));
        }

        public void Update(Duel d, Rival rival, float dt, float victoryPose, bool peril, float clock, ActionCue cue)
        {
            bool lesson = !rival.Armed;
            bool gamepad = Controls.UsingPad;
            bool end = d.Won || d.Lost;
            if (duel != d)
            {
                duel = d;
                Fit(status, rival.Title);
                Fit(plates[0].name, "Cupcake");
                Fit(plates[1].name, rival.Name);
                kit.Face(plates[0].portrait, 10);
                kit.Face(plates[1].portrait, rival.Face);
                foreach (var p in plates) { p.hp = -1; p.flash = 0; p.peril = false; }
                techniqueBar.sizeDelta = new Vector2((lesson ? 1 : skills.Length) * SlotWidth + 22, TechniqueHeight);
                skills[1].root.anchoredPosition = lesson ? Vector2.zero : Vector2.left * (SlotWidth * .5f);
                for (int i = 0; i < skills.Length; i++)
                {
                    var slot = skills[i];
                    Show(slot.root, !lesson || i == 1);
                    slot.available = true;
                    slot.pulse = 0;
                    shownCharge[i] = -1;
                }
                streak = 0;
                streakPulse = 0;
                combo.localScale = Vector3.one;
                padShown = !gamepad;
            }
            if (gamepad != padShown)
            {
                padShown = gamepad;
                var bindings = gamepad ? pad : pc;
                for (int i = 0; i < skills.Length; i++) Fit(skills[i].input, bindings[i]);
            }
            UpdateHealth(0, d.Hero, false, peril, dt, clock);
            UpdateHealth(1, d.Rival, lesson, false, dt, clock);
            Show(techniqueBar, !end);
            Show(victory, victoryPose > 0);
            if (victoryPose > 0)
            {
                float scale = 1 - victoryPose;
                victory.localScale = settings.ReduceMotion ? Vector3.one :
                    Vector3.one * (1 + scale * scale * (1.7f - 2.7f * scale));
            }

            bool flank = rival.Flanks && d.Exposed;
            bool threatened = d.Threatened;
            bool dodge = d.DodgeNow;
            bool dodged = d.DodgedInTime;
            bool chain = d.CanChain && d.Art1Ready >= 1;
            bool counter = d.CounterLeft > 0;
            bool inRange = !lesson && d.InRange;
            UpdateWarning(d, lesson, threatened, dodge, dodged, cue);
            Show(stance, !end && (flank || d.Guarded));
            if (stance.gameObject.activeSelf)
            {
                attitude.text = flank ? "Flanco aberto" : "Em guarda";
                attitude.color = flank ? Mint : Gold;
            }
            Show(combo, d.Combo >= 2);
            if (streak != d.Combo)
            {
                streak = d.Combo;
                if (streak >= 2) { Fit(count, $"{streak} golpes"); streakPulse = .23f; }
            }
            if (streakPulse > 0)
            {
                streakPulse = Mathf.Max(0, streakPulse - dt);
                combo.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (1 + streakPulse * .44f);
            }
            UpdateSkill(1, d.CanDodge || end ? "Esquiva" : "Recuperando", d.DodgeReady, d.CanDodge, dodge, dt, clock);
            if (!lesson)
            {
                UpdateSkill(0, "Espada", d.AutoReady, inRange && d.AutoReady >= 1, false, dt, clock);
                UpdateSkill(2, d.Art1Name, counter ? d.CounterFraction : chain ? d.ChainFraction : d.Art1Ready,
                    d.Art1Ready >= 1, chain || counter, dt, clock);
                UpdateSkill(3, d.Art2Name, d.Art2Ready, d.Art2Ready >= 1, d.Art2Ready >= 1, dt, clock);
            }

            string message;
            if (end || dodge || dodged || d.Hero.Action == Act.Dodge) message = "";
            else if (lesson)
            {
                if (d.Warning && !threatened) message = "Espere Bruma se aproximar sem se mover.";
                else if (d.Warning) message = Hint.DodgeOnCue.Text;
                else message = "Solte a direção e espere Bruma se aproximar para esquivar.";
            }
            else if (threatened && d.CanDodge) message = Hint.WaitToDodge.Text;
            else if (counter) message = "";
            else if (chain) message = Chain.Text;
            else if (d.NeedsTechnique)
            {
                if (!inRange) message = d.Aiming ? "Aproxime-se e mire em Bruma com o mouse. O corte é automático." :
                    "Aproxime-se de Bruma para cortar automaticamente.";
                else if (d.Art1Ready >= 1 && d.Art2Ready >= 1) message = Hint.FinishBruma.Text;
                else if (d.Art2Ready >= 1) message = SpinBruma.Text;
                else if (d.Art1Ready >= 1) message = Hint.ThrustAfterCut.Text;
                else message = "Aguarde a Estocada recarregar.";
            }
            else if (flank && d.Art1Ready >= 1) message = Flank.Text;
            else if (d.Art2Ready >= 1) message = SpinReady.Text;
            else if (rival.TeachesBlade) message = !inRange ? "Chegue perto e mire no rival para cortar." : Hint.ChainAfterCut.Text;
            else message = "";
            if (advice.text != message) FitAdvice(message);
        }

        void FitAdvice(string message)
        {
            Show(tip, message != "");
            float width = FitWidth(advice, message);
            if (message != "") tip.sizeDelta = new Vector2((width + 38) * 1.18f, 54);
        }
    }
}
