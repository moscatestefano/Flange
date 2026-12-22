using System;
using System.Collections.Generic;
using UnityEngine;
using Preliy.Flange;

namespace Preliy.Flange.Orchestration
{
    /// <summary>
    /// Builds the syringe/glue/support workflow. The legacy static TaskBuilder
    /// remains unchanged and continues to build the screw workflow.
    /// </summary>
    public sealed class KukaAssemblyTaskBuilder : TaskBuilderBase
    {
        private const int WorldFrame = -1;

        [SerializeField] private KukaAssemblyTaskRequest _request;
        [SerializeField] private MonoBehaviour _repositoryComponent;

        private IKukaAssemblyRepository _repository;

        private void Awake()
        {
            ResolveRepository();
        }

        private void OnValidate()
        {
            ResolveRepository();
        }

        public override IEnumerable<IRobotState> Build(Controller controller)
        {
            return Build(controller, _request);
        }

        public IEnumerable<IRobotState> Build(
            Controller controller,
            KukaAssemblyTaskRequest request)
        {
            if (controller == null) throw new ArgumentNullException(nameof(controller));
            ResolveRepository();
            if (_repository == null)
                throw new InvalidOperationException(
                    "KukaAssemblyTaskBuilder needs a component implementing IKukaAssemblyRepository.");

            ValidateRequest(request);
            if (controller.Tool.Value != 0)
                throw new InvalidOperationException(
                    "The syringe assembly task must start with IK tool profile 0.");

            AssemblyToolAssemblyInfo holder;
            if (!_repository.TryGetSyringeHolder(out holder) || holder == null)
                throw new InvalidOperationException("Syringe holder configuration was not found.");

            AssemblyToolAssemblyInfo gripper;
            if (!_repository.TryGetGripper(out gripper) || gripper == null)
                throw new InvalidOperationException("Gripper configuration was not found.");

            AssemblyObjectInfo syringe;
            if (!_repository.TryGetSyringe(request.SyringeColorId, out syringe) || syringe == null)
                throw new InvalidOperationException(
                    "Syringe was not found for identifier '" + request.SyringeColorId + "'.");

            AssemblyObjectInfo support;
            if (!_repository.TryGetSupport(request.SupportId, out support) || support == null)
                throw new InvalidOperationException(
                    "Support was not found for identifier '" + request.SupportId + "'.");

            Transform panelGlueTarget;
            if (!_repository.TryGetGlueTarget(request.PanelGlueTargetId, out panelGlueTarget) ||
                panelGlueTarget == null)
                throw new InvalidOperationException(
                    "Panel glue target was not found for identifier '" +
                    request.PanelGlueTargetId + "'.");

            Transform traySupportGlueTarget;
            if (!_repository.TryGetGlueTarget(request.TraySupportGlueTargetId, out traySupportGlueTarget) ||
                traySupportGlueTarget == null)
                throw new InvalidOperationException(
                    "Support glue target was not found for identifier '" +
                    request.TraySupportGlueTargetId + "'.");

            AssemblyPanelSlotInfo panelSlot;
            if (!_repository.TryGetPanelSlot(request.PanelSlotId, out panelSlot) || panelSlot == null)
                throw new InvalidOperationException(
                    "Panel slot was not found for identifier '" + request.PanelSlotId + "'.");

            ValidateConfiguration(controller, holder, gripper, syringe, support, panelSlot);

            var states = new List<IRobotState>();

            // Mount the bare syringe holder on the robot, then select profile 1.
            states.Add(CreateMove(holder.StationPose, request.IgnoreMask,
                "Move to syringe holder station", RobotPoseTargetKind.Flange));
            states.Add(new AttachObjectState(
                holder.Root, holder.MountFrame, _repository.FlangeMountFrame,
                "Mount syringe holder"));
            states.Add(new SetSolverToolState(holder.SolverToolIndex,
                "Activate bare syringe holder profile"));

            // Pick the selected visual syringe and switch to the full holder TCP.
            states.Add(CreateMove(syringe.PickupPose, request.IgnoreMask,
                "Move to syringe " + syringe.Id, RobotPoseTargetKind.ActiveToolTcp));
            states.Add(new AttachObjectState(
                syringe.Root, syringe.MountFrame, holder.GripPoint,
                "Attach syringe " + syringe.Id + " to holder"));
            states.Add(new SetSolverToolState(holder.CompleteSolverToolIndex,
                "Activate complete syringe holder profile"));

            // Glue the plate and then the support while it is still on its tray.
            states.Add(CreateMove(panelGlueTarget, request.IgnoreMask,
                "Move to panel glue point", RobotPoseTargetKind.ActiveToolTcp));
            states.Add(CreateGlueWait(request, "Apply glue to panel"));
            states.Add(CreateMove(support.PickupPose, request.IgnoreMask,
                "Move to support in tray", RobotPoseTargetKind.ActiveToolTcp));
            states.Add(CreateMove(traySupportGlueTarget, request.IgnoreMask,
                "Move to glue point on support", RobotPoseTargetKind.ActiveToolTcp));
            states.Add(CreateGlueWait(request, "Apply glue to support"));

            // Return both holder and syringe to their assigned rests.
            states.Add(CreateMove(syringe.RestPose, request.IgnoreMask,
                "Move to syringe rest slot", RobotPoseTargetKind.ActiveToolTcp));
            states.Add(new DetachObjectState(
                syringe.Root, syringe.MountFrame, syringe.RestDockFrame,
                "Detach syringe to rest slot"));
            states.Add(new SetSolverToolState(holder.SolverToolIndex,
                "Return to bare syringe holder profile"));
            states.Add(CreateMove(holder.RestPose, request.IgnoreMask,
                "Move to syringe holder rest slot", RobotPoseTargetKind.Flange));
            states.Add(new DetachObjectState(
                holder.Root, holder.MountFrame, holder.RestDockFrame,
                "Detach syringe holder to rest slot"));
            states.Add(new SetSolverToolState(0, "Deactivate syringe holder profile"));

            // Mount the gripper and transfer the support to the selected panel slot.
            states.Add(CreateMove(gripper.StationPose, request.IgnoreMask,
                "Move to gripper station", RobotPoseTargetKind.Flange));
            states.Add(new AttachObjectState(
                gripper.Root, gripper.MountFrame, _repository.FlangeMountFrame,
                "Mount gripper"));
            states.Add(new SetSolverToolState(gripper.SolverToolIndex,
                "Activate gripper profile"));
            states.Add(CreateMove(support.PickupPose, request.IgnoreMask,
                "Move to support pickup pose", RobotPoseTargetKind.ActiveToolTcp));
            states.Add(new AttachObjectState(
                support.Root, support.MountFrame, gripper.GripPoint,
                "Pick support with gripper"));
            states.Add(CreateMove(panelSlot.RobotPose, request.IgnoreMask,
                "Move to selected panel slot", RobotPoseTargetKind.ActiveToolTcp));
            states.Add(new DetachObjectState(
                support.Root, support.MountFrame, panelSlot.MountFrame,
                "Place support in panel slot"));
            states.Add(new ApplyPressureState(
                request.Pressure,
                false,
                GlueColor.NONE,
                "Apply pressure to support"));

            // Park the gripper, clear the active TCP and return Home.
            states.Add(CreateMove(gripper.RestPose, request.IgnoreMask,
                "Move to gripper rest slot", RobotPoseTargetKind.Flange));
            states.Add(new DetachObjectState(
                gripper.Root, gripper.MountFrame, gripper.RestDockFrame,
                "Detach gripper to rest slot"));
            states.Add(new SetSolverToolState(0, "Deactivate gripper profile"));

            Transform home;
            if (!_repository.TryGetHome(out home) || home == null)
                throw new InvalidOperationException("Robot Home pose was not found.");
            states.Add(CreateMove(home, request.IgnoreMask,
                "Return to home", RobotPoseTargetKind.Flange));

            return states;
        }

