using System;
using UnityEngine;

[System.Serializable]

public class Force
{
    public Vector3 Vector;
    public Color Color;
    public string Name;

    public Force(Vector3 vector, Color color, string name) 
    { 
        this.Vector = vector;
        this.Color = color;
        this.Name = name;
    }
}
