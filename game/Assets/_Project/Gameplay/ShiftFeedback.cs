using Game.UI.CabDisplays;
using Game.Vehicle.Physics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Gameplay
{
    // DrivingLab installs CabScreens in Awake. Bind once per scene, before the first refresh.
    [DisallowMultipleComponent]
    public sealed class ShiftFeedback : MonoBehaviour
    {
        CabScreens _screens;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Bind;
            SceneManager.sceneLoaded += Bind;
        }

        static void Bind(Scene scene, LoadSceneMode mode)
        {
            foreach (var screens in Object.FindObjectsByType<CabScreens>(FindObjectsSortMode.None))
            {
                if (screens.gameObject.scene != scene) continue;
                if (!screens.TryGetComponent(out ShiftFeedback feedback))
                    feedback = screens.gameObject.AddComponent<ShiftFeedback>();
                feedback._screens = screens;
            }
        }

        void Update()
        {
            if (_screens == null) return;
            var vehicle = _screens.vehicle;
            Sample(vehicle != null ? vehicle.Model?.Amt : null, ref _screens.State);
        }

        public static string Sample(AmtController amt, ref CabDisplayState state)
        {
            state.ShiftRefusal = amt?.LastShiftRejection ?? ShiftRejection.None;
            return state.ShiftMessage;
        }
    }
}
