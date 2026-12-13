using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace TrickyTowersPuzzleEditor.Editor
{
    /// <summary>
    /// Captures the live SinglePlayerLeaderboardGameTypeController so the editor can open/detect pause (B2).
    /// </summary>
    internal static class GameTypeAccess
    {
        private static AbstractGameTypeController _current;
        private static readonly AccessTools.FieldRef<AbstractGameTypeController, PauseMenu> PauseMenuField =
            AccessTools.FieldRefAccess<AbstractGameTypeController, PauseMenu>("_pauseMenu");

        private static MethodInfo _pauseGameMethod;
        private static MethodInfo _unpauseGameMethod;

        public static void Capture(AbstractGameTypeController controller)
        {
            _current = controller;
        }

        public static void Clear()
        {
            _current = null;
        }

        public static bool TryOpenPause(string controllerId)
        {
            if (_current == null || string.IsNullOrEmpty(controllerId))
                return false;
            try
            {
                // N2: do not call _PauseGame when PauseMenu was cleaned up — it would freeze timeScale
                // with no UI, and Esc hatch would return to the editor with timeScale still 0.
                PauseMenu menu = PauseMenuField(_current);
                if (menu == null)
                {
                    Plugin.Log.LogWarning("[pause] _pauseMenu is null; refusing _PauseGame");
                    return false;
                }

                if (_pauseGameMethod == null)
                {
                    _pauseGameMethod = AccessTools.Method(
                        typeof(AbstractGameTypeController),
                        "_PauseGame",
                        new Type[] { typeof(string), typeof(bool) });
                }
                if (_pauseGameMethod == null) return false;
                _pauseGameMethod.Invoke(_current, new object[] { controllerId, true });
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[pause] _PauseGame invoke failed: " + e.Message);
                return false;
            }
        }

        public static bool IsPauseMenuEnabled()
        {
            if (_current == null) return false;
            try
            {
                PauseMenu menu = PauseMenuField(_current);
                return menu != null && menu.enabled;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Ensure scaled time is running after leaving the editor pause path (N2).
        /// Prefer vanilla _UnpauseGame; fall back to Time.timeScale = 1.
        /// </summary>
        public static void EnsureTimeScaleRunning()
        {
            if (Time.timeScale >= 0.99f) return;
            try
            {
                if (_current != null)
                {
                    if (_unpauseGameMethod == null)
                        _unpauseGameMethod = AccessTools.Method(typeof(AbstractGameTypeController), "_UnpauseGame", Type.EmptyTypes);
                    if (_unpauseGameMethod != null)
                    {
                        _unpauseGameMethod.Invoke(_current, null);
                        if (Time.timeScale >= 0.99f) return;
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[pause] _UnpauseGame failed: " + e.Message);
            }
            Time.timeScale = 1f;
        }
    }
}
