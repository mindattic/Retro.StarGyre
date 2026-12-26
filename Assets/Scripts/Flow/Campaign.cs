using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The campaign script (RSG-T104) as the game reads it: speakers, acts, and a hundred stages with their look, boss
    /// design and radio lines, from Resources/Story/campaign.json. The one place that file is loaded (RSG-T105).
    /// </summary>
    public static class Campaign
    {
        [Serializable] public sealed class Speaker { public string id, name, role, colorHex, voice; public Color Color => Hex(colorHex, Color.white); }
        [Serializable] public sealed class Act { public int number; public string title, region, summary; }
        [Serializable] public sealed class Palette
        {
            public string sky, fog, rock, accent;
            public Color Sky => Hex(sky, Color.black);
            public Color Fog => Hex(fog, Color.black);
            public Color Rock => Hex(rock, Color.gray);
            public Color Accent => Hex(accent, Color.cyan);
        }
        [Serializable] public sealed class BossDesign { public string name, subtitle, body, signature, weakPoint, death; }
        /// <summary>Cues: start, mid, hazard, ring, boss, bossHalf, bossDown, hurt; fork, forkA, forkB where the lane splits. when: the lane
        /// that must have been taken for it to be said (<see cref="Route.Holds"/>, RSG-T193); none is always.</summary>
        [Serializable] public sealed class Line { public string cue, speaker, text, when; }
        [Serializable] public sealed class Stage
        {
            public int number, act;
            /// <summary>The 1-based sector in <see cref="Levels"/> this stage was before the campaign, or 0 if it is new.</summary>
            public int existing;
            public string title, place, scenery, hazardIdea, moment;
            public Palette palette;
            public float twist, speed;
            public BossDesign boss;
            public Line[] lines;
        }
        [Serializable] sealed class Script { public Speaker[] speakers; public Act[] acts; public Stage[] stages; }

        static Script script;
        static Script Data
        {
            get
            {
                if (script != null) return script;
                var text = Resources.Load<TextAsset>("Story/campaign");
                script = text != null ? JsonUtility.FromJson<Script>(text.text) : null;
                if (script == null || script.stages == null) Debug.LogError("[StarGyre] Story/campaign.json is missing or unreadable");
                script ??= new Script();
                script.speakers ??= Array.Empty<Speaker>();
                script.acts ??= Array.Empty<Act>();
                script.stages ??= Array.Empty<Stage>();
                return script;
            }
        }

        public static Speaker[] Speakers => Data.speakers;
        public static Act[] Acts => Data.acts;
        public static Stage[] Stages => Data.stages;

        /// <summary>Stage by its 1-based number, or null.</summary>
        public static Stage StageAt(int number) => Array.Find(Stages, s => s.number == number);
        /// <summary>The stage a present-day sector (1-based) became, or null.</summary>
        public static Stage ForSector(int sector) => Array.Find(Stages, s => s.existing == sector && sector > 0);
        public static Speaker SpeakerOf(string id) => Array.Find(Speakers, s => s.id == id);
        public static Act ActOf(int number) => Array.Find(Acts, a => a.number == number);

        static Color Hex(string hex, Color fallback) => !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex[0] == '#' ? hex : "#" + hex, out Color c) ? c : fallback;
    }
}
