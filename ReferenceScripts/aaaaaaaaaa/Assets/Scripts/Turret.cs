using UnityEngine;

public class Turret : MonoBehaviour
{
    [SerializeField] private Transform yawBase;
    [SerializeField] private Transform barrelPivot;
    [SerializeField] private Transform target;


    [SerializeField, Range(-30f, 0f)] private float yawSpeed = 90f;
    [SerializeField][Range(0f, 85f)] private float pitchSpeed = 69f;

    
}
