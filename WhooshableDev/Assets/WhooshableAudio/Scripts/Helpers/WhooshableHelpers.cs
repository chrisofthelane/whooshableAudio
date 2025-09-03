using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.PlayerLoop;

namespace WhooshableAudio
{
	public static class DoubleExtension 
	{
		/// <summary>
		/// Evaluate if a double is nearly equal, given a specific precision qualification.
		/// </summary>
		/// <param name="value1"></param>
		/// <param name="value2"></param>
		/// <param name="precision"></param>
		/// <returns></returns>
		public static bool AlmostEqualTo(this double value1, double value2, double precision = 0.00001)
		{
			return Math.Abs(value1 - value2) < precision; 
		}
	}
	
	/// <summary>
	/// Enum for how to progress through a collection of sounds.
	/// </summary>
	public enum ClipSelectionMode
	{
		Linear,
		Random,
		RandomNoRepeats
	}
	
	/// <summary>
	/// Timed Window supports collecting data within a given length of time, and providing the average of currently valid data. 
	/// </summary>
	[System.Serializable]
	public class CLMathTimedWindow
	{
		/// <summary>
		/// Custom Struct used to store data with a timestamp
		/// </summary>
		struct dataPoint
		{
			public double expirationTime;
			public float value;
		}
		
		//How long data is valid for, in seconds
		private float _windowInSeconds;
		/// <summary>
		/// How long data is valid for, in seconds
		/// </summary>
		public float WindowInSeconds
		{
			get => _windowInSeconds;
			set => UpdateExpirationTimes(value);
		}

		//Collection of all the recorded data.
		//We'll keep and move cursors within this set to mark valid unexpired data.
		private dataPoint[] _data;
		
		//The index in the data array where valid data starts 
		private int _dataStartCursor;
		//The first index in the data array after valid data ends. This is also where new data will be written.
		private int _dataEndCursor;

		//The current average of the valid data values in the data collection. 
		private float _currentAverage;
		/// <summary>
		/// The current average of the valid data values in the data collection.
		/// </summary>
		public float CurrentAverage
		{
			get
			{
				if (_dataIsDirty)
				{
					CalculateAverage();
				}
				return _currentAverage;
			}
		}

		//When new data comes in we mark the collection dirty so we know to recalculate the averages.
		private bool _dataIsDirty = true;
		private double _mostRecentTimestamp; 

		//Constructor to setup an instance of CLMathTimedWindow
		public CLMathTimedWindow(float windowTime)
		{
			//Simple Max to make sure we're not a negative number.
			_windowInSeconds = Mathf.Max(windowTime,0f);
			Init();
		}

		/// <summary>
		/// Initialize the data tracker with empty data and resetting cursors.
		/// </summary>
		public void Init()
		{
			_dataStartCursor = 0;
			_dataEndCursor = 0;
			_currentAverage = 0;
			_dataIsDirty = false;
			_data = new dataPoint[256];
		}
		
		/// <summary>
		/// Update the timestamp to check if any recorded data has expired 
		/// </summary>
		/// <param name="currentTimestamp">The latest timestamp from the engine or AudioSettings.dspTime</param>
		public void Update(double currentTimestamp)
		{
			_mostRecentTimestamp = currentTimestamp;
			UpdateValidDataRange();	
		}

		private void UpdateValidDataRange()
		{
			int firstValidDataPoint = -1;
			
			for (int i = _dataStartCursor; i != _dataEndCursor; IncrementCursor(ref i))
			{
				if (_data[i].expirationTime > _mostRecentTimestamp)
				{
					firstValidDataPoint = i;
					break;
				}
			}

			//Our first valid data point has moved, so mark the data dirty.
			if (firstValidDataPoint != _dataStartCursor)
			{
				_dataIsDirty = true;
			}
			
			//If no valid data found, set the start to the end, otherwise start at the first valid data
			_dataStartCursor = firstValidDataPoint == -1 ? _dataEndCursor : firstValidDataPoint;
		}

		/// <summary>
		/// Add a new data point to the recorded data
		/// </summary>
		/// <param name="value">The float value to add to the data collection</param>
		/// <param name="timestamp">The timestamp at the time of this data, likely from AudioSettings.dspTime</param>
		public void AddDataPoint(float value, double timestamp)
		{
			_mostRecentTimestamp = timestamp;
			
			//First prune out any expired data
			UpdateValidDataRange();
			
			//Check if we have a full array of still-valid data
			if (_data[_dataEndCursor].expirationTime > timestamp)
			{
				//We are about to overwrite valid data, so we should expand our array first
				ExpandDataArray();
			}
			
			//Add the new data entry at the current cursor point
			_data[_dataEndCursor].value = value;
			_data[_dataEndCursor].expirationTime = timestamp + _windowInSeconds;
			
			//Advance the cursor
			IncrementCursor(ref _dataEndCursor);

			//Mark the data dirty
			_dataIsDirty = true;
		}

