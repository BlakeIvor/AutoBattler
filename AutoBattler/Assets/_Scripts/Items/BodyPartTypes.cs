using UnityEngine;
using System;

/// <summary>
/// Types of body parts that can have sprites applied
/// </summary>
public enum BodyPartType
{
    RearShoulder,
    RearForearm,
    RearHand,
    FrontShoulder,
    FrontForearm,
    FrontHand,
    FrontThigh,
    FrontCalve,
    FrontFoot,
    RearThigh,
    RearCalve,
    RearFoot,
    PrimaryWeapon,
    SecondaryWeapon,
    Helmet,
    Head,
    Torso,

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
