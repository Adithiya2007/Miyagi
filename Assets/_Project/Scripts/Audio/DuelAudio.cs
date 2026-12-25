using Miyagi.Blade;
using Miyagi.Combat;
using Miyagi.Core;
using UnityEngine;

namespace Miyagi.Audio
{
    /// <summary>
    /// Decoupled audio hub for sword foley, parries, footsteps, blade break, and dojo ambience.
    /// Drop WAV clips in the Inspector whenever ready — safely no-ops when clips aren't assigned yet.
    /// </summary>
    public class DuelAudio : MonoBehaviour
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource ambienceSource;

        [Header("Placeholder Clips (Optional Until Art/Audio Pass)")]
        [SerializeField] private AudioClip dojoAmbience;
        [SerializeField] private AudioClip swingWhoosh;
        [SerializeField] private AudioClip swordHit;
        [SerializeField] private AudioClip blockClang;
        [SerializeField] private AudioClip perfectParry;
        [SerializeField] private AudioClip bladeBreak;
        [SerializeField] private AudioClip[] footsteps;

        private void Awake()
        {
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
            if (ambienceSource != null && dojoAmbience != null)
            {
                ambienceSource.clip = dojoAmbience;
                ambienceSource.loop = true;
                ambienceSource.Play();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnAttackWindup += HandleWindup;
            GameEvents.OnParryTriggered += HandleParry;
            GameEvents.OnHitLanded += HandleHit;
            GameEvents.OnBladeStateChanged += HandleBladeState;
        }

        private void OnDisable()
        {
            GameEvents.OnAttackWindup -= HandleWindup;
            GameEvents.OnParryTriggered -= HandleParry;
            GameEvents.OnHitLanded -= HandleHit;
            GameEvents.OnBladeStateChanged -= HandleBladeState;
        }

        public void PlayFootstep()
        {
            if (footsteps == null || footsteps.Length == 0 || sfxSource == null) return;
            AudioClip clip = footsteps[Random.Range(0, footsteps.Length)];
            PlayOneShot(clip, 0.45f, Random.Range(0.92f, 1.08f));
        }

        private void HandleWindup(SwordFighter attacker, AttackDirection dir, float duration) => PlayOneShot(swingWhoosh, 0.55f, Random.Range(0.95f, 1.08f));

        private void HandleHit(SwordFighter attacker, SwordFighter target, float damage) => PlayOneShot(swordHit, 0.8f, Random.Range(0.94f, 1.06f));

        private void HandleParry(SwordFighter defender, SwordFighter attacker, bool isPerfect)
        {
            PlayOneShot(isPerfect ? perfectParry : blockClang, isPerfect ? 0.95f : 0.7f, isPerfect ? 1.05f : 0.95f);
        }

        private void HandleBladeState(BladeState state)
        {
            if (state == BladeState.Broken) PlayOneShot(bladeBreak, 1f, 1f);
        }

        private void PlayOneShot(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
