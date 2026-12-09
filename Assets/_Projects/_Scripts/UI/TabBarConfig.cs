using UnityEngine;

[CreateAssetMenu(menuName = "Meowgical/Tab Bar Config")]
public sealed class TabBarConfig : ScriptableObject
{
    [Min(0.01f)] public float transitionTime = 0.25f;
    [Range(0.1f, 1f)] public float incomingAlpha = 0.8f;
}
