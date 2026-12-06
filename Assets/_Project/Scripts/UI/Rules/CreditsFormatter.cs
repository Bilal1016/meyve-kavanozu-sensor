using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace MeyveKavanozu.UI
{
    // CREDITS.md → TextMeshPro zengin metni (Ayarlar > Lisanslar ekranı).
    // Desteklenen Markdown: başlıklar (#, ##, ###), tablolar (satır başına "Ad — Lisans" + not),
    // kod blokları (lisans metinleri; olduğu gibi, küçük punto), **kalın**, `kod`, bağlantı adresleri.
    // Oyuncuya gösterilmeyenler: "<!-- gizli -->" ... "<!-- /gizli -->" arası ve tablolardaki "Not" sütunu.
    // TMP etiketiyle karışmasın diye '<' kaçırılır.
    public static class CreditsFormatter
    {
        public static string ToRichText(string markdown)
        {
            var sb = new StringBuilder();
            var lines = markdown.Replace("\r\n", "\n").Split('\n');
            bool inCode = false, hidden = false;
            List<string> header = null;

            foreach (var raw in lines)
            {
                string line = raw.TrimEnd();

                if (line == HiddenStart) { hidden = true; continue; }
                if (line == HiddenEnd) { hidden = false; continue; }
                if (hidden) continue;

                if (line.StartsWith("```"))
                {
                    inCode = !inCode;
                    sb.Append(inCode ? "<size=80%>" : "</size>\n");
                    continue;
                }
                if (inCode)
                {
                    sb.Append(Escape(line)).Append('\n');
                    continue;
                }

                if (line.StartsWith("|"))
                {
                    var cells = SplitRow(line);
                    if (IsSeparator(cells)) continue;
                    if (header == null) { header = cells; continue; } // ilk satır başlık: atlanır
                    sb.Append(TableRow(cells, header.IndexOf("Not"))).Append('\n');
                    continue;
                }
                header = null;

                if (line.StartsWith("### ")) sb.Append("<size=105%><b>").Append(Inline(line.Substring(4))).Append("</b></size>\n");
                else if (line.StartsWith("## ")) sb.Append("\n<size=125%><b>").Append(Inline(line.Substring(3))).Append("</b></size>\n");
                else if (line.StartsWith("# ")) sb.Append("<size=150%><b>").Append(Inline(line.Substring(2))).Append("</b></size>\n");
                else if (line.Length == 0) sb.Append('\n');
                else sb.Append(Inline(line)).Append('\n');
            }
            if (inCode) sb.Append("</size>\n");
            return Regex.Replace(sb.ToString(), "\n{3,}", "\n\n").Trim();
        }

        // "| Ad | Sürüm | Kaynak | Lisans | Not |" → "• Ad" + alt satırda sürüm · kaynak · lisans.
        public const string HiddenStart = "<!-- gizli -->", HiddenEnd = "<!-- /gizli -->";

        static string TableRow(List<string> c, int noteColumn)
        {
            string name = c.Count > 0 ? c[0] : "";
            if (name.Length == 0 || name == "—") return "";
            var rest = new List<string>();
            for (int i = 1; i < c.Count; i++)
                if (i != noteColumn && c[i].Length > 0 && c[i] != "—") rest.Add(c[i]);
            var sb = new StringBuilder("• <b>").Append(Inline(name)).Append("</b>");
            if (rest.Count > 0)
                sb.Append("\n<size=92%>").Append(Inline(string.Join(" · ", rest))).Append("</size>");
            return sb.ToString();
        }

        static List<string> SplitRow(string line)
        {
            var parts = line.Trim().Trim('|').Split('|');
            var list = new List<string>(parts.Length);
            foreach (var p in parts) list.Add(p.Trim());
            return list;
        }

        static bool IsSeparator(List<string> cells)
        {
            foreach (var c in cells)
                if (c.Length > 0 && !Regex.IsMatch(c, "^:?-{2,}:?$")) return false;
            return true;
        }

        static string Inline(string s)
        {
            s = Escape(s);
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "<b>$1</b>");
            s = Regex.Replace(s, "`(.+?)`", "$1");
            s = Regex.Replace(s, @"\[(.+?)\]\((.+?)\)", "$1 ($2)");
            return s;
        }

        // TMP '<' karakterini etiket başlangıcı sanmasın.
        public const string EscapedLt = "<noparse><</noparse>";
        static string Escape(string s) => s.Replace("<", EscapedLt);
    }
}
