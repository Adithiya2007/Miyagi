using System;
using System.Collections.Generic;
using System.IO;
using Miyagi.Core;
using UnityEngine;

namespace Miyagi.Dialogue
{
    /// <summary>
    /// Loads editable dialogue JSON files from StreamingAssets/Story/
    /// and steps through lines filtered by StoryState flags.
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        private readonly Queue<DialogueLine> _queue = new Queue<DialogueLine>();
        private Action _onCompleteCallback;
        private StoryState _storyState;

        public bool IsPlaying => CurrentLine != null;
        public DialogueLine CurrentLine { get; private set; }

        public void Initialize(StoryState state)
        {
            _storyState = state;
        }

        public EncounterDialogueFile LoadDialogue(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;
            string fullPath = Path.Combine(Application.streamingAssetsPath, "Story", relativePath);
            if (!File.Exists(fullPath))
            {
                Debug.LogWarning($"[DialogueRunner] Missing dialogue file: {fullPath}");
                return null;
            }

            string json = File.ReadAllText(fullPath);
            return JsonUtility.FromJson<EncounterDialogueFile>(json);
        }

        public void PlayLines(List<DialogueLine> lines, Action onComplete = null)
        {
            _queue.Clear();
            _onCompleteCallback = onComplete;

            if (lines != null)
            {
                foreach (DialogueLine line in lines)
                {
                    if (_storyState == null || _storyState.HasFlag(line.requiredFlag))
                    {
                        _queue.Enqueue(line);
                    }
                }
            }

            Advance();
        }

        public void Advance()
        {
            if (_queue.Count == 0)
            {
                CurrentLine = null;
                Action done = _onCompleteCallback;
                _onCompleteCallback = null;
                done?.Invoke();
                return;
            }

            CurrentLine = _queue.Dequeue();
            if (_storyState != null && !string.IsNullOrEmpty(CurrentLine.setFlag))
            {
                _storyState.SetFlag(CurrentLine.setFlag);
            }
        }

        private void Update()
        {
            if (!IsPlaying) return;
            if (MiyagiInput.DialogueAdvancePressed())
            {
                Advance();
            }
        }
    }
}