		private void CalculateAverage()
		{
			float sum = 0f;
			int numDataPoints = 0;
			for (int i = _dataStartCursor; i != _dataEndCursor; IncrementCursor(ref i))
			{
				sum += _data[i].value;
				numDataPoints++;
			}

			//If there's no data, then avg is zero, otherwise calculate a new avg
			_currentAverage = numDataPoints == 0 ? 0 : sum / numDataPoints;

			//We've updated, so data is no longer dirty.
			_dataIsDirty = false;
		}
		
		private void ExpandDataArray()
		{
			//Double the array size in the new one
			var newArray = new dataPoint[_data.Length * 2];

			//Copy the current valid data range of the old data into the new array
			//Note: Because we're using a circular buffer we can't just copy with an index range
			int newArrayCursor = 0;
			for (int i = _dataStartCursor; i != _dataEndCursor; IncrementCursor(ref i), IncrementCursor(ref newArrayCursor))
			{
				newArray[newArrayCursor] = _data[i];
			}

			//Reset start and end cursors to the new array's positions
			_dataStartCursor = 0;
			_dataEndCursor = newArrayCursor;

			//Replace the main data with the new array
			_data = newArray;
		}

		private void UpdateExpirationTimes(float newTimeWindow)
		{
			//Note: it would be more complete to re-evaluate the entire data array, but that's expensive for little practical benefit.
			//   so for now we just re-evalute the currently valid data.
			
			//Remove the previous time window expiration offsets, then add the new ones.
			for (int i = _dataStartCursor; i != _dataEndCursor; IncrementCursor(ref i))
			{
				_data[i].expirationTime -= _windowInSeconds;
				_data[i].expirationTime += newTimeWindow;
			}
			
			_windowInSeconds = newTimeWindow;
			UpdateValidDataRange();
		}
		
		private void IncrementCursor(ref int cursor)
		{
			cursor++;
			if (cursor >= _data.Length)
			{
				cursor = 0;
			}
		}
	}

	public static class AudioMath
	{
		/// <summary>
		/// Convert a linear 0.0 to 1.0 volume to a -144.0dB to 0dB decibel value.
		/// </summary>
		/// <returns>Decibel volume value (generally between -144.0dB and 0.0dB).</returns>
		/// <param name="linear">The linear value to convert to decibels.</param>
		public static float LinearToDecibel(float linear)
		{
			float dB;
			if (linear > 0)
				dB = 20.0f * Mathf.Log10(linear);
			else
				dB = -144.0f;

			return dB;
		}
		/// <summary>
		/// Convert a decibel -144.0dB to 0dB volume to a 0.0 to 1.0 linear value.
		/// </summary>
		/// <returns>Linear value (generally between 0.0 and 1.0).</returns>
		/// <param name="dB">The decibel value to convert to linear.</param>
		public static float DecibelToLinear(float dB)
		{
			float linear = Mathf.Pow(10.0f, 0.05f * dB);
			return linear;
		}
		
		/// <summary>
		/// Scales the a value between known input and output ranges.
		/// </summary>
		/// <returns>The scaled value.</returns>
		/// <param name="inValue">The value to scale.</param>
		/// <param name="inMin">The minimum expected value of the input value.</param>
		/// <param name="inMax">The max expected value of the input value.</param>
		/// <param name="outMin">The maximum output value to scale to.</param>
		/// <param name="outMax">The minimum output value to scale to.</param>
		public static float ScaleValue(float inValue, float inMin, float inMax, float outMin, float outMax)
		{
			return (((outMax - outMin) * (inValue - inMin)) / (inMax - inMin)) + outMin;
		}

		/// <summary>
		/// Scales the a value between known input and output ranges, with a power value for an exponential curve.
		/// </summary>
		/// <returns>The scaled, curved value.</returns>
		/// <param name="inValue">The value to scale.</param>
		/// <param name="inMin">The minimum expected value of the input value.</param>
		/// <param name="inMax">The max expected value of the input value.</param>
		/// <param name="outMin">The maximum output value to scale to.</param>
		/// <param name="outMax">The minimum output value to scale to.</param>
		/// <param name="power">The power of an exponential curve to apply.</param>
		public static float ScaleValue(float inValue, float inMin, float inMax, float outMin, float outMax, float power)
		{
			float linearValue = ScaleValue(inValue, inMin, inMax, outMin, outMax);
			float curvedValue = Mathf.Pow(linearValue, power);
			return ScaleValue(curvedValue, Mathf.Pow(outMin, power), Mathf.Pow(outMax, power), outMin, outMax);
		}
	}
	
}
