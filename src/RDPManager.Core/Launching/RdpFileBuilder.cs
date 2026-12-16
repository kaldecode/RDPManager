using System.Text;
using RDPManager.Core.Models;

namespace RDPManager.Core.Launching;

/// <summary>Builds the contents of a Microsoft .rdp file, as read by mstsc.exe.</summary>
public static class RdpFileBuilder
{
    public static string Build(RdpConnection c)
    {
        var sb = new StringBuilder();
        void Line(string key, string type, object value) => sb.Append(key).Append(':').Append(type).Append(':').Append(value).Append("\r\n");

        Line("full address", "s", c.Address);
        if (!string.IsNullOrWhiteSpace(c.Username))
        {
            var user = string.IsNullOrWhiteSpace(c.Domain) ? c.Username : $"{c.Domain}\\{c.Username}";
            Line("username", "s", user);
        }

        // screen mode id: 1 = window, 2 = full screen
        Line("screen mode id", "i", c.FullScreen ? 2 : 1);
        if (!c.FullScreen)
        {
            Line("desktopwidth", "i", c.Width);
            Line("desktopheight", "i", c.Height);
        }
        Line("use multimon", "i", c.MultiMonitor ? 1 : 0);
        Line("redirectclipboard", "i", c.RedirectClipboard ? 1 : 0);
        Line("prompt for credentials", "i", 0);
        return sb.ToString();
    }
}
