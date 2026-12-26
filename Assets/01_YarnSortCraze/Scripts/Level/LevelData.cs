using System;
using System.Collections.Generic;

namespace YarnSortCraze
{
    public enum LevelDifficulty
    {
        Normal,
        Hard,
        SuperHard
    }

    [Serializable]
    public class LevelData
    {
        public int theme = 1;
        public LevelDifficulty difficulty;
        public int width;
        public int height;
        public int viewRows;
        public int unitsPerCell = 1;
        public int slots = 6;
        public bool hasAddSlot = true;
        public int stripeRows = 5;
        public List<PaletteData> palette = new();
        public List<string> rows = new();
        public List<string> stripes = new();
        public List<SpoolColumnData> columns = new();
        public List<KeyData> keys = new();
    }

    [Serializable]
    public class PaletteData
    {
        public string key;
        public string color;
    }

    [Serializable]
    public class SpoolColumnData
    {
        public List<SpoolData> spools = new();
    }

    [Serializable]
    public class SpoolData
    {
        public string color;
        public int count;
        public bool huge;
        public bool hugeTail;
        public bool padlock;
        public bool mystery;
        public int ice;
        public int box;
    }

    [Serializable]
    public class KeyData
    {
        public int column;
        public int row;
    }
}
