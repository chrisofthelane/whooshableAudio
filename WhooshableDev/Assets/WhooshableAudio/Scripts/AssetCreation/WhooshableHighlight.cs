using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WhooshableAudio
{
    /// <summary>
    /// A sound, usually a one-shot, that is used to add additional sound layers to a whooshing object, like a "shing" on a fast-moving sword.
    /// </summary>
    [CreateAssetMenu(fileName = "New Whooshable Highlight", menuName = "WhooshableAudio/WhooshableHighlight", order = 3)]
    [System.Serializable]
    public class WhooshableHighlight : WhooshableSound
    {
        /// <summary>
        /// Amount of pitch randomization as a percentage.
        /// </summary>
        [Header("Highlight Settings")]
        [Tooltip("Amount of pitch randomization as a percentage.")] 
        [Range(0f, 1f)] public float pitchRandomization;

        /// <summary>
        /// What condition must be met before another highlight sound can be played
        /// </summary>
        public enum CoolingMode
        {
            PowerThreshold,
            Time,
            Both
        }

        /// <summary>
        /// What condition must be met before another highlight sound can be played
        /// </summary>
        [Tooltip("What condition must be met before another highlight sound can be played:" +
                 "\n\nPower Threshold: whoosh intensity must drop to or below this value" +
                 "\nTime: this many seconds must pass" +
                 "\nBoth: drop below threshold and time elapsed")]
        public CoolingMode coolingMode;

        /// <summary>
        /// The Whoosh Intensity that must be reached before another highlight can play (when in Power Threshold cooling mode).
        /// </summary>
        [Tooltip("The Whoosh Intensity that must be reached before another highlight can play (when in Power Threshold cooling mode).")]
        [Range(0f, 1f)] public float cooldownPowerThreshold = 0.1f;
        
        /// <summary>
        /// Time in seconds after a highlight is played before another can trigger.
        /// </summary>
        [Tooltip("Time in seconds after a highlight is played before another can trigger.")]
        [Range(0f, 60f)] public float cooldownTime = 2f;
    }
}
