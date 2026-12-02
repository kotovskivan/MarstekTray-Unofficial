// Marstek Tray (unofficial) — tiny HTTP server for the app window, 127.0.0.1 only (TcpListener: no http.sys, no admin rights).
// Taken from our Heat Soundtrack (src/Http.cs), file serving removed.
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Req
{
    public string Method, Path, RawQuery;
    public NameValueCollection Q = new NameValueCollection();
    public Dictionary<string, string> H = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public long Length;
    public Stream Body;           // ровно Length байт
    public string Text() { var b = new byte[Length]; int o = 0; while (o < Length) { int n = Body.Read(b, o, (int)Length - o); if (n <= 0) break; o += n; } return Encoding.UTF8.GetString(b, 0, o); }
    public Dictionary<string, object> JsonBody() { string t = Text(); if (string.IsNullOrWhiteSpace(t)) return new Dictionary<string, object>(); return new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string, object>>(t) ?? new Dictionary<string, object>(); }
}

class Resp
{
    readonly Stream s; public bool Sent;
    public Resp(Stream s) { this.s = s; }
    void Head(int code, string type, long len, IDictionary<string, string> extra)
    {
        var sb = new StringBuilder("HTTP/1.1 " + code + " " + (code == 200 ? "OK" : code == 206 ? "Partial Content" : code == 404 ? "Not Found" : code == 416 ? "Range Not Satisfiable" : "Error") + "\r\n");
        sb.Append("Content-Type: " + type + "\r\nContent-Length: " + len + "\r\nConnection: close\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\n");
        if (extra != null) foreach (var kv in extra) sb.Append(kv.Key + ": " + kv.Value + "\r\n");
        sb.Append("\r\n");
        byte[] h = Encoding.ASCII.GetBytes(sb.ToString());
        s.Write(h, 0, h.Length); Sent = true;
    }
    public void Bytes(int code, string type, byte[] b) { Head(code, type, b.Length, null); s.Write(b, 0, b.Length); }
    public void Json(object o, int code = 200) { Bytes(code, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(o))); }
    public void Error(string msg, int code = 500) { Json(new Dictionary<string, object> { { "error", msg } }, code); }
}

class HttpServer
{
    readonly TcpListener l;
    readonly Action<Req, Resp> handler;
    public int Port { get { return ((IPEndPoint)l.LocalEndpoint).Port; } }
    public HttpServer(Action<Req, Resp> h) { handler = h; l = new TcpListener(IPAddress.Loopback, 0); l.Start(); }

    public void Serve()
    {
        while (true)
        {
            TcpClient c;
            try { c = l.AcceptTcpClient(); } catch { return; }
            var t = new Thread(() => One(c)) { IsBackground = true };
            t.Start();
        }
    }
    public void Stop() { try { l.Stop(); } catch { } }

    void One(TcpClient c)
    {
        using (c)
        {
            try
            {
                c.ReceiveTimeout = 120000; c.SendTimeout = 120000;
                var ns = c.GetStream();
                var bs = new BufferedStream(ns, 65536);
                string line = ReadLine(bs); if (string.IsNullOrEmpty(line)) return;
                string[] p = line.Split(' ');
                var r = new Req { Method = p[0] };
                string url = p.Length > 1 ? p[1] : "/";
                int qi = url.IndexOf('?');
                r.Path = Uri.UnescapeDataString(qi >= 0 ? url.Substring(0, qi) : url);
                r.RawQuery = qi >= 0 ? url.Substring(qi + 1) : "";
                foreach (string kv in r.RawQuery.Split('&'))
                {
                    if (kv == "") continue; int e = kv.IndexOf('=');
                    r.Q[Uri.UnescapeDataString(e >= 0 ? kv.Substring(0, e) : kv)] = e >= 0 ? Uri.UnescapeDataString(kv.Substring(e + 1).Replace('+', ' ')) : "";
                }
                while (true)
                {
                    string h = ReadLine(bs); if (string.IsNullOrEmpty(h)) break;
                    int i = h.IndexOf(':'); if (i > 0) r.H[h.Substring(0, i).Trim()] = h.Substring(i + 1).Trim();
                }
                // защита от чужих страниц: запросы только со своего адреса (Host = 127.0.0.1:порт)
                string host; r.H.TryGetValue("Host", out host);
                var resp = new Resp(ns);
                if (host != "127.0.0.1:" + Port && host != "localhost:" + Port) { resp.Bytes(403, "text/plain", Encoding.ASCII.GetBytes("forbidden")); return; }
                string cl; r.Length = r.H.TryGetValue("Content-Length", out cl) ? long.Parse(cl) : 0;
                r.Body = new LimitedStream(bs, r.Length);
                handler(r, resp);
                if (!resp.Sent) resp.Bytes(404, "text/plain", Encoding.ASCII.GetBytes("not found"));
                ns.Flush();
            }
            catch (IOException) { }
            catch (Exception e) { MarstekTray.Log.Write("http: " + e.Message); }
        }
    }

    static string ReadLine(Stream s)
    {
        var sb = new StringBuilder();
        while (true)
        {
            int b = s.ReadByte();
            if (b < 0) return sb.Length > 0 ? sb.ToString() : null;
            if (b == '\n') break;
            if (b != '\r') sb.Append((char)b);
            if (sb.Length > 16384) throw new IOException("line too long");
        }
        return sb.ToString();
    }
}

class LimitedStream : Stream
{
    readonly Stream s; long left;
    public LimitedStream(Stream s, long n) { this.s = s; left = n; }
    public override int Read(byte[] b, int o, int c) { if (left <= 0) return 0; int n = s.Read(b, o, (int)Math.Min(c, left)); left -= n; return n; }
    public override bool CanRead { get { return true; } }
    public override bool CanSeek { get { return false; } }
    public override bool CanWrite { get { return false; } }
    public override long Length { get { throw new NotSupportedException(); } }
    public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
    public override void Flush() { }
    public override long Seek(long a, SeekOrigin b) { throw new NotSupportedException(); }
    public override void SetLength(long v) { throw new NotSupportedException(); }
    public override void Write(byte[] b, int o, int c) { throw new NotSupportedException(); }
}
