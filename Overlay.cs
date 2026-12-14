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
        public Func<byte[]> Frame;          // PNG of the current overlay (one big picture)
        public Func<string> State;          // or: JSON list of small boxes ...
        public Func<string, byte[]> Box;    // ... and the PNG of one box
        public Func<string> State2;         // newer page: boxes can be cut out ("c") or be text ("t")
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
                    if (path.StartsWith("/state2") && State2 != null)
                    {
                        string js = null;
                        try { js = State2(); } catch { }
                        Write(ns, "200 OK", "application/json", Encoding.UTF8.GetBytes(js ?? "{\"w\":0,\"h\":0,\"boxes\":[]}"));
                    }
                    else if (path.StartsWith("/state") && State != null)
                    {
                        string js = null;
                        try { js = State(); } catch { }
                        Write(ns, "200 OK", "application/json", Encoding.UTF8.GetBytes(js ?? "{\"w\":0,\"h\":0,\"boxes\":[]}"));
                    }
                    else if (path.StartsWith("/box/") && Box != null)
                    {
                        string k = path.Substring(5);
                        int q = k.IndexOf('/'); if (q >= 0) k = k.Substring(0, q);
                        byte[] png = null;
                        try { png = Box(Uri.UnescapeDataString(k)); } catch { }
                        byte[] body = png ?? Empty();
                        bool jpg = body.Length > 2 && body[0] == 0xFF && body[1] == 0xD8;
                        Write(ns, "200 OK", jpg ? "image/jpeg" : "image/png", body);
                    }
                    else if (path.StartsWith("/frame"))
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
            if (State2 != null) return BoxPage2();
            if (State != null) return BoxPage();
            return "<!DOCTYPE html><html><head><meta charset='utf-8'><title>" + Title + "</title><style>" +
                   "html,body{margin:0;padding:0;background:transparent;overflow:hidden;width:100%;height:100%}" +
                   "img{position:absolute;left:0;top:0;width:100%;height:100%;object-fit:contain}</style></head><body>" +
                   "<img id='f' alt=''><script>" +
                   "var img=document.getElementById('f'),last=null;" +
                   "function next(){fetch('/frame?'+Date.now(),{cache:'no-store'}).then(function(r){return r.blob();})" +
                   ".then(function(b){var u=URL.createObjectURL(b);img.onload=function(){if(last)URL.revokeObjectURL(last);last=u;setTimeout(next,90);};img.src=u;})" +
                   ".catch(function(){setTimeout(next,1000);});}next();" +
                   "</script></body></html>";
        }

        // boxes page: only the small timer boxes are sent, and only when they change - no lag
        string BoxPage()
        {
            return "<!DOCTYPE html><html><head><meta charset='utf-8'><title>" + Title + "</title><style>" +
                   "html,body{margin:0;padding:0;background:transparent;overflow:hidden;width:100%;height:100%}" +
                   "#r{position:absolute;left:0;top:0;transform-origin:0 0}#r img{position:absolute;image-rendering:auto}</style></head><body>" +
                   "<div id='r'></div><script>" +
                   "var root=document.getElementById('r'),imgs={};" +
                   "function apply(st){" +
                   " if(st.w>0&&st.h>0){var s=Math.min(window.innerWidth/st.w,window.innerHeight/st.h);" +
                   "  root.style.width=st.w+'px';root.style.height=st.h+'px';root.style.transform='scale('+s+')';}" +
                   " var seen={};" +
                   " for(var i=0;i<st.boxes.length;i++){var b=st.boxes[i];seen[b.k]=1;var im=imgs[b.k];" +
                   "  if(!im){im=document.createElement('img');root.appendChild(im);imgs[b.k]=im;}" +
                   "  var src='/box/'+encodeURIComponent(b.k)+'/'+b.v+'.png';if(im.getAttribute('src')!==src)im.setAttribute('src',src);" +
                   "  im.style.left=b.x+'px';im.style.top=b.y+'px';im.style.width=b.w+'px';im.style.height=b.h+'px';im.style.opacity=(b.o===undefined?1:b.o);}" +
                   " for(var k in imgs){if(!seen[k]){root.removeChild(imgs[k]);delete imgs[k];}}}" +
                   "function tick(){fetch('/state?'+Date.now(),{cache:'no-store'}).then(function(r){return r.json();})" +
                   ".then(function(st){apply(st);setTimeout(tick,100);}).catch(function(){setTimeout(tick,1000);});}tick();" +
                   "</script></body></html>";
        }

        // pictures are only loaded when they change; the marked area is cut out of a picture already loaded,
        // and the size label is text - so while you drag, only a few numbers travel, ~30 times a second
        string BoxPage2()
        {
            return "<!DOCTYPE html><html><head><meta charset='utf-8'><title>" + Title + "</title><style>" +
                   "html,body{margin:0;padding:0;background:transparent;overflow:hidden;width:100%;height:100%}" +
                   "#r{position:absolute;left:0;top:0;transform-origin:0 0}#r img{position:absolute}" +
                   "#r div{position:absolute;white-space:nowrap;background:rgba(20,20,24,.75);color:#fff;font:bold 12px 'Segoe UI',sans-serif;padding:4px 10px}" +
                   "</style></head><body><div id='r'></div><script>" +
                   "var root=document.getElementById('r'),els={};" +
                   "function apply(st){" +
                   " if(st.w>0&&st.h>0){var s=Math.min(window.innerWidth/st.w,window.innerHeight/st.h);" +
                   "  root.style.width=st.w+'px';root.style.height=st.h+'px';root.style.transform='scale('+s+')';}" +
                   " var seen={};" +
                   " for(var i=0;i<st.boxes.length;i++){var b=st.boxes[i];seen[b.k]=1;var el=els[b.k];" +
                   "  if(!el){el=document.createElement(b.t!==undefined?'div':'img');root.appendChild(el);els[b.k]=el;}" +
                   "  if(b.t!==undefined){if(el.textContent!==b.t)el.textContent=b.t;}" +
                   "  else{var src='/box/'+encodeURIComponent(b.k)+'/'+b.v+'.png';if(el.getAttribute('src')!==src)el.setAttribute('src',src);" +
                   "   el.style.width=b.w+'px';el.style.height=b.h+'px';}" +
                   "  el.style.left=b.x+'px';el.style.top=b.y+'px';" +
                   "  if(b.c){el.style.clipPath='inset('+b.c[1]+'px '+(b.w-b.c[0]-b.c[2])+'px '+(b.h-b.c[1]-b.c[3])+'px '+b.c[0]+'px)';}else if(el.style.clipPath)el.style.clipPath='';}" +
                   " for(var k in els){if(!seen[k]){root.removeChild(els[k]);delete els[k];}}}" +
                   "function tick(){fetch('/state2?'+Date.now(),{cache:'no-store'}).then(function(r){return r.json();})" +
                   ".then(function(st){apply(st);setTimeout(tick,30);}).catch(function(){setTimeout(tick,1000);});}tick();" +
                   "</script></body></html>";
        }

        public static byte[] Jpeg(Bitmap b, long quality)
        {
            ImageCodecInfo codec = null;
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") codec = c;
            using (MemoryStream ms = new MemoryStream())
            using (EncoderParameters ep = new EncoderParameters(1))
            {
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
                b.Save(ms, codec, ep);
                return ms.ToArray();
            }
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
