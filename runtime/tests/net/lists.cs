using System; using System.Collections; using System.Linq;
class T { static int bad; static string S(Array a) { return a.GetType().GetElementType().Name + " " + string.Join(",", a.Cast<object>().Select(x => x == null ? "none" : x.ToString())); }
 static void Is(string n, string want, Func<string> f) { string r; try { r = f(); } catch (Exception e) { r = e.GetType().Name; } if (r != want) bad++; Console.WriteLine((r == want ? "ok    " : "WRONG ") + n + ": " + r); }
 static void Main() { var some = new object[] { null, 5 };
  Is("list with an empty place to int?[]", "Nullable`1 none,5", () => S(new ArrayList(some).ToArray(typeof(int?))));
  Is("copy to int?[]", "Nullable`1 none,5", () => { var d = new int?[2]; Array.Copy(some, d, 2); return S(d); });
  Is("copy to DateTime?[]", "Nullable`1 none", () => { var d = new DateTime?[1]; new object[1].CopyTo(d, 0); return S(d); });
  Is("copy to int[]: refused", "InvalidCastException", () => { var d = new int[2]; Array.Copy(some, d, 2); return S(d); });
  Is("copy without gaps to int[]", "Int32 4,5", () => { var d = new int[2]; Array.Copy(new object[] { 4, 5 }, d, 2); return S(d); });
  Is("text into int?[]: refused", "InvalidCastException", () => { var d = new int?[1]; Array.Copy(new object[] { "x" }, d, 1); return S(d); });
  Is("long into int?[]: refused", "InvalidCastException", () => { var d = new int?[1]; ((Array)d).SetValue(7L, 0); return S(d); });
  Is("number into int?[]", "Nullable`1 7", () => { var d = new int?[1]; ((Array)d).SetValue(7, 0); return S(d); });
  Is("copy to text", "String none,a", () => { var d = new string[2]; Array.Copy(new object[] { null, "a" }, d, 2); return S(d); });
  Is("int?[] to objects", "Object none,5", () => { var d = new object[2]; Array.Copy(new int?[] { null, 5 }, d, 2); return S(d); });
  Is("overlap", "Int32 1,1,2", () => { var d = new[] { 1, 2, 3 }; Array.Copy(d, 0, d, 1, 2); return S(d); });
  Console.WriteLine(bad == 0 ? "all ok" : bad + " WRONG"); } }