        private void ResolveRepository()
        {
            _repository = _repositoryComponent as IKukaAssemblyRepository;
        }

        private static void ValidateRequest(KukaAssemblyTaskRequest request)
        {
            RequireId(request.SyringeColorId, "syringe color/id");
            RequireId(request.SupportId, "support id");
            RequireId(request.PanelGlueTargetId, "panel glue target id");
            RequireId(request.TraySupportGlueTargetId, "support glue target id");
            RequireId(request.PanelSlotId, "panel slot id");

            if (!Enum.IsDefined(typeof(GlueColor), request.GlueColor) ||
                request.GlueColor == GlueColor.NONE)
                throw new ArgumentOutOfRangeException(
                    nameof(request), "A valid glue color must be selected.");
        }

        private static void RequireId(string value, string field)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Missing " + field + ".");
        }

        private void ValidateConfiguration(
            Controller controller,
            AssemblyToolAssemblyInfo holder,
            AssemblyToolAssemblyInfo gripper,
            AssemblyObjectInfo syringe,
            AssemblyObjectInfo support,
            AssemblyPanelSlotInfo panelSlot)
        {
            if (!controller.IsValid.Value)
                throw new InvalidOperationException("Flange Controller is not valid.");
            if (_repository.FlangeMountFrame == null)
                throw new InvalidOperationException("Robot flange mount frame is not assigned.");

            RequireTransform(holder.Root, "syringe holder root");
            RequireTransform(holder.MountFrame, "syringe holder mount frame");
            RequireTransform(holder.StationPose, "syringe holder station pose");
            RequireTransform(holder.RestPose, "syringe holder rest pose");
            RequireTransform(holder.RestDockFrame, "syringe holder rest dock frame");
            RequireTransform(holder.GripPoint, "syringe grip point");
            RequireChildFrame(holder.Root, holder.MountFrame, "syringe holder mount frame");
            RequireChildFrame(holder.Root, holder.GripPoint, "syringe holder grip point");

            RequireTransform(gripper.Root, "gripper root");
            RequireTransform(gripper.MountFrame, "gripper mount frame");
            RequireTransform(gripper.StationPose, "gripper station pose");
            RequireTransform(gripper.RestPose, "gripper rest pose");
            RequireTransform(gripper.RestDockFrame, "gripper rest dock frame");
            RequireTransform(gripper.GripPoint, "gripper support grip point");
            RequireChildFrame(gripper.Root, gripper.MountFrame, "gripper mount frame");
            RequireChildFrame(gripper.Root, gripper.GripPoint, "gripper support grip point");

            RequireTransform(syringe.Root, "syringe root");
            RequireTransform(syringe.MountFrame, "syringe mount frame");
            RequireTransform(syringe.PickupPose, "syringe pickup pose");
            RequireTransform(syringe.RestPose, "syringe rest pose");
            RequireTransform(syringe.RestDockFrame, "syringe rest dock frame");
            RequireChildFrame(syringe.Root, syringe.MountFrame, "syringe mount frame");

            RequireTransform(support.Root, "support root");
            RequireTransform(support.MountFrame, "support mount frame");
            RequireTransform(support.PickupPose, "support pickup pose");
            RequireChildFrame(support.Root, support.MountFrame, "support mount frame");
            RequireTransform(panelSlot.RobotPose, "panel slot robot pose");
            RequireTransform(panelSlot.MountFrame, "panel slot mount frame");

            if (holder.SolverToolIndex != 1 || holder.CompleteSolverToolIndex != 3)
                throw new InvalidOperationException(
                    "Syringe holder must use IK profiles 1 (bare) and 3 (complete). ");
            if (gripper.SolverToolIndex != 2)
                throw new InvalidOperationException("Gripper must use IK profile 2.");
            if (controller.Tools.Count < 3)
                throw new InvalidOperationException(
                    "Controller needs three configured Tool offsets for profiles 1, 2 and 3.");

            for (var i = 0; i < 3; i++)
            {
                if (controller.Tools[i] == null || controller.Tools[i].Point == null)
                    throw new InvalidOperationException(
                        "Controller Tool profile " + (i + 1) + " needs a Tool component and Point Transform.");
            }

            if (!IsWithin(controller.Tools[0].transform, holder.Root) ||
                !IsWithin(controller.Tools[2].transform, holder.Root))
                throw new InvalidOperationException(
                    "IK profiles 1 and 3 must be Tool components on the syringe holder assembly.");
            if (!IsWithin(controller.Tools[1].transform, gripper.Root))
                throw new InvalidOperationException(
                    "IK profile 2 must be a Tool component on the gripper assembly.");
        }

