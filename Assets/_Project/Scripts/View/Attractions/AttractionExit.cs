using Fairground.Core.Attractions;
using Fairground.ViewModel;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// One scene change at a time. A second press while the load is running is ignored.
    /// </summary>
    public static class AttractionExit
    {
        static bool _loading;

        public static bool IsBusy => _loading;

        public static void ReturnToFairground(FairgroundVisitState visit)
        {
            if (_loading)
                return;

#if FERIA_EVALUACION
            EvaluationRecorder.Begin(AttractionScenes.Fairground);
#endif
            ActivePhotorealisticCity.ReleaseCurrent();
            visit?.LeaveAttraction();
            Debug.Log("[Fairground] Return to map");
            Load(AttractionScenes.Fairground);
        }

        public static bool TryEnter(string sceneName)
        {
            if (_loading || string.IsNullOrEmpty(sceneName))
                return false;

            if (ActivePhotorealisticCity.Current != null)
                return false;

            Debug.Log("[Fairground] Enter " + sceneName);
#if FERIA_EVALUACION
            EvaluationRecorder.Begin(sceneName);
#endif
            Load(sceneName);
            return true;
        }

        public static void Enter(string sceneName)
        {
            TryEnter(sceneName);
        }

        static void Load(string sceneName)
        {
            _loading = true;
            var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (operation == null)
            {
                _loading = false;
                return;
            }

            operation.completed += _ =>
            {
                _loading = false;
#if FERIA_EVALUACION
                EvaluationRecorder.Loaded();
#endif
            };
        }
    }
}
