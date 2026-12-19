using TMPro;
using UnityEngine;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // The damage figures that jump off a hit in a duel.
    sealed class DamageNumbers
    {
        readonly Settings settings;
        readonly Material outline;
        readonly TMP_Text[] numbers = new TMP_Text[10];
        readonly float[] age = new float[10];
        readonly Vector3[] marks = new Vector3[10];
        readonly float[] numberSide = new float[10];
        int last;

        public DamageNumbers(Kit kit, RectTransform fight, Settings options)
        {
            settings = options;
            outline = new Material(kit.Book.material);
            outline.EnableKeyword("OUTLINE_ON");
            outline.SetColor(ShaderUtilities.ID_OutlineColor, Navy);
            for (int i = 0; i < numbers.Length; i++)
            {
                numbers[i] = Label(fight, Center, 0, 0, 200, 90, 45, Gold, "", kit.Book);
                numbers[i].fontSharedMaterial = outline;
            }
            Restyle();
            settings.Changed += Restyle;
        }

        void Restyle()
        {
            outline.SetFloat(ShaderUtilities.ID_OutlineWidth, settings.HighContrast ? .36f : .24f);
            foreach (var n in numbers) n.UpdateMeshPadding();
        }

        public void Clear()
        {
            foreach (var n in numbers) n.text = "";
            System.Array.Clear(age, 0, age.Length);
        }

        public void Add(Vector3 at, int damage, bool hurt, float side, bool blocked)
        {
            int i = settings.ReduceMotion ? (hurt ? 0 : 1) : last;
            if (!settings.ReduceMotion) last = (last + 1) % age.Length;
            marks[i] = at + Vector3.up * 1.57f;
            numberSide[i] = Mathf.Abs(side) > .24f ? Mathf.Sign(side) : hurt ? -1 : 1;
            age[i] = .76f;
            numbers[i].text = blocked ? $"Defesa  {damage}" : hurt ? $"−{damage}" : damage.ToString();
            numbers[i].color = hurt ? Coral : damage >= 15 ? Gold : Paper;
            numbers[i].fontSize = blocked ? 29 : damage >= 15 ? 56 : 41;
        }

        public void Tick(Camera cam, float dt)
        {
            for (int i = 0; i < age.Length; i++)
            {
                if (age[i] <= 0) continue;
                age[i] -= dt;
                var n = numbers[i];
                var point = cam.WorldToViewportPoint(marks[i]);
                // Keep the arc on screen, below the health plates and above the tip and the technique bar.
                n.rectTransform.anchorMin = n.rectTransform.anchorMax = new Vector2(Mathf.Clamp(point.x, .16f, .84f), Mathf.Clamp(point.y, .22f, .74f));
                float t = .76f - age[i];
                n.rectTransform.anchoredPosition = settings.ReduceMotion ? new Vector2(numberSide[i] * 114, 37) :
                    new Vector2(numberSide[i] * (106 + 73 * t), 12 + 176 * t - 142 * t * t);
                n.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (1 + .22f * Mathf.Exp(-t * 8));
                n.color = Alpha(n.color, Mathf.Clamp01(age[i] * 4));
                if (age[i] <= 0) n.text = "";
            }
        }
    }
}