        private static void RequireTransform(Transform value, string name)
        {
            if (value == null)
                throw new InvalidOperationException("Missing " + name + ".");
        }

        private static void RequireChildFrame(Transform root, Transform frame, string name)
        {
            if (root == null || frame == null) return;
            if (frame != root && !frame.IsChildOf(root))
                throw new InvalidOperationException(name + " must be the root or a child of its object.");
        }

        private static bool IsWithin(Transform candidate, Transform root)
        {
            return candidate != null && root != null &&
                   (candidate == root || candidate.IsChildOf(root));
        }

        private static ApplyPressureState CreateGlueWait(
            KukaAssemblyTaskRequest request,
            string label)
        {
            return new ApplyPressureState(
                request.Pressure,
                true,
                request.GlueColor,
                label);
        }

        private static MoveToPoseState CreateMove(
            Transform pose,
            SolutionIgnoreMask ignoreMask,
            string label,
            RobotPoseTargetKind targetKind)
        {
            if (pose == null) throw new ArgumentNullException(nameof(pose));
            var cartesianTarget = new CartesianTarget(
                Matrix4x4.TRS(pose.position, pose.rotation, Vector3.one),
                Configuration.Default,
                ExtJoint.Default);

            return new MoveToPoseState(
                cartesianTarget,
                WorldFrame,
                ignoreMask,
                label,
                targetKind);
        }
    }
}
