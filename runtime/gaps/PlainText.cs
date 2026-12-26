using System;

// ---- comparing plain names. "Does this name end with that one?" is answered by Mono with all rules of a language: it walks the whole text backwards, letter by letter, through its
// sorting tables. Acumatica asks that for every table name against every other one before the first report (3 minutes). Microsoft's own open .NET has a shortcut for this: in English or
// neutral language, texts of plain characters are simply compared. The same here; anything else (accents, hyphens, apostrophes, control characters, other languages) still goes to Mono's rules.
[AttributeUsage(AttributeTargets.Method)] public sealed class FirstAttribute : Attribute { public FirstAttribute(string assembly, string type, string method) { } }     // runs before the method there; int.MinValue means "carry on"
public static class PlainText {
    const int Ask = int.MinValue;                                                    // "Mono shall answer this one"
    static bool Plain(char c) { return c >= ' ' && c < 127 && c != '-' && c != '\''; }
    static char Low(char c) { return c >= 'A' && c <= 'Z' ? (char)(c + 32) : c; }
    static bool English(System.Globalization.CompareInfo c) { string n = c.Name; return n.Length == 0 || n.Length >= 2 && n[0] == 'e' && n[1] == 'n' && (n.Length == 2 || n[2] == '-'); }
    static bool Mine(System.Globalization.CompareInfo c, string s, string t, System.Globalization.CompareOptions o) { return s != null && t != null && t.Length > 0 && (o & ~System.Globalization.CompareOptions.IgnoreCase) == 0 && English(c); }
    [First("mscorlib", "System.Globalization.CompareInfo", "IsSuffix")] public static int Ends(System.Globalization.CompareInfo c, string s, string t, System.Globalization.CompareOptions o) {
        if (!Mine(c, s, t, o)) return Ask; bool any = o != 0, same = s.Length >= t.Length;
        for (int i = s.Length - 1, k = t.Length - 1; k >= 0; i--, k--) { if (!Plain(t[k])) return Ask; if (i < 0) continue; if (!Plain(s[i])) return Ask; if (s[i] != t[k] && !(any && Low(s[i]) == Low(t[k]))) same = false; }
        return same ? 1 : 0;
    }
    [First("mscorlib", "System.Globalization.CompareInfo", "IsPrefix")] public static int Begins(System.Globalization.CompareInfo c, string s, string t, System.Globalization.CompareOptions o) {
        if (!Mine(c, s, t, o)) return Ask; bool any = o != 0, same = s.Length >= t.Length;
        for (int k = 0; k < t.Length; k++) { if (!Plain(t[k])) return Ask; if (k >= s.Length) continue; if (!Plain(s[k])) return Ask; if (s[k] != t[k] && !(any && Low(s[k]) == Low(t[k]))) same = false; }
        return !same ? 0 : s.Length > t.Length && !Plain(s[t.Length]) ? Ask : 1;     // an accent as a character of its own may follow
    }
    [First("mscorlib", "System.Globalization.CompareInfo", "internal_index_switch")] public static int Find(System.Globalization.CompareInfo c, string s, int at, int count, string t, System.Globalization.CompareOptions o, bool first) {
        if (!Mine(c, s, t, o) || count <= 0) return Ask; bool any = o != 0; int from = first ? at : at - count + 1, to = from + count; if (from < 0 || to > s.Length) return Ask;
        for (int k = 0; k < t.Length; k++) if (!Plain(t[k])) return Ask;
        for (int i = from; i < to; i++) if (!Plain(s[i])) return Ask;
        if (to < s.Length && !Plain(s[to])) return Ask;
        for (int n = to - t.Length - from; n >= 0; n--) { int i = first ? to - t.Length - n : from + n, k = 0; while (k < t.Length && (s[i + k] == t[k] || any && Low(s[i + k]) == Low(t[k]))) k++; if (k == t.Length) return i; }
        return -1;
    }
}
