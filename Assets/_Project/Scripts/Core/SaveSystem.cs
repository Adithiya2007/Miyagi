using System.IO;
using UnityEngine;

namespace Miyagi.Core
{
    /// <summary>
    /// JSON persistence for StoryState in Application.persistentDataPath.
    /// </summary>
    public static class SaveSystem
    {
        private const string SaveFileName = "miyagi_save.json";

        private static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public static void Save(StoryState state)
        {
            if (state == null) return;
            string json = JsonUtility.ToJson(state, true);
            File.WriteAllText(SavePath, json);
        }

        public static StoryState LoadOrCreate()
        {
            if (!File.Exists(SavePath))
            {
                return new StoryState();
            }

            string json = File.ReadAllText(SavePath);
            StoryState loaded = JsonUtility.FromJson<StoryState>(json);
            return loaded ?? new StoryState();
        }
    }
}
