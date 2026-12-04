// Marstek Tray (unofficial) — one station at work (03.12: several stations). Everything that was TrayApp's for its one station:
// the last reading, misses, trend, PV inputs, battery details, the power log for the time to full / empty, the "Refresh" answer, its tray icon.
// The math is the same as before (moved here, not changed); TrayApp keeps one StationRun per station of the settings.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;

namespace MarstekTray
{
    class StationRun
    {
        public readonly StationCfg Cfg;
        public StationRun(StationCfg c) { Cfg = c; }

        // polling
        public bool polling, finding;
        public int fails, pollNo;
        public Reading last;
        public DateTime pollAt = DateTime.MinValue;
        public string mode;
        public int modeMiss;   // ES.GetMode asked and not answered, in a row: 2+ = this station likely has no mode -> asked only every 5th poll
        // trend / notifications
        public int? lastSoc, peak;
        public int dir, fallingPolls;
        public DateTime dirAt;
        public bool batSent, lowSent;
        // a lone 0 % right after a higher charge: firmwares send it now and then (aiomarstek keeps the old value until 0 repeats)
        public bool zeroOnce;
        // rare extra reads: PV inputs (Venus A / D, not more than every ~2 min), battery details (firmware 150+, every 5 min), firmware once
        public List<PvInput> pvInputs;
        public DateTime pvAt = DateTime.MinValue, pvGot = DateTime.MinValue;
        public BatInfo batInfo;
        public DateTime batAt = DateTime.MinValue;
        public bool verAsked;
        // "Refresh" always answers: "Updating…" -> "Updated at …", or why not
        public string refMsg = "";
        public bool refErr, manualPoll;
        public DateTime refAt = DateTime.MinValue;
        // own tray icon (one icon per station is on); null = the main icon
        public NotifyIcon icon;
        public string lastTip = "";

        public string RefNow { get { return (DateTime.Now - refAt).TotalSeconds < 12 ? refMsg : ""; } }

        public bool Offline
        {
            get { return last == null || fails >= 3; }
        }

        // Venus C / E 2.0: never faster than 2 min, even if settings.ini says so (saved before, or another station)
        public int EffPoll() { int p = Station.SharesCt(Cfg.Name) && Cfg.Poll < Config.SafePoll ? Config.SafePoll : Cfg.Poll; return Math.Max(p, Rol.MinPoll); }   // the brother's laptop: 600 s and more

        // what the powers say right now. Venus A sends no bat_power; ongrid_power is the inverter's grid side:
        // minus = it takes power from the grid into the battery (Vanya's Venus A 02.12 22:13: -1210 W = "battery 1.21 kW charging" in the Marstek app,
        // grid 1.44 kW = 1210 + 234 W of the backup outlet), plus = the battery gives power out to the grid side.
        // 0 W: the grid passes through to the backup outlet, OR (grid down) the battery feeds the outlet — only the charge going down tells which.
        public string FlowCode()
        {
            if (last == null) return "";
            double g = last.Grid ?? 0, s = last.Solar ?? 0, b = last.Backup ?? 0;
            if (g < -5) return "charging";
            if (g > 5) return "discharging";
            if (s > b + 10) return "charging";
            return "";
        }

        // ---------- time to full / to empty: the power into the battery, averaged over the last 10 minutes ----------
        readonly List<KeyValuePair<DateTime, double>> flowLog = new List<KeyValuePair<DateTime, double>>();

        // W into the battery (+ charging, - discharging). Venus A sends no bat_power: the inverter's grid side (minus = from the grid into the battery)
        // plus the sun; at 0 W on the inverter the battery feeds the backup socket only when the charge is going down.
        public void Flow(Reading r)
        {
            double g = r.Grid ?? 0, b = r.Backup ?? 0, s = r.Solar ?? 0, p;
            if (g < -5 || g > 5) p = -g + s;
            else p = TrendCode() == "discharging" ? s - b : s;
            DateTime now = DateTime.Now;
            flowLog.Add(new KeyValuePair<DateTime, double>(now, p));
            flowLog.RemoveAll(delegate(KeyValuePair<DateTime, double> x) { return (now - x.Key).TotalMinutes > 10.5; });
        }

