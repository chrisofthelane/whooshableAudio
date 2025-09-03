using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WhooshableAudio
{
    /// <summary>
    /// Complete settings for a whooshable sound.
    /// </summary>
    [CreateAssetMenu(fileName = "New Whooshable SoundBank", menuName = "WhooshableAudio/WhooshableSoundBank", order = 1)]
    [System.Serializable]
    public class WhooshableSoundBank : ScriptableObject
    {
        [Header("Main Looping Layer")]
        [Tooltip("The WhooshableLoop to use in this bank for the sustaining whoosh sounds.")]
        [SerializeField] private WhooshableLoop loopingSound;
        public WhooshableLoop LoopingSound => loopingSound;

        [Tooltip("A prefab for AudioSource and AudioSmoother settings to use with the WhooshableLoop." +
                 "\n\nThis is optional, but helpful when you need specific spatial audio settings or mixer group routings, or want to tune AudioSmoother settings.")]
        [SerializeField] private GameObject loopingPlaybackPrefab;
        public GameObject LoopingPlaybackPrefab => loopingPlaybackPrefab;

        [Header("Special Highlights Layer")]
        [Tooltip("The WhooshableHighlights to use for momentary one-shot effects at specific movement speeds.")]
        [SerializeField] private List<WhooshableHighlight> highlightSounds;
        public List<WhooshableHighlight> HighlightSounds => highlightSounds;
        
        [Tooltip("A prefab for AudioSource settings to use with the WhooshableHighlights." +
                 "\n\nThis is optional, but helpful when you need specific spatial audio settings or mixer group routings.")]
        [SerializeField] private GameObject highlightPlaybackPrefab;
        public GameObject HighlightPlaybackPrefab => highlightPlaybackPrefab;

        /// <summary>
        /// Additional scaling of the sample's volume when played.
        /// </summary>
        [Header("Additional Settings")]
        [Tooltip("Additional scaling of the sample's volume when played.")]
        [Range(0f, 3.0f)] public float mainVolume = 1.0f;
    }
}
