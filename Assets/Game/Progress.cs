using UnityEngine;

namespace Mare
{
    // The whole save is one int: the chapter above one bit per chart piece.
    public sealed class Progress
    {
        public const int Pieces = 5;
        const int AllPieces = (1 << Pieces) - 1;
        const string Key = "cupcake.chapter1.v1";
        public Chapter Stage { get; set; }
        public int Pages { get; set; }
        public bool HasSave => PlayerPrefs.HasKey(Key);
        public bool ChartComplete => Pages == AllPieces;

        public void Load()
        {
            int data = PlayerPrefs.GetInt(Key, 0);
            Pages = data & AllPieces;
            Stage = (Chapter)Mathf.Clamp(data >> Pieces, 0, (int)Chapter.Complete);
        }

        public void Reset()
        {
            Pages = 0;
            Stage = 0;
        }

        public void Save()
        {
            PlayerPrefs.SetInt(Key, ((int)Stage << Pieces) | Pages);
            PlayerPrefs.Save();
        }
    }
}