        // «до повної ≈ 1 год 05 хв» / «вистачить на ≈ 7 год 40 хв» / «майже повна» / «майже порожня» / ""
        // Idea from taurgis/has-marstek-local-api (idea only, own code): stop at the discharge floor (DOD 88 % -> 12 %; Rev 3.1.2 can not read DOD, so 88 % by default),
        // conversion loss 0.93, own use of the station ~20 W. Rough by nature (up to ~12 % off at 100 W), hence the sign of approximation.
        const double FloorPct = 12, Eff = 0.93, SelfW = 20;
        public string Eta()
        {
            double? capWh = CapWh();
            if (last == null || !capWh.HasValue || flowLog.Count == 0 || Offline) return "";
            double avg = 0;
            foreach (KeyValuePair<DateTime, double> x in flowLog) avg += x.Value;
            avg /= flowLog.Count;
            string tc = TrendCode();
            double cap = capWh.Value;
            if (tc == "charging" && avg > 20)
            {
                if (last.Soc >= 98) return Lang.T("w_a_almost");
                double into = avg * Eff - SelfW;   // W that really goes into the cells
                if (into < 10) return "";
                return Lang.T("w_a_eta_full").Replace("{0}", Dur(cap * (100 - last.Soc) / 100.0 / into));
            }
            if (tc == "discharging" && avg < -20)
            {
                if (last.Soc <= FloorPct + 1) return Lang.T("w_t5_empty_soon");
                double drain = -avg / Eff + SelfW;  // W taken from the cells
                return Lang.T("w_a_eta_empty").Replace("{0}", Dur(cap * (last.Soc - FloorPct) / 100.0 / drain));
            }
            return "";
        }

        // total capacity: ES.GetStatus bat_cap, else Bat.GetStatus rated_capacity
        public double? CapWh()
        {
            if (last != null && last.CapWh.HasValue && last.CapWh.Value > 0) return last.CapWh;
            if (batInfo != null && batInfo.RatedWh.HasValue && batInfo.RatedWh.Value > 0) return batInfo.RatedWh;
            return null;
        }

        // energy left: Bat.GetStatus bat_capacity when it fits the charge (some firmwares send it in 10 Wh steps -> x10), else capacity x charge
        public double? LeftWh()
        {
            double? cap = CapWh();
            if (last == null || !cap.HasValue) return null;
            double expect = cap.Value * last.Soc / 100.0;
            if (batInfo != null && batInfo.RemainWh.HasValue && (DateTime.Now - batInfo.At).TotalMinutes < 20 && expect > 100)
            {
                double rw = batInfo.RemainWh.Value;
                if (Math.Abs(rw - expect) <= expect * 0.25) return rw;
                if (Math.Abs(rw * 10 - expect) <= expect * 0.25) return rw * 10;
            }
            return expect;
        }

        // counters since the station started counting, kWh; only the ones the station really fills (0 = not counted on this firmware)
        public List<object> Energy()
        {
            List<object> l = new List<object>();
            if (last == null) return l;
            AddKwh(l, "w_t5_grid_in", last.GridInKwh);
            AddKwh(l, "w_t5_grid_out", last.GridOutKwh);
            AddKwh(l, "w_t5_pv_total", last.PvKwh);
            AddKwh(l, "w_t5_load_total", last.LoadKwh);
            return l;
        }

        static void AddKwh(List<object> l, string key, double? kwh)
        {
            if (!kwh.HasValue || kwh.Value <= 0) return;
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["k"] = Lang.T(key);
            d["key"] = key;   // окно рисует иконку по ключу (з мережі / у мережу / сонце / розетка)
            d["v"] = Math.Round(kwh.Value, kwh.Value < 100 ? 1 : 0);
            l.Add(d);
        }

