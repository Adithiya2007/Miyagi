using Miyagi.Combat;
using Miyagi.Core;
using Miyagi.Dialogue;
using Miyagi.Interaction;
using Miyagi.World;
using UnityEngine;

namespace Miyagi.UI
{
    /// <summary>
    /// Resolution-scaled minimal HUD for the Unity greybox vertical slice.
    /// Scales cleanly to a 1280x720 virtual canvas so nothing clips or overlaps
    /// regardless of Game View panel size. Swap cleanly with uGUI/UI Toolkit later.
    /// </summary>
    public class DuelHUD : MonoBehaviour
    {
        private const float RefWidth = 1280f;
        private const float RefHeight = 720f;

        private SwordFighter _player;
        private SwordFighter _opponent;
        private DialogueRunner _dialogue;
        private StoryState _storyState;
        private PlayerInteractor _interactor;
        private DojoTrainingSequence _training;

        private string _notice = "";
        private float _noticeTimer;
        private string _telegraphText = "";
        private float _telegraphTimer;

        private GUIStyle _titleStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _centerBoldStyle;
        private GUIStyle _dialogueTextStyle;
        private Texture2D _whiteTex;

        public void Bind(SwordFighter player, SwordFighter opponent, DialogueRunner dialogue, StoryState storyState, DojoTrainingSequence training = null)
        {
            _player = player;
            _opponent = opponent;
            _dialogue = dialogue;
            _storyState = storyState;
            _training = training;
            _interactor = player != null ? player.GetComponent<PlayerInteractor>() : null;
        }

        private void OnEnable()
        {
            GameEvents.OnSystemNotice += ShowNotice;
            GameEvents.OnAttackWindup += OnAttackWindup;
        }

        private void OnDisable()
        {
            GameEvents.OnSystemNotice -= ShowNotice;
            GameEvents.OnAttackWindup -= OnAttackWindup;
        }

        private void ShowNotice(string msg)
        {
            _notice = msg;
            _noticeTimer = 2.6f;
        }

        private void OnAttackWindup(SwordFighter attacker, AttackDirection dir, float duration)
        {
            if (_player == null || attacker == null || attacker == _player) return;
            if (_player.Ki == null || !_player.Ki.PresenceSensingActive) return;

            _telegraphText = _player.Ki.PresenceTier == MasteryTier.Advanced
                ? $"SENSE: INCOMING {dir.ToString().ToUpper()}!"
                : "SENSE: ATTACK INCOMING!";

            _telegraphTimer = Mathf.Max(0.45f, duration);
        }

        private void Update()
        {
            if (_noticeTimer > 0f) _noticeTimer -= Time.deltaTime;
            if (_telegraphTimer > 0f) _telegraphTimer -= Time.deltaTime;
        }

        private void EnsureStyles()
        {
            if (_whiteTex == null)
            {
                _whiteTex = Texture2D.whiteTexture;
            }

            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _titleStyle.normal.textColor = Color.white;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft
            };
            _labelStyle.normal.textColor = new Color(0.93f, 0.94f, 0.96f);

            _smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft
            };
            _smallStyle.normal.textColor = new Color(0.82f, 0.86f, 0.92f);

            _centerBoldStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _centerBoldStyle.normal.textColor = Color.white;

