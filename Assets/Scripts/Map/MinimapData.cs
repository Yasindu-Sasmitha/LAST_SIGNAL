using UnityEngine;

// Created by LAST SIGNAL > Minimap Baker. Holds the flat map image and where it sits in the world.
public class MinimapData : ScriptableObject
{
    public Texture2D texture;

    [Tooltip("World X and Z of the bottom-left corner of the image.")]
    public Vector2 worldMin;

    [Tooltip("Width and height of the square image, in metres.")]
    public float worldSize = 600f;
}
