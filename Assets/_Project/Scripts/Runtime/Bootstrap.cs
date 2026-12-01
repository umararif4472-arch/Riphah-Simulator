// Entry point that needs no scene wiring: on start and after every scene
// load, if no GameManager exists, create one. The arena, karts and UI are
// built procedurally at runtime, so Main.unity only needs a camera.
// Do not add a second GameManager in the scene while this is active.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SmashKarts.Runtime
{
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            // Re-register on every start (safe with Domain Reload disabled).
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            StartGame();
        }

        // "Leave Match" reloads the scene; this recreates the game + lobby.
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) StartGame();
        }

        private static void StartGame()
        {
            if (Object.FindAnyObjectByType<GameManager>() != null) return;
            var go = new GameObject("Game");
            go.AddComponent<GameManager>();
        }
    }
}
