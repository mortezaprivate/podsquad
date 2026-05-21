using UnityEngine;

/* Stores data for when an NPC whale joins the player's pod. */
public struct WhaleJoinedPodEvent
{
    // World position where the whale joined the pod.
    public Vector3 origin;

    // Name of the whale that joined the pod.
    public string whaleName;
}