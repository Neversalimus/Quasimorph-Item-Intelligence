using System;
using System.Collections.Generic;
using MGSC;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        [Flags]
        private enum TradeLimit
        {
            None = 0, Unknown = 1, Closed = 2, Capture = 4, Mission = 8, Reputation = 16,
            Points = 32, Proxy = 64, ShuttleReputation = 128,
            Direct = Closed | Capture | Mission | Reputation | Points
        }

        // One quote, one direction. An unavailable check is not a refusal.
        private struct TradeAccess
        {
            public TradeLimit Limits;
            public string Owner;
            public bool StationBuys;
            public float Reputation;
            public int Minimum, ShuttleMinimum;
            public double Points;
            public int Price;

            public bool Has(TradeLimit flags) { return (Limits & flags) != 0; }

            public int ColorRelation(int relation)
            {
                if (Has(TradeLimit.Direct)) return -1;
                if (Has(TradeLimit.Unknown)) return 2;
                return relation == -1 ? 0 : relation;
            }

            public bool SameDisplay(TradeAccess other)
            {
                return Limits == other.Limits && Owner == other.Owner && StationBuys == other.StationBuys &&
                    Reputation == other.Reputation && Minimum == other.Minimum &&
                    ShuttleMinimum == other.ShuttleMinimum && Points == other.Points && Price == other.Price;
            }
        }

        private static TradeAccess ReadTradeAccess(LiveMarketEntry entry, bool stationBuys)
        {
            TradeAccess a = new TradeAccess { StationBuys = stationBuys, Limits = TradeLimit.Unknown };
            Stations stations = _stationsState as Stations;
            Factions factions = _factionsState as Factions;
            if (entry == null || stations == null || string.IsNullOrEmpty(entry.StationId) ||
                !Game11.Allows(_compatAssemblySha256, Game11.Feature.TradeAccess)) return a;
            Station station = stations.Get(entry.StationId, false);
            if (station == null || string.IsNullOrEmpty(station.OwnerFactionId)) return a;
            a.Owner = station.OwnerFactionId;
            // Do not compare a previous owner's quote with a new owner's wallet.
            if (a.Owner != entry.OwnerFactionId || factions == null) return a;
            Faction owner = factions.Get(a.Owner, false);
            if (owner == null || owner.Id != a.Owner || owner.Record == null) return a;
            if (!owner.Record.CanBeTraded) { a.Limits = TradeLimit.Closed; return a; }
            a.Limits = TradeLimit.None;
            SpaceTime time = _tradeSpaceTimeState as SpaceTime;
            Missions missions = _tradeMissionsState as Missions;
            if (missions == null || time == null) a.Limits |= TradeLimit.Unknown;
            else
            {
                StationStatus status = StationSystem.GetStationStatus(missions, factions, time, station);
                if (status == StationStatus.LockedAfterCapture) a.Limits |= TradeLimit.Capture;
                else if (status == StationStatus.Mission) a.Limits |= TradeLimit.Mission;
            }

            bool canCheckRep = Data.Global != null && !float.IsNaN(owner.PlayerReputation) &&
                !float.IsInfinity(owner.PlayerReputation);
            if (!canCheckRep) a.Limits |= TradeLimit.Unknown;
            else
            {
                int side = stationBuys ? Data.Global.TradeMinReputationToSell : Data.Global.TradeMinReputationToBuy;
                int minimum = Math.Max(Data.Global.TradeMinReputationToExchange, side);
                if (owner.PlayerReputation < minimum)
                {
                    a.Limits |= TradeLimit.Reputation;
                    a.Reputation = owner.PlayerReputation;
                    a.Minimum = minimum;
                }
            }

            if (!stationBuys)
            {
                if (!entry.StationSellPrice.HasValue) a.Limits |= TradeLimit.Unknown;
                else if (owner.PlayerTradePoints < entry.StationSellPrice.Value)
                {
                    a.Limits |= TradeLimit.Points;
                    a.Points = owner.PlayerTradePoints;
                    a.Price = entry.StationSellPrice.Value;
                }
                return a;
            }

            // Contraband bypasses only the shuttle's reputation check.
            MagnumProgression ship = _magnumProgression as MagnumProgression;
            if (ship == null || !ship.HasTradeShuttleDepartment) return a;
            ProxyCorpDepartment proxy = ship.GetDepartment<ProxyCorpDepartment>();
            if (proxy != null && !string.IsNullOrEmpty(proxy.ProxyFactionId) && proxy.ProxyFactionId == a.Owner)
                a.Limits |= TradeLimit.Proxy;
            else if (canCheckRep && !ship.TradeShuttleContraband &&
                owner.PlayerReputation < Data.Global.TradeMinReputationToExchange)
            {
                a.Limits |= TradeLimit.ShuttleReputation;
                a.ShuttleMinimum = Data.Global.TradeMinReputationToExchange;
            }
            return a;
        }

        private sealed class TradeRowInfo
        {
            public readonly LiveMarketEntry Entry;
            public readonly TradeAccess Access;
            public readonly string Badge, Reasons;
            public readonly int Relation;

            public TradeRowInfo(LiveMarketEntry entry, bool stationBuys)
            {
                Entry = entry;
                Access = ReadTradeAccess(entry, stationBuys);
                Relation = Access.ColorRelation(entry.OwnerRelation);
                FormatTradeAccess(Access, out Badge, out Reasons);
            }

            public string Label(string text, bool card)
            {
                return Badge.Length == 0 ? text : text + (card ? "   ·   " : "\n") + Badge;
            }

            public string Detail(string owner)
            {
                if (Badge.Length == 0) return string.Empty;
                string heading = Entry.Label;
                if (!string.IsNullOrEmpty(owner)) heading += "  ·  " + owner;
                if (Access.Has(TradeLimit.Direct))
                    heading += "  ·  " + Ui(Access.StationBuys ? "ui.trade_sell_blocked" : "ui.trade_buy_blocked");
                return heading + "\n" + Reasons;
            }

            public bool IsSelection(string id, bool stationBuys)
            {
                return !string.IsNullOrEmpty(id) && Entry.StationId == id &&
                    Access.StationBuys == stationBuys && Badge.Length != 0;
            }
        }

        private static string TradeRepText(TradeAccess access, bool compact)
        {
            var culture = GetUiNumberCulture();
            return Ui(compact ? "ui.trade_rep_now" : "ui.trade_rep_detail")
                .Replace("{0}", access.Reputation.ToString("R", culture)).Replace("{1}", access.Minimum.ToString(culture));
        }

        private static string TradeShuttleName()
        {
            return LocalizeCandidates(new string[] { "ui.caption.tradeshuttle" }, Ui("ui.trade_limits"));
        }

        private static void FormatTradeAccess(TradeAccess a, out string compact, out string details)
        {
            compact = details = string.Empty;
            if (a.Limits == TradeLimit.None) return;
            List<string> reasons = new List<string>(4);
            if (a.Has(TradeLimit.Reputation)) reasons.Add(TradeRepText(a, false));
            if (a.Has(TradeLimit.Closed)) reasons.Add(Ui("ui.trade_closed"));
            if (a.Has(TradeLimit.Capture)) reasons.Add(Ui("ui.trade_after_capture"));
            if (a.Has(TradeLimit.Mission)) reasons.Add(Ui("ui.trade_mission_lock"));
            if (a.Has(TradeLimit.Points))
                reasons.Add(Ui("ui.trade_points_short") + " (" + a.Points.ToString(GetUiNumberCulture()) +
                    " / " + a.Price.ToString(GetUiNumberCulture()) + ")");
            if (a.Has(TradeLimit.Proxy))
                reasons.Add(TradeShuttleName() + " — " + Ui("ui.trade_proxy"));
            if (a.Has(TradeLimit.ShuttleReputation))
                reasons.Add(TradeShuttleName() + " — " + Ui("ui.trade_min_rep") + " " +
                    a.ShuttleMinimum.ToString(GetUiNumberCulture()));

            if (a.Has(TradeLimit.Reputation)) compact = TradeRepText(a, true);
            else if (!a.Has(TradeLimit.Direct) && a.Has(TradeLimit.Proxy)) compact = Ui("ui.trade_shuttle_limit").Replace("{0}", TradeShuttleName());
            else if (a.Has(TradeLimit.Points) && !a.Has(TradeLimit.Capture | TradeLimit.Mission))
                compact = Ui("ui.trade_points_short");
            else if (reasons.Count != 0) compact = reasons[0];
            if (reasons.Count > 1) compact += " +" + (reasons.Count - 1).ToString(GetUiNumberCulture());
            if (a.Has(TradeLimit.Unknown))
            {
                reasons.Add(Ui("ui.trade_access") + " — " + Ui("ui.state_unknown"));
                compact = compact.Length == 0 ? Ui("ui.trade_access") + " ?" : compact + " ?";
            }
            details = string.Join(" · ", reasons.ToArray());
        }
    }
}
