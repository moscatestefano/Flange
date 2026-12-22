using System;
using Preliy.Flange;
using UnityEngine;

namespace Preliy.Flange.Orchestration
{
    /// <summary>
    /// Aligns an object's mount frame to a destination frame, then parents the
    /// object under the destination's parent. It does not change Controller.Tool.
    /// </summary>
    public abstract class TransformTransferState : IRobotState
    {
        public string Label { get; private set; }
        public string ErrorMessage { get; private set; }

        private readonly Transform _objectRoot;
        private readonly Transform _objectMountFrame;
        private readonly Transform _destinationFrame;
        private bool _completed;

        protected TransformTransferState(
            Transform objectRoot,
            Transform objectMountFrame,
            Transform destinationFrame,
            string label)
        {
            _objectRoot = objectRoot;
            _objectMountFrame = objectMountFrame;
            _destinationFrame = destinationFrame;
            Label = label;
        }

        public void Enter(Controller controller)
        {
            ErrorMessage = null;
            _completed = false;

            try
            {
                ValidateFrames();
                TransformAttachment.AlignAndParent(
                    _objectRoot, _objectMountFrame, _destinationFrame);
                _completed = true;
            }
            catch (Exception exception)
            {
                ErrorMessage = string.Format("{0}: {1}", Label, exception.Message);
            }
        }

        private void ValidateFrames()
        {
            if (_objectRoot == null)
                throw new ArgumentNullException("objectRoot");
            if (_objectMountFrame == null)
                throw new ArgumentNullException("objectMountFrame");
            if (_destinationFrame == null)
                throw new ArgumentNullException("destinationFrame");
            if (_objectMountFrame != _objectRoot && !_objectMountFrame.IsChildOf(_objectRoot))
                throw new InvalidOperationException("The object's mount frame must belong to its root.");

            var destinationParent = _destinationFrame.parent;
            if (destinationParent == _objectRoot ||
                (destinationParent != null && destinationParent.IsChildOf(_objectRoot)))
                throw new InvalidOperationException("The destination is inside the object being transferred.");
        }

        public RobotStateResult Tick(Controller controller, float deltaTime)
        {
            return _completed ? RobotStateResult.Completed : RobotStateResult.Failed;
        }

        public void Exit(Controller controller, RobotStateResult result)
        {
        }
    }

    public sealed class AttachObjectState : TransformTransferState
    {
        public AttachObjectState(
            Transform objectRoot,
            Transform objectMountFrame,
            Transform gripPoint,
            string label = "Attach object")
            : base(objectRoot, objectMountFrame, gripPoint, label)
        {
        }
    }

    public sealed class DetachObjectState : TransformTransferState
    {
        public DetachObjectState(
            Transform objectRoot,
            Transform objectMountFrame,
            Transform restDockFrame,
            string label = "Detach object")
            : base(objectRoot, objectMountFrame, restDockFrame, label)
        {
        }
    }

    internal static class TransformAttachment
    {
        public static void AlignAndParent(
            Transform objectRoot,
            Transform objectMountFrame,
            Transform destinationFrame)
        {
            if (objectRoot == null) throw new ArgumentNullException("objectRoot");
            if (objectMountFrame == null) throw new ArgumentNullException("objectMountFrame");
            if (destinationFrame == null) throw new ArgumentNullException("destinationFrame");
            if (objectMountFrame != objectRoot && !objectMountFrame.IsChildOf(objectRoot))
                throw new InvalidOperationException("The object's mount frame must belong to its root.");

            var destinationParent = destinationFrame.parent;
            if (destinationParent == objectRoot ||
                (destinationParent != null && destinationParent.IsChildOf(objectRoot)))
                throw new InvalidOperationException("The destination is inside the object being transferred.");

            var destinationPosition = destinationFrame.position;
            var destinationRotation = destinationFrame.rotation;
            objectRoot.SetParent(destinationParent, true);

            var deltaRotation = destinationRotation * Quaternion.Inverse(objectMountFrame.rotation);
            objectRoot.rotation = deltaRotation * objectRoot.rotation;
            objectRoot.position += destinationPosition - objectMountFrame.position;
        }
    }
}
