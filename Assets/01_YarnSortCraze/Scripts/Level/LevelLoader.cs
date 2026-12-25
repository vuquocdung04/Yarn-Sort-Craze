using UnityEngine;

namespace YarnSortCraze
{
    public static class LevelLoader
    {
        private const string RESOURCE_DIR = "Levels";

        public static LevelData Load(int number)
        {
            TextAsset json = Find(number);

            if (json == null)
            {
                int count = Count();
                if (count > 0) json = Find((Mathf.Max(1, number) - 1) % count + 1);
            }

            if (json != null) return JsonUtility.FromJson<LevelData>(json.text);

            Debug.LogError($"[LevelLoader] Khong co level nao trong Resources/{RESOURCE_DIR}.");
            return null;
        }

        private static TextAsset Find(int number) => Resources.Load<TextAsset>($"{RESOURCE_DIR}/level_{number:000}");

        private static int Count()
        {
            int count = 0;
            while (Find(count + 1) != null) count++;
            return count;
        }
    }
}
