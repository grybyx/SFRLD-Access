using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>Verzoegerte Aktionen nach Echtzeit (laufen auch bei Pause).</summary>
    internal static class Scheduler
    {
        private sealed class Job
        {
            public float At;
            public Action Act;
        }

        private static readonly List<Job> Jobs = new List<Job>();

        public static void After(float seconds, Action act)
        {
            Job j = new Job();
            j.At = Time.realtimeSinceStartup + seconds;
            j.Act = act;
            Jobs.Add(j);
        }

        public static void Update()
        {
            if (Jobs.Count == 0) return;
            float now = Time.realtimeSinceStartup;
            for (int i = Jobs.Count - 1; i >= 0; i--)
            {
                if (Jobs[i].At > now) continue;
                Job j = Jobs[i];
                Jobs.RemoveAt(i);
                try { j.Act(); }
                catch (Exception ex) { Log.Error("Scheduler", ex); }
            }
        }
    }

    /// <summary>
    /// Spiel leiser, solange der Mod spricht. Arbeitet mit AudioListener.volume und respektiert
    /// Werte, die das Spiel selbst setzt (Zeitlupe, Ein-/Ausblenden).
    /// </summary>
    internal static class Ducking
    {
        private static float _factor = 1f;
        private static float _base = 1f;
        private static float _lastSet = -1f;

        public static void Update()
        {
            Settings s = Settings.Current;
            bool want = (s.DuckOnSpeech && Speech.IsSpeaking) ||
                        (s.DuckOnTones && Time.realtimeSinceStartup < Speech.ToneUntil + 0.1f);
            float target = want ? Mathf.Clamp(s.DuckLevel / 100f, 0.05f, 1f) : 1f;
            float speed = want ? 6f : 1.5f;
            _factor = Mathf.MoveTowards(_factor, target, Time.unscaledDeltaTime * speed);

            float cur = AudioListener.volume;
            if (_lastSet < 0f)
            {
                if (_factor >= 0.999f) return;
                _base = cur;
            }
            else if (Mathf.Abs(cur - _lastSet) > 0.001f)
            {
                // Das Spiel hat die Lautstaerke selbst geaendert: neuer Grundwert
                _base = cur;
            }

            if (_factor >= 0.999f)
            {
                AudioListener.volume = _base;
                _lastSet = -1f;
                return;
            }
            float v = _base * _factor;
            AudioListener.volume = v;
            _lastSet = v;
        }

        public static void Release()
        {
            if (_lastSet >= 0f)
            {
                AudioListener.volume = _base;
                _lastSet = -1f;
            }
            _factor = 1f;
        }
    }
}
