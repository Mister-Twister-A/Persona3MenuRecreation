using System;
using UnityEngine;

[Serializable]
public class SkillData
{
    public Sprite icon;
    public string skillName;
    public string desc;
    public int cost;

    public int section; // !!!! used only for items, beacause I was lazy to make another class
    public bool useable; // !!!! used only for items, beacause I was lazy to make another class

}