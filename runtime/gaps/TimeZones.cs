using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text;

// Time zones under their Windows names ("Pacific Standard Time"). Linux only knows "America/Los_Angeles", and it writes down every single change of the clock, while
// Windows has rules ("second Sunday in March, 2 o'clock"). Programs written for Windows read those rules, so they are worked out here from Linux's data, one set for each run
// of years with the same rule. The table of names is from the Unicode CLDR project (windowsZones.xml, Unicode License V3, https://www.unicode.org/license.txt).
public static class WindowsTimeZones {
    const string Table = "AUS Central Standard Time=Australia/Darwin;AUS Eastern Standard Time=Australia/Sydney;Afghanistan Standard Time=Asia/Kabul;Alaskan Standard Time=America/Anchorage;" +
        "Alberta Standard Time=America/Edmonton;Aleutian Standard Time=America/Adak;Altai Standard Time=Asia/Barnaul;Arab Standard Time=Asia/Riyadh;Arabian Standard Time=Asia/Dubai;" +
        "Arabic Standard Time=Asia/Baghdad;Argentina Standard Time=America/Argentina/Buenos_Aires;Astrakhan Standard Time=Europe/Astrakhan;Atlantic Standard Time=America/Halifax;" +
        "Aus Central W. Standard Time=Australia/Eucla;Azerbaijan Standard Time=Asia/Baku;Azores Standard Time=Atlantic/Azores;Bahia Standard Time=America/Bahia;Bangladesh Standard Time=Asia/Dhaka;" +
        "Belarus Standard Time=Europe/Minsk;Bougainville Standard Time=Pacific/Bougainville;British Columbia Standard Time=America/Vancouver;Canada Central Standard Time=America/Regina;" +
        "Cape Verde Standard Time=Atlantic/Cape_Verde;Caucasus Standard Time=Asia/Yerevan;Cen. Australia Standard Time=Australia/Adelaide;Central America Standard Time=America/Guatemala;" +
        "Central Asia Standard Time=Asia/Bishkek;Central Brazilian Standard Time=America/Cuiaba;Central Europe Standard Time=Europe/Budapest;Central European Standard Time=Europe/Warsaw;" +
        "Central Pacific Standard Time=Pacific/Guadalcanal;Central Standard Time (Mexico)=America/Mexico_City;Central Standard Time=America/Chicago;Chatham Islands Standard Time=Pacific/Chatham;" +
        "China Standard Time=Asia/Shanghai;Cuba Standard Time=America/Havana;Dateline Standard Time=Etc/GMT+12;E. Africa Standard Time=Africa/Nairobi;E. Australia Standard Time=Australia/Brisbane;" +
        "E. Europe Standard Time=Europe/Chisinau;E. South America Standard Time=America/Sao_Paulo;Easter Island Standard Time=Pacific/Easter;Eastern Standard Time (Mexico)=America/Cancun;" +
        "Eastern Standard Time=America/New_York;Egypt Standard Time=Africa/Cairo;Ekaterinburg Standard Time=Asia/Yekaterinburg;FLE Standard Time=Europe/Kyiv;Fiji Standard Time=Pacific/Fiji;" +
        "GMT Standard Time=Europe/London;GTB Standard Time=Europe/Bucharest;Georgian Standard Time=Asia/Tbilisi;Greenland Standard Time=America/Nuuk;Greenwich Standard Time=Atlantic/Reykjavik;" +
        "Haiti Standard Time=America/Port-au-Prince;Hawaiian Standard Time=Pacific/Honolulu;India Standard Time=Asia/Kolkata;Iran Standard Time=Asia/Tehran;Israel Standard Time=Asia/Jerusalem;" +
        "Jordan Standard Time=Asia/Amman;Kaliningrad Standard Time=Europe/Kaliningrad;Korea Standard Time=Asia/Seoul;Libya Standard Time=Africa/Tripoli;Line Islands Standard Time=Pacific/Kiritimati;" +
        "Lord Howe Standard Time=Australia/Lord_Howe;Magadan Standard Time=Asia/Magadan;Magallanes Standard Time=America/Punta_Arenas;Manitoba Standard Time=America/Winnipeg;" +
        "Marquesas Standard Time=Pacific/Marquesas;Mauritius Standard Time=Indian/Mauritius;Middle East Standard Time=Asia/Beirut;Montevideo Standard Time=America/Montevideo;" +
        "Morocco Standard Time=Africa/Casablanca;Mountain Standard Time (Mexico)=America/Mazatlan;Mountain Standard Time=America/Denver;Myanmar Standard Time=Asia/Yangon;" +
        "N. Central Asia Standard Time=Asia/Novosibirsk;Namibia Standard Time=Africa/Windhoek;Nepal Standard Time=Asia/Kathmandu;New Zealand Standard Time=Pacific/Auckland;" +
        "Newfoundland Standard Time=America/St_Johns;Norfolk Standard Time=Pacific/Norfolk;North Asia East Standard Time=Asia/Irkutsk;North Asia Standard Time=Asia/Krasnoyarsk;" +
        "North Korea Standard Time=Asia/Pyongyang;Omsk Standard Time=Asia/Omsk;Pacific SA Standard Time=America/Santiago;Pacific Standard Time (Mexico)=America/Tijuana;Pacific Standard Time=America/Los_Angeles;" +
        "Pakistan Standard Time=Asia/Karachi;Paraguay Standard Time=America/Asuncion;Qyzylorda Standard Time=Asia/Qyzylorda;Romance Standard Time=Europe/Paris;Russia Time Zone 10=Asia/Srednekolymsk;" +
        "Russia Time Zone 11=Asia/Kamchatka;Russia Time Zone 3=Europe/Samara;Russian Standard Time=Europe/Moscow;SA Eastern Standard Time=America/Cayenne;SA Pacific Standard Time=America/Bogota;" +
        "SA Western Standard Time=America/La_Paz;SE Asia Standard Time=Asia/Bangkok;Saint Pierre Standard Time=America/Miquelon;Sakhalin Standard Time=Asia/Sakhalin;Samoa Standard Time=Pacific/Apia;" +
        "Sao Tome Standard Time=Africa/Sao_Tome;Saratov Standard Time=Europe/Saratov;Singapore Standard Time=Asia/Singapore;South Africa Standard Time=Africa/Johannesburg;South Sudan Standard Time=Africa/Juba;" +
        "Sri Lanka Standard Time=Asia/Colombo;Sudan Standard Time=Africa/Khartoum;Syria Standard Time=Asia/Damascus;Taipei Standard Time=Asia/Taipei;Tasmania Standard Time=Australia/Hobart;" +
        "Tocantins Standard Time=America/Araguaina;Tokyo Standard Time=Asia/Tokyo;Tomsk Standard Time=Asia/Tomsk;Tonga Standard Time=Pacific/Tongatapu;Transbaikal Standard Time=Asia/Chita;" +
        "Turkey Standard Time=Europe/Istanbul;Turks And Caicos Standard Time=America/Grand_Turk;US Eastern Standard Time=America/Indiana/Indianapolis;US Mountain Standard Time=America/Phoenix;UTC+12=Etc/GMT-12;" +
        "UTC+13=Etc/GMT-13;UTC-02=Etc/GMT+2;UTC-08=Etc/GMT+8;UTC-09=Etc/GMT+9;UTC-11=Etc/GMT+11;UTC=Etc/UTC;Ulaanbaatar Standard Time=Asia/Ulaanbaatar;Venezuela Standard Time=America/Caracas;" +
        "Vladivostok Standard Time=Asia/Vladivostok;Volgograd Standard Time=Europe/Volgograd;W. Australia Standard Time=Australia/Perth;W. Central Africa Standard Time=Africa/Lagos;" +
        "W. Europe Standard Time=Europe/Berlin;W. Mongolia Standard Time=Asia/Hovd;West Asia Standard Time=Asia/Tashkent;West Bank Standard Time=Asia/Hebron;West Pacific Standard Time=Pacific/Port_Moresby;" +
        "Yakutsk Standard Time=Asia/Yakutsk;Yukon Standard Time=America/Whitehorse;";
    static readonly Dictionary<string, string> names = Table.Split(new[]{';'}, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('=')).ToDictionary(x => x[0], x => x[1], StringComparer.OrdinalIgnoreCase);

