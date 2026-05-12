using System;
using System.Collections.Generic;
using UnityEngine;

namespace PinFootball.Runtime.Replay
{
    [Serializable]
    public class ReplayFrame
    {
        public float timestamp;
        public Vector2 coinPosition;
        public float coinRotation;
        // Add nail positions if they move
    }

    public class ReplayRecorder : MonoBehaviour
    {
        public static ReplayRecorder Instance { get; private set; }

        private List<ReplayFrame> _currentRecording = new List<ReplayFrame>();
        private bool _isRecording;
        private float _recordStartTime;

        public Transform coinTransform;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void StartRecording()
        {
            _currentRecording.Clear();
            _isRecording = true;
            _recordStartTime = Time.time;
            Debug.Log("Replay recording started.");
        }

        public void StartRecording(Transform trackedCoin)
        {
            coinTransform = trackedCoin;
            StartRecording();
        }

        public void StopRecording()
        {
            _isRecording = false;
            Debug.Log($"Replay recording stopped. Frames: {_currentRecording.Count}");
        }

        private void FixedUpdate()
        {
            if (_isRecording && coinTransform != null)
            {
                _currentRecording.Add(new ReplayFrame
                {
                    timestamp = Time.time - _recordStartTime,
                    coinPosition = coinTransform.position,
                    coinRotation = coinTransform.eulerAngles.z
                });
            }
        }

        public List<ReplayFrame> GetLastReplay() => _currentRecording;

        public void PlayHighlight()
        {
            if (_currentRecording.Count == 0) return;
            
            Debug.Log("Playing back highlight...");
            // Implementation for playback would involve a ReplayPlayer component
        }
    }
}
