using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace RhythmGame
{
    public class NoteTrack : MonoBehaviour
    {
        public KeyCode keyCode;
        public Sprite trackSprite;
        public Sprite highlightSprite;
        public SpriteRenderer trackRenderer;
        public LineRenderer lineRenderer;
        public List<FallingNote> activeNotes = new List<FallingNote>();
        public FallingNote currentHoldNote;
        public int trackIndex;
    
        public void AddNote(FallingNote note, NoteData noteData)
        {
            if (note == null || noteData == null) return;
            activeNotes.Add(note);
            float targetY = transform.position.y;
            note.Initialize(noteData, noteData.time, targetY);
            Vector3 p = note.transform.position;
            note.transform.position = new Vector3(transform.position.x, p.y, p.z);
        }

        private FallingNote FindBottomMostNote()
        {
            FallingNote best = null;
            float minY = float.MaxValue;
            foreach (var n in activeNotes)
            {
                if (n == null) continue;
                if (n.transform.position.y < minY) { minY = n.transform.position.y; best = n; }
            }
            return best;
        }

        private FallingNote GetHoldNoteAtJudgmentLine()
        {
            foreach (var n in activeNotes)
            {
                if (n != null && n.data != null && n.data.type == NoteType.Hold)
                    return n;
            }
            return currentHoldNote;
        }

        private int GetTrackIndex()
        {
            if (trackIndex >= 0) return trackIndex;
            return Mathf.Clamp(Mathf.RoundToInt(transform.position.x + 2f), 0, 3);
        }

        private void OnKeyDown()
        {
            if (trackRenderer != null && highlightSprite != null)
                trackRenderer.sprite = highlightSprite;
            var holdNote = GetHoldNoteAtJudgmentLine();
            if (holdNote != null)
            {
                currentHoldNote = holdNote;
                holdNote.OnHoldStart();
                return;
            }
            var target = FindBottomMostNote();
            if (target != null) target.OnClick();
        }

        public void RemoveNote(FallingNote note)
        {
            if (note != null && activeNotes.Contains(note))
                activeNotes.Remove(note);
        }

        public void RefreshLine()
        {
            if (lineRenderer != null)
            {
                lineRenderer.SetPosition(0, transform.position);
                lineRenderer.SetPosition(1, transform.position + Vector3.up * 13f);
            }
            if (trackRenderer == null) trackRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            trackIndex = GetTrackIndex();
            RefreshLine();
        }

        private bool virtualHeld;

        private void Update()
        {
            if (GameAPP.theGameStatus != 0) return;
            var manager = RhythmGameManager.Instance;
            if (manager != null && manager.isPlaying) return;
            activeNotes.RemoveAll(n => n == null);
            bool down = keyCode != KeyCode.None && GameAPP.GetKeyDown(keyCode);
            bool heldNow = keyCode != KeyCode.None && GameAPP.GetKey(keyCode);
            if (down)
            {
                virtualHeld = true;
                OnKeyDown();
            }
            else if (virtualHeld && (!heldNow || Input.GetKeyUp(keyCode)))
            {
                virtualHeld = false;
                if (trackRenderer != null && trackSprite != null)
                    trackRenderer.sprite = trackSprite;
            }
        }
}
}
