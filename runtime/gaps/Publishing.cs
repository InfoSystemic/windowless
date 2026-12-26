using System; using System.Collections.Generic; using System.IO; using System.Linq;


// ---- publishing a customization project
// "Act as the web server's own user for a moment": on Linux the program already is that user, so there's nothing to switch.
[Body("mscorlib", "System.Security.Principal.WindowsImpersonationContext", ".ctor", "nothing")] [Body("mscorlib", "System.Security.Principal.WindowsImpersonationContext", "Undo", "nothing")]
public static class GapsForPublishing {
    // Acumatica starts its checking program as "...\bin\px.commandLine.exe". The started program looks for its libraries in its own folder, and Mono only knows a folder that ends with "/".
    [After("System", "System.Diagnostics.ProcessStartInfo", ".ctor")] public static void PlainPath(System.Diagnostics.ProcessStartInfo s, string file, string arguments) { if (file != null && file.StartsWith("/") && file.IndexOf('\\') > 0) s.FileName = file.Replace('\\', '/'); }

    // The compiler for an add-on's own code is started with the whole command line in the field for the file name. Windows accepts that, because the text begins and
    // ends with a quote. And the compiler itself is the one of this image: it knows that Mono's core library has to be read from the untouched copy.
    [First("System", "System.Diagnostics.Process", "StartWithCreateProcess")] public static int CommandLine(System.Diagnostics.Process p, System.Diagnostics.ProcessStartInfo s) {
        string f = s.FileName; int q = f.Length > 1 && f[0] == '"' ? f.IndexOf('"', 1) : -1;
        if (q > 0) { string more = f.Substring(q + 1).Trim(); f = f.Substring(1, q - 1); if (more != "") s.Arguments = (more + " " + s.Arguments).Trim(); }
        if (f.StartsWith("/") && f.IndexOf('\\') > 0) f = f.Replace('\\', '/');
        if (f.EndsWith("/roslyn/csc.exe", StringComparison.OrdinalIgnoreCase)) f = "/opt/acu-host/csc";
        if (f != s.FileName) s.FileName = f; return int.MinValue; }        // = go on as usual
}
// Joining paths. The files of an add-on are stored under Windows names ("App_RuntimeCode\\X.cs") and joined to a Linux folder. Programs compare the result, letter by letter,
// with what a folder listing says, and that uses "/": the same file looked like two, and an old version overwrote the new one. So below a Linux folder everything is written
// with "/", and a relative path that is written the Windows way goes on the Windows way.
public static class Paths {
    static string Check(string p, string name) { if (p == null) throw new ArgumentNullException(name); if (p.IndexOf('\0') >= 0) throw new ArgumentException("Illegal characters in path."); return p; }
    static string Join(string a, string b) {
        if (b.Length == 0) return a; if (a.Length == 0 || Path.IsPathRooted(b)) return b; char end = a[a.Length - 1]; bool linux = a[0] == '/';
        string r = end == '/' || end == '\\' || end == ':' ? a + b : a + (!linux && a.IndexOf('\\') >= 0 ? "\\" : "/") + b; return linux && r.IndexOf('\\') >= 0 ? r.Replace('\\', '/') : r; }
    [Gap("mscorlib", "System.IO.Path", "Combine")] public static string Combine(string path1, string path2) { return Join(Check(path1, "path1"), Check(path2, "path2")); }
    [Gap("mscorlib", "System.IO.Path", "Combine")] public static string Combine(string path1, string path2, string path3) { return Join(Join(Check(path1, "path1"), Check(path2, "path2")), Check(path3, "path3")); }
    [Gap("mscorlib", "System.IO.Path", "Combine")] public static string Combine(string path1, string path2, string path3, string path4) { return Join(Join(Join(Check(path1, "path1"), Check(path2, "path2")), Check(path3, "path3")), Check(path4, "path4")); }
    [Gap("mscorlib", "System.IO.Path", "Combine")] public static string Combine(string[] paths) { if (paths == null) throw new ArgumentNullException("paths"); string r = ""; foreach (var p in paths) Check(p, "One of the paths is null"); foreach (var p in paths) r = Join(r, p); return r; }
}
// A design-time class. It never runs on a server, but two types in PX.Web.UI.Design are built on it, and the check of a project lists all types.
namespace System.Web.UI.Design.WebControls { [Forward("System.Design")] public class PreviewControlDesigner : System.Web.UI.Design.ControlDesigner { protected override bool UsePreviewControl { get { return true; } } } }
// Pictures with a transparent background, saved as GIF: Mono drops the transparency and what is left is black (the company logo on every printed invoice).
// Half-transparent edges are blended with white; the clear parts get a colour of their own, and the GIF says that this colour is transparent.
public static class ClearGif {
    static System.Drawing.Imaging.ImageCodecInfo Codec(System.Drawing.Imaging.ImageFormat f) { return System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders().FirstOrDefault(c => c.FormatID == f.Guid); }
    [Gap("System.Drawing", "System.Drawing.Image", "Save")] public static void Save(System.Drawing.Image i, Stream s, System.Drawing.Imaging.ImageFormat f) {
        var codec = Codec(f); if (codec == null) throw new ArgumentException("No codec available for format:" + f.Guid);
        if (f.Guid != System.Drawing.Imaging.ImageFormat.Gif.Guid || (i.Flags & 2) == 0 || !(i is System.Drawing.Bitmap)) { i.Save(s, codec, null); return; }
        var all = new System.Drawing.Rectangle(0, 0, i.Width, i.Height); var argb = System.Drawing.Imaging.PixelFormat.Format32bppArgb; int none = 0;
        using (var from = new System.Drawing.Bitmap(i.Width, i.Height, argb)) using (var to = new System.Drawing.Bitmap(i.Width, i.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) {
            using (var g = System.Drawing.Graphics.FromImage(from)) g.DrawImage(i, all, 0, 0, i.Width, i.Height, System.Drawing.GraphicsUnit.Pixel);
            var a = from.LockBits(all, System.Drawing.Imaging.ImageLockMode.ReadOnly, argb); var b = to.LockBits(all, System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            var x = new byte[a.Stride * i.Height]; var y = new byte[b.Stride * i.Height]; System.Runtime.InteropServices.Marshal.Copy(a.Scan0, x, 0, x.Length);
            for (int r = 0; r < i.Height; r++) for (int c = 0; c < i.Width; c++) { int p = r * a.Stride + c * 4, q = r * b.Stride + c * 3, w = x[p + 3];
                if (w < 128) { y[q] = 255; y[q + 1] = 0; y[q + 2] = 255; none++; } else for (int k = 0; k < 3; k++) y[q + k] = (byte)((x[p + k] * w + 255 * (255 - w)) / 255); }
            System.Runtime.InteropServices.Marshal.Copy(y, 0, b.Scan0, y.Length); from.UnlockBits(a); to.UnlockBits(b); to.SetResolution(i.HorizontalResolution, i.VerticalResolution);
            var m = new MemoryStream(); to.Save(m, codec, null); var gif = m.ToArray(); int table = (gif[10] & 0x80) != 0 ? 1 << ((gif[10] & 7) + 1) : 0, best = -1, far = 3 * 40 * 40;
            for (int k = 0; k < table; k++) { int r = 255 - gif[13 + 3 * k], g = gif[14 + 3 * k], d = 255 - gif[15 + 3 * k], n = r * r + g * g + d * d; if (n < far) { far = n; best = k; } }
            if (none == 0 || best < 0) { s.Write(gif, 0, gif.Length); return; }
            int end = 13 + 3 * table; s.Write(new byte[] { 71, 73, 70, 56, 57, 97 }, 0, 6); s.Write(gif, 6, end - 6); s.Write(new byte[] { 0x21, 0xF9, 4, 1, 0, 0, (byte)best, 0 }, 0, 8); s.Write(gif, end, gif.Length - end);
        }
    }
}
