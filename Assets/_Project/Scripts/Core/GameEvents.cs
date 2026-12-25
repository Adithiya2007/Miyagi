using System;
using Miyagi.Blade;
using Miyagi.Combat;
using Miyagi.Ki;

namespace Miyagi.Core
{
    /// <summary>
    /// Lightweight event bus keeping Combat, Ki, Blade, Dialogue, and UI decoupled.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<string> OnStoryFlagChanged;
        public static event Action<SwordFighter, AttackDirection, float> OnAttackWindup;
        public static event Action<SwordFighter, SwordFighter, bool> OnParryTriggered;
        public static event Action<SwordFighter, SwordFighter, float> OnHitLanded;
        public static event Action<BladeState> OnBladeStateChanged;
        public static event Action<KiStateSnapshot> OnKiStateChanged;
        public static event Action<string, bool> OnDuelEnded;
        public static event Action<string> OnSystemNotice;

        public static void RaiseStoryFlagChanged(string flag) => OnStoryFlagChanged?.Invoke(flag);
        public static void RaiseAttackWindup(SwordFighter attacker, AttackDirection direction, float duration) => OnAttackWindup?.Invoke(attacker, direction, duration);
        public static void RaiseParryTriggered(SwordFighter defender, SwordFighter attacker, bool isPerfect) => OnParryTriggered?.Invoke(defender, attacker, isPerfect);
        public static void RaiseHitLanded(SwordFighter attacker, SwordFighter target, float damage) => OnHitLanded?.Invoke(attacker, target, damage);
        public static void RaiseBladeStateChanged(BladeState state) => OnBladeStateChanged?.Invoke(state);
        public static void RaiseKiStateChanged(KiStateSnapshot snapshot) => OnKiStateChanged?.Invoke(snapshot);
        public static void RaiseDuelEnded(string encounterId, bool playerWon) => OnDuelEnded?.Invoke(encounterId, playerWon);
        public static void RaiseSystemNotice(string message) => OnSystemNotice?.Invoke(message);
    }
}
