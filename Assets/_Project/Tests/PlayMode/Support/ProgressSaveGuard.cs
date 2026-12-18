using Fairground.View;
using UnityEngine;

namespace Fairground.Tests.PlayMode.Support
{
    /// <summary>
    /// Puts the headset save back, including the case where the key did not exist.
    /// TearDown runs even when an assertion fails.
    /// </summary>
    public sealed class ProgressSaveGuard
    {
        bool _existed;
        string _value = string.Empty;

        public void Capture()
        {
            _existed = PlayerPrefs.HasKey(FairgroundProgressStore.Key);
            _value = _existed ? PlayerPrefs.GetString(FairgroundProgressStore.Key) : string.Empty;
        }

        public void Restore()
        {
            if (_existed)
                PlayerPrefs.SetString(FairgroundProgressStore.Key, _value);
            else
                PlayerPrefs.DeleteKey(FairgroundProgressStore.Key);

            PlayerPrefs.Save();
        }
    }
}
