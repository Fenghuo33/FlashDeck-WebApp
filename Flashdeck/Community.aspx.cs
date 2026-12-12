using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;
using FlashDeck;

namespace FlashDeck
{
    // The public library of approved decks. Works for guests too (they just cannot upvote).
    // State is in the URL: Community.aspx?q=cell&tag=biology&sort=new&n=24
    public partial class Community : System.Web.UI.Page
    {
        private const int PageSize = 12;

        protected string CurrentTag { get; private set; }
        private string query;
        private string sort;
        private int shown;

        protected void Page_Load(object sender, EventArgs e)
        {
            query = (Request.QueryString["q"] ?? "").Trim();
            if (query.Length > 100) query = query.Substring(0, 100);
            CurrentTag = (Request.QueryString["tag"] ?? "").Trim().ToLower();
            if (CurrentTag.Length > 30) CurrentTag = "";
            sort = Request.QueryString["sort"];
            if (sort != "new" && sort != "talk" && sort != "cards") sort = "top";
            if (!int.TryParse(Request.QueryString["n"], out shown) || shown < PageSize || shown > 240) shown = PageSize;

            if (!IsPostBack)
            {
                txtSearch.Text = query;
                BindEverything();
            }
        }

        private void BindEverything()
        {
            try
            {
                BindHero();
                BindDecks();
                BindCloud();
                BindRanks();
                BindLatest();
                pnlJoin.Visible = !SessionHelper.IsLoggedIn;
            }
            catch (Exception)
            {
                lblError.Text = "The library could not be loaded right now. Please refresh the page.";
            }
        }

        // ---------- URL building ----------
        private string Url(string q, string tag, string s, int n)
        {
            List<string> parts = new List<string>();
            if (!string.IsNullOrEmpty(q)) parts.Add("q=" + HttpUtility.UrlEncode(q));
            if (!string.IsNullOrEmpty(tag)) parts.Add("tag=" + HttpUtility.UrlEncode(tag));
            if (s != "top") parts.Add("sort=" + s);
            if (n > PageSize) parts.Add("n=" + n);
            return "Community.aspx" + (parts.Count > 0 ? "?" + string.Join("&", parts) : "");
        }

        protected string TagUrl(string tag)
        {
            // clicking the active tag again removes the filter
            return HttpUtility.HtmlAttributeEncode(Url(query, tag == CurrentTag ? "" : tag, sort, PageSize));
        }

