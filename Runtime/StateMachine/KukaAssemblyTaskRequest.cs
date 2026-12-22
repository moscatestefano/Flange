using System;
using UnityEngine;
using Preliy.Flange;

namespace Preliy.Flange.Orchestration
{
    /// <summary>Assignments for the new syringe/glue/support workflow.</summary>
    [Serializable]
    public struct KukaAssemblyTaskRequest
    {
        [Tooltip("Identifier/color understood by IKukaAssemblyRepository.")]
        public string SyringeColorId;

        [Tooltip("Identifier of the support to pick from the tray and place on the panel.")]
        public string SupportId;

        [Tooltip("Repository identifier of the glue target on the panel.")]
        public string PanelGlueTargetId;

        [Tooltip("Repository identifier of the glue target on the support in the tray.")]
        public string TraySupportGlueTargetId;

        [Tooltip("Repository identifier of the selected panel slot.")]
        public string PanelSlotId;

        public GlueColor GlueColor;

        [Range(0f, 1f)]
        [Tooltip("Pressure 0..1; duration is pressure × 8 seconds. Invalid values use 1.")]
        public float Pressure;

        public SolutionIgnoreMask IgnoreMask;
    }
}
