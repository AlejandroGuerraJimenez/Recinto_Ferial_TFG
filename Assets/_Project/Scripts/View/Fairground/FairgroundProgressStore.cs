using Fairground.Model;
using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// Local copy of the records. The room surface is not stored.
    /// </summary>
    public static class FairgroundProgressStore
    {
        public const string Key = "fairground.progress.v1";

        public static void LoadInto(FairgroundProgress progress)
        {
            if (progress == null || progress.Restored)
                return;

            ProgressCodec.Decode(PlayerPrefs.GetString(Key, string.Empty), progress);
            progress.MarkRestored();
        }

        public static void Save(FairgroundProgress progress)
        {
            if (progress == null)
                return;

            PlayerPrefs.SetString(Key, ProgressCodec.Encode(progress));
            PlayerPrefs.Save();
        }

        /// <summary>Forgets the local copy and the in-memory records. A later launch reads an empty file.</summary>
        public static void Erase(FairgroundProgress progress)
        {
            if (progress != null)
                progress.ClearSaved();

            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
