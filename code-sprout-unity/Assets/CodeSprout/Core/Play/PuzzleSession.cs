using System;
using CodeSprout.Core.Editing;
using CodeSprout.Core.Engine;
using CodeSprout.Core.Levels;
using CodeSprout.Core.Model;

namespace CodeSprout.Core.Play
{
    /// <summary>Whether the child is building, watching Sprout run, or seeing how the run ended.</summary>
    public enum Phase
    {
        Editing,
        Running,
        Finished,
    }

    /// <summary>
    /// Everything about one open puzzle, independent of Unity: the editor, playback of a run step by
    /// step against a clock, and scoring. The screen calls <see cref="Tick"/> every frame and redraws
    /// from the properties; <see cref="Changed"/> fires when anything other than animation changes.
    /// </summary>
    public sealed class PuzzleSession
    {
        public const float StepSeconds = 0.42f;
        public const float QuickStepSeconds = 0.26f;
        public const float BumpStepSeconds = 0.55f;

        private readonly Interpreter interpreter;
        private RunResult run;
        private int stepIndex;

        public Level Level { get; }
        public EditorState Editor { get; private set; }
        public Phase Phase { get; private set; } = Phase.Editing;
        public Outcome Outcome { get; private set; }

        /// <summary>Sprout before the current step, for animation.</summary>
        public RobotState PreviousRobot { get; private set; }

        /// <summary>Sprout after the current step.</summary>
        public RobotState Robot { get; private set; }

        /// <summary>The step being animated, or null.</summary>
        public Step CurrentStep { get; private set; }

        /// <summary>0 to 1 through the current step.</summary>
        public float StepProgress => CurrentStep == null ? 1f : Math.Min(1f, stepElapsed / Duration(CurrentStep));

        public long ActiveBlockId => Phase == Phase.Running && CurrentStep != null ? CurrentStep.BlockId : 0;

        /// <summary>Stars from the last successful run, or 0.</summary>
        public int EarnedStars { get; private set; }

        public event Action Changed;

        /// <summary>Fires after an edit, with the new program, so the game can save it.</summary>
        public event Action<Program> ProgramEdited;

        /// <summary>Fires once when a run succeeds.</summary>
        public event Action<int> Succeeded;

        /// <summary>Raised as each step of a run begins playing (for sound and effects).</summary>
        public event Action<Step> StepStarted;

        /// <summary>Raised when a run ends, solved or not.</summary>
        public event Action<Outcome> RunFinished;

        private float stepElapsed;

        public PuzzleSession(Level level, Program saved)
        {
            Level = level;
            interpreter = new Interpreter(level.Board);
            Editor = EditorState.For(saved ?? level.Starter ?? Program.Empty);
            Robot = PreviousRobot = interpreter.InitialState();
        }

        public int BlockCount => Editor.BlockCount;

        public bool AtLimit => Level.MaxBlocks.HasValue && BlockCount >= Level.MaxBlocks.Value;

        public bool CanEdit => Phase != Phase.Running;

        public bool CanAdd => CanEdit && !AtLimit;

        public Level NextLevel => LevelCatalog.Next(Level);

        // ------------------------------------------------------------ editing

        public void Add(BlockType type)
        {
            if (CanAdd) Edit(Editor.Add(type));
        }

        public void Select(long id) => Edit(Editor.Select(id));

        public void SelectInside(long id) => Edit(Editor.SelectInside(id));

        public void Focus(Slot slot) => Edit(Editor.Focus(slot));

        public void FocusStart(Slot slot) => Edit(Editor.FocusStart(slot));

        public void Delete(long id) => Edit(Editor.Delete(id));

        public void CycleNumber(long id) => Edit(Editor.CycleNumber(id));

        public void CycleLook(long id) => Edit(Editor.CycleLook(id));

        public void ShowRoot(Slot root) => Edit(Editor.Focus(root));

        /// <summary>Replaces the whole program, e.g. with a saved or reference solution.</summary>
        public void Load(Program program) => Edit(EditorState.For(program ?? Program.Empty));

        /// <summary>Bug Hunt puzzles go back to their buggy starter; others empty the current tab.</summary>
        public void Clear() => Edit(Level.Starter != null ? EditorState.For(Level.Starter) : Editor.ClearRoot());

        private void Edit(EditorState next)
        {
            if (!CanEdit || ReferenceEquals(next, Editor)) return;
            bool programChanged = !ReferenceEquals(next.Program, Editor.Program);
            Editor = next;
            BackToStart();
            Changed?.Invoke();
            if (programChanged) ProgramEdited?.Invoke(Editor.Program);
        }

        // ------------------------------------------------------------ running

        /// <summary>The big button: Play while editing, Stop while running, Try again afterwards.</summary>
        public void Primary()
        {
            switch (Phase)
            {
                case Phase.Editing: Play(); break;
                default: BackToStart(); break;
            }
            Changed?.Invoke();
        }

        private void Play()
        {
            run = interpreter.Run(Editor.Program);
            Editor = new EditorState(Editor.Program, Editor.Cursor);
            Phase = Phase.Running;
            stepIndex = -1;
            AdvanceStep();
        }

        /// <summary>Advances playback by <paramref name="dt"/> seconds. Returns true while animating.</summary>
        public bool Tick(float dt)
        {
            if (Phase != Phase.Running) return false;
            stepElapsed += dt;
            while (Phase == Phase.Running && CurrentStep != null && stepElapsed >= Duration(CurrentStep))
            {
                stepElapsed -= Duration(CurrentStep);
                AdvanceStep();
            }
            if (Phase == Phase.Running && CurrentStep == null) AdvanceStep();
            return true;
        }

        private void AdvanceStep()
        {
            stepIndex++;
            if (stepIndex >= run.Steps.Count)
            {
                Finish();
                return;
            }
            PreviousRobot = Robot;
            CurrentStep = run.Steps[stepIndex];
            Robot = CurrentStep.State;
            StepStarted?.Invoke(CurrentStep);
            Changed?.Invoke();
        }

        private void Finish()
        {
            Phase = Phase.Finished;
            Outcome = run.Outcome;
            PreviousRobot = Robot;
            stepElapsed = 0;
            if (Outcome.IsSuccess)
            {
                EarnedStars = Level.StarsFor(BlockCount);
                Succeeded?.Invoke(EarnedStars);
            }
            RunFinished?.Invoke(Outcome);
            Changed?.Invoke();
        }

        private void BackToStart()
        {
            Phase = Phase.Editing;
            Outcome = null;
            CurrentStep = null;
            EarnedStars = 0;
            stepElapsed = 0;
            Robot = PreviousRobot = interpreter.InitialState();
        }

        public static float Duration(Step step)
        {
            switch (step.Kind)
            {
                case StepKind.Check:
                case StepKind.Call:
                case StepKind.Counter:
                case StepKind.Event:
                    return QuickStepSeconds;
                case StepKind.Bump:
                    return BumpStepSeconds;
                default:
                    return StepSeconds;
            }
        }
    }
}
