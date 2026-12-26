using UnityEngine;

namespace StarGyre
{
    // The pages of the rendezvous, and the map of the way down (RSG-T193).
    public sealed partial class Menu
    {
        /// <summary>The map, from outside: -routeMap.</summary>
        public void ShowRoute() { if (Showing && page != Page.Route) OpenRoute(Save.Sectors[Save.Furthest].Act); }

        void OpenRoute(int to) { act = to; Open(Page.Route); }

        static void Refuse() => AudioHub.I.Play(Sfx.Back, 0.4f, 0.75f);

        void FillVoyage(Game g)
        {
            Holdings own = Save.Own;
            switch (page)
            {
                case Page.Dock:
                    Add("Fit", () => Open(Page.Fit));
                    Add("Strip", () => Open(Page.Strip), null, !Fitted(own));
                    Add("Ships", () => Open(Page.Ships, own.ship));
                    Add("Route", () => OpenRoute(Save.Sectors[g.LevelIndex].Act));
                    Add("Launch", () => Rendezvous.I.Launch()).Gap = 14f;
                    break;

                case Page.Fit:
                    for (int i = 0; i < Loadout.Kinds; i++)
                    {
                        int kind = i, price = Loadout.NextPrice(i);
                        Item it = Add(Loadout.Upgrades[i].Name, () =>
                        {
                            if (!Loadout.Fit(kind)) { Refuse(); return; }
                            if (kind == Loadout.Spare) g.Spare(1);
                            Rendezvous.I.Work();
                        }, price < 0 ? "Fitted" : Hud.Num(price));
                        it.Own = price >= 0;
                        it.Done = price < 0;
                    }
                    Add("Back", Back).Gap = 14f;
                    break;

                case Page.Strip:
                    for (int i = 0; i < Loadout.Kinds; i++)
                    {
                        if (own.fitted[i] == 0) continue;
                        int kind = i;
                        Item it = Add(Loadout.Upgrades[i].Name, () =>
                        {
                            // The spare is one of the ships left: the last of them can't be sold from under you.
                            if (kind == Loadout.Spare && g.Lives < 2 || !Loadout.Strip(kind)) { Refuse(); return; }
                            if (kind == Loadout.Spare) g.Spare(-1);
                            Rendezvous.I.Work();
                        }, "+" + Hud.Num(Loadout.StripPrice(i)));
                        it.Own = true;
                    }
                    Add("Back", Back).Gap = 14f;
                    break;

                case Page.Ships:
                    for (int i = 0; i < Loadout.Ships.Length; i++)
                    {
                        int ship = i;
                        bool owned = Loadout.Owns(i), flown = own.ship == i;
                        Item it = Add(Loadout.Ships[i].Name, () =>
                        {
                            if (own.ship == ship) return;
                            if (!Loadout.Take(ship)) { Refuse(); return; }
                            Rendezvous.I.Change();
                        }, flown ? "Flying" : owned ? "Owned" : Hud.Num(Loadout.Ships[i].Price));
                        it.Title = Loadout.Ships[i].Name;       // a ship's name is the same in every language
                        it.Own = !owned;
                        it.Done = flown;
                    }
                    bool first = true;
                    for (int i = 1; i < Loadout.Ships.Length; i++)
                    {
                        if (!Loadout.Owns(i) || own.ship == i) continue;
                        int ship = i;
                        Item it = Add("Sell {0}", () => { if (Loadout.Sell(ship)) Rendezvous.I.Work(); }, "+" + Hud.Num(Loadout.SalePrice(i)));
                        it.Title = Words.Of("Sell {0}", Loadout.Ships[i].Name);
                        it.Own = true;
                        if (first) { it.Gap = 14f; first = false; }
                    }
                    Add("Back", Back).Gap = 14f;
                    break;

                case Page.Route:
                    items.Add(new Item { Label = "Campaign", Value = Roman(act), Own = true, Nudge = by => act = (act - 1 + by + Save.Pages.Count) % Save.Pages.Count + 1 });
                    Route.Fork f = Route.Of(act);
                    if (f != null)
                    {
                        int chosen = Route.Chosen(f);
                        for (int lane = Route.Main; lane <= Route.Other; lane++)
                        {
                            int to = lane;
                            Item it = Add(lane == Route.Main ? f.Main : f.Other, () => { if (Route.Open(f)) Route.Choose(f, to); else Refuse(); }, f.Taken(lane).ToString(), !Route.Open(f) && chosen != lane);
                            it.Own = true;
                            it.Done = chosen == lane;
                            if (lane == Route.Main) it.Gap = 14f;
                        }
                    }
                    Add("Back", Back).Gap = 14f;
                    break;
            }
        }

