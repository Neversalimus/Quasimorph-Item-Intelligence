using System;
using System.Collections.Generic;
using MGSC;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        private static string TradeRepLimit(int limit)
        {
            return Ui("ui.trade_min_rep") + " " + limit.ToString(GetUiNumberCulture());
        }

        // Pricing and permission are independent. The station's cargo page
        // sells to the player. Its exchange page buys from the player.
        private static void AddTradeRestrictions(LiveMarketEntry entry, bool stationBuys)
        {
            if (entry == null) return;
            Factions factions = _factionsState as Factions;
            Stations stations = _stationsState as Stations;
            Faction owner = factions == null ? null : factions.Get(entry.OwnerFactionId, false);
            if (!Game11.Allows(_compatAssemblySha256, Game11.Feature.TradeAccess) ||
                owner == null || owner.Record == null || Data.Global == null ||
                float.IsNaN(owner.PlayerReputation) || float.IsInfinity(owner.PlayerReputation))
            {
                BrowserLines.Add(BrowserLine.Normal(Ui("ui.trade_access"), Ui("ui.state_unknown")));
                return;
            }
            if (!owner.Record.CanBeTraded)
            {
                BrowserLines.Add(BrowserLine.FullNote(Ui("ui.trade_closed")));
                return;
            }
            List<string> limits = new List<string>();
            Station station = stations == null ? null : stations.Get(entry.StationId, false);
            SpaceTime time = _tradeSpaceTimeState as SpaceTime;
            Missions missions = _tradeMissionsState as Missions;
            if (station != null && missions != null && time != null && station.OwnerFactionId == owner.Id)
            {
                StationStatus status = StationSystem.GetStationStatus(missions, factions, time, station);
                if (status == StationStatus.LockedAfterCapture) limits.Add(Ui("ui.trade_after_capture"));
                else if (status == StationStatus.Mission) limits.Add(Ui("ui.trade_mission_lock"));
            }
            else limits.Add(Ui("ui.trade_access") + " — " + Ui("ui.state_unknown"));

            int visit = Data.Global.TradeMinReputationToExchange;
            int required = stationBuys ? Data.Global.TradeMinReputationToSell : Data.Global.TradeMinReputationToBuy;
            if (owner.PlayerReputation < Math.Max(visit, required))
                limits.Add(TradeRepLimit(Math.Max(visit, required)));
            if (!stationBuys && entry.StationSellPrice.HasValue && owner.PlayerTradePoints < entry.StationSellPrice.Value)
                limits.Add(Ui("ui.trade_points_short"));
            if (limits.Count != 0)
                BrowserLines.Add(BrowserLine.FullNote(string.Join(" · ", limits.ToArray())));

            // Shuttle barter excludes the proxy's stations. Contraband only
            // bypasses the shuttle reputation check, never the station check.
            MagnumProgression ship = _magnumProgression as MagnumProgression;
            if (!stationBuys || ship == null || !ship.HasTradeShuttleDepartment) return;
            ProxyCorpDepartment proxy = ship.GetDepartment<ProxyCorpDepartment>();
            string reason = null;
            if (proxy != null && !string.IsNullOrEmpty(proxy.ProxyFactionId) && proxy.ProxyFactionId == owner.Id)
                reason = Ui("ui.trade_proxy");
            else if (!ship.TradeShuttleContraband && owner.PlayerReputation < visit)
                reason = TradeRepLimit(visit);
            if (reason != null)
                BrowserLines.Add(BrowserLine.Normal(LocalizeCandidates(new string[] { "ui.caption.tradeshuttle" },
                    Ui("ui.trade")), reason));
        }
    }
}
