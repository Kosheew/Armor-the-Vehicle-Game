using System;
using System.IO;
using System.Reflection;
using ArmorRush.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    // Temporary: deleted before the commit.
    [InitializeOnLoad]
    public static class T098Probe
    {
        private static int _run;
        private static int _phase;
        private static float _killAt = -1f;
        private static float _reviveAt = -1f;

        static T098Probe()
        {
            var tick = (Action)Delegate.CreateDelegate(typeof(Action),
                typeof(EditorApplication).GetMethod("SignalTick", BindingFlags.Static | BindingFlags.NonPublic));
            EditorApplication.update += () =>
            {
                if (!EditorApplication.isPlaying) return;
                Application.runInBackground = true;
                tick();
                if (Time.frameCount % 60 == 0 && File.Exists("Recordings/stop"))
                {
                    File.Delete("Recordings/stop");
                    EditorApplication.isPlaying = false;
                }
                try { ReviveCheck(); } catch (Exception e) { _killAt = _reviveAt = -1f; Write("probe " + e); }
            };
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (!EditorApplication.isPlaying) return;
                if (message.Contains("boss_")) Write(message);
                else if (type == LogType.Exception || type == LogType.Error) Write(message + "\n" + stack);
                if (!File.Exists("Recordings/revive")) return;
                if (message.Contains("boss_start")) { _phase = 1; _run++; Plan(3.2f); }
                if (message.Contains("boss_phase")) { _phase++; Plan(1.6f); }
            };
        }

        private static void Plan(float wait)
        {
            if ((_run - 1) % 3 + 1 == _phase) _killAt = Time.time + wait;
        }

        private static T Get<T>()
        {
            foreach (var context in UnityEngine.Object.FindObjectsByType<Zenject.SceneContext>(FindObjectsSortMode.None))
                if (context.Container.HasBinding<BossRun>()) return context.Container.Resolve<T>();
            throw new Exception("no game scene");
        }

        private static void ReviveCheck()
        {
            if (_killAt > 0f && Time.time >= _killAt)
            {
                _killAt = -1f;
                Write($"KILL phase {_phase} boss {Get<BossRun>().HealthShare:0.00}");
                Get<Car>().Invulnerable = false;
                Get<Car>().TakeDamage(1000000);
                _reviveAt = Time.realtimeSinceStartup + 0.5f;
            }

            if (_reviveAt < 0f || Time.realtimeSinceStartup < _reviveAt) return;

            _reviveAt = -1f;
            var session = Get<GameSession>();
            string before = session.State.ToString();
            session.ReviveForCoins();
            Write($"REVIVE {before} -> {session.State} phase {_phase} boss {Get<BossRun>().HealthShare:0.00}");
        }

        private static void Write(string text) => File.AppendAllText("Recordings/boss.log", $"{Time.time:0.0} {text}\n");

        public static void Stop() => EditorApplication.isPlaying = false;

        public static void Waves()
        {
            ConfigBuilder.FillWaves();
            AssetDatabase.SaveAssets();
            File.WriteAllText("Recordings/build.txt", "waves " + DateTime.Now);
        }

        public static void Content()
        {
            try
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Scenes/Boot.unity");
                ArmorRushBuilder.Build();
                RunContentBuilder.BuildAll();
                File.WriteAllText("Recordings/build.txt", "ok " + DateTime.Now);
            }
            catch (Exception e)
            {
                File.WriteAllText("Recordings/build.txt", e.ToString());
            }
        }
    }
}
