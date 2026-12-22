using UnityEngine;

namespace Preliy.Flange.Orchestration
{
    /// <summary>
    /// App-specific scene lookup contract for the syringe, glue and support
    /// placement workflow. The legacy IManipulationRepository contract stays
    /// available for the original screw task.
    /// </summary>
    public interface IKukaAssemblyRepository : IManipulationRepository
    {
        Transform FlangeMountFrame { get; }

        bool TryGetSyringe(string colorId, out AssemblyObjectInfo syringe);
        bool TryGetSyringeHolder(out AssemblyToolAssemblyInfo holder);
        bool TryGetGripper(out AssemblyToolAssemblyInfo gripper);
        bool TryGetSupport(string supportId, out AssemblyObjectInfo support);
        bool TryGetGlueTarget(string targetId, out Transform targetPose);
        bool TryGetPanelSlot(string slotId, out AssemblyPanelSlotInfo slot);
    }

    /// <summary>Scene object and its pickup/rest frames.</summary>
    public sealed class AssemblyObjectInfo
    {
        public string Id { get; private set; }
        public Transform Root { get; private set; }
        public Transform MountFrame { get; private set; }
        public Transform PickupPose { get; private set; }
        public Transform RestPose { get; private set; }
        public Transform RestDockFrame { get; private set; }

        public AssemblyObjectInfo(
            string id,
            Transform root,
            Transform mountFrame,
            Transform pickupPose,
            Transform restPose,
            Transform restDockFrame)
        {
            Id = id;
            Root = root;
            MountFrame = mountFrame;
            PickupPose = pickupPose;
            RestPose = restPose;
            RestDockFrame = restDockFrame;
        }
    }

    /// <summary>Physical robot tool and its one or two IK profiles.</summary>
    public sealed class AssemblyToolAssemblyInfo
    {
        public string Id { get; private set; }
        public Transform Root { get; private set; }
        public Transform MountFrame { get; private set; }
        public Transform StationPose { get; private set; }
        public Transform RestPose { get; private set; }
        public Transform RestDockFrame { get; private set; }
        public Transform GripPoint { get; private set; }
        public int SolverToolIndex { get; private set; }
        public int CompleteSolverToolIndex { get; private set; }

        public AssemblyToolAssemblyInfo(
            string id,
            Transform root,
            Transform mountFrame,
            Transform stationPose,
            Transform restPose,
            Transform restDockFrame,
            Transform gripPoint,
            int solverToolIndex,
            int completeSolverToolIndex)
        {
            Id = id;
            Root = root;
            MountFrame = mountFrame;
            StationPose = stationPose;
            RestPose = restPose;
            RestDockFrame = restDockFrame;
            GripPoint = gripPoint;
            SolverToolIndex = solverToolIndex;
            CompleteSolverToolIndex = completeSolverToolIndex;
        }
    }

    /// <summary>Robot pose and object docking frame for a panel slot.</summary>
    public sealed class AssemblyPanelSlotInfo
    {
        public string Id { get; private set; }
        public Transform RobotPose { get; private set; }
        public Transform MountFrame { get; private set; }

        public AssemblyPanelSlotInfo(string id, Transform robotPose, Transform mountFrame)
        {
            Id = id;
            RobotPose = robotPose;
            MountFrame = mountFrame;
        }
    }
}
