using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The recorded music (RSG-T325). Resources/Music/songs.json says which piece belongs where, where it loops and who made it; tools/music.py
    /// writes it. A piece is streamed on one of two decks: one song passes into the next, and the end of a loop into its start, by a
    /// crossfade, so neither needs to fall on an exact sample. Where a slot has no song, the hub's own synthesised one plays.
    /// </summary>
    public sealed class Songbook : MonoBehaviour
    {
        [Serializable] public sealed class Song { public string slot, title, artist, licence, url; public float loopStart, loopEnd, fade; public bool once; }
        [Serializable] sealed class Book { public Song[] songs; }
        sealed class Deck { public AudioSource A; public Song S; public float Level, To, Rate; public bool Handed; }

        static Dictionary<string, Song> songs;
        public static IEnumerable<Song> Songs { get { Load(); return songs.Values; } }
        static void Load()
        {
            if (songs != null) return;
            songs = new Dictionary<string, Song>();
            TextAsset t = Resources.Load<TextAsset>("Music/songs");
            if (t == null) return;
            foreach (Song s in JsonUtility.FromJson<Book>(t.text).songs) songs[s.slot] = s;
        }

        readonly Deck[] decks = { new Deck(), new Deck() };
        readonly Dictionary<string, ResourceRequest> coming = new Dictionary<string, ResourceRequest>();
        Song now;
        int on;
        float wait, volume = 1f;

        void Awake()
        {
            foreach (Deck d in decks) { d.A = gameObject.AddComponent<AudioSource>(); d.A.playOnAwake = false; d.A.ignoreListenerPause = true; d.A.priority = 0; }
        }

        /// <summary>The level everything here is under: the options, the pause, someone speaking.</summary>
        internal float Volume { set => volume = value; }
        internal bool Playing => now != null;

        // ---------------------------------------------------------------- what goes where

        /// <summary>Which stretch of an act a stage is in: act01a is stages 1 to 5, act01b 6 to 10.</summary>
        public static string ForStage(int stage)
        {
            string slot = "act" + ((stage - 1) / 10 + 1).ToString("00") + ((stage - 1) % 10 < 5 ? "a" : "b");
            Load();
            return stage % 2 == 0 && songs.ContainsKey(slot + "-2") ? slot + "-2" : slot;
        }

        static readonly int[]
            Creature = { 3, 21, 22, 23, 24, 25, 27, 28, 32, 33, 34, 35, 37, 41, 45, 48, 49, 54, 74, 83, 87, 96 },
            Cult = { 18, 40, 51, 52, 56, 57, 59, 91, 93, 94 },
            Machine = { 6, 11, 13, 36, 38, 39, 43, 46, 47, 53, 55, 64, 66, 67, 68, 69, 72, 75, 76, 77, 79, 88, 89, 95 },
            Duel = { 7, 9, 19, 26, 78, 84, 85, 86, 92, 97, 98, 99 },
            Metal = { 8, 17, 29, 42, 44, 61, 65, 71, 82 };

        public static string ForBoss(int stage)
        {
            if (stage == 100) return "last-1";
            string slot = stage % 10 == 0 ? "boss-act" : Has(Creature, stage) ? "boss-creature" : Has(Cult, stage) ? "boss-cult" : Has(Machine, stage) ? "boss-machine"
                : Has(Duel, stage) ? "boss-duel" : Has(Metal, stage) ? "boss-metal" : "boss-warship";
            return slot;
        }
        static bool Has(int[] of, int stage) => Array.IndexOf(of, stage) >= 0;

        // ---------------------------------------------------------------- playing it

        /// <summary>Starts loading a song that will soon be wanted.</summary>
        internal bool Ready(string slot)
        {
            Load();
            if (!songs.ContainsKey(slot)) return false;
            if (!coming.ContainsKey(slot)) coming[slot] = Resources.LoadAsync<AudioClip>("Music/" + slot);
            return true;
        }

        /// <summary>Passes to this slot's song within so many seconds; one already playing plays on. False if the slot has none.</summary>
        internal bool Play(string slot, float over = 1.6f)
        {
            if (!Ready(slot)) return false;
            if (now != null && now.slot == slot && !(now.once && !decks[on].A.isPlaying)) { decks[on].To = 1f; return true; }
            now = songs[slot];
            wait = over;
            Fall(over);
            return true;
        }

        /// <summary>The music dies away.</summary>
        internal void Quiet(float over) { now = null; Fall(over); }

        void Fall(float over) { foreach (Deck d in decks) { d.To = 0f; d.Rate = 1f / Mathf.Max(0.05f, over); } }

        void Start1(Song s, float from, float over)
        {
            on = 1 - on;
            Deck d = decks[on];
            var clip = (AudioClip)coming[s.slot].asset;
            if (d.A.clip != clip) d.A.clip = clip;
            d.S = s; d.Handed = false; d.Level = 0f; d.To = 1f; d.Rate = 1f / Mathf.Max(0.05f, over);
            d.A.volume = 0f;
            d.A.time = Mathf.Clamp(from, 0f, clip.length - 0.1f);
            d.A.Play();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (now != null && (decks[on].S != now || decks[on].To <= 0f) && coming.TryGetValue(now.slot, out ResourceRequest r) && r.isDone)
            {
                if (r.asset == null) { Debug.LogWarning("[StarGyre] no music file for " + now.slot); songs.Remove(now.slot); now = null; }
                else { Start1(now, 0f, wait * 0.6f); Debug.Log("[StarGyre] music: " + now.slot + ", " + now.title + " by " + now.artist); }
            }
            foreach (Deck d in decks)
            {
                if (d.S == null) continue;
                d.Level = Mathf.MoveTowards(d.Level, d.To, d.Rate * dt);
                d.A.volume = volume * Mathf.Sin(d.Level * Mathf.PI * 0.5f);       // equal power: no dip where two cross
                if (d.Level <= 0f && d.To <= 0f) Free(d);
            }
            Deck at = decks[on];
            if (at.S == null || at.S != now || at.Handed || at.S.once || at.To <= 0f) return;
            if (at.A.time >= at.S.loopEnd - at.S.fade || !at.A.isPlaying)
            {
                at.Handed = true; at.To = 0f; at.Rate = 1f / at.S.fade;
                Start1(at.S, Mathf.Max(0f, at.S.loopStart - at.S.fade), at.S.fade);
            }
        }

        void Free(Deck d)
        {
            Song s = d.S;
            d.A.Stop(); d.S = null;
            foreach (Deck other in decks) if (other.S == s) return;
            AudioClip c = d.A.clip;
            d.A.clip = null;
            if (s == now) return;
            coming.Remove(s.slot);
            if (c != null) Resources.UnloadAsset(c);
        }
    }
}
