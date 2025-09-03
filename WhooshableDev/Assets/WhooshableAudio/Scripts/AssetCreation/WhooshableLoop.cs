using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WhooshableAudio;

/// <summary>
/// A sound, usually looping, that is used to play at a volume and pitch that is driven by the movement velocity of the parent object.
/// </summary>
[CreateAssetMenu(fileName = "New Whooshable Loop", menuName = "WhooshableAudio/WhooshableLoop", order = 2)]
public class WhooshableLoop : WhooshableSound
{
    /// <summary>
    /// Maximum amount of pitch change allowed per frame when pitch is rising.
    /// <para>Lower values mean more gradual pitch changing/smoothing.</para>
    /// <para>Higher values mean faster, more reactive pitch changes.</para>
    /// </summary>
    [Header("Loop Settings")]
    [Tooltip("Maximum amount of pitch change allowed per frame when pitch is rising." +
             "\n\nLower values mean more gradual pitch changing/smoothing." +
             "\nHigher values mean faster, more reactive pitch changes.")]
    [Range(0f, 1f)] public float pitchUpChangeSpeed = 0.1f;
    
    /// <summary>
    /// Maximum amount of pitch change allowed per frame when pitch is going down.
    /// <para>Lower values mean more gradual pitch changing/smoothing.</para>
    /// <para>Higher values mean faster, more reactive pitch changes.</para>
    /// </summary>
    [Tooltip("Maximum amount of pitch change allowed per frame when pitch is going down." +
             "\n\nLower values mean more gradual pitch changing/smoothing." +
             "\nHigher values mean faster, more reactive pitch changes.")]
    [Range(0f, 1f)] public float pitchDownChangeSpeed = 0.1f;
    
    /// <summary>
    /// How far into the file the sample can randomly start from.
    /// <para>0 is no randomized start positions, 1 could start anywhere in the file.</para>
    /// <para>Useful for variety in the sound when using one longer loop file instead of variations.</para>
    /// </summary>
    [Tooltip("How far into the file the sample can randomly start from." +
             "\n\n0 is no randomized start positions, 1 could start anywhere in the file." +
             "\n\nUseful for variety in the sound when using one longer loop file instead of variations.")]
    [Range(0.0f, 1.0f)] public float maxRandomStartOffset = 1f;
    
    /// <summary>
    /// Whether to drop to silence when whoosh intensity is at or below minimum
    /// </summary>
    [Tooltip("Whether to drop to silence when whoosh intensity is at or below minimum")]
    public bool silenceAtMin = true;

}
