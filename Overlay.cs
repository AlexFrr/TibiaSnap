using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace TibiaSnap
{
    // A tiny web server on this PC only (127.0.0.1) for an OBS "Browser Source":
    // http://127.0.0.1:<port>/ shows a picture of the overlay with a transparent background.
    class OverlayServer
    {
        public int Port;
        public Func<byte[]> Frame;          // PNG of the current overlay
        public string Title = "Overlay";
        public volatile string Status = "Off";
        TcpListener listener;
        Thread thread;

        public bool Running { get { return listener != null; } }
        public string Url { get { return "http://127.0.0.1:" + Port + "/"; } }

        public void Start()
        {
            if (listener != null) return;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, Port);
                listener.Start();
                Status = "Running - " + Url;
            }
            catch (Exception ex) { listener = null; Status = "Couldn't start on port " + Port + ": " + ex.Message; return; }
            thread = new Thread(Accept);
            thread.IsBackground = true;
            thread.Start();
        }

        public void Stop()
        {
            try { if (listener != null) listener.Stop(); } catch { }
            listener = null;
            Status = "Off";
        }

        void Accept()
        {
            TcpListener l = listener;
            while (l != null && listener == l)
            {
                TcpClient c;
                try { c = l.AcceptTcpClient(); }
                catch { return; }
                ThreadPool.QueueUserWorkItem(_ => Serve(c));
            }
        }

        void Serve(TcpClient c)
        {
            try
            {
                using (c)
                using (NetworkStream ns = c.GetStream())
                {
                    ns.ReadTimeout = 3000;
                    StringBuilder req = new StringBuilder();
                    byte[] buf = new byte[2048];
                    while (!req.ToString().Contains("\r\n\r\n"))
                    {
                        int n = ns.Read(buf, 0, buf.Length);
                        if (n <= 0) break;
                        req.Append(Encoding.ASCII.GetString(buf, 0, n));
                        if (req.Length > 16384) break;
                    }
                    string first = req.ToString().Split('\n')[0];
                    string[] parts = first.Split(' ');
                    string path = parts.Length > 1 ? parts[1] : "/";
                    if (path.StartsWith("/frame"))
                    {
                        byte[] png = null;
                        try { png = Frame != null ? Frame() : null; } catch { }
                        if (png == null) png = Empty();
                        Write(ns, "200 OK", "image/png", png);
                    }
                    else if (path == "/" || path.StartsWith("/?") || path.StartsWith("/index"))
                        Write(ns, "200 OK", "text/html; charset=utf-8", Encoding.UTF8.GetBytes(Page()));
                    else
                        Write(ns, "404 Not Found", "text/plain", Encoding.ASCII.GetBytes("not found"));
                }
            }
            catch { }
        }

        static void Write(NetworkStream ns, string status, string type, byte[] body)
        {
            string head = "HTTP/1.1 " + status + "\r\nContent-Type: " + type + "\r\nContent-Length: " + body.Length +
                          "\r\nCache-Control: no-store\r\nAccess-Control-Allow-Origin: *\r\nConnection: close\r\n\r\n";
            byte[] h = Encoding.ASCII.GetBytes(head);
            ns.Write(h, 0, h.Length);
            ns.Write(body, 0, body.Length);
        }

        static byte[] emptyPng;
        static byte[] Empty()
        {
            if (emptyPng == null)
                using (Bitmap b = new Bitmap(1, 1, PixelFormat.Format32bppArgb))
                using (MemoryStream ms = new MemoryStream())
                {
                    b.SetPixel(0, 0, Color.Transparent);
                    b.Save(ms, ImageFormat.Png);
                    emptyPng = ms.ToArray();
                }
            return emptyPng;
        }

        // the page OBS shows: the overlay picture, refreshed about 10 times a second, stretched to the source size
        string Page()
        {
            return "<!DOCTYPE html><html><head><meta charset='utf-8'><title>" + Title + "</title><style>" +
                   "html,body{margin:0;padding:0;background:transparent;overflow:hidden;width:100%;height:100%}" +
                   "img{position:absolute;left:0;top:0;width:100%;height:100%;object-fit:fill}</style></head><body>" +
                   "<img id='f' alt=''><script>" +
                   "var img=document.getElementById('f'),last=null;" +
                   "function next(){fetch('/frame?'+Date.now(),{cache:'no-store'}).then(function(r){return r.blob();})" +
                   ".then(function(b){var u=URL.createObjectURL(b);img.onload=function(){if(last)URL.revokeObjectURL(last);last=u;setTimeout(next,90);};img.src=u;})" +
                   ".catch(function(){setTimeout(next,1000);});}next();" +
                   "</script></body></html>";
        }

        public static byte[] Png(Bitmap b)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                b.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }
}
