using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Neuralis
{
    public static class MarkdownRich
    {
        static readonly Regex Bold = new(@"\*\*(.+?)\*\*", RegexOptions.Singleline);
        static readonly Regex Italic = new(@"(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)", RegexOptions.Singleline);
        static readonly Regex Code = new(@"`([^`]+)`");
        static readonly Regex Link = new(@"\[([^\]]+)\]\(([^)]+)\)");
        static readonly Regex Heading = new(@"^#{1,3}\s+(.*)$", RegexOptions.Multiline);

        public static string ToRich(string md)
        {
            if (string.IsNullOrEmpty(md)) return "";
            var s = md.Replace("\r\n", "\n");
            s = Fence(s);
            s = Heading.Replace(s, "<b>$1</b>");
            s = Link.Replace(s, "<color=#2E7A6E>$1</color>");
            s = Bold.Replace(s, "<b>$1</b>");
            s = Italic.Replace(s, "<i>$1</i>");
            s = Code.Replace(s, "<color=#5A4030><b>$1</b></color>");
            s = Bullets(s);
            s = Quote(s);
            return s.TrimEnd();
        }

        public static string FirstUrl(string md)
        {
            if (string.IsNullOrEmpty(md)) return null;
            var m = Link.Match(md);
            if (m.Success) return m.Groups[2].Value;
            var http = Regex.Match(md, @"https?://[^\s)]+");
            return http.Success ? http.Value : null;
        }

        static string Fence(string s)
        {
            var sb = new StringBuilder();
            var i = 0;
            while (i < s.Length)
            {
                var start = s.IndexOf("```", i, System.StringComparison.Ordinal);
                if (start < 0)
                {
                    sb.Append(s.Substring(i));
                    break;
                }
                sb.Append(s.Substring(i, start - i));
                var end = s.IndexOf("```", start + 3, System.StringComparison.Ordinal);
                if (end < 0)
                {
                    sb.Append(s.Substring(start));
                    break;
                }
                var inner = s.Substring(start + 3, end - (start + 3)).Trim('\n');
                var nl = inner.IndexOf('\n');
                if (nl > 0 && nl < 24 && !inner.Substring(0, nl).Contains(' '))
                    inner = inner.Substring(nl + 1);
                sb.Append("<color=#3A2C22>");
                foreach (var line in inner.Split('\n'))
                    sb.Append("  ").Append(line).Append('\n');
                sb.Append("</color>");
                i = end + 3;
            }
            return sb.ToString();
        }

        static string Bullets(string s)
        {
            var lines = s.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var t = lines[i];
                if (t.StartsWith("- ") || t.StartsWith("* "))
                    lines[i] = "  • " + t.Substring(2);
                else if (Regex.IsMatch(t, @"^\d+\.\s"))
                    lines[i] = "  " + t;
            }
            return string.Join("\n", lines);
        }

        static string Quote(string s)
        {
            var lines = s.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("> "))
                    lines[i] = "<i><color=#6A5040>" + lines[i].Substring(2) + "</color></i>";
            }
            return string.Join("\n", lines);
        }
    }
}
