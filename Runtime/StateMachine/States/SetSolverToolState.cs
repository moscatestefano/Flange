using System;
using Preliy.Flange;

namespace Preliy.Flange.Orchestration
{
    /// <summary>Changes only the active Flange IK tool profile.</summary>
    public sealed class SetSolverToolState : IRobotState
    {
        public string Label { get; private set; }
        public string ErrorMessage { get; private set; }

        private readonly int _toolIndex;
        private bool _completed;

        public SetSolverToolState(int toolIndex, string label = null)
        {
            _toolIndex = toolIndex;
            Label = label ?? "Set IK tool profile " + toolIndex;
        }

        public void Enter(Controller controller)
        {
            ErrorMessage = null;
            _completed = false;

            if (controller == null)
            {
                ErrorMessage = "Controller is null.";
                return;
            }

            if (_toolIndex < 0 || _toolIndex > controller.Tools.Count)
            {
                ErrorMessage = string.Format(
                    "Tool profile index {0} is invalid; Controller has {1} tool profiles.",
                    _toolIndex,
                    controller.Tools.Count);
                return;
            }

            controller.Tool.Value = _toolIndex;
            _completed = true;
        }

        public RobotStateResult Tick(Controller controller, float deltaTime)
        {
            return _completed ? RobotStateResult.Completed : RobotStateResult.Failed;
        }

        public void Exit(Controller controller, RobotStateResult result)
        {
        }
    }
}
