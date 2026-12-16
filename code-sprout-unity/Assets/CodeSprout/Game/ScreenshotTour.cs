using System;
using System.Collections;
using System.IO;
using CodeSprout.Core.Levels;
using CodeSprout.Core.Play;
using CodeSprout.Core.Progress;
using CodeSprout.Game.UI;
using UnityEngine;

namespace CodeSprout.Game
{
    /// <summary>
    /// Captures store and README screenshots of the real game. Started only when the player is
    /// launched with <c>-codesprout-screenshots &lt;folder&gt;</c> (CI does this on a Linux build under
    /// a virtual display). It plays through a few screens with the reference solutions, saves a
    /// PNG of each, and quits. Progress goes to a throwaway folder, never the real save.
    /// </summary>
    public sealed class ScreenshotTour : MonoBehaviour
    {
        public const string Flag = "-codesprout-screenshots";

        private GameApp app;
        private string folder;

        /// <summary>The output folder if the tour was requested on the command line, else null.</summary>
        public static string RequestedFolder()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, Flag);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        /// <summary>A fresh progress folder with some stars, so the screens look mid-game.</summary>
        public static ProgressStore SeededProgress()
        {
            string dir = Path.Combine(Application.temporaryCachePath, "codesprout-screenshots");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            var store = new ProgressStore(dir);
            int[] stars = { 3, 3, 3, 2, 3, 3, 3, 3, 3, 3, 2, 3, 3 };
            for (int i = 0; i < stars.Length; i++) store.RecordSuccess(LevelCatalog.Levels[i].Id, stars[i]);
            return store;
        }

        public void Begin(GameApp owner, string outputFolder)
        {
            app = owner;
            folder = outputFolder;
            Directory.CreateDirectory(folder);
            StartCoroutine(Tour());
        }

        private IEnumerator Tour()
        {
            yield return new WaitForSeconds(1.5f);
            yield return Shot("01-home");

            app.OpenWorld(LevelCatalog.Worlds[1]);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("02-world-map");

            // A loop running: Sprout mid-path, the active block lit up.
            var loops = Open("loops-6", solved: true);
            loops.Primary();
            yield return new WaitForSeconds(2.3f);
            yield return Shot("03-loops-running");

            // Let it finish and show the stars.
            yield return new WaitUntil(() => loops.Phase == Phase.Finished);
            yield return new WaitForSeconds(1.6f);
            yield return Shot("04-result");

            var vars = Open("vars-2", solved: true);
            vars.Primary();
            yield return new WaitForSeconds(3.2f);
            yield return Shot("05-variables");

            Open("bugs-4", solved: false);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("06-bug-hunt");

            var events = Open("events-5", solved: true);
            events.Primary();
            yield return new WaitForSeconds(2.6f);
            yield return Shot("07-events");

            var maze = Open("smart-5", solved: true);
            maze.Primary();
            yield return new WaitForSeconds(4f);
            yield return Shot("08-conditions");

            Debug.Log("CodeSprout screenshots saved to " + folder);
            Application.Quit(0);
        }

        /// <summary>Opens a puzzle as the only screen above the map, optionally with its solution.</summary>
        private PuzzleSession Open(string id, bool solved)
        {
            var level = LevelCatalog.Find(id) ?? throw new ArgumentException("No level " + id);
            var screen = new PuzzleScreen(app, level);
            app.Replace(screen);
            if (solved) screen.Session.Load(level.Solution);
            return screen.Session;
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            Destroy(texture);
            Debug.Log("Saved screenshot " + name);
        }
    }
}
