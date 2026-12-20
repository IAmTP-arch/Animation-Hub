using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;

namespace AnimationHub
{
    internal static class Program
    {
        private static readonly Dictionary<string, string> MimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".html", "text/html; charset=utf-8" },
            { ".css", "text/css; charset=utf-8" },
            { ".js", "application/javascript; charset=utf-8" },
            { ".json", "application/json; charset=utf-8" },
            { ".svg", "image/svg+xml" },
            { ".png", "image/png" }
        };

        [STAThread]
        private static void Main()
        {
            int port = GetFreePort();
            string baseUrl = "http://127.0.0.1:" + port + "/";
            Assembly asm = Assembly.GetExecutingAssembly();

            using (var listener = new HttpListener())
            {
                listener.Prefixes.Add(baseUrl);
                listener.Start();

                bool running = true;
                var serverThread = new Thread(() => ServeLoop(listener, asm, () => running))
                {
                    IsBackground = true
                };
                serverThread.Start();

                string tempProfile = Path.Combine(Path.GetTempPath(), "AnimationHubProfile_" + port);
                try
                {
                    Process appProc = LaunchDesktopWindow(baseUrl, tempProfile);
                    if (appProc != null)
                    {
                        appProc.WaitForExit();
                    }
                    else
                    {
                        Process.Start(new ProcessStartInfo(baseUrl) { UseShellExecute = true });
                        Thread.Sleep(600000);
                    }
                }
                finally
                {
                    running = false;
                    try { listener.Stop(); } catch { }
                    try
                    {
                        if (Directory.Exists(tempProfile))
                        {
                            Directory.Delete(tempProfile, true);
                        }
                    }
                    catch { }
                }
            }
        }

        private static void ServeLoop(HttpListener listener, Assembly asm, Func<bool> isRunning)
        {
            while (isRunning())
            {
                HttpListenerContext ctx;
                try
                {
                    ctx = listener.GetContext();
                }
                catch
                {
                    break;
                }

                try
                {
                    string rawPath = (ctx.Request.Url.AbsolutePath ?? "/").TrimStart('/');
                    if (string.IsNullOrEmpty(rawPath))
                    {
                        rawPath = "index.html";
                    }

                    // Embedded resource names use "/" normalized to "." or exact logical name
                    string resourceName = rawPath.Replace('\\', '/');
                    using (Stream stream = asm.GetManifestResourceStream(resourceName))
                    {
                        if (stream == null)
                        {
                            ctx.Response.StatusCode = 404;
                            ctx.Response.Close();
                            continue;
                        }

                        string ext = Path.GetExtension(rawPath);
                        string mime;
                        ctx.Response.ContentType = MimeTypes.TryGetValue(ext, out mime)
                            ? mime
                            : "application/octet-stream";
                        ctx.Response.Headers["Cache-Control"] = "no-cache";
                        ctx.Response.ContentLength64 = stream.Length;
                        stream.CopyTo(ctx.Response.OutputStream);
                        ctx.Response.OutputStream.Flush();
                        ctx.Response.Close();
                    }
                }
                catch
                {
                    try { ctx.Response.Close(); } catch { }
                }
            }
        }

        private static Process LaunchDesktopWindow(string url, string profileDir)
        {
            string[] candidates =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\Application\chrome.exe")
            };

            foreach (string exe in candidates)
            {
                if (File.Exists(exe))
                {
                    Directory.CreateDirectory(profileDir);
                    var psi = new ProcessStartInfo
                    {
                        FileName = exe,
                        Arguments = string.Format(
                            "--app=\"{0}\" --window-size=1440,900 --no-first-run --no-default-browser-check --user-data-dir=\"{1}\"",
                            url,
                            profileDir
                        ),
                        UseShellExecute = false
                    };
                    return Process.Start(psi);
                }
            }
            return null;
        }

        private static int GetFreePort()
        {
            var tcp = new TcpListener(IPAddress.Loopback, 0);
            tcp.Start();
            int port = ((IPEndPoint)tcp.LocalEndpoint).Port;
            tcp.Stop();
            return port;
        }
    }
}
