using Miyagi.AI;
using Miyagi.Combat;
using Miyagi.Core;
using Miyagi.Dialogue;
using Miyagi.Interaction;
using Miyagi.Player;
using Miyagi.UI;
using UnityEngine;

namespace Miyagi.World
{
    /// <summary>
    /// Orchestrates duels in Genzan's Dojo and beyond.
    /// Supports explore-before-duel (walk up to Master Genzan and press F),
    /// canonical Airi first-duel victory with real performance tiers,
    /// and Story v5.0 core rule: Defeat Is Part of Growth.
    /// </summary>
    public class DuelManager : MonoBehaviour
    {
        [Header("Scene Fighters")]
        [SerializeField] private SwordFighter playerFighter;
        [SerializeField] private SwordFighter opponentFighter;
        [SerializeField] private DialogueRunner dialogueRunner;
        [SerializeField] private DuelHUD duelHud;
        [SerializeField] private InteractableNPC introNpc;
        [SerializeField] private DojoTrainingSequence trainingSequence;

        [Header("Current Encounter Config")]
        [SerializeField] private string encounterId = "dojo_airi_first";
        [SerializeField] private string dialogueRelativePath = "dialogue/dojo_first_duel.json";
        [SerializeField] private int insightOnLose = 30;
        [SerializeField] private int insightOnWin = 60;
        [SerializeField] private bool allowBladeBreak;
        [SerializeField] private bool isFinalRyukenDuel;
        [SerializeField] private bool enforceCanonicalLoss;
        [Range(0.05f, 0.5f)] [SerializeField] private float canonicalCounterThreshold = 0.25f;
        [SerializeField] private bool unlockKiForGreyboxTesting = true;

        private StoryState _storyState;
        private PlayerController _playerController;
        private PlayerInteractor _playerInteractor;
        private DuelistBrain _opponentBrain;
        private EncounterDialogueFile _dialogueData;
        private readonly DuelPerformanceTracker _performance = new DuelPerformanceTracker();
        private bool _duelActive;
        private bool _introTriggered;

        public StoryState CurrentStoryState => _storyState;
        public DuelPerformanceTracker Performance => _performance;

        private void OnEnable()
        {
            GameEvents.OnHitLanded += HandleHitLanded;
            GameEvents.OnParryTriggered += HandleParryTriggered;
        }

        private void OnDisable()
        {
            GameEvents.OnHitLanded -= HandleHitLanded;
            GameEvents.OnParryTriggered -= HandleParryTriggered;
            if (introNpc != null) introNpc.OnInteracted -= HandleIntroNpcInteracted;
        }

        private void Start()
        {
            _storyState = SaveSystem.LoadOrCreate();

            if (dialogueRunner != null)
            {
                dialogueRunner.Initialize(_storyState);
                _dialogueData = dialogueRunner.LoadDialogue(dialogueRelativePath);
            }

            if (playerFighter != null)
            {
                _playerController = playerFighter.GetComponent<PlayerController>();
                _playerInteractor = playerFighter.GetComponent<PlayerInteractor>();
                if (playerFighter.Blade != null) playerFighter.Blade.ConfigureEncounterBreakRule(allowBladeBreak);
                if (playerFighter.Ki != null)
                {
                    if (unlockKiForGreyboxTesting && _storyState.presenceSensing == MasteryTier.Locked)
                    {
                        _storyState.presenceSensing = MasteryTier.Advanced;
                        _storyState.soulInfusion = MasteryTier.Basic;
                        _storyState.zeroPresence = MasteryTier.Basic;
                    }
                    playerFighter.Ki.SyncFromStoryState(_storyState);
                }
            }

            if (opponentFighter != null)
            {
                _opponentBrain = opponentFighter.GetComponent<DuelistBrain>();
                if (_opponentBrain != null && playerFighter != null) _opponentBrain.SetTarget(playerFighter);
                if (_playerController != null) _playerController.SetLockOnTarget(opponentFighter.transform);
            }

            if (duelHud != null)
            {
                duelHud.Bind(playerFighter, opponentFighter, dialogueRunner, _storyState, trainingSequence);
            }

            if (introNpc != null)
            {
                // 15-20 min slice mode: Kaito explores the dojo first, then presses [F] to challenge Genzan.
                introNpc.OnInteracted += HandleIntroNpcInteracted;
                if (_playerController != null)
                {
                    _playerController.SetLockOnEnabled(false);
                    _playerController.SetInputBlocked(false);
                }
                if (_opponentBrain != null) _opponentBrain.SetPaused(true);
                if (_playerInteractor != null) _playerInteractor.SetInteractionEnabled(true);
                GameEvents.RaiseSystemNotice($"Explore the dojo — approach {introNpc.NpcName} and press [F]");
            }
            else
            {
                BeginEncounterIntro();
            }
        }

        private void HandleIntroNpcInteracted(InteractableNPC npc, GameObject interactor)
        {
            if (_introTriggered) return;
            _introTriggered = true;
            npc.SetInteractable(false);
            if (_playerInteractor != null) _playerInteractor.SetInteractionEnabled(false);
            BeginEncounterIntro();
        }

