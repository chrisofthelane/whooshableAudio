using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WhooshableAudio
{
	[AddComponentMenu("WhooshableAudio/SmoothAudioFader")]
	public class SmoothAudioFader : MonoBehaviour
	{
		/// <summary>
        /// The initial value for the fader.
        /// </summary>
        [Tooltip("The initial value for the fader.")]
		[Range(0.0f, 1.0f)]
		public double startingValue;

        /// <summary>
        /// Time in seconds to move from the current value to a new higher target value.
        /// </summary>
        [Tooltip("Time in seconds to move from the current value to a new higher target value.")]
		[Range(0.0f, 5.0f)]
		public double smoothingTimeUp = 0.01f;

        /// <summary>
        /// Time in seconds to move from the current value to a new lower target value.
        /// </summary>
        [Tooltip("Time in seconds to move from the current value to a new lower target value.")]
        [Range(0.0f, 5.0f)]
        public double smoothingTimeDown = 0.01f;
        
        /// <summary>
        /// The current target volume to move to.
        /// </summary>
        [Tooltip("The current target volume to move to.")]
		[Range(0.0f, 1.0f)]
		public double volume = 1.0f;
        
		private double _targetValue = 0f;
		private double _currentValue = 0;
		
		/// <summary>
		/// The current smoothed fader volume.
		/// </summary>
		public double CurrentValue => _currentValue;

		private bool _isMoving;
		private double _stepIncrement;

		enum Direction { Positive, Negative };
		private Direction _direction;

		void Awake()
		{
			volume = startingValue;
			_currentValue = startingValue;
            _targetValue = startingValue;
		}
        
		// Update late after all other factors have updated their values in normal Update()
		void LateUpdate()
		{
			if (!volume.AlmostEqualTo(_targetValue))
			{
				SetupNewTargetMove(volume);	
			}
		}

		void SetupNewTargetMove(double newTarget)
		{
			_targetValue = newTarget;
			_direction = _targetValue < _currentValue ? Direction.Negative : Direction.Positive;

			double smoothingTimeInSamples = _direction == Direction.Negative
				? AudioSettings.outputSampleRate * smoothingTimeDown
				: AudioSettings.outputSampleRate * smoothingTimeUp;
			_stepIncrement = (_targetValue - _currentValue) / smoothingTimeInSamples;
			_isMoving = true;
		}

		void OnAudioFilterRead(float[] data, int channels)
		{
			//For efficiency, check if we'll reach our target this audio frame,
			//   so we only check for moving state changes in frames where that's possible.
			bool targetWillBeReachedThisFrame = false;
			if (_isMoving)
			{
				double endOfFrameValue = _currentValue + (_stepIncrement * (data.Length / channels)); 
				targetWillBeReachedThisFrame = _direction == Direction.Negative 
					? endOfFrameValue < _targetValue
					: endOfFrameValue > _targetValue;	
			}
			
			//Increment each sample by the current value then go to the next step
			for (int i = 0; i < data.Length; i += channels)
			{
				for (int j = 0; j < channels; ++j)
				{
					data[i + j] *= (float)_currentValue;
				}

				if (_isMoving)
				{
					_currentValue += _stepIncrement;
					
					//Only check moving state if we are likely to hit it this audio frame
					if (targetWillBeReachedThisFrame)
					{
						UpdateMovingState();
					}
				}
			}
		}

		// Make sure we haven't reached our target
		void UpdateMovingState()
		{
			switch (_direction)
			{
				case Direction.Negative:
					if (_currentValue <= _targetValue)
					{
						_currentValue = _targetValue;
						_isMoving = false;
					}
					break;
				case Direction.Positive:
					if (_currentValue >= _targetValue)
					{
						_currentValue = _targetValue;
						_isMoving = false;
					}
					break;
			}
		}
	}
}