        static bool Fitted(Holdings own) { foreach (int n in own.fitted) if (n > 0) return true; return false; }

        string SubVoyage(Game g)
        {
            switch (page)
            {
                case Page.Dock:
                case Page.Fit:
                case Page.Strip:
                case Page.Ships: return Words.Of("Salvage {0}", Hud.Num(Save.Own.shards));
                case Page.Route: return Titled(PageOf(act).Title) + "   " + Words.Of(PageOf(act).Region);
                default: return null;
            }
        }

        float wordsTall;
        void DetailVoyage(Game g, Rect r, float m, float w, float h)
        {
            float y = r.y + 4f;
            // The tender's bright side lies behind these words: they get a dark ground, as tall as they were a frame ago.
            if (page != Page.Route && page != Page.End && wordsTall > 0f) Ui.Fill(new Rect(r.x - 20f, r.y - 14f, r.width + 40f, wordsTall + 24f), new Color(0.01f, 0.02f, 0.03f, 0.72f));
            switch (page)
            {
                case Page.Dock:
                    Para(r, ref y, Words.Of("A tender the current took, like everyone down here. Her crew works for salvage."));
                    break;

                case Page.Fit:
                {
                    if (sel >= Loadout.Kinds) break;
                    Loadout.Upgrade u = Loadout.Upgrades[sel];
                    int have = Save.Own.fitted[sel];
                    Para(r, ref y, Words.Of(u.Says[Mathf.Min(have, u.Says.Length - 1)]));
                    y += 6f;
                    Fact(r, ref y, "Fitted so far", Words.Of("{0} of {1}", have, u.Prices.Length));
                    break;
                }

                case Page.Strip:
                    Para(r, ref y, Words.Of("She pays most of the price for what comes off."));
                    break;

                case Page.Ships:
                {
                    int at = sel;
                    if (at >= Loadout.Ships.Length) break;
                    Loadout.Ship s = Loadout.Ships[at];
                    Para(r, ref y, Words.Of(s.Says));
                    y += 6f;
                    Gauge(r, ref y, "Turning", s.Turn);
                    Gauge(r, ref y, "Roll charge", 1f / s.Charge);
                    Gauge(r, ref y, "Rate of fire", 1f / s.Beat);
                    break;
                }

                case Page.Route: Map(r, m, h); break;

                case Page.End:
                {
                    if (g.State != Game.Mode.Victory || !Loadout.Live) break;
                    bool any = false;
                    foreach (Route.Fork f in Route.Forks)
                    {
                        int c = Route.Chosen(f);
                        string line = c == Route.Main ? f.MainEnd : c == Route.Other ? f.OtherEnd : null;
                        if (line == null) continue;
                        if (!any) Head(r, ref y, Words.Of("The way down"));
                        any = true;
                        Para(r, ref y, Words.Of(line));
                    }
                    break;
                }
            }
            wordsTall = y > r.y + 5f ? y - r.y : 0f;
        }

