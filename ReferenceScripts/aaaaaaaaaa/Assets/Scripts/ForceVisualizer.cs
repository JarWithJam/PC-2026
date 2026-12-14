using System.Collections.Generic;
using JetBrains.Annotations;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;


namespace LectureOne {

    public class ForceVisualizer : MonoBehaviour
    {
        [SerializeField] private bool _showForces = true;
        [SerializeField] private float _arrowScale = 0.1f;

        public List<Force> Forces = new List<Force>();

        public void OnDrawGizmos()
        {
            if (!_showForces || Forces == null) return;

            const float cubeScale = 0.1f;
            const float labelOffset = 0.1f;

            foreach (var force in Forces)
            {
                Gizmos.color = force.Color;
                Vector3 start = transform.position;
                Vector3 end = start + force.Vector * _arrowScale;
                Gizmos.DrawLine(start, end);
                Gizmos.DrawWireCube(center: end, size: Vector3.one * cubeScale);

#if UNITY_EDITOR
                UnityEditor.Handles.Label(position:end + Vector3.up*labelOffset, force.Name);

#endif
            }
        }

        public void AddForce(Vector3 force, Color color, string name) { }
    }

}