            _dialogueTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft
            };
            _dialogueTextStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            if (_player == null) return;
            EnsureStyles();

            Matrix4x4 prevMatrix = GUI.matrix;
            float scaleX = Screen.width / RefWidth;
            float scaleY = Screen.height / RefHeight;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scaleX, scaleY, 1f));

            // Top-left: Kaito Miyagi compact panel.
            DrawFighterPanel(new Rect(24, 20, 300, 92), "KAITO MIYAGI", _player, true);

            // Top-right: Opponent compact panel.
            if (_opponent != null)
            {
                string oppName = _opponent.Data != null ? _opponent.Data.displayName.ToUpper() : _opponent.name.ToUpper();
                DrawFighterPanel(new Rect(RefWidth - 324, 20, 300, 74), oppName, _opponent, false);
            }

            // Bottom-left: Ki & Blade panel (keeps center clear for fighting).
            if (_player.Ki != null)
            {
                DrawKiPanel(new Rect(24, RefHeight - 138, 300, 114));
            }

            // Center-bottom: Interaction prompt ([F] Talk — Master Genzan).
            if (_interactor != null && !string.IsNullOrEmpty(_interactor.CurrentPrompt) && (_dialogue == null || !_dialogue.IsPlaying))
            {
                Rect pRect = new Rect(RefWidth * 0.5f - 180, RefHeight - 170, 360, 36);
                DrawFilledRect(pRect, new Color(0.08f, 0.11f, 0.16f, 0.88f));
                DrawBorder(pRect, new Color(0.85f, 0.72f, 0.45f, 0.85f), 1.5f);
                GUI.Label(pRect, _interactor.CurrentPrompt, _centerBoldStyle);
            }

            // Bottom-right: Tiny control legend (hidden during dialogue).
            if (_dialogue == null || !_dialogue.IsPlaying)
            {
                DrawControlsHint(new Rect(RefWidth - 260, RefHeight - 114, 236, 90));
            }

            // Center-top: Presence Sensing telegraph.
            if (_telegraphTimer > 0f)
            {
                Rect tRect = new Rect(RefWidth * 0.5f - 170, 130, 340, 34);
                DrawFilledRect(tRect, new Color(0.75f, 0.12f, 0.12f, 0.85f));
                GUI.Label(tRect, _telegraphText, _centerBoldStyle);
            }

            // Top-center: System notice banner.
            if (_noticeTimer > 0f)
            {
                Rect nRect = new Rect(RefWidth * 0.5f - 230, 22, 460, 32);
                DrawFilledRect(nRect, new Color(0.08f, 0.10f, 0.14f, 0.86f));
                GUI.Label(nRect, _notice, _centerBoldStyle);
            }

            // Below top banner: Live Dojo Training objective.
            if (_training != null && _training.IsActive && (_dialogue == null || !_dialogue.IsPlaying))
            {
                Rect trRect = new Rect(RefWidth * 0.5f - 250, 62, 500, 32);
                DrawFilledRect(trRect, new Color(0.10f, 0.24f, 0.36f, 0.88f));
                DrawBorder(trRect, new Color(0.35f, 0.78f, 1f, 0.85f), 1.5f);
                GUI.Label(trRect, _training.CurrentObjectiveText, _centerBoldStyle);
            }

            // Bottom-center: Dialogue box.
            if (_dialogue != null && _dialogue.IsPlaying)
            {
                DialogueLine line = _dialogue.CurrentLine;
                Rect box = new Rect(RefWidth * 0.5f - 360, RefHeight - 160, 720, 132);
                DrawFilledRect(box, new Color(0.06f, 0.08f, 0.12f, 0.90f));
                DrawBorder(box, new Color(0.85f, 0.72f, 0.45f, 0.75f), 2f);

                GUI.Label(new Rect(box.x + 20, box.y + 12, box.width - 40, 24), $"{line.speaker.ToUpper()}  ({line.mood})", _titleStyle);
                GUI.Label(new Rect(box.x + 20, box.y + 42, box.width - 40, 60), line.text, _dialogueTextStyle);
                GUI.Label(new Rect(box.x + box.width - 150, box.y + box.height - 28, 135, 22), "[Space / Click]", _smallStyle);
            }

            GUI.matrix = prevMatrix;
        }

        private void DrawFighterPanel(Rect rect, string title, SwordFighter fighter, bool showState)
        {
            DrawFilledRect(rect, new Color(0.07f, 0.09f, 0.13f, 0.78f));
            GUI.Label(new Rect(rect.x + 12, rect.y + 6, rect.width - 24, 20), title, _titleStyle);

            float hpPct = fighter.MaxHealth > 0f ? Mathf.Clamp01(fighter.CurrentHealth / fighter.MaxHealth) : 0f;
            float posPct = fighter.MaxPosture > 0f ? Mathf.Clamp01(fighter.CurrentPosture / fighter.MaxPosture) : 0f;

            DrawBar(new Rect(rect.x + 12, rect.y + 30, rect.width - 24, 15), hpPct,
                new Color(0.22f, 0.78f, 0.36f), $"HP {fighter.CurrentHealth:0}/{fighter.MaxHealth:0}");
            DrawBar(new Rect(rect.x + 12, rect.y + 50, rect.width - 24, 14), posPct,
                new Color(0.92f, 0.72f, 0.22f), $"Posture {fighter.CurrentPosture:0}/{fighter.MaxPosture:0}");

            if (showState)
            {
                GUI.Label(new Rect(rect.x + 12, rect.y + 69, rect.width - 24, 18), $"State: {fighter.State}", _smallStyle);
            }
        }

        private void DrawKiPanel(Rect rect)
        {
            DrawFilledRect(rect, new Color(0.07f, 0.09f, 0.13f, 0.78f));

            float kiPct = _player.Ki.MaxKi > 0f ? Mathf.Clamp01(_player.Ki.CurrentKi / _player.Ki.MaxKi) : 0f;
            int insight = _storyState != null ? _storyState.combatInsight : 0;

            DrawBar(new Rect(rect.x + 12, rect.y + 10, rect.width - 24, 16), kiPct,
                new Color(0.25f, 0.68f, 1f), $"KI {_player.Ki.CurrentKi:0}/{_player.Ki.MaxKi:0}  |  Insight {insight}");

            string ps = _player.Ki.PresenceSensingActive ? "ON" : "off";
            string si = _player.Ki.SoulInfusionActive ? "ON" : "off";
            string zp = _player.Ki.ZeroPresenceActive ? "ON (No Sensing)" : "off";
            string blade = _player.Blade != null
                ? $"{_player.Blade.CurrentState} ({_player.Blade.CurrentIntegrity:0}%)"
                : "N/A";

            GUI.Label(new Rect(rect.x + 12, rect.y + 32, rect.width - 24, 18), $"[Q] Presence Sensing: {ps}", _labelStyle);
            GUI.Label(new Rect(rect.x + 12, rect.y + 50, rect.width - 24, 18), $"[E] Soul Infusion: {si}", _labelStyle);
            GUI.Label(new Rect(rect.x + 12, rect.y + 68, rect.width - 24, 18), $"[Z] Zero Presence: {zp}", _labelStyle);
            GUI.Label(new Rect(rect.x + 12, rect.y + 88, rect.width - 24, 18), $"Blade: {blade}", _smallStyle);
        }

        private void DrawControlsHint(Rect rect)
        {
            DrawFilledRect(rect, new Color(0.07f, 0.09f, 0.13f, 0.65f));
            GUI.Label(new Rect(rect.x + 12, rect.y + 8, rect.width - 20, 18), "WASD Move   |   Space Dodge", _smallStyle);
            GUI.Label(new Rect(rect.x + 12, rect.y + 27, rect.width - 20, 18), "J/LMB Light |   K/RMB Heavy", _smallStyle);
            GUI.Label(new Rect(rect.x + 12, rect.y + 46, rect.width - 20, 18), "L/Shift Guard/Parry | Tab Lock", _smallStyle);
            GUI.Label(new Rect(rect.x + 12, rect.y + 65, rect.width - 20, 18), "F Interact  |  Q/E/Z Ki", _smallStyle);
        }

        private void DrawBar(Rect rect, float fill, Color fillColor, string text)
        {
            DrawFilledRect(rect, new Color(0.16f, 0.18f, 0.22f, 0.9f));
            Rect fillRect = new Rect(rect.x, rect.y, rect.width * fill, rect.height);
            DrawFilledRect(fillRect, fillColor);

            GUIStyle barText = new GUIStyle(_smallStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                fontStyle = FontStyle.Bold
            };
            barText.normal.textColor = Color.white;
            GUI.Label(rect, text, barText);
        }

        private void DrawFilledRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _whiteTex);
            GUI.color = prev;
        }

        private void DrawBorder(Rect rect, Color color, float thickness)
        {
            DrawFilledRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawFilledRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            DrawFilledRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawFilledRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }
    }
}