        /// <summary>A quality against KESTREL's, which is the mark in the middle of the line.</summary>
        static void Gauge(Rect r, ref float y, string name, float value)
        {
            float half = r.width * 0.5f, line = half - 12f, x = r.x + half + 12f;
            Ui.Text(new Rect(r.x, y, half, 34f), Words.Of(name), 16, Ui.Dim, TextAnchor.MiddleLeft, FontStyle.Normal);
            Ui.Bar(new Rect(x, y + 16f, line, 3f), Mathf.Clamp01(0.5f + (value - 1f) * 1.4f), Ui.Accent);
            Ui.Fill(new Rect(x + line * 0.5f - 0.5f, y + 11f, 1f, 13f), Ui.Dim);
            y += 36f;
        }

        // ---------------------------------------------------------------- the map

        /// <summary>One act of the way down, from the top: its stages as places on the lane, the two branches side by side, what has been flown lit.</summary>
        void Map(Rect r, float m, float h)
        {
            var on = PageOf(act).Sectors;
            Route.Fork f = Route.Of(act);
            int chosen = f != null ? Route.Chosen(f) : Route.None, here = Game.I.State == Game.Mode.Playing ? Game.I.LevelIndex : Save.Furthest;

            // What the split is about, under the list.
            if (f != null && rows.Length > 0)
            {
                var under = new Rect(m, rows[rows.Length - 1].yMax + 22f, 330f, 120f);
                float y = under.y;
                if (y < h - 130f) Para(under, ref y, Words.Of(f.Says));
            }

            float top = r.y - 60f, step = Mathf.Min(46f, (h - 90f - top) / Mathf.Max(1, on.Count)), mid = r.x + r.width * 0.42f, off = 30f;
            Vector2 At(int i)
            {
                int stage = on[i].Index + 1;
                float x = f == null ? 0f : stage == f.OnMain ? -off : stage == f.OnOther ? off : 0f;
                return new Vector2(mid + x, top + (i + 0.5f) * step);
            }

            for (int lane = Route.Other; lane >= Route.Main; lane--)
            {
                int was = -1;
                for (int i = 0; i < on.Count; i++)
                {
                    int stage = on[i].Index + 1;
                    if (f != null && stage == f.Missed(lane)) continue;
                    if (was >= 0) Lane(At(was), At(i), Save.Cleared(on[was].Index) && Save.Cleared(on[i].Index) ? Ui.Accent : f != null && chosen != Route.None && chosen != lane ? Ui.Faint : Ui.Dim);
                    was = i;
                }
            }

            for (int i = 0; i < on.Count; i++)
            {
                Save.Sector s = on[i];
                Vector2 p = At(i);
                bool flown = Save.Cleared(s.Index), now = s.Index == here, missed = f != null && !flown && s.Index + 1 == f.Missed(chosen);
                Color c = missed ? Ui.Faint : flown ? Ui.Accent : now ? Ui.White : Ui.Dim;
                Ui.Circle(p, 8f, new Color(0.008f, 0.012f, 0.022f, 1f));
                Ui.Circle(p, 6f, c, flown);
                if (now) Ui.Circle(p, 11f, Ui.White, false);
                bool left = p.x < mid - 1f;
                Color name = missed ? Ui.Faint : now ? Ui.White : Ui.Dim;
                string words = s.Index + 1 + "   " + Titled(s.Name);
                Ui.Text(left ? new Rect(r.x - 40f, p.y - 14f, p.x - 18f - r.x + 40f, 28f) : new Rect(p.x + 18f, p.y - 14f, r.xMax + 60f - p.x - 18f, 28f), words, 16, name, left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, now ? FontStyle.Bold : FontStyle.Normal);
            }
        }

        /// <summary>A lane between two places: a row of points.</summary>
        static void Lane(Vector2 a, Vector2 b, Color c)
        {
            float far = Vector2.Distance(a, b);
            for (float at = 13f; at < far - 11f; at += 6f)
            {
                Vector2 p = Vector2.Lerp(a, b, at / far);
                Ui.Fill(new Rect(p.x - 1f, p.y - 1f, 2f, 2f), c);
            }
        }
    }
}
