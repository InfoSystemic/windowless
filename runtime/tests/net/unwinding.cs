// Clean-up code asks whether it runs because of an error (Marshal.GetExceptionCode, GetExceptionPointers), as in .NET
using System; using System.Runtime.CompilerServices; using System.Runtime.InteropServices; using System.Threading; using System.Threading.Tasks;
class P {
    static int ok, bad; static void Is(string what, object got, object want) { if (Equals(got, want)) ok++; else { bad++; Console.WriteLine("WRONG " + what + ": " + got + ", expected " + want); } }
    static bool Flying() { bool a = Marshal.GetExceptionPointers() != IntPtr.Zero, b = Marshal.GetExceptionCode() != 0; if (a != b) { bad++; Console.WriteLine("WRONG the two disagree"); } return a; }
    class Scope : IDisposable { public bool? Seen; public Action Inside; public void Dispose() { Seen = Flying(); if (Inside != null) Inside(); } }
    [MethodImpl(MethodImplOptions.NoInlining)] static void Throw(string t = "x") { throw new InvalidOperationException(t); }
    [MethodImpl(MethodImplOptions.NoInlining)] static void Use(Scope s, bool fail) { using (s) if (fail) Throw(); }
    static bool? Run(Scope s, bool fail) { try { Use(s, fail); } catch (InvalidOperationException) { } return s.Seen; }
    static int Main() {
        Is("nothing happened", Flying(), false); Is("left normally", Run(new Scope(), false), false); Is("left by an error", Run(new Scope(), true), true); Is("after that", Flying(), false); Is("the code", Code(), unchecked((int)0xE0434352));
        // an error inside the clean-up, caught there: the outer one is still flying
        bool? later = null; var s = new Scope(); s.Inside = () => { try { Throw("inner"); } catch (InvalidOperationException) { } later = Flying(); }; Run(s, true); Is("still flying after an inner error", later, true); Is("and over at the end", Flying(), false);
        // an error that leaves the clean-up and replaces the first one
        s = new Scope { Inside = () => Throw("second") }; string which = null; try { Use(s, true); } catch (InvalidOperationException e) { which = e.Message; } Is("the second error wins", which, "second"); Is("over, although the clean-up never came to its end", Flying(), false); Is("deeper in the stack too", Deep(40), false);
        // clean-up of two levels, and a scope that ends well while an error is flying
        var outer = new Scope(); var inner = new Scope(); try { using (outer) using (inner) Throw(); } catch (InvalidOperationException) { } Is("inner level", inner.Seen, true); Is("outer level", outer.Seen, true);
        // the system finds an error itself: empty reference, division, wrong cast
        var n = new Scope(); try { using (n) ((string)null).Trim(); } catch (NullReferenceException) { } Is("empty reference", n.Seen, true); n = new Scope(); int z = 0; try { using (n) z = 1 / z; } catch (DivideByZeroException) { } Is("division by zero", n.Seen, true); Is("over again", Flying(), false);
        // each thread for itself
        bool? other = null; s = new Scope(); s.Inside = () => { var t = new Thread(() => other = Flying()); t.Start(); t.Join(); }; Run(s, true); Is("another thread", other, false);
        var a = new Scope(); try { Async(a).Wait(); } catch (AggregateException) { } Is("asynchronous", a.Seen, true); Is("over after that", Flying(), false);
        // a hundred thousand times, on several threads
        int odd = 0; Parallel.For(0, 100000, i => { var q = new Scope(); if (Run(q, i % 2 == 0) != (i % 2 == 0) || Flying()) Interlocked.Increment(ref odd); }); Is("100,000 times on several threads", odd, 0);
        Console.WriteLine("clean-up on the way out: " + ok + " ok, " + bad + " wrong"); return bad;
    }
    static int Code() { int c = 0; try { try { Throw(); } finally { c = Marshal.GetExceptionCode(); } } catch (InvalidOperationException) { } return c; }
    static bool Deep(int n) { return n == 0 ? Flying() : Deep(n - 1); }
    static async Task Async(Scope s) { using (s) { await Task.Delay(5); Throw(); } }
}