    [First("mscorlib", "System.TimeZoneInfo", "TryGetTimeZoneFromLocalMachine")] public static int Find(string id, out TimeZoneInfo zone, out Exception error) {
        zone = null; error = null; string world; if (id == null || !names.TryGetValue(id, out world)) return int.MinValue;     // = go on as usual
        try { zone = Make(names.Keys.First(k => k.Equals(id, StringComparison.OrdinalIgnoreCase)), world); return 0; } catch (Exception) { return int.MinValue; } }

    // Mono turns every rule into "from this day to that day" before it hands them out. That is right for Linux's own zones, but it ruins rules that already say "second Sunday".
    static readonly FieldInfo kept = typeof(TimeZoneInfo).GetField("_adjustmentRules", BindingFlags.NonPublic | BindingFlags.Instance); static readonly PropertyInfo days = typeof(TimeZoneInfo.AdjustmentRule).GetProperty("NoDaylightTransitions", BindingFlags.NonPublic | BindingFlags.Instance);
    [Gap("mscorlib", "System.TimeZoneInfo", "GetAdjustmentRules")] public static TimeZoneInfo.AdjustmentRule[] Rules(TimeZoneInfo zone) { var r = (TimeZoneInfo.AdjustmentRule[])kept.GetValue(zone); return r == null ? new TimeZoneInfo.AdjustmentRule[0] : r.Select(x => (bool)days.GetValue(x, null) ? Filled(x, zone) : x).ToArray(); }
    static TimeZoneInfo.AdjustmentRule Filled(TimeZoneInfo.AdjustmentRule r, TimeZoneInfo zone) { Func<DateTime, DateTime> local = d => d.Kind == DateTimeKind.Utc ? new DateTime(TimeZoneInfo.ConvertTime(d, zone).Ticks) : d; Func<DateTime, TimeZoneInfo.TransitionTime> day = d => TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, d.Hour, d.Minute, d.Second), d.Month, d.Day);
        DateTime a = local(r.DateStart), b = local(r.DateEnd); return TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(a.Date, b.Date, r.DaylightDelta, day(a), day(b)); }

    // One change of the clock: when (as the clock on the wall shows it just before), and from which offset to which
    struct Change { public DateTime Wall; public int From, To; public bool ToSummer; }
    static int Int(byte[] b, int p) { return b[p] << 24 | b[p + 1] << 16 | b[p + 2] << 8 | b[p + 3]; }
    static long Long(byte[] b, int p) { return (long)Int(b, p) << 32 | (uint)Int(b, p + 4); }
    static readonly DateTime epoch = new DateTime(1970, 1, 1);

    static List<Change> Read(string world, out int nowBase) {                       // the file format is RFC 8536
        var b = File.ReadAllBytes("/usr/share/zoneinfo/" + world); if (b[0] != 'T' || b[4] < (byte)'2') throw new InvalidDataException();
        int first = 44 + Int(b, 32) * 5 + Int(b, 36) * 6 + Int(b, 40) + Int(b, 28) * 8 + Int(b, 24) + Int(b, 20), p = first;       // skip the old 32-bit half
        int leaps = Int(b, p + 28), times = Int(b, p + 32), types = Int(b, p + 36), chars = Int(b, p + 40), std = Int(b, p + 24), ut = Int(b, p + 20); p += 44;
        Func<int, int> type = i => b[p + times * 8 + i], offset = t => Int(b, p + times * 9 + t * 6); Func<int, bool> summer = t => b[p + times * 9 + t * 6 + 4] != 0;
        var l = new List<Change>(); int was = Enumerable.Range(0, types).FirstOrDefault(t => !summer(t));
        for (int i = 0; i < times; i++) { long at = Long(b, p + i * 8); int t = type(i); if (at > -3000000000L) l.Add(new Change { Wall = epoch.AddSeconds(at + offset(was)), From = offset(was), To = offset(t), ToSummer = summer(t) }); was = t; }
        string rule = Encoding.ASCII.GetString(b, p + times * 9 + types * 6 + chars + leaps * 12 + std + ut, b.Length - (p + times * 9 + types * 6 + chars + leaps * 12 + std + ut)).Trim('\n');
        nowBase = l.Count == 0 ? offset(0) : summer(was) ? l.Last(c => !c.ToSummer).To : offset(was);
        var parts = rule.Split(','); if (parts.Length == 3) { int s, d; Offsets(parts[0], out s, out d); nowBase = s;       // after the last change in the file this rule goes on for ever
            int from = l.Count == 0 ? 1970 : l[l.Count - 1].Wall.Year; DateTime last = l.Count == 0 ? DateTime.MinValue : l[l.Count - 1].Wall;
            for (int y = from; y <= 2037; y++) { var two = new[]{ new Change { Wall = When(parts[1], y), From = s, To = d, ToSummer = true }, new Change { Wall = When(parts[2], y), From = d, To = s } }; foreach (var c in two.OrderBy(c => c.Wall)) if (c.Wall > last.AddDays(1)) l.Add(c); } }
        else if (rule != "") { int s, d; Offsets(rule, out s, out d); nowBase = s; }
        return l; }
    static void Offsets(string s, out int standard, out int daylight) { int p = 0; Name(s, ref p); standard = -Time(s, ref p); daylight = standard + 3600; if (p < s.Length) { Name(s, ref p); if (p < s.Length) daylight = -Time(s, ref p); } }
    static void Name(string s, ref int p) { if (s[p] == '<') { while (s[p++] != '>') ; } else while (p < s.Length && char.IsLetter(s[p])) p++; }
    static int Time(string s, ref int p) { int sign = 1, v = 0, unit = 3600; if (p < s.Length && (s[p] == '-' || s[p] == '+')) { if (s[p] == '-') sign = -1; p++; } while (true) { int n = 0; while (p < s.Length && char.IsDigit(s[p])) n = n * 10 + s[p++] - '0'; v += n * unit; unit /= 60; if (p < s.Length && s[p] == ':' && unit > 0) p++; else return sign * v; } }
    static DateTime When(string s, int year) { var a = s.Split('/'); int p = 0, t = a.Length > 1 ? Time(a[1], ref p) : 7200; if (a[0][0] != 'M') throw new NotSupportedException(s); var m = a[0].Substring(1).Split('.').Select(int.Parse).ToArray(); return Day(year, m[0], m[1], (DayOfWeek)m[2]).AddSeconds(t); }
    static DateTime Day(int year, int month, int week, DayOfWeek day) { var d = new DateTime(year, month, 1); d = d.AddDays(((int)day - (int)d.DayOfWeek + 7) % 7 + 7 * (week - 1)); while (d.Month != month) d = d.AddDays(-7); return d; }

    // The ways to say a date as "the n-th such weekday of the month" (5 = the last one)
    static IEnumerable<int> Weeks(DateTime d) { int n = (d.Day - 1) / 7 + 1; if (n < 5) yield return n; if (d.AddDays(7).Month != d.Month) yield return 5; }
    class Run { public int First, Last, Base, Delta; public DateTime Start, End; public List<int> StartWeeks, EndWeeks; }
    static bool Same(DateTime a, DateTime b) { return a.Month == b.Month && a.DayOfWeek == b.DayOfWeek && a.TimeOfDay == b.TimeOfDay; }

    static TimeZoneInfo Make(string id, string world) {
        int nowBase; var changes = Read(world, out nowBase); var runs = new List<Run>();
        for (int y = 1970; y <= 2037; y++) {
            var c = changes.Where(x => x.Wall.Year == y && x.To != x.From && Math.Abs(x.To - x.From) < 14 * 3600 && !(x.To < x.From && x.Wall < new DateTime(y, 1, 1, 0, 0, 1))).ToList(); var up = c.Where(x => x.To > x.From).ToList(); var down = c.Where(x => x.To < x.From).ToList(); var before = changes.LastOrDefault(x => x.Wall.Year <= y); var r = runs.LastOrDefault();
            var next = c.Count > 0 ? new Run { First = y, Last = y } : null;                    // the hour ahead is "summer time" here, whatever the country calls it
            if (up.Count > 0 && down.Count > 0) { next.Start = up[0].Wall; next.End = down[down.Count - 1].Wall; next.Base = up[0].From; next.Delta = up[0].To - up[0].From; }
            else if (up.Count > 0) { next.Start = up[0].Wall; next.End = new DateTime(y, 12, 31, 23, 59, 59, 999); next.Base = up[0].From; next.Delta = up[0].To - up[0].From; }       // ahead, and it stays that way
            else if (down.Count > 0) { next.Start = new DateTime(y, 1, 1); next.End = down[0].Wall; next.Base = down[0].To; next.Delta = down[0].From - down[0].To; }                       // no longer ahead
            if (next != null) { next.StartWeeks = Weeks(next.Start).ToList(); next.EndWeeks = Weeks(next.End).ToList();
                if (r != null && r.Last == y - 1 && r.Delta == next.Delta && r.Base == next.Base && Same(r.Start, next.Start) && Same(r.End, next.End) && r.StartWeeks.Intersect(next.StartWeeks).Any() && r.EndWeeks.Intersect(next.EndWeeks).Any()) { r.Last = y; r.StartWeeks = r.StartWeeks.Intersect(next.StartWeeks).ToList(); r.EndWeeks = r.EndWeeks.Intersect(next.EndWeeks).ToList(); }
                else runs.Add(next); }
            else { int then = changes.Count == 0 ? nowBase : before.Wall == default(DateTime) ? changes[0].From : before.To; if (then != nowBase) { if (r != null && r.Last == y - 1 && r.Delta == 0 && r.Base == then) r.Last = y; else runs.Add(new Run { First = y, Last = y, Base = then }); } } }
        var rules = runs.Select(Rule(nowBase)).ToArray(); string plain = id.Replace(" Standard Time", " Time"); bool any = runs.Any(r => r.Delta != 0); var o = TimeSpan.FromSeconds(nowBase);
        string shown = id == "UTC" ? "(UTC) Coordinated Universal Time" : "(UTC" + (nowBase == 0 ? "+00:00" : (nowBase < 0 ? "-" : "+") + o.ToString("hh\\:mm")) + ") " + plain;
        return TimeZoneInfo.CreateCustomTimeZone(id, o, shown, id == "UTC" ? "Coordinated Universal Time" : id, id.Replace("Standard", "Daylight"), rules.Length == 0 ? null : rules, !any && rules.Length == 0); }

    // .NET keeps "the standard time was a different one in those years" in a part of the rule that isn't public
    static readonly MethodInfo inner = typeof(TimeZoneInfo.AdjustmentRule).GetMethods(BindingFlags.NonPublic | BindingFlags.Static).FirstOrDefault(m => m.Name == "CreateAdjustmentRule" && m.GetParameters().Length == 7);
    static Func<Run, TimeZoneInfo.AdjustmentRule> Rule(int nowBase) { return r => {
        var from = r.First <= 1970 ? DateTime.MinValue.Date : new DateTime(r.First, 1, 1); var until = r.Last >= 2037 ? DateTime.MaxValue.Date : new DateTime(r.Last, 12, 31); var other = TimeSpan.FromSeconds(r.Base - nowBase);
        Func<DateTime, List<int>, TimeZoneInfo.TransitionTime> at = (d, w) => TimeZoneInfo.TransitionTime.CreateFloatingDateRule(DateTime.MinValue.Add(d.TimeOfDay), d.Month, w.Min(), d.DayOfWeek);
        var start = r.Delta != 0 ? at(r.Start, r.StartWeeks) : TimeZoneInfo.TransitionTime.CreateFixedDateRule(DateTime.MinValue, 1, 1); var end = r.Delta != 0 ? at(r.End, r.EndWeeks) : TimeZoneInfo.TransitionTime.CreateFixedDateRule(DateTime.MinValue.AddMilliseconds(1), 1, 1);
        if (other == TimeSpan.Zero || inner == null) return TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(from, until, TimeSpan.FromSeconds(r.Delta), start, end);
        return (TimeZoneInfo.AdjustmentRule)inner.Invoke(null, new object[]{ from, until, TimeSpan.FromSeconds(r.Delta), start, end, other, false }); }; }
}
