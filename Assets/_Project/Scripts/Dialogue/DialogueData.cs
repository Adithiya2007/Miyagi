using System;
using System.Collections.Generic;

namespace Miyagi.Dialogue
{
    [Serializable]
    public class DialogueLine
    {
        public string speaker;
        public string mood;
        public string text;
        public string requiredFlag;
        public string setFlag;
    }

    [Serializable]
    public class EncounterDialogueFile
    {
        public string encounterId;
        public List<DialogueLine> preDuelLines = new List<DialogueLine>();
        public List<DialogueLine> onWinLines = new List<DialogueLine>();
        public List<DialogueLine> onLoseLines = new List<DialogueLine>();
    }
}
