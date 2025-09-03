using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.PlayerLoop;

namespace WhooshableAudio
{
    /// <summary>
    /// A base class for whooshable audio assets.
    /// </summary>
    public abstract class WhooshableSound : ScriptableObject
    {
        /// <summary>
        /// Collection of AudioClips that will be cycled through.
        /// <para>One will be chosen each time audio is totally stopped and restarted.</para>
        /// </summary>
        [Header("Whooshable Sound Data")]
        [Tooltip("Collection of AudioClips that will be cycled through. " +
                 "\n\nOne will be chosen each time audio is totally stopped and restarted.")]
        [SerializeField] private List<AudioClip> sounds;
        
        /// How to move through the sound collection.
        /// </summary>
        [Tooltip("How to move through the sound collection.")]
        [SerializeField] private ClipSelectionMode clipSelectionMode; 

        /// <summary>
        /// The minimum whoosh power to trigger starting playback, which will start playback at the minimum volume.
        /// </summary>
        [Header("Playback Conditions")]
        [Tooltip("The minimum whoosh power to trigger starting playback, which will start playback at the minimum volume.")]
        [Range(0f,1f)]
        public float whooshPowerMin = 0f;
        
        /// <summary>
        /// The max whoosh power this sound will play at, playing at max volume.
        /// </summary>
        [Tooltip("The max whoosh power this sound will play at, playing at max volume.")]
        [Range(0f,1f)]
        public float whooshPowerMax = 1f;
        
        /// <summary>
        /// A curve to shape the whoosh intensity effect on volume & pitch. Must be between 0-1.
        /// </summary>
        [Tooltip("A curve to shape the whoosh intensity effect on volume & pitch. Must be between 0-1.")]
        public AnimationCurve intensityCurve = AnimationCurve.Linear(0,0,1f,1f);

        /// <summary>
        /// Whether the whoosh layer will play when whoosh power is above the max power range.
        /// <para>It could be useful to not play above max if you want to trigger different sounds at different ranges</para>
        /// </summary>
        [Tooltip("Whether the whoosh layer will play when whoosh power is above the max power range." +
                 "It could be useful to not play above max if you want to trigger different sounds at different ranges.")]
        public bool playWhenAboveMax = true;
        
        /// <summary>
        /// The volume in decibels that will play at the minimum whoosh power.
        /// </summary>
        [Header("Playback Parameters")]
        [Tooltip("The volume in decibels that will play at the minimum triggering whooshpower.")]
        [Range(-120f, 0f)] public float volumeDbAtMin = -35f;
        
        /// <summary>
        /// The volume in decibels that will play at the max whoosh power and higher.
        /// </summary>
        [Tooltip("The volume in decibels that will play at the max power and higher.")]
        [Range(-120f, 0f)] public float volumeDbAtMax = 0f;
        
        /// <summary>
        /// The pitch of the sound at the minimum triggering power.
        /// </summary>
        [Tooltip("The pitch of the sound at the minimum whoosh power.")]
        [Range(0f, 3f)] public float pitchAtMin = 0.8f;
        
        /// <summary>
        /// The pitch of the sound at the max power and higher.
        /// </summary>
        [Tooltip("The pitch of the sound at the max whoosh power and higher.")]
        [Range(0f, 3f)] public float pitchAtMax = 1.25f;

        /// <summary>
        /// Additional scaling of the sample's volume when played.
        /// </summary>
        [Tooltip("Additional scaling of the sample's volume when played.")]
        [Range(0f, 1f)] public float volumeScaling = 1.0f;
        
        //Index to keep track of which clip in the sound collection is next when in linear mode.
        private int _clipIndex = 0;

        /// <summary>
        /// Initializes the whooshable sound to its default state.
        /// </summary>
        public void Init()
        {
            _clipIndex = 0;
        }
        
        /// <summary>
        /// Get the next audio clip in the collection based on the selection mode.
        /// </summary>
        /// <returns>Returns the next audio clip to play</returns>
        public AudioClip getClip()
        {
            if (sounds.Count == 0)
            {
                Debug.Log("No clips present in requested Whooshable Sound.");
                return null;
            }

            //There's only one sound, just return it.
            if (sounds.Count == 1)
            {
                _clipIndex = 0;
                return sounds[_clipIndex];
            }

            switch (clipSelectionMode)
            {
                case ClipSelectionMode.Random:
                    _clipIndex = Random.Range(0, sounds.Count);
                    return sounds[_clipIndex];
                case ClipSelectionMode.RandomNoRepeats:
                    var currentClipIndex = _clipIndex;
                    while (_clipIndex == currentClipIndex)
                    {
                        _clipIndex = Random.Range(0, sounds.Count);
                    }
                    return sounds[_clipIndex];
                case ClipSelectionMode.Linear:
                    AudioClip clipToReturn = sounds[_clipIndex];

                    //Increment the clip index, watching for wraparound
                    _clipIndex++;
                    if (_clipIndex == sounds.Count)
                    {
                        _clipIndex = 0;
                    }
                    return clipToReturn;
                default:
                    return null;
            }
        }
    }
}
