using System;
using Miyagi.Core;
using UnityEngine;

namespace Miyagi.Combat
{
    public enum FirstDuelPerformanceTier
    {
        Overwhelmed = 0,
        HeldGround = 1,
        PressedAiri = 2
    }

    /// <summary>
    /// Tracks real player performance during a duel (hits landed, perfect parries, blocks, survival time).
    /// Enables Airi's canonical first-duel victory to feel genuinely earned and reactive
    /// rather than a disguised cutscene.
    /// </summary>
    [Serializable]
    public class DuelPerformanceTracker
    {
        public int hitsLanded;
        public int perfectParries;
        public int blocks;
        public float elapsedSeconds;
        private bool _tracking;

        public void Begin()
        {
            hitsLanded = 0;
            perfectParries = 0;
            blocks = 0;
            elapsedSeconds = 0f;
            _tracking = true;
        }

        public void Stop() => _tracking = false;

        public void Tick(float deltaTime)
        {
            if (_tracking) elapsedSeconds += deltaTime;
        }

        public void RecordPlayerHit()
        {
            if (_tracking) hitsLanded++;
        }

        public void RecordPlayerDefense(bool isPerfectParry)
        {
            if (!_tracking) return;
            if (isPerfectParry) perfectParries++;
            else blocks++;
        }

        public FirstDuelPerformanceTier EvaluateFirstDuel()
        {
            int score = hitsLanded * 15 + perfectParries * 25 + blocks * 5 + Mathf.FloorToInt(elapsedSeconds * 0.8f);
            if (score >= 85 || perfectParries >= 2 || hitsLanded >= 4)
            {
                return FirstDuelPerformanceTier.PressedAiri;
            }

            if (score >= 35 || hitsLanded >= 2 || elapsedSeconds >= 18f)
            {
                return FirstDuelPerformanceTier.HeldGround;
            }

            return FirstDuelPerformanceTier.Overwhelmed;
        }

        public int GetBonusInsight(FirstDuelPerformanceTier tier)
        {
            return tier switch
            {
                FirstDuelPerformanceTier.PressedAiri => 25,
                FirstDuelPerformanceTier.HeldGround => 10,
                _ => 0
            };
        }
    }
}
