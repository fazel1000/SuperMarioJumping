using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Instructions
{
    [Title("Initialize Interact System")]
    [Category("FFF/Primitive/Interact System/Initialize Interact System")]
    [Description("Initialize Interact System by filling the options and settings.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Interact_Init : Instruction
    {
        #region SerializeField
        [Header("Camera Options")]
        [SerializeField] private Camera _camera;
        [SerializeField] private Vector2 _cameraCenter = new(0.5f, 0.5f);

        [Header("Ray Options")]
        [SerializeField] private LayerMask _targetLayer;
        [SerializeField] private float _rayDistance = 10.0f;

        [Header("Debug Options")]
        [SerializeField] private bool _showRay;
        [SerializeField] private bool _showHitPoint;
        #endregion

        #region Override
        public override string Title => $"Initialize Interact System";

        protected override Task Run(Args args)
        {
            Manager_Interact.Init(_camera, _cameraCenter, _targetLayer, _rayDistance, _showRay, _showHitPoint);
            return DefaultResult;
        } 
        #endregion
    }
}