        // PV inputs with power right now (fresh: last 6 min); empty when nothing is on the inputs
        public List<object> PvList()
        {
            List<object> l = new List<object>();
            if (pvInputs == null || (DateTime.Now - pvGot).TotalMinutes > 6) return l;
            foreach (PvInput p in pvInputs)
            {
                if (p.Power < 1) continue;
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["n"] = p.N; d["w"] = Math.Round(p.Power); d["v"] = Math.Round(p.Volt, 1); d["a"] = Math.Round(p.Amp, 1);
                l.Add(d);
            }
            return l;
        }

        public double PvSum()
        {
            if (pvInputs == null || (DateTime.Now - pvGot).TotalMinutes > 6) return 0;
            double sum = 0;
            foreach (PvInput p in pvInputs) sum += p.Power;
            return sum;
        }

        public static string Dur(double hours)
        {
            int min = (int)Math.Round(hours * 60 / 5.0) * 5;
            if (min < 5) min = 5;
            if (min >= 100 * 60) return "99+ " + Lang.T("w_a_hm").Split(' ')[1];
            if (min < 60) return Lang.T("w_a_min").Replace("{0}", min.ToString(CultureInfo.InvariantCulture));
            return Lang.T("w_a_hm").Replace("{0}", (min / 60).ToString(CultureInfo.InvariantCulture)).Replace("{1}", (min % 60).ToString("00", CultureInfo.InvariantCulture));
        }

        // from the grid right now, W (minus = out to the grid): the inverter's grid side + the backup outlet when the grid feeds it
        public double? GridIn()
        {
            if (last == null || !last.Grid.HasValue) return null;
            double g = last.Grid.Value, b = last.Backup ?? 0;
            if (g < -5) return -g + b;
            if (g > 5) return -g;
            return TrendCode() == "discharging" ? 0 : b;
        }

        // "full" / "charging" / "discharging" / "": the powers first (right now), then the charge going up / down in the last 30 minutes
        public string TrendCode()
        {
            if (last == null) return "";
            if (last.Soc >= 100) return "full";
            string f = FlowCode();
            if (f != "") return f;
            if (dir != 0 && (DateTime.Now - dirAt).TotalMinutes < 30) return dir > 0 ? "charging" : "discharging";
            return "";
        }

        public string Trend()
        {
            string c = TrendCode();
            return c == "" ? "" : Lang.T(c);
        }

        public string StatusLine()
        {
            if (last == null) return fails > 0 ? Lang.T("offline") : Lang.T("searching");
            string s = Lang.Pct(last.Soc);
            string t = Trend();
            if (t.Length > 0) s += " · " + t;
            if (fails >= 3) s += " · " + Lang.T("offline");
            return s;
        }

        public string PowerLine()
        {
            if (last == null || !last.Ok) return "";
            List<string> parts = new List<string>();
            if (last.Grid.HasValue) parts.Add(Lang.T("grid") + " " + Watts(last.Grid.Value));
            if (last.Backup.HasValue && last.Backup.Value != 0) parts.Add(Lang.T("backup") + " " + Watts(last.Backup.Value));
            if (last.Solar.HasValue && last.Solar.Value != 0) parts.Add(Lang.T("solar") + " " + Watts(last.Solar.Value));
            return string.Join(" · ", parts.ToArray());
        }

        static string Watts(double w)
        {
            return Math.Round(w).ToString(CultureInfo.InvariantCulture) + " W";
        }

        public string UpdatedLine()
        {
            return last == null ? "" : Lang.F("updated", last.At.ToString("HH:mm", CultureInfo.InvariantCulture));
        }

        // the same station: by MAC when both are known, else by address
        public bool Is(Device d)
        {
            if (Cfg.Mac.Length > 0 && !string.IsNullOrEmpty(d.Mac)) return string.Equals(Cfg.Mac, d.Mac, StringComparison.OrdinalIgnoreCase);
            return Cfg.Ip == d.Ip && Cfg.Port == d.Port;
        }
    }
}
