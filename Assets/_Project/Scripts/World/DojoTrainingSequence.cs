using Miyagi.Combat;
using Miyagi.Core;
using UnityEngine;

namespace Miyagi.World
{
    public enum TrainingStep
    {
        Inactive = 0,
        GuardOrParry = 1,
        PresenceSenseRead = 2,
        LandPrecisionStrikes = 3,
        Complete = 4
    }

    /// <summary>
    /// Short interactive Dojo training sequence following Airi's canonical first duel.
    /// Teaches the three core pillars of Story v5.0:
    /// 1) Patience & defense (block/parry)
    /// 2) Reading intent with Presence Sensing [Q]
    /// 3) Disciplined strikes [J / K]
    /// </summary>
    public class DojoTrainingSequence : MonoBehaviour
    {
        [SerializeField] private int requiredDefenses = 2;
        [SerializeField] private int requiredSensedReads = 1;
        [SerializeField] private int requiredHits = 2;
        [SerializeField] private int completionInsightReward = 60;

        private SwordFighter _player;
        private StoryState _storyState;
        private TrainingStep _step = TrainingStep.Inactive;
        private int _progress;

        public TrainingStep CurrentStep => _step;
        public bool IsActive => _step != TrainingStep.Inactive && _step != TrainingStep.Complete;

        public string CurrentObjectiveText
        {
            get
            {
                return _step switch
                {
                    TrainingStep.GuardOrParry => $"Lesson 1/3: Guard or Parry Airi [L / Shift] ({_progress}/{requiredDefenses})",
                    TrainingStep.PresenceSenseRead => $"Lesson 2/3: Activate Presence Sensing [Q] & read an attack ({_progress}/{requiredSensedReads})",
                    TrainingStep.LandPrecisionStrikes => $"Lesson 3/3: Land disciplined strikes [J / K] ({_progress}/{requiredHits})",
                    _ => string.Empty
                };
            }
        }

        private void OnEnable()
        {
            GameEvents.OnParryTriggered += HandleParry;
            GameEvents.OnAttackWindup += HandleAttackWindup;
            GameEvents.OnHitLanded += HandleHit;
        }

        private void OnDisable()
        {
            GameEvents.OnParryTriggered -= HandleParry;
            GameEvents.OnAttackWindup -= HandleAttackWindup;
            GameEvents.OnHitLanded -= HandleHit;
        }

        public void BeginTraining(SwordFighter player, StoryState storyState)
        {
            _player = player;
            _storyState = storyState;

            if (_storyState != null && _storyState.HasFlag("dojo_training_complete"))
            {
                _step = TrainingStep.Complete;
                return;
            }

            _step = TrainingStep.GuardOrParry;
            _progress = 0;
            _storyState?.SetFlag("dojo_training_started");
            GameEvents.RaiseSystemNotice("TRAINING STARTED — Lesson 1: Guard or Parry [L / Shift]");
        }

        private void HandleParry(SwordFighter defender, SwordFighter attacker, bool isPerfect)
        {
            if (_step != TrainingStep.GuardOrParry || defender != _player) return;
            _progress++;
            if (_progress >= requiredDefenses)
            {
                _step = TrainingStep.PresenceSenseRead;
                _progress = 0;
                GameEvents.RaiseSystemNotice("Lesson 2: Press [Q] Presence Sensing & read Airi's strike!");
            }
        }

        private void HandleAttackWindup(SwordFighter attacker, AttackDirection direction, float duration)
        {
            if (_step != TrainingStep.PresenceSenseRead || _player == null || attacker == _player) return;
            if (_player.Ki == null || !_player.Ki.PresenceSensingActive) return;

            _progress++;
            if (_progress >= requiredSensedReads)
            {
                _step = TrainingStep.LandPrecisionStrikes;
                _progress = 0;
                GameEvents.RaiseSystemNotice("Lesson 3: Strike with discipline [J / K]!");
            }
        }

        private void HandleHit(SwordFighter attacker, SwordFighter target, float damage)
        {
            if (_step != TrainingStep.LandPrecisionStrikes || attacker != _player) return;
            _progress++;
            if (_progress >= requiredHits)
            {
                CompleteTraining();
            }
        }

        private void CompleteTraining()
        {
            _step = TrainingStep.Complete;
            if (_storyState != null)
            {
                _storyState.SetFlag("dojo_training_complete");
                _storyState.oneSwordStyleLevel = Mathf.Max(_storyState.oneSwordStyleLevel, 2);
                _storyState.combatInsight += completionInsightReward;
                SaveSystem.Save(_storyState);
            }

            GameEvents.RaiseSystemNotice($"DOJO SLICE COMPLETE! One Sword Style Lv.2 (+{completionInsightReward} Insight)");
        }
    }
}
