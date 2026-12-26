// PlainText (gaps/PlainText.cs) must give the same answers as Mono's own rules: 6 million random texts, run with the untouched core library
using System; using System.Collections.Generic; using System.Globalization; using System.Linq;
public static class Test {
    static string Rnd(Random r, string abc, int max) { var c = new char[r.Next(max + 1)]; for (int i = 0; i < c.Length; i++) c[i] = abc[r.Next(abc.Length)]; return new string(c); }
    public static int Main() {
        string[] cultures = { "", "en-US", "en-GB", "de-DE", "es-MX", "cs-CZ", "da-DK", "tr-TR", "hu-HU" }; string[] abc = { "aAbB", "ab_.1 ", "ab-'", "aA\u0301e", "PXarT.0_", "AEae\u00e6\u00c6s\u00df", "a\u00adb\0", "chCH", "iI\u0131\u0130", " !\"#$%&()*+,./:;<=>?@[\\]^_`{|}~aZ09" };
        long asked = 0, mine = 0, bad = 0; var r = new Random(42); var opts = new[] { CompareOptions.None, CompareOptions.IgnoreCase, CompareOptions.IgnoreNonSpace, CompareOptions.IgnoreSymbols, CompareOptions.Ordinal, CompareOptions.OrdinalIgnoreCase }; var per = new Dictionary<string, long>();
        for (int n = 0; n < 1500000; n++) {
            string cn = cultures[r.Next(r.Next(2) == 0 ? 3 : cultures.Length)]; var c = CultureInfo.GetCultureInfo(cn).CompareInfo; string a = abc[r.Next(abc.Length)], s = Rnd(r, a, 14), t = Rnd(r, a, 4); if (r.Next(4) == 0 && s.Length > 3) t = r.Next(2) == 0 ? s.Substring(s.Length - 2) : s.Substring(0, 3); if (r.Next(9) == 0) t = t.ToUpperInvariant(); var o = opts[r.Next(3) > 0 ? r.Next(2) : r.Next(opts.Length)];
            int e = PlainText.Ends(c, s, t, o), b = PlainText.Begins(c, s, t, o), f = int.MinValue, l = int.MinValue, at = 0, cnt = 0; if (s.Length > 0) { at = r.Next(s.Length); cnt = r.Next(s.Length - at + 1); f = PlainText.Find(c, s, at, cnt, t, o, true); l = PlainText.Find(c, s, at, Math.Min(cnt, at + 1), t, o, false); }
            Action<string, int, Func<int>> chk = (w, got, real) => { if (got == int.MinValue) { asked++; return; } mine++; long z; per.TryGetValue(cn + "|" + w, out z); per[cn + "|" + w] = z + 1; int x = real(); if (x != got) { if (bad++ < 25) Console.WriteLine("DIFFERENT " + w + " [" + cn + "] " + o + " '" + s + "' '" + t + "' at " + at + "," + cnt + ": mine " + got + ", Mono " + x); } };
            chk("ends", e, () => c.IsSuffix(s, t, o) ? 1 : 0); chk("begins", b, () => c.IsPrefix(s, t, o) ? 1 : 0); chk("first", f, () => c.IndexOf(s, t, at, cnt, o)); chk("last", l, () => c.LastIndexOf(s, t, at, Math.Min(cnt, at + 1), o));
        }
        Console.WriteLine("answered here " + mine + ", passed on to Mono " + asked + ", different " + bad); foreach (var k in per.Keys.OrderBy(q => q)) Console.Write(k + " " + per[k] + "; "); Console.WriteLine();
        var names = Enumerable.Range(0, 4000).Select(i => "PX.Objects.AR.ARSomeTable" + i).ToArray(); var ci = CultureInfo.GetCultureInfo("en-US").CompareInfo; var w1 = System.Diagnostics.Stopwatch.StartNew(); int hit = 0; for (int i = 0; i < 100000; i++) if (ci.IsSuffix(names[i % 4000], "SomeTable17", 0)) hit++; w1.Stop();
        var w2 = System.Diagnostics.Stopwatch.StartNew(); int hit2 = 0; for (int i = 0; i < 100000; i++) if (PlainText.Ends(ci, names[i % 4000], "SomeTable17", 0) == 1) hit2++; w2.Stop(); Console.WriteLine("100,000 endings: Mono " + w1.ElapsedMilliseconds + " ms, here " + w2.ElapsedMilliseconds + " ms; hits " + hit + " " + hit2); return bad == 0 ? 0 : 1;
    }
}