        private void BeginEncounterIntro()
        {
            _introTriggered = true;
            SetCombatControlsActive(false);

            if (dialogueRunner != null && _dialogueData != null && _dialogueData.preDuelLines.Count > 0)
            {
                dialogueRunner.PlayLines(_dialogueData.preDuelLines, StartDuel);
            }
            else
            {
                StartDuel();
            }
        }

        private void StartDuel()
        {
            _duelActive = true;
            _performance.Begin();
            if (_playerController != null) _playerController.SetLockOnEnabled(true);
            SetCombatControlsActive(true);
            GameEvents.RaiseSystemNotice("DUEL START");
        }

        private void HandleHitLanded(SwordFighter attacker, SwordFighter target, float damage)
        {
            if (!_duelActive || attacker == null) return;
            if (attacker == playerFighter)
            {
                _performance.RecordPlayerHit();
            }
        }

        private void HandleParryTriggered(SwordFighter defender, SwordFighter attacker, bool isPerfect)
        {
            if (!_duelActive || defender == null) return;
            if (defender == playerFighter)
            {
                _performance.RecordPlayerDefense(isPerfect);
            }
        }

        private void Update()
        {
            if (!_duelActive || playerFighter == null || opponentFighter == null) return;

            _performance.Tick(Time.deltaTime);

            // First-duel story rule: Airi must win canonically, while respecting strong player performance.
            bool trainingActive = trainingSequence != null && trainingSequence.IsActive;
            if (!trainingActive && enforceCanonicalLoss && opponentFighter.CurrentHealth <= opponentFighter.MaxHealth * canonicalCounterThreshold)
            {
                GameEvents.RaiseSystemNotice($"{opponentFighter.Data.displayName} reads your rhythm and disarms you!");
                playerFighter.Disarm();
                EndDuel(false);
                return;
            }

            if (opponentFighter.IsDefeated)
            {
                EndDuel(true);
            }
            else if (playerFighter.IsDefeated || (allowBladeBreak && playerFighter.Blade != null && playerFighter.Blade.IsBroken))
            {
                EndDuel(false);
            }
        }

        private void EndDuel(bool playerWon)
        {
            _duelActive = false;
            _performance.Stop();
            SetCombatControlsActive(false);

            int bonusInsight = 0;
            if (!playerWon && enforceCanonicalLoss)
            {
                FirstDuelPerformanceTier tier = _performance.EvaluateFirstDuel();
                bonusInsight = _performance.GetBonusInsight(tier);
                _storyState.SetFlag(tier switch
                {
                    FirstDuelPerformanceTier.PressedAiri => "first_duel_pressed_airi",
                    FirstDuelPerformanceTier.HeldGround => "first_duel_held_ground",
                    _ => "first_duel_overwhelmed"
                });
            }

            int insight = (playerWon ? insightOnWin : insightOnLose) + bonusInsight;
            _storyState.RecordDuelResult(encounterId, playerWon, insight);

            if (allowBladeBreak && playerFighter.Blade != null && playerFighter.Blade.IsBroken)
            {
                _storyState.SetFlag("sword_broken");
            }

            if (isFinalRyukenDuel)
            {
                if (playerWon && _storyState.IsReadyForRyukenEndingA())
                {
                    _storyState.SetFlag("defeated_ryuken");
                    GameEvents.RaiseSystemNotice("ENDING A: The Greatest Swordsman");
                }
                else
                {
                    _storyState.SetFlag("lost_to_ryuken_final");
                    GameEvents.RaiseSystemNotice("ENDING B: The Unfinished Dream");
                }
            }

            SaveSystem.Save(_storyState);
            GameEvents.RaiseDuelEnded(encounterId, playerWon);

            if (dialogueRunner != null && _dialogueData != null)
            {
                var lines = playerWon ? _dialogueData.onWinLines : _dialogueData.onLoseLines;
                dialogueRunner.PlayLines(lines, () =>
                {
                    if (!playerWon && enforceCanonicalLoss && trainingSequence != null && !_storyState.HasFlag("dojo_training_complete"))
                    {
                        playerFighter.ResetForDuel();
                        opponentFighter.ResetForDuel();
                        trainingSequence.BeginTraining(playerFighter, _storyState);
                        StartDuel();
                    }
                    else
                    {
                        GameEvents.RaiseSystemNotice(playerWon
                            ? $"Victory (+{insight} Insight)"
                            : $"Defeat is part of growth (+{insight} Insight) — press R to rematch");
                    }
                });
            }
        }

        private void LateUpdate()
        {
            if (!_duelActive && _introTriggered && (dialogueRunner == null || !dialogueRunner.IsPlaying) && MiyagiInput.RematchPressed())
            {
                playerFighter.ResetForDuel();
                opponentFighter.ResetForDuel();
                StartDuel();
            }
        }

        private void SetCombatControlsActive(bool active)
        {
            if (_playerController != null) _playerController.SetInputBlocked(!active);
            if (_opponentBrain != null) _opponentBrain.SetPaused(!active);
        }
    }
}
