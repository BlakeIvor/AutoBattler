using UnityEngine;
using System;

/// <summary>
/// Types of body parts that can have sprites applied
/// </summary>
public enum BodyPartType
{
    LShoulder,
    RShoulder,
    Chest,
    RArmUpper,
    LArmUpper,
    RArmLower,
    LArmLower,
    RLegUpper,
    LLegUpper,
    RLegLower,
    LLegLower,
    Head,
    PrimaryWeapon,
    SecondaryWeapon
}

/// <summary>
/// Maps a body part to its sprite
/// </summary>
[Serializable]
public class BodyPartSprite
{
    public BodyPartType bodyPart;
    public Sprite sprite;
}