        // ---------- hero: numbers + the bookshelf ----------
        private void BindHero()
        {
            DataTable stats = DbHelper.GetTable(@"
SELECT COUNT(*) AS Decks, COUNT(DISTINCT d.OwnerId) AS Authors,
       (SELECT COUNT(*) FROM Upvotes v JOIN Decks x ON x.DeckId = v.DeckId WHERE x.Status = 'Approved') AS Votes
FROM Decks d JOIN Users u ON u.UserId = d.OwnerId
WHERE d.Status = 'Approved' AND u.IsActive = 1");
            DataRow r = stats.Rows[0];
            litHeroStats.Text = CommunityTools.Plural(r["Decks"], "deck") + " &middot; " +
                                CommunityTools.Plural(r["Authors"], "author") + " &middot; " +
                                CommunityTools.Plural(r["Votes"], "upvote");

            // the shelf: the most upvoted decks, the spine height shows how many cards they have
            rptShelf.DataSource = DbHelper.GetTable(@"
SELECT TOP 14 d.DeckId, d.Title" + CommunityTools.ColourColumn("d") + @",
       (SELECT COUNT(*) FROM Cards c WHERE c.DeckId = d.DeckId) AS CardCount,
       (SELECT COUNT(*) FROM Upvotes v WHERE v.DeckId = d.DeckId) AS Votes
FROM Decks d JOIN Users u ON u.UserId = d.OwnerId
WHERE d.Status = 'Approved' AND u.IsActive = 1
ORDER BY Votes DESC, d.CreatedAt DESC");
            rptShelf.DataBind();

            // a nearly empty shelf looks broken, so fill the rest with faint unnamed books
            StringBuilder ghosts = new StringBuilder();
            for (int i = rptShelf.Items.Count; i < 12; i++)
                ghosts.Append("<span class=\"cm-spine cm-spine--ghost\" aria-hidden=\"true\" style=\"--h:")
                      .Append(70 + (i * 37) % 60).Append("px;--w:").Append(20 + (i * 13) % 12).Append("px\"></span>");
            litGhostBooks.Text = ghosts.ToString();
        }

        protected string SpineStyle(object dataItem)
        {
            DataRowView row = (DataRowView)dataItem;
            int id = Convert.ToInt32(row["DeckId"]);
            int cards = Convert.ToInt32(row["CardCount"]);
            int height = Math.Min(150, 78 + cards * 7);                         // more cards = taller book
            int width = 22 + (id * 7) % 12;                                     // slightly different widths, but stable
            return CommunityTools.DeckStyle(row["CoverColour"], id) + ";--h:" + height + "px;--w:" + width + "px";
        }

        // ---------- the catalogue ----------
        private void BindDecks()
        {
            int uid = SessionHelper.IsLoggedIn ? SessionHelper.UserId : 0;
            List<string> where = new List<string> { "d.Status = 'Approved'", "u.IsActive = 1" };
            List<SqlParameter> ps = new List<SqlParameter>();

            if (query.Length > 0)
            {
                where.Add("(d.Title LIKE @q ESCAPE '\\' OR d.Description LIKE @q ESCAPE '\\' OR d.Tags LIKE @q ESCAPE '\\' OR u.Username LIKE @q ESCAPE '\\')");
                ps.Add(DbHelper.P("@q", "%" + CommunityTools.EscapeLike(query) + "%"));
            }
            if (CurrentTag.Length > 0)
            {
                where.Add("(',' + REPLACE(LOWER(d.Tags), ', ', ',') + ',') LIKE @tag ESCAPE '\\'");
                ps.Add(DbHelper.P("@tag", "%," + CommunityTools.EscapeLike(CurrentTag) + ",%"));
            }
            string whereSql = string.Join(" AND ", where);

            string order;
            switch (sort)
            {
                case "new": order = "d.CreatedAt DESC, d.DeckId DESC"; break;
                case "talk": order = "ThreadCount DESC, Votes DESC, d.DeckId DESC"; break;
                case "cards": order = "CardCount DESC, Votes DESC, d.DeckId DESC"; break;
                default: order = "Votes DESC, ThreadCount DESC, d.CreatedAt DESC"; break;
            }

            int total = Convert.ToInt32(DbHelper.Scalar(
                "SELECT COUNT(*) FROM Decks d JOIN Users u ON u.UserId = d.OwnerId WHERE " + whereSql,
                CommunityTools.Copy(ps)));

            ps.Add(DbHelper.P("@uid", uid));
            ps.Add(DbHelper.P("@n", shown));
            DataTable dt = DbHelper.GetTable(@"
SELECT d.DeckId, d.OwnerId, d.Title, d.Description, d.Tags, d.CreatedAt" + CommunityTools.ColourColumn("d") + @",
       u.Username, u.ProfilePic,
       (SELECT COUNT(*) FROM Cards c WHERE c.DeckId = d.DeckId) AS CardCount,
       (SELECT COUNT(*) FROM Upvotes v WHERE v.DeckId = d.DeckId) AS Votes,
       (SELECT COUNT(*) FROM Threads t WHERE t.DeckId = d.DeckId AND t.IsHidden = 0) AS ThreadCount,
       (SELECT COUNT(*) FROM Decks k WHERE k.CopiedFromDeckId = d.DeckId AND k.OwnerId <> d.OwnerId) AS Saves,
       CASE WHEN EXISTS (SELECT 1 FROM Upvotes v WHERE v.DeckId = d.DeckId AND v.UserId = @uid) THEN 1 ELSE 0 END AS Voted
FROM Decks d JOIN Users u ON u.UserId = d.OwnerId
WHERE " + whereSql + @"
ORDER BY " + order + @"
OFFSET 0 ROWS FETCH NEXT @n ROWS ONLY", ps.ToArray());

            rptDecks.DataSource = dt;
            rptDecks.DataBind();

            // tabs
            string[,] tabs = { { "top", "Most upvoted" }, { "new", "Newest" }, { "talk", "Most discussed" }, { "cards", "Biggest" } };
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < tabs.GetLength(0); i++)
            {
                bool on = tabs[i, 0] == sort;
                sb.Append("<a href=\"").Append(HttpUtility.HtmlAttributeEncode(Url(query, CurrentTag, tabs[i, 0], PageSize))).Append("\"")
                  .Append(on ? " class=\"on\" aria-current=\"true\"" : "").Append(">").Append(tabs[i, 1]).Append("</a>");
            }
            litTabs.Text = sb.ToString();

            // result line + removable filter chips
            litResult.Text = total == 0 ? "" : "Showing " + dt.Rows.Count + " of " + CommunityTools.Plural(total, "deck");
            StringBuilder chips = new StringBuilder();
            if (CurrentTag.Length > 0)
                chips.Append("<span class=\"cm-filterchip\">#").Append(HttpUtility.HtmlEncode(CurrentTag))
                     .Append(" <a href=\"").Append(HttpUtility.HtmlAttributeEncode(Url(query, "", sort, PageSize)))
                     .Append("\" title=\"Remove tag filter\" aria-label=\"Remove tag filter\">&times;</a></span>");
            if (query.Length > 0)
                chips.Append("<span class=\"cm-filterchip\">&ldquo;").Append(HttpUtility.HtmlEncode(query)).Append("&rdquo;")
                     .Append(" <a href=\"").Append(HttpUtility.HtmlAttributeEncode(Url("", CurrentTag, sort, PageSize)))
                     .Append("\" title=\"Clear search\" aria-label=\"Clear search\">&times;</a></span>");
            litFilterChips.Text = chips.ToString();

            pnlNone.Visible = dt.Rows.Count == 0;
            litNone.Text = query.Length > 0 || CurrentTag.Length > 0
                ? "No approved decks match that yet. Try a shorter word or another tag."
                : "No decks have been approved yet. Be the first: submit one from My decks.";

            hlMore.Visible = total > dt.Rows.Count;
            hlMore.NavigateUrl = Url(query, CurrentTag, sort, shown + PageSize);
        }

        // ---------- sidebar ----------
        private void BindCloud()
        {
            DataTable raw = DbHelper.GetTable(@"
SELECT d.Tags FROM Decks d JOIN Users u ON u.UserId = d.OwnerId
WHERE d.Status = 'Approved' AND u.IsActive = 1 AND d.Tags IS NOT NULL AND d.Tags <> ''");
            Dictionary<string, int> uses = new Dictionary<string, int>();
            foreach (DataRow r in raw.Rows)
            {
                foreach (string t in CommunityTools.SplitTags(r["Tags"]))
                {
                    int n;
                    uses.TryGetValue(t, out n);
                    uses[t] = n + 1;
                }
            }

            List<KeyValuePair<string, int>> top = uses.OrderByDescending(k => k.Value).ThenBy(k => k.Key).Take(24).ToList();
            int max = top.Count == 0 ? 1 : top.Max(k => k.Value);

            DataTable cloud = new DataTable();
            cloud.Columns.Add("Tag", typeof(string));
            cloud.Columns.Add("Uses", typeof(int));
            cloud.Columns.Add("Size", typeof(string));
            foreach (KeyValuePair<string, int> kv in top.OrderBy(k => k.Key))
            {
                // the more decks use a tag, the bigger it is (0.82rem to 1.45rem)
                double size = 0.82 + 0.63 * (kv.Value - 1) / Math.Max(1, max - 1);
                cloud.Rows.Add(kv.Key, kv.Value, size.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
            }
            rptCloud.DataSource = cloud;
            rptCloud.DataBind();
            pnlCloud.Visible = cloud.Rows.Count > 0;
        }

        private void BindRanks()
        {
            DataTable dt = DbHelper.GetTable(@"
SELECT TOP 5 u.Username, u.ProfilePic, COUNT(v.UserId) AS Votes, COUNT(DISTINCT d.DeckId) AS Decks
FROM Users u
JOIN Decks d ON d.OwnerId = u.UserId AND d.Status = 'Approved'
LEFT JOIN Upvotes v ON v.DeckId = d.DeckId
WHERE u.IsActive = 1
GROUP BY u.UserId, u.Username, u.ProfilePic
ORDER BY Votes DESC, Decks DESC, u.Username");
            rptRanks.DataSource = dt;
            rptRanks.DataBind();
            pnlRanks.Visible = dt.Rows.Count > 0;
        }

        private void BindLatest()
        {
            DataTable dt = DbHelper.GetTable(@"
SELECT TOP 4 t.ThreadId, t.Title, u.Username, d.Title AS DeckTitle,
       (SELECT COUNT(*) FROM Comments c WHERE c.ThreadId = t.ThreadId AND c.IsHidden = 0) AS Replies
FROM Threads t
JOIN Users u ON u.UserId = t.UserId
JOIN Decks d ON d.DeckId = t.DeckId
WHERE t.IsHidden = 0 AND d.Status = 'Approved'
ORDER BY t.CreatedAt DESC, t.ThreadId DESC");
            rptLatest.DataSource = dt;
            rptLatest.DataBind();
            litNoTalk.Visible = dt.Rows.Count == 0;
        }

        // ---------- upvotes ----------
        protected bool CanVote(object ownerId)
        {
            return SessionHelper.IsLoggedIn && Convert.ToInt32(ownerId) != SessionHelper.UserId;
        }

        // what guests and owners see instead of the upvote button
        protected string VoteBadge(object ownerId, object votes)
        {
            string inner = "<svg class=\"cm-ico\"><use href=\"#cm-i-up\" /></svg>" + votes;
            if (!SessionHelper.IsLoggedIn)
                return "<a class=\"cm-vote\" href=\"Login.aspx\" title=\"Log in to upvote\">" + inner + "</a>";
            return "<span class=\"cm-vote\" title=\"Upvotes on your deck\">" + inner + "</span>";
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            Response.Redirect(Url(txtSearch.Text.Trim(), CurrentTag, sort, PageSize));
        }

        protected void rptDecks_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "Vote") return;
            int deckId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out deckId)) return;

            if (!SessionHelper.IsLoggedIn)
            {
                Response.Redirect("~/Login.aspx");
                return;
            }
            try
            {
                bool nowOn;
                string problem = CommunityTools.ToggleUpvote(deckId, SessionHelper.UserId, out nowOn);
                if (problem != null) lblError.Text = problem;
            }
            catch (Exception)
            {
                lblError.Text = "Your upvote could not be saved. Please try again.";
            }
            BindEverything();
        }
    }

    // Shared helpers for the four Part D pages (Community, DeckDetails, Forum, Thread).
    // Kept in this file so the group only has to add the page files.
    public static class CommunityTools
    {
        // same colours Part B offers, used when a deck has no colour of its own
        private static readonly string[] Palette = { "#4a3a8c", "#2f66c9", "#1f7a7a", "#2e7d4f", "#d1495b", "#9c3d7a", "#f2c230", "#2b2d42" };
        private static readonly string[] AvatarColours = { "#4a3a8c", "#2f66c9", "#1f7a7a", "#2e7d4f", "#d1495b", "#9c3d7a", "#b7791f", "#2b2d42" };

        // ---------- optional columns from Part B ----------
        // Part B adds Decks.CoverColour and Cards.Position. These pages use them when they exist
        // and still work on a database without them.
        private static bool? hasColour, hasPosition;

        private static bool ColumnExists(string table, string column)
        {
            return DbHelper.Scalar("SELECT COL_LENGTH(@t, @c)", DbHelper.P("@t", table), DbHelper.P("@c", column)) != null;
        }

        public static string ColourColumn(string alias)
        {
            if (hasColour == null) hasColour = ColumnExists("Decks", "CoverColour");
            return hasColour.Value ? ", " + alias + ".CoverColour" : ", CAST(NULL AS NVARCHAR(7)) AS CoverColour";
        }

        public static string CardOrder()
        {
            if (hasPosition == null) hasPosition = ColumnExists("Cards", "Position");
            return hasPosition.Value ? "Position, CardId" : "CardId";
        }

        // ---------- deck colour ----------
        public static string DeckColour(object colour, object deckId)
        {
            string c = colour == null || colour == DBNull.Value ? null : colour.ToString();
            if (c != null && Regex.IsMatch(c, "^#[0-9a-fA-F]{6}$")) return c.ToLower();
            return Palette[Math.Abs(Convert.ToInt32(deckId)) % Palette.Length];
        }

        public static string InkFor(string hex)
        {
            int r = Convert.ToInt32(hex.Substring(1, 2), 16);
            int g = Convert.ToInt32(hex.Substring(3, 2), 16);
            int b = Convert.ToInt32(hex.Substring(5, 2), 16);
            return (0.299 * r + 0.587 * g + 0.114 * b) / 255 > 0.62 ? "#1f1a3d" : "#ffffff";
        }

        // inline CSS variables for anything tinted by its deck
        public static string DeckStyle(object colour, object deckId)
        {
            string c = DeckColour(colour, deckId);
            return "--deck:" + c + ";--ink:" + InkFor(c);
        }

        // library style reference number, e.g. FD-0004
        public static string CallNumber(object deckId)
        {
            return "FD-" + Convert.ToInt32(deckId).ToString("0000");
        }

        // ---------- people ----------
        // profile picture if the file exists, otherwise a coloured circle with the first letter
        public static string Avatar(object username, object picPath, string sizeClass)
        {
            string name = Convert.ToString(username);
            string pic = picPath == null || picPath == DBNull.Value ? "" : picPath.ToString();
            string css = ("cm-av " + sizeClass).Trim();

            if (pic.StartsWith("~/"))
            {
                HttpContext ctx = HttpContext.Current;
                string full = ctx.Server.MapPath(pic);
                if (File.Exists(full))
                {
                    string url = VirtualPathUtility.ToAbsolute(pic) + "?v=" + File.GetLastWriteTime(full).Ticks;
                    return "<img class=\"" + css + "\" src=\"" + HttpUtility.HtmlAttributeEncode(url) + "\" alt=\"\" />";
                }
            }

            int hash = 0;
            foreach (char ch in name) hash = (hash * 31 + ch) & 0x7fffffff;
            string initial = name.Length > 0 ? name.Substring(0, 1).ToUpper() : "?";
            return "<span class=\"" + css + "\" style=\"--c:" + AvatarColours[hash % AvatarColours.Length] + "\" aria-hidden=\"true\">" +
                   HttpUtility.HtmlEncode(initial) + "</span>";
        }

        // ---------- text ----------
        public static string Plural(object count, string one, string many = null)
        {
            int n = Convert.ToInt32(count);
            return n + " " + (n == 1 ? one : (many ?? one + "s"));
        }

        public static string TimeAgo(object when)
        {
            if (when == null || when == DBNull.Value) return "";
            DateTime t = Convert.ToDateTime(when);
            TimeSpan ago = DateTime.Now - t;
            if (ago.TotalMinutes < 1) return "just now";
            if (ago.TotalMinutes < 60) return (int)ago.TotalMinutes + " min ago";
            if (ago.TotalHours < 24) return (int)ago.TotalHours + " h ago";
            if (ago.TotalDays < 2) return "yesterday";
            if (ago.TotalDays < 7) return (int)ago.TotalDays + " days ago";
            return t.ToString(t.Year == DateTime.Now.Year ? "d MMM" : "d MMM yyyy");
        }

        public static string Excerpt(object text, int max)
        {
            string s = Regex.Replace(Convert.ToString(text), "\\s+", " ").Trim();
            if (s.Length > max) s = s.Substring(0, max).TrimEnd() + "...";
            return HttpUtility.HtmlEncode(s);
        }

        public static List<string> SplitTags(object tags)
        {
            List<string> list = new List<string>();
            if (tags == null || tags == DBNull.Value) return list;
            foreach (string part in tags.ToString().Split(','))
            {
                string t = Regex.Replace(part.Trim().ToLower(), "\\s+", " ");
                if (t.Length > 0 && !list.Contains(t)) list.Add(t);
            }
            return list;
        }

        // tags as links into the filtered library
        public static string TagLinks(object tags, int max)
        {
            List<string> list = SplitTags(tags);
            if (list.Count == 0) return "";
            StringBuilder sb = new StringBuilder("<ul class=\"cm-tags\">");
            foreach (string t in list.Take(max))
                sb.Append("<li><a href=\"Community.aspx?tag=").Append(HttpUtility.UrlEncode(t)).Append("\">#")
                  .Append(HttpUtility.HtmlEncode(t)).Append("</a></li>");
            if (list.Count > max) sb.Append("<li><span>+").Append(list.Count - max).Append("</span></li>");
            return sb.Append("</ul>").ToString();
        }

        public static string EscapeLike(string s)
        {
            return s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
        }

        // SqlParameters cannot be used by two commands, so copy them for the COUNT query
        public static SqlParameter[] Copy(List<SqlParameter> ps)
        {
            return ps.Select(p => new SqlParameter(p.ParameterName, p.Value)).ToArray();
        }

        // ---------- upvotes ----------
        // Adds or removes this user's upvote. Returns an error message, or null when it worked.
        public static string ToggleUpvote(int deckId, int uid, out bool nowOn)
        {
            nowOn = false;
            DataTable dt = DbHelper.GetTable("SELECT OwnerId, Status FROM Decks WHERE DeckId = @id", DbHelper.P("@id", deckId));
            if (dt.Rows.Count != 1 || dt.Rows[0]["Status"].ToString() != "Approved") return "That deck is not in the community library.";
            if (Convert.ToInt32(dt.Rows[0]["OwnerId"]) == uid) return "You cannot upvote your own deck.";

            int removed = DbHelper.Execute("DELETE FROM Upvotes WHERE DeckId = @d AND UserId = @u",
                DbHelper.P("@d", deckId), DbHelper.P("@u", uid));
            if (removed == 0)
            {
                // NOT EXISTS guards against a double click inserting twice (the primary key would refuse it anyway)
                DbHelper.Execute("INSERT INTO Upvotes (DeckId, UserId) SELECT @d, @u WHERE NOT EXISTS (SELECT 1 FROM Upvotes WHERE DeckId = @d AND UserId = @u)",
                    DbHelper.P("@d", deckId), DbHelper.P("@u", uid));
                nowOn = true;
            }
            return null;
        }

        // ---------- forum permissions ----------
        // Who may read a thread: everyone if visible and its deck is approved; admins always.
        public static bool CanModerate()
        {
            return SessionHelper.IsAdmin;
        }

        public static bool IsMine(object userId)
        {
            return SessionHelper.IsLoggedIn && Convert.ToInt32(userId) == SessionHelper.UserId;
        }
    }
}
