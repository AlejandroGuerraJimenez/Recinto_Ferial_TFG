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
            if (!Load(AttractionScenes.Fairground))
                return;

            ActivePhotorealisticCity.ReleaseCurrent();
            if (visit != null && SceneManager.GetActiveScene().name == AttractionScenes.RollerCoaster)
                visit.ReturningFromWorkshop = true;
            visit?.LeaveAttraction();
            Debug.Log("[Fairground] Return to map");
        }

        public static bool TryEnter(string sceneName)
        {
            if (_loading)
                return false;

            if (ActivePhotorealisticCity.Current != null)
                return Failed();

            Debug.Log("[Fairground] Enter " + sceneName);
            return Load(sceneName);
        }

        public static void Enter(string sceneName)
        {
            TryEnter(sceneName);
        }

        static bool Load(string sceneName)
        {
            if (_loading)
                return false;
            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
                return Failed();
            _loading = true;
            AsyncOperation operation;
            try
            {
                operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                return Failed();
            }
            if (operation == null)
                return Failed();

#if FERIA_EVALUACION
            EvaluationRecorder.Begin(sceneName);
#endif
            operation.completed += _ =>
            {
                _loading = false;
#if FERIA_EVALUACION
                EvaluationRecorder.Loaded();
#endif
            };
            PlaneDetectionStatusView.Transition(sceneName == AttractionScenes.Fairground
                ? "Volviendo al mapa…" : "Cargando la atracción…");
            return true;
        }

        static bool Failed()
        {
            _loading = false;
            PlaneDetectionStatusView.Transition("No se pudo cargar la escena. Repite la selección para volver a intentarlo.", 5f);
            return false;
        }
    }
}
