using System;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Zentrale Stelle fuer "Wann ist der Mod still?": Level laeuft, Pause, Menue, Zwischensequenz.
    /// </summary>
    internal static class GameState
    {
        private static string _stageState = string.Empty;
        private static float _nextStateRead;

        /// <summary>Stage existiert und hat begonnen.</summary>
        public static bool InStage
        {
            get
            {
                Stage st = Stage.singleton;
                if (st == null) return false;
                try { return st.isStarted(); }
                catch { return false; }
            }
        }

        /// <summary>Zustand der Stage: Intro, Game, Pause, GameOver, GameCompleted.</summary>
        public static string StageState
        {
            get
            {
                if (Time.realtimeSinceStartup >= _nextStateRead)
                {
                    _nextStateRead = Time.realtimeSinceStartup + 0.2f;
                    Stage st = Stage.singleton;
                    object v = st == null ? null : R.Get(st, "stage_state");
                    _stageState = v == null ? string.Empty : v.ToString();
                }
                return _stageState;
            }
        }

        public static Player Ship
        {
            get
            {
                Player p = Player.singleton;
                if (p == null) return null;
                return p;
            }
        }

        public static Camera MainCamera
        {
            get
            {
                try
                {
                    if (TSingleton<GameCamera>.IsSingletonCreated)
                    {
                        GameCamera gc = TSingleton<GameCamera>.singleton;
                        if (gc != null && gc.MainCamera != null) return gc.MainCamera;
                    }
                }
                catch { }
                return Camera.main;
            }
        }

        /// <summary>
        /// Aktiver Flug: Level laeuft, Schiff fliegt, keine Pause, Mod-Menue zu.
        /// Nur dann gibt es Peiltoene und Warnungen.
        /// </summary>
        public static bool Flying
        {
            get
            {
                if (ModMenu.IsOpen) return false;
                if (Time.timeScale < 0.01f) return false;
                if (!InStage) return false;
                string s = StageState;
                if (s.Length > 0 && s != "Game") return false;
                Player p = Ship;
                if (p == null) return false;
                try
                {
                    string fs = p.FlyingState.ToString();
                    if (fs != "FLYING" && fs != "FURY") return false;
                }
                catch { return false; }
                if (MenuReader.PauseMenuOpen) return false;
                return true;
            }
        }

        /// <summary>
        /// Bildschirmposition (Viewport 0..1) eines Weltpunkts relativ zum Schiff:
        /// dx positiv = rechts, dy positiv = oben. Gibt false zurueck, wenn nicht berechenbar.
        /// </summary>
        public static bool Relative(Vector3 world, out float dx, out float dy)
        {
            dx = 0f;
            dy = 0f;
            Camera cam = MainCamera;
            Player p = Ship;
            if (cam == null || p == null) return false;
            Vector3 vt = cam.WorldToViewportPoint(world);
            Vector3 vp = cam.WorldToViewportPoint(p.Position);
            if (vt.z < 0f) return false;
            dx = vt.x - vp.x;
            dy = vt.y - vp.y;
            return true;
        }

        /// <summary>Bildschirmposition (0..1) eines Weltpunkts.</summary>
        public static bool Viewport(Vector3 world, out Vector3 vp)
        {
            vp = Vector3.zero;
            Camera cam = MainCamera;
            if (cam == null) return false;
            vp = cam.WorldToViewportPoint(world);
            return vp.z > 0f;
        }

        /// <summary>Viewport-Position eines Weltpunkts (fuer "ist auf dem Bildschirm").</summary>
        public static bool OnScreen(Vector3 world)
        {
            Camera cam = MainCamera;
            if (cam == null) return false;
            Vector3 v = cam.WorldToViewportPoint(world);
            return v.z > 0f && v.x > -0.05f && v.x < 1.05f && v.y > -0.05f && v.y < 1.05f;
        }

        /// <summary>Weltlaenge (am Schiff) in Viewport-Breite umrechnen.</summary>
        public static float WorldToViewportSize(float worldSize)
        {
            Camera cam = MainCamera;
            Player p = Ship;
            if (cam == null || p == null) return 0.03f;
            Vector3 a = cam.WorldToViewportPoint(p.Position);
            Vector3 b = cam.WorldToViewportPoint(p.Position + cam.transform.right * worldSize);
            float d = Mathf.Abs(b.x - a.x);
            if (float.IsNaN(d) || d <= 0f) return 0.03f;
            return d;
        }
    }
}
