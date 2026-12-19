using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // The letterboxed horizon and closing lines while the Sardinha leaves port.
    sealed class Ending
    {
        readonly RawImage horizon;
        readonly TMP_Text closing;

        public Ending(Kit kit, RectTransform ending)
        {
            horizon = Painting(ending, "Horizon");
            foreach (var edge in new[] { Top, Bottom })
            {
                var band = Art(ending, null, edge, 0, 0, 0, 206, Navy).rectTransform;
                StretchWidth(band);
                var rim = Art(band, null, edge == Bottom ? Top : Bottom, 0, 0, 0, 3, Gold).rectTransform;
                StretchWidth(rim);
            }
            Art(ending, kit.Flourish, Top, 0, -52, 398, 56);
            closing = Label(ending, Bottom, 0, 53, 1250, 80, 33, Paper, "", kit.Book);
        }

        public void Sail(string text, float time)
        {
            closing.text = text;
            horizon.color = Alpha(Color.white, Mathf.SmoothStep(0, 1, (time - 6) * .75f));
        }
    }
}
