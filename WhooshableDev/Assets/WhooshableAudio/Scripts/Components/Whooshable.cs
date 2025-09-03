using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WhooshableAudio
{
    [AddComponentMenu("WhooshableAudio/Whooshable")]
    public class Whooshable : MonoBehaviour
    {
        /// <summary>
        /// Reference to the Whooshable SoundBank asset to use for your whooshing sounds
        /// </summary>
        [Header("SoundBank Settings")]
        [Tooltip("Reference to the Whooshable SoundBank asset to use for your whooshing sounds.")] 
        [SerializeField] private WhooshableSoundBank whooshableSoundBank;

        /// <summary>
        /// Whether to play Highlights on the moving object, or spawn them fixed to the position where it was triggered
        /// </summary>
        [Tooltip("Whether to play Highlights on the moving object, or spawn them fixed to the position where it was triggered")]
        [SerializeField] private HighlightPlayLocation highlightPlaybackLocation;

        public enum HighlightPlayLocation
        {
            Attached,
            Detached
        }

        private GameObject _detachedHighlightsParent;
        
        public enum TrackingMode
        {
            Relative,
            WorldPosition
        }
        
        /// <summary>
        /// Whether movement tracking is relative to another game object or is absolute to world position.
        /// <para>Relative tracking is good for things like hands in a VR rig.</para>
        /// <para>World Position tracking is good for physics objects in the world that aren't moved abstractly.</para>
        /// </summary>
        [Header("Relative or World-Position Tracking")]
        [Tooltip("Whether movement tracking is relative to another game object or is absolute to world position." +
                 "\n\nRelative tracking is good for things like hands in a VR rig." +
                 "\nWorld Position tracking is good for physics objects in the world that aren't moved abstractly.")]
        public TrackingMode trackingMode;

        /// <summary>
        /// The Transform to reference movement relative to when in Relative Tracking mode.
        /// <para>For example, if you have whooshing hands in a VR rig, the reference Transform is probably the Rig's root Transform.</para> 
        /// </summary>
        [Tooltip("The Transform to reference movement relative to when in Relative Tracking mode." +
                 "\n\nFor example, if you have whooshing hands in a VR rig, the reference Transform is probably the Rig's root Transform.")]
        public Transform relativeTransform;

        /// <summary>
        /// Stores data about the components/values needed for playing a Highlight.
        /// </summary>
        private class HighlightPlayer
        {
            public WhooshableHighlight soundData;
            public float curvedWhooshIntensity;
            public AudioSource audioSource;
            public bool timeIsCooling;
            public bool powerIsCooling;
        }

        /// <summary>
        /// A reference of all the spawned Highlight Players needed. 
        /// </summary>
        private List<HighlightPlayer> _highlightPlayers = new List<HighlightPlayer>();

        /// <summary>
        /// A reference to the audio source used to play highlight one-shots
        /// </summary>
        private AudioSource _highlightAudioSource;
        
        /// <summary>
        /// A reference to the looping Audiosource that was instantiated from the whooshable's Looping prefab
        /// </summary>
        private AudioSource _loopAudioSource;
        
        /// <summary>
        /// A reference to the AudioSmoother that was instantiated from the whooshable's Looping prefab
        /// </summary>
        private SmoothAudioFader _loopSmoothAudioFader;
        
        /// <summary>
        /// Parent gameobject that holds spawned audio prefabs\ 
        /// </summary>
        private GameObject _childrenObjectHolder;

        #region movementTrackerVariables

        // MOVEMENT TRACKER VARIABLES

        /// <summary>
        /// The minimum whoosh power to trigger starting playback, which will start playback at the minimum volume.
        /// </summary>
        [Header("Playback Conditions")]
        [Tooltip(
            "The minimum whoosh power to trigger starting playback, which will start playback at the minimum volume.")]
        public float velocityRangeMin = 0.5f;

        /// <summary>
        /// The max whoosh power this sound will play at, playing at max volume.
        /// </summary>
        [Tooltip("The max whoosh power this sound will play at, playing at max volume.")]
        public float velocityRangeMax = 40f;

        /// <summary>
        /// Specify a high limit to totally ignore velocities above. This can be an easy solve for some issues of sudden physics reactions causing overly reactive audio.
        /// </summary>
        [Tooltip("Specify a high limit to totally ignore velocities above. This can be an easy solve for some issues of sudden physics reactions causing overly reactive audio.")]
        public float ignoreVelocitiesAbove = 100f;
        
        /// <summary>
        /// <para>The number of seconds of data to average.</para>
        /// <para>Larger values will be slower/smoother, smaller will be faster.</para>
        /// </summary>
        [Header("Movement Tracking Settings")]
        [Tooltip("The number of seconds of data to average." +
                 "\n\nLarger values will be slower/smoother, smaller will be faster.")]
        public float numSecondsToSmoothInput = 0.05f;

        /// <summary>
        /// The minimum magnitude value required to start tracking input values.
        /// </summary>
        [Tooltip("The minimum magnitude value required to start tracking input values.")] [Range(0.0f, 15.0f)]
        public float velocityTrackingThreshold = 0.01f;

        /// <summary>
        /// How long to wait during silence before stopping playback and swapping the clip.
        /// </summary>
        [Tooltip("How long to wait during silence before stopping playback and swapping the clip.")] [Range(0.0f, 5.0f)]
        public float clipResetCooldown = 2f;

        /// <summary>
        /// The current calculated velocity. Use this to tune your velocity range settings.
        /// </summary>
        [Header("Runtime Values Hit")]
        [Tooltip("The current calculated velocity. Use this to tune your velocity range settings.")]
        [SerializeField]
        private float currentMagnitude;

        /// <summary>
        /// The highest velocity reached during this Play mode. Use this to tune your velocity range settings.
        /// </summary>
        [Tooltip("The highest velocity reached during this Play mode. Use this to tune your velocity range settings.")]
        [SerializeField]
        private float highestMagnitude;

        /// <summary>
        /// The current tracking state of the tracker.
        /// </summary>
        /// <value><c>true</c> if tracking is active; otherwise, <c>false</c>.</value>
        private bool _isTracking;

        /// <summary>
        /// Keeps track of in-range movement data and provides the current data average. 
        /// </summary>
        private CLMathTimedWindow _averageMagnitude;
        
        /// <summary>
        /// Store the previous frame's position so we can calculate change between frames
        /// </summary>
        private Vector3 _previousPosition;

        /// <summary>
        /// 0-1 range value to abstractly represent the whoosh power between the min and max tracked velocities.
        /// </summary>
        private float _whooshIntensity;

        /// <summary>
        /// Reference to the clip resetting coroutine, so that we can stop and restart it if the timer is interrupted.
        /// </summary>
        private Coroutine _clipResetTimer;

        /// <summary>
        /// Whether whooshing playback is allowed, and tracking data logged. Useful to turn off when repositioning items across a scene.
        /// </summary>
        private bool _whooshingAllowed = true;
        
        #endregion

        void Awake()
        {
            InitMovementTracking();
        }

        // Start is called before the first frame update
        void Start()
        {
            CreateAudioChildren();
        }

        private void OnEnable()
        {
            InitMovementTracking();
        }

        /// <summary>
        /// Set the current WhooshableSoundBank. When called at Runtime, will rebuild and re-init the Whooshable.
        /// </summary>
        /// <param name="newSoundBank"></param>
        public void LoadWhooshableSoundBank(WhooshableSoundBank newSoundBank)
        {
            _highlightPlayers.Clear();
            Destroy(_childrenObjectHolder);
            whooshableSoundBank = newSoundBank;
            CreateAudioChildren();
        }

        /// <summary>
        /// Instantiate and initialize the prefabs used for audio playback.
        /// </summary>
        private void CreateAudioChildren()
        {
            _childrenObjectHolder = new GameObject("Whoosh Audio Players");
            _childrenObjectHolder.transform.SetParent(this.transform, worldPositionStays: false);

            if (whooshableSoundBank)
            {
                SetupLoopingLayer();
                SetupHighlightSounds();
            }
        }

        /// <summary>
        /// Build the prefabs for the looping layer
        /// </summary>
        private void SetupLoopingLayer()
        {
            // Only bother if we have a sound for this category.
            if (whooshableSoundBank.LoopingSound == null)
            {
                Debug.LogWarning("No Looping sound present in WhooshableItem: " + whooshableSoundBank.name);
                return;
            }

            GameObject layerChild;

            //If we've been given a playback prefab, build the child from that.
            if (whooshableSoundBank.LoopingPlaybackPrefab != null)
            {
                layerChild = Instantiate(whooshableSoundBank.LoopingPlaybackPrefab);
                _loopAudioSource = layerChild.GetComponent<AudioSource>();
                if (_loopAudioSource == null)
                {
                    Debug.LogError("Chosen whooshable playback prefab does not have an AudioSource! " +
                                   whooshableSoundBank.LoopingPlaybackPrefab.name);
                }
            }
            //Otherwise make everything from scratch with defaults
            else
            {
                layerChild = new GameObject("Default Whoosh Looping");
                _loopAudioSource = layerChild.AddComponent<AudioSource>();
                _loopAudioSource.playOnAwake = false;
                
                //By default, use 3D audio
                _loopAudioSource.spatialBlend = 1.0f;
                
                //By default, don't use the built-in AudioSource doppler.
            	_loopAudioSource.dopplerLevel = 0;
            }

            //Ensure the audiosource is in looping mode
            _loopAudioSource.loop = true;

            //Check for an existing smoother on the looping child's object
            var foundSmoother = _loopAudioSource.gameObject.GetComponentInChildren<SmoothAudioFader>();

            //Assign the found smoother, or add one if needed.
            _loopSmoothAudioFader =
                foundSmoother ? foundSmoother : _loopAudioSource.gameObject.AddComponent<SmoothAudioFader>();

            //Init to reset any counters in the sounds.
            whooshableSoundBank.LoopingSound.Init();
            foreach (var highlight in whooshableSoundBank.HighlightSounds)
            {
                highlight.Init();
            }

            //Load our first clip into the looper
            PrepLoopingAudioClip();

            //Move this new audio child under the whooshable players holder
            layerChild.transform.SetParent(_childrenObjectHolder.transform, worldPositionStays: false);
        }

        /// <summary>
        /// Build the prefabs for any Highlight layers
        /// </summary>
        void SetupHighlightSounds()
        {
            foreach (var highlight in whooshableSoundBank.HighlightSounds)
            {
                var newPlayer = new HighlightPlayer();
                newPlayer.soundData = highlight;

                //If our playback mode is Attached, we instantiate the prefab to play on.
                if (highlightPlaybackLocation == HighlightPlayLocation.Attached)
                {
                    GameObject layerChild;

                    //If we've been given a playback prefab, build the child from that.
                    if (whooshableSoundBank.HighlightPlaybackPrefab != null)
                    {
                        layerChild = Instantiate(whooshableSoundBank.HighlightPlaybackPrefab);
                        newPlayer.audioSource = layerChild.GetComponent<AudioSource>();
                        if (newPlayer.audioSource == null)
                        {
                            Debug.LogError("Chosen whooshable playback prefab does not have an AudioSource! " +
                                           whooshableSoundBank.HighlightPlaybackPrefab.name);
                        }
                    }
                    //Otherwise make everything from scratch with defaults
                    else
                    {
                        layerChild = new GameObject("Whoosh Highlight Layer Default");
                        newPlayer.audioSource = layerChild.AddComponent<AudioSource>();
                        newPlayer.audioSource.playOnAwake = false;
                        //By default, set the audio to be 3D
                        newPlayer.audioSource.spatialBlend = 1.0f;
                    }

                    layerChild.transform.SetParent(_childrenObjectHolder.transform, worldPositionStays: false);
    
                }
                else
                {
                    //We're in detached mode, so make an empty game object to hold detached sounds so they don't clutter the hierarchy
                    _detachedHighlightsParent = new GameObject("Whoosh Highlight Sounds - " + whooshableSoundBank.name);
                }
                
                _highlightPlayers.Add(newPlayer);
            }
        }

        /// <summary>
        /// Turns on/off whooshing. Useful if you need to temporarily disable whooshing for an object.
        /// </summary>
        /// <param name="allowedState"></param>
        public void WhooshingAllowed(bool allowedState)
        {
            if (_whooshingAllowed == allowedState)
            {
                //No change, abort.
                return;
            }
            
            _whooshingAllowed = allowedState;
            if (_whooshingAllowed)
            {
                //We're starting whooshing, so start with clean data.
                InitMovementTracking();
                _averageMagnitude.Init();
            }
        }
        
        //We're using FixedUpdate since we're generally at a physics-rate step and want consistent results.
        void FixedUpdate()
        {
            UpdateMovementTracker();
            UpdateLoopingAudio();
            UpdateHighlightAudio();
        }

        /// <summary>
        /// Update the volume and pitch of the looping layer with the current whoosh intensity. 
        /// </summary>
        private void UpdateLoopingAudio()
        {
            UpdateSmoothAudioFaderVolume();
            UpdateLoopingPitch();
        }

        /// <summary>
        /// Is the current whoosh intensity less than the minimum power, and we want to silence it
        /// </summary>
        /// <returns></returns>
        private bool SilenceUnderMin()
        {
            return _whooshIntensity <= whooshableSoundBank.LoopingSound.whooshPowerMin &&
                   whooshableSoundBank.LoopingSound.silenceAtMin;
        }

        /// <summary>
        /// /// Is the current whoosh intensity more than the max power, and we want to silence it
        /// </summary>
        /// <returns></returns>
        private bool SilenceOverMax()
        {
            return _whooshIntensity > whooshableSoundBank.LoopingSound.whooshPowerMax &&
                   !whooshableSoundBank.LoopingSound.playWhenAboveMax;
        }
        
        /// <summary>
        /// Updates the audio volume target to the latest scaled whooshIntensity
        /// </summary>
        private void UpdateSmoothAudioFaderVolume()
        {
            //If we're below our minimum (or above max and not playing above max), set loop to silence
            if (SilenceUnderMin() || SilenceOverMax())
            {
                _loopSmoothAudioFader.volume = 0;
            }
            else
            {
                //Scale our intensity to our volume range.
                var curvedIntensity = Mathf.Clamp01(whooshableSoundBank.LoopingSound.intensityCurve.Evaluate(_whooshIntensity));
                var newVolumeDb = AudioMath.ScaleValue(
                    Mathf.Min(curvedIntensity, whooshableSoundBank.LoopingSound.whooshPowerMax),
                    whooshableSoundBank.LoopingSound.whooshPowerMin,
                    whooshableSoundBank.LoopingSound.whooshPowerMax,
                    whooshableSoundBank.LoopingSound.volumeDbAtMin,
                    whooshableSoundBank.LoopingSound.volumeDbAtMax
                );
                _loopSmoothAudioFader.volume = AudioMath.DecibelToLinear(newVolumeDb);
            }

            //Check if we're truly fully silent
            if (_loopSmoothAudioFader.volume == 0 && _loopSmoothAudioFader.CurrentValue == 0)
            {
                //We're silent, but still playing. Stop the AudioSource.    
                if (_loopAudioSource.isPlaying && _clipResetTimer == null)
                {
                    _clipResetTimer = StartCoroutine(ClipResetTimer());
                }
            }
            else
            {
                if (_clipResetTimer != null)
                {
                    StopCoroutine(_clipResetTimer);
                    _clipResetTimer = null;
                }

                //We will have or do still have some volume
                if (!_loopAudioSource.isPlaying)
                {
                    //We weren't playing, so start playback
                    _loopAudioSource.Play();
                }
            }
        }

        /// <summary>
        /// Update the looping pitch based on the current whoosh intensity 
        /// </summary>
        private void UpdateLoopingPitch()
        {
            if (_loopAudioSource.isPlaying)
            {
                var curvedIntensity = Mathf.Clamp01(whooshableSoundBank.LoopingSound.intensityCurve.Evaluate(_whooshIntensity));
                var newPitch = AudioMath.ScaleValue(
                    Mathf.Min(curvedIntensity, whooshableSoundBank.LoopingSound.whooshPowerMax),
                    whooshableSoundBank.LoopingSound.whooshPowerMin,
                    whooshableSoundBank.LoopingSound.whooshPowerMax,
                    whooshableSoundBank.LoopingSound.pitchAtMin,
                    whooshableSoundBank.LoopingSound.pitchAtMax
                );
                var pitchMaxChange = newPitch > _loopAudioSource.pitch 
                    ? _loopAudioSource.pitch * whooshableSoundBank.LoopingSound.pitchUpChangeSpeed
                    : _loopAudioSource.pitch * whooshableSoundBank.LoopingSound.pitchDownChangeSpeed;
                
                newPitch = Mathf.Clamp(newPitch,
                    _loopAudioSource.pitch - pitchMaxChange,
                    _loopAudioSource.pitch + pitchMaxChange);
                _loopAudioSource.pitch = newPitch;
            }
        }

        /// <summary>
        /// Coroutine to wait the minimum amount of time before getting a new clip or clip start position
        /// </summary>
        /// <returns></returns>
        private IEnumerator ClipResetTimer()
        {
            yield return new WaitForSeconds(clipResetCooldown);
            _loopAudioSource.Stop();
            PrepLoopingAudioClip();
        }

        /// <summary>
        /// Get a playable clip and offset into the start position as needed
        /// </summary>
        private void PrepLoopingAudioClip()
        {
            _loopAudioSource.clip = whooshableSoundBank.LoopingSound.getClip();
            if (whooshableSoundBank.LoopingSound.maxRandomStartOffset > 0)
            {
                //Get a random start position between the beginning of the clip and the max offset 
                var randomStartSample = (int) Random.Range(0f,
                    _loopAudioSource.clip.samples * whooshableSoundBank.LoopingSound.maxRandomStartOffset);
                _loopAudioSource.timeSamples = randomStartSample;
            }
        }

        /// <summary>
        /// Checks if it's appropriate to trigger a new Highlight at this time.
        /// </summary>
        private void UpdateHighlightAudio()
        {
            foreach (var highlightPlayer in _highlightPlayers)
            {
                bool isCooling = false;
                switch (highlightPlayer.soundData.coolingMode)
                {
                    case WhooshableHighlight.CoolingMode.Time:
                        isCooling = highlightPlayer.timeIsCooling;
                        break;
                    case WhooshableHighlight.CoolingMode.PowerThreshold:
                        isCooling = highlightPlayer.powerIsCooling;
                        break;
                    case WhooshableHighlight.CoolingMode.Both:
                        isCooling = highlightPlayer.timeIsCooling || highlightPlayer.powerIsCooling;
                        break;
                }
                
                if (!isCooling)
                {
                    highlightPlayer.curvedWhooshIntensity = Mathf.Clamp01(highlightPlayer.soundData.intensityCurve.Evaluate(_whooshIntensity));
                    if (highlightPlayer.curvedWhooshIntensity > highlightPlayer.soundData.whooshPowerMin)
                    {
                        if (highlightPlayer.soundData.playWhenAboveMax ||
                            highlightPlayer.curvedWhooshIntensity < highlightPlayer.soundData.whooshPowerMax)
                        {
                            TriggerHighlight(highlightPlayer);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Play a highlight sound given the current WhooshIntensity
        /// </summary>
        /// <param name="player"></param>
        private void TriggerHighlight(HighlightPlayer player)
        {
            //Calculate the volume
            var clipVolumeDb = AudioMath.ScaleValue(
                Mathf.Clamp(player.curvedWhooshIntensity, player.soundData.whooshPowerMin,
                    player.soundData.whooshPowerMax),
                player.soundData.whooshPowerMin,
                player.soundData.whooshPowerMax,
                player.soundData.volumeDbAtMin,
                player.soundData.volumeDbAtMax
            );
            var clipVolume = AudioMath.DecibelToLinear(clipVolumeDb) * player.soundData.volumeScaling *
                             whooshableSoundBank.mainVolume;
            
            //Calculate the pitch
            var clipPitch = AudioMath.ScaleValue(
                Mathf.Min(player.curvedWhooshIntensity, player.soundData.whooshPowerMax),
                player.soundData.whooshPowerMin,
                player.soundData.whooshPowerMax,
                player.soundData.pitchAtMin,
                player.soundData.pitchAtMax
            );
            
            //Determine the random offset and add or subtract it
            var randomPitchOffset = clipPitch * Random.Range(0f, player.soundData.pitchRandomization);
            clipPitch = Random.Range(0, 2) == 0
                ? clipPitch - randomPitchOffset
                : clipPitch + randomPitchOffset;
            //Make sure the pitch range is still valid after randomization
            clipPitch = Mathf.Clamp(clipPitch, 0.001f, 3f);

            switch (highlightPlaybackLocation)
            {
                case HighlightPlayLocation.Attached:
                    //Use the attached audiosource
                    player.audioSource.pitch = clipPitch;
                    player.audioSource.PlayOneShot(player.soundData.getClip(), clipVolume);
                    break;
                case HighlightPlayLocation.Detached:
                    //Instantiate a fresh detached prefab so the sound stays in a fixed location.
                    var tempGO = Instantiate(whooshableSoundBank.HighlightPlaybackPrefab, transform.position,
                        transform.rotation, _detachedHighlightsParent.transform);
                    var tempAudioSource = tempGO.GetComponentInChildren<AudioSource>();
                    tempAudioSource.pitch = clipPitch;
                    tempAudioSource.volume = clipVolume;
                    tempAudioSource.clip = player.soundData.getClip();
                    tempAudioSource.Play();
                    
                    //We need to destroy the temp object after the clip is done playing.
                    var soundLengthInSeconds = tempAudioSource.clip.length / clipPitch;
                    Destroy(tempGO, soundLengthInSeconds + 0.1f);
                    break;
            }

            //Start appropriate cooling timers.
            switch (player.soundData.coolingMode)
            {
                case WhooshableHighlight.CoolingMode.Time:
                    StartCoroutine(HighlightCooldownTimer(player));
                    break;
                case WhooshableHighlight.CoolingMode.PowerThreshold:
                    StartCoroutine(HighlightPowerCooldown(player));
                    break;
                case WhooshableHighlight.CoolingMode.Both:
                    StartCoroutine(HighlightCooldownTimer(player));
                    StartCoroutine(HighlightPowerCooldown(player));
                    break;
            }
        }

        /// <summary>
        /// Coroutine to wait the chosen amount of time after playing a highlight before another can be triggered.
        /// </summary>
        /// <param name="player"></param>
        /// <returns></returns>
        private IEnumerator HighlightCooldownTimer(HighlightPlayer player)
        {
            player.timeIsCooling = true;
            yield return new WaitForSeconds(player.soundData.cooldownTime);
            player.timeIsCooling = false;
        }

        /// <summary>
        /// /// Coroutine to wait until the chosen minimum power is reached before another highlight can be triggered.
        /// </summary>
        /// <param name="player"></param>
        /// <returns></returns>
        private IEnumerator HighlightPowerCooldown(HighlightPlayer player)
        {
            player.powerIsCooling = true;
            while (player.powerIsCooling)
            {
                //Check if the intensity this frame dropped below the cooling threshold
                if (_whooshIntensity <= player.soundData.cooldownPowerThreshold)
                {
                    player.powerIsCooling = false;
                }

                //Wait again and check next frame
                yield return null;
            }
        }


        #region movementTrackerFunctions

        // MOVEMENT TRACKER FUNCTIONS


        /// <summary>
        /// Resets and initialized the tracking averagers to the current window sizes.
        /// </summary>
        public void InitMovementTracking()
        {
            if (relativeTransform == null)
            {
                relativeTransform = transform.root;
            }

            _isTracking = false;

            switch (trackingMode)
            {
                case TrackingMode.Relative:
                    _previousPosition = transform.position - relativeTransform.position;
                    break;
                case TrackingMode.WorldPosition:
                    _previousPosition = transform.position;
                    break;
            }
            
            _averageMagnitude = new CLMathTimedWindow(numSecondsToSmoothInput);
            currentMagnitude = 0.0f;
            highestMagnitude = 0.0f;
        }
        
        /// <summary>
        /// Get the latest position data to calculate velocity and whoosh intensity.
        /// Recommended to call this in FixedUpdate for more consistent physics-related tracking 
        /// </summary>
        void UpdateMovementTracker()
        {
            Vector3 currentPosition;
            switch (trackingMode)
            {
                case TrackingMode.Relative:
                    currentPosition = transform.position - relativeTransform.position;
                    break;
                case TrackingMode.WorldPosition:
                    currentPosition = transform.position;
                    break;
                default:
                    currentPosition = transform.position;
                    break;
            }

            Vector3 currentVelocity = (currentPosition - _previousPosition) / Time.deltaTime;
            currentMagnitude = currentVelocity.sqrMagnitude;
            _previousPosition = currentPosition;
            
            if (currentMagnitude > ignoreVelocitiesAbove)
            {
                //We're over the limit with an extremely high velocity. Object may be glitching or moving unnaturally. Zero out magnitude for safety.
                currentMagnitude = 0;
            }
            
            //If we aren't currently whooshing, send zeros and bail.
            if (!_whooshingAllowed)
            {
                _averageMagnitude.AddDataPoint(0, AudioSettings.dspTime);
                _whooshIntensity = 0;
                return;
            }
            
            UpdateMaximumReached(currentMagnitude);
            UpdateMovingState(currentMagnitude);

            if (_isTracking || _averageMagnitude.CurrentAverage > 0)
            {
                currentMagnitude = _whooshingAllowed ? currentMagnitude : 0;
                _averageMagnitude.AddDataPoint(currentMagnitude, AudioSettings.dspTime);
            }

            _whooshIntensity = AudioMath.ScaleValue(
                Mathf.Clamp(_averageMagnitude.CurrentAverage, velocityRangeMin, velocityRangeMax),
                velocityRangeMin,
                velocityRangeMax,
                0f,
                1f);
        }

        /// <summary>
        /// Updates the displayed maximum velocity magnitude. Used strictly for monitoring values from the inspector.
        /// </summary>
        /// <param name="magnitude"></param>
        void UpdateMaximumReached(float magnitude)
        {
            if (magnitude > highestMagnitude)
            {
                highestMagnitude = magnitude;
            }
        }

        /// <summary>
        /// Updates whether we're currently in a valid velocity range for tracking whoosh intensity.
        /// </summary>
        /// <param name="magnitude"></param>
        void UpdateMovingState(float magnitude)
        {
            if (!_isTracking && magnitude > velocityTrackingThreshold)
            {
                _isTracking = true;
            }
            else if (_isTracking && magnitude <= velocityTrackingThreshold)
            {
                _isTracking = false;
            }
        }

        #endregion

        private void OnDestroy()
        {
            StopAllCoroutines();
        }
    }
}
