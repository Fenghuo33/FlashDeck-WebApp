using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;
using FlashDeck;

namespace FlashDeck
{
    public partial class MyDecks : System.Web.UI.Page
    {
        private int totalDecks;

        // filter state survives postbacks in ViewState (same approach as the Admin page)
        protected string CurrentTag { get { return ViewState["tag"] as string ?? ""; } }
        private string CurrentStatus { get { return ViewState["status"] as string ?? ""; } }
        private string CurrentQuery { get { return ViewState["q"] as string ?? ""; } }

        protected void Page_Load(object sender, EventArgs e)
        {
            SessionHelper.RequireLogin(this);

            if (!IsPostBack)
            {
                ShowMessageFromRedirect(Request.QueryString["msg"]);
                BindAll();
            }
        }

        // DeckEdit / ManageCards redirect here with ?msg=... after some actions
        private void ShowMessageFromRedirect(string code)
        {
            if (code == "deleted") lblMessage.Text = "Deck deleted.";
            else if (code == "notfound") lblError.Text = "That deck does not exist, or it belongs to someone else.";
        }

        private void BindAll()
        {
            try
            {
                totalDecks = BindStats();
                pnlEmpty.Visible = totalDecks == 0;
                pnlDesk.Visible = totalDecks > 0;
                if (totalDecks > 0)
                {
                    BindTags();
                    BindDecks();
                }
            }
            catch (Exception)
            {
                lblError.Text = "Your decks could not be loaded. Please refresh the page.";
            }
        }

        // ---------- the four stat cards + counts on the status filter ----------
        private int BindStats()
        {
            DataTable dt = DbHelper.GetTable(@"
SELECT COUNT(*) AS Total,
       SUM(CASE WHEN Status = 'Private'  THEN 1 ELSE 0 END) AS PrivateCount,
       SUM(CASE WHEN Status = 'Pending'  THEN 1 ELSE 0 END) AS PendingCount,
       SUM(CASE WHEN Status = 'Approved' THEN 1 ELSE 0 END) AS ApprovedCount,
       SUM(CASE WHEN Status = 'Rejected' THEN 1 ELSE 0 END) AS RejectedCount,
       (SELECT COUNT(*) FROM Cards c JOIN Decks x ON x.DeckId = c.DeckId WHERE x.OwnerId = @uid) AS CardTotal,
       (SELECT COUNT(*) FROM Upvotes v JOIN Decks x ON x.DeckId = v.DeckId WHERE x.OwnerId = @uid) AS UpvoteTotal
FROM Decks WHERE OwnerId = @uid", DbHelper.P("@uid", SessionHelper.UserId));

            DataRow r = dt.Rows[0];
            int total = Num(r["Total"]);
            int pending = Num(r["PendingCount"]);

            litDecks.Text = total.ToString();
            litCards.Text = Num(r["CardTotal"]).ToString();
            litLive.Text = Num(r["ApprovedCount"]).ToString();
            litUpvotes.Text = Num(r["UpvoteTotal"]).ToString();
            litReview.Text = pending == 0 ? "&nbsp;" : pending + " waiting for review";

            // the little handwritten note next to the title
            int cards = Num(r["CardTotal"]);
            int live = Num(r["ApprovedCount"]);
            if (total == 0) litScribble.Text = "empty for now, let's fix that";
            else if (cards == 0) litScribble.Text = "now write some cards!";
            else if (live > 0) litScribble.Text = cards + " cards so far, " + live + " shared with everyone";
            else litScribble.Text = cards + " cards so far, keep going!";

            lbAll.Text = "All <i>" + total + "</i>";
            lbPrivate.Text = "Private <i>" + Num(r["PrivateCount"]) + "</i>";
            lbPending.Text = "In review <i>" + pending + "</i>";
            lbApproved.Text = "Live <i>" + Num(r["ApprovedCount"]) + "</i>";
            lbRejected.Text = "Rejected <i>" + Num(r["RejectedCount"]) + "</i>";
            lbRejected.Visible = Num(r["RejectedCount"]) > 0 || CurrentStatus == "Rejected";

            foreach (LinkButton lb in new[] { lbAll, lbPrivate, lbPending, lbApproved, lbRejected })
            {
                bool on = Convert.ToString(lb.CommandArgument) == CurrentStatus;
                lb.CssClass = on ? "on" : "";
                if (on) lb.Attributes["aria-current"] = "true"; else lb.Attributes.Remove("aria-current");
            }
            return total;
        }

        private static int Num(object o)
        {
            return o == null || o == DBNull.Value ? 0 : Convert.ToInt32(o);
        }

        // ---------- tag chips: the 12 tags this user uses most ----------
        private void BindTags()
        {
            DataTable raw = DbHelper.GetTable(
                "SELECT Tags FROM Decks WHERE OwnerId = @uid AND Tags IS NOT NULL AND Tags <> ''",
                DbHelper.P("@uid", SessionHelper.UserId));

            Dictionary<string, int> uses = new Dictionary<string, int>();
            foreach (DataRow r in raw.Rows)
            {
                foreach (string t in DeckTools.SplitTags(r["Tags"]))
                {
                    int n;
                    uses.TryGetValue(t, out n);
                    uses[t] = n + 1;
                }
            }

            DataTable tags = new DataTable();
            tags.Columns.Add("Tag", typeof(string));
            tags.Columns.Add("Uses", typeof(int));
            foreach (KeyValuePair<string, int> kv in uses.OrderByDescending(k => k.Value).ThenBy(k => k.Key).Take(12))
                tags.Rows.Add(kv.Key, kv.Value);

            rptTags.DataSource = tags;
            rptTags.DataBind();
            pnlTagBar.Visible = tags.Rows.Count > 0;
        }

        // ---------- the deck grid ----------
        private void BindDecks()
        {
            List<string> where = new List<string> { "d.OwnerId = @uid" };
            List<SqlParameter> ps = new List<SqlParameter> { DbHelper.P("@uid", SessionHelper.UserId) };

            if (CurrentQuery.Length > 0)
            {
                where.Add("(d.Title LIKE @q ESCAPE '\\' OR d.Description LIKE @q ESCAPE '\\' OR d.Tags LIKE @q ESCAPE '\\')");
                ps.Add(DbHelper.P("@q", "%" + DeckTools.EscapeLike(CurrentQuery) + "%"));
            }
            if (DeckTools.IsKnownStatus(CurrentStatus))
            {
                where.Add("d.Status = @status");
                ps.Add(DbHelper.P("@status", CurrentStatus));
            }
            if (CurrentTag.Length > 0)
            {
                // Tags are stored as "biology,exam". Wrapping in commas lets us match a whole tag only.
                where.Add("(',' + REPLACE(LOWER(d.Tags), ', ', ',') + ',') LIKE @tag ESCAPE '\\'");
                ps.Add(DbHelper.P("@tag", "%," + DeckTools.EscapeLike(CurrentTag) + ",%"));
            }

            // order comes from a fixed list, never from the page directly
            string order;
            switch (ddlSort.SelectedValue)
            {
                case "az": order = "d.Title ASC"; break;
                case "cards": order = "CardCount DESC, d.Title ASC"; break;
                case "old": order = "d.CreatedAt ASC, d.DeckId ASC"; break;
                default: order = "d.CreatedAt DESC, d.DeckId DESC"; break;
            }

            string sql = @"
SELECT d.DeckId, d.Title, d.Description, d.Tags, d.Status, d.CoverColour, d.CreatedAt,
       (SELECT COUNT(*) FROM Cards c WHERE c.DeckId = d.DeckId) AS CardCount,
       (SELECT COUNT(*) FROM Upvotes v WHERE v.DeckId = d.DeckId) AS Upvotes
FROM Decks d
WHERE " + string.Join(" AND ", where) + @"
ORDER BY " + order;

            DataTable dt = DbHelper.GetTable(sql, ps.ToArray());
            rptDecks.DataSource = dt;
            rptDecks.DataBind();

            bool filtered = CurrentQuery.Length > 0 || CurrentStatus.Length > 0 || CurrentTag.Length > 0;
            pnlNoMatch.Visible = dt.Rows.Count == 0;
            lbClear.Visible = filtered;

            if (filtered)
            {
                List<string> parts = new List<string>();
                if (CurrentQuery.Length > 0) parts.Add("&ldquo;" + HttpUtility.HtmlEncode(CurrentQuery) + "&rdquo;");
                if (CurrentTag.Length > 0) parts.Add("#" + HttpUtility.HtmlEncode(CurrentTag));
                if (CurrentStatus.Length > 0) parts.Add(DeckTools.StatusLabel(CurrentStatus).ToLower());
                litResult.Text = "Showing " + dt.Rows.Count + " of " + totalDecks + " decks for " + string.Join(" &middot; ", parts) + ".";
            }
            else
            {
                litResult.Text = "";
            }
        }

        // ---------- helpers used by the Repeater markup ----------
        protected string StudyButton(object deckId, object cardCount)
        {
            if (Convert.ToInt32(cardCount) == 0)
                return "<a class=\"btn\" href=\"ManageCards.aspx?deckId=" + deckId + "\"><svg class=\"dk-ico\"><use href=\"#dk-i-plus\" /></svg>Add cards</a>";
            return "<a class=\"btn\" href=\"Study.aspx?deckId=" + deckId + "\"><svg class=\"dk-ico\"><use href=\"#dk-i-play\" /></svg>Study</a>";
        }

        protected string CommunityLink(object deckId, object status)
        {
            if (Convert.ToString(status) != "Approved") return "";
            return "<a href=\"DeckDetails.aspx?deckId=" + deckId + "\"><svg class=\"dk-ico\"><use href=\"#dk-i-eye\" /></svg>View in community</a>";
        }

        // ---------- filter events ----------
        protected void btnSearch_Click(object sender, EventArgs e)
        {
            ViewState["q"] = txtSearch.Text.Trim();
            BindAll();
        }

        protected void Status_Command(object sender, CommandEventArgs e)
        {
            string s = Convert.ToString(e.CommandArgument);
            ViewState["status"] = DeckTools.IsKnownStatus(s) ? s : "";
            BindAll();
        }

        protected void ddlSort_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindAll();
        }

        protected void rptTags_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            string tag = Convert.ToString(e.CommandArgument);
            ViewState["tag"] = tag == CurrentTag ? "" : tag;   // clicking the active tag turns it off
            BindAll();
        }

        protected void lbClear_Click(object sender, EventArgs e)
        {
            ViewState["q"] = "";
            ViewState["tag"] = "";
            ViewState["status"] = "";
            txtSearch.Text = "";
            BindAll();
        }

        // ---------- actions from the "..." menu on a deck ----------
        protected void rptDecks_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int deckId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out deckId)) return;
            int uid = SessionHelper.UserId;

            try
            {
                bool ok;
                switch (e.CommandName)
                {
                    case "Duplicate":
                        int newId = DuplicateDeck(deckId, uid);
                        if (newId > 0) lblMessage.Text = "Copy created. It starts out private.";
                        else lblError.Text = "That deck could not be copied.";
                        break;

                    case "Submit":
                        string sent = DeckTools.SubmitToCommunity(deckId, uid, out ok);
                        if (ok) lblMessage.Text = sent; else lblError.Text = sent;
                        break;

                    case "Withdraw":
                        string back = DeckTools.MakePrivate(deckId, uid, out ok);
                        if (ok) lblMessage.Text = back; else lblError.Text = back;
                        break;

                    case "Remove":
                        int rows = DbHelper.Execute("DELETE FROM Decks WHERE DeckId = @id AND OwnerId = @uid",
                            DbHelper.P("@id", deckId), DbHelper.P("@uid", uid));
                        if (rows == 1) lblMessage.Text = "Deck deleted.";
                        else lblError.Text = "That deck was already gone.";
                        break;
                }
            }
            catch (Exception)
            {
                lblError.Text = "Something went wrong. Please try again.";
            }

            BindAll();
        }

        // Own copy of a deck. Unlike DeckCopyHelper this keeps the card order and the colour,
        // and the owner check is part of the INSERT so nobody can copy someone else's private deck.
        private static int DuplicateDeck(int deckId, int uid)
        {
            object id = DbHelper.Scalar(@"
INSERT INTO Decks (OwnerId, Title, Description, Tags, Status, CoverColour)
SELECT OwnerId, LEFT(Title + ' (copy)', 100), Description, Tags, 'Private', CoverColour
FROM Decks WHERE DeckId = @src AND OwnerId = @uid;
IF @@ROWCOUNT = 0
BEGIN
    SELECT 0;
    RETURN;
END
DECLARE @new INT = CAST(SCOPE_IDENTITY() AS INT);
INSERT INTO Cards (DeckId, Question, Answer, Position)
SELECT @new, Question, Answer, Position FROM Cards WHERE DeckId = @src ORDER BY Position, CardId;
SELECT @new;", DbHelper.P("@src", deckId), DbHelper.P("@uid", uid));
            return id == null ? 0 : Convert.ToInt32(id);
        }
    }

    // Small shared toolbox for the three Part B pages (MyDecks, DeckEdit, ManageCards).
    // Kept in this file so the group only has to add the page files.
    public static class DeckTools
    {
        // a deck needs at least this many cards before it can go to the community library
        public const int MinCardsForCommunity = 3;
        public const int MaxTags = 5;
        public const int MaxTagLength = 24;

        // colours offered on DeckEdit: hex, name
        public static readonly string[,] Palette =
        {
            { "#4a3a8c", "Plum" },
            { "#2f66c9", "Ocean" },
            { "#1f7a7a", "Lagoon" },
            { "#2e7d4f", "Fern" },
            { "#d1495b", "Coral" },
            { "#9c3d7a", "Orchid" },
            { "#f2c230", "Marigold" },
            { "#2b2d42", "Ink" }
        };

        private static readonly string[] Statuses = { "Private", "Pending", "Approved", "Rejected" };

        public static bool IsKnownStatus(string s)
        {
            return Array.IndexOf(Statuses, s) >= 0;
        }

        // Pending is shown as "In review" and Approved as "Live" because that reads better on the stamp
        public static string StatusLabel(object status)
        {
            switch (Convert.ToString(status))
            {
                case "Pending": return "In review";
                case "Approved": return "Live";
                case "Rejected": return "Rejected";
                default: return "Private";
            }
        }

        public static bool CanSubmit(object status)
        {
            string s = Convert.ToString(status);
            return s == "Private" || s == "Rejected";
        }

        public static bool CanWithdraw(object status)
        {
            string s = Convert.ToString(status);
            return s == "Pending" || s == "Approved";
        }

        // ---------- colours ----------
        public static bool IsHex(string s)
        {
            return s != null && Regex.IsMatch(s, "^#[0-9a-fA-F]{6}$");
        }

        // Decks that never got a colour (copied, imported, seed data) still get a stable one.
        public static string ColourFor(object colour, object deckId)
        {
            string c = colour == null || colour == DBNull.Value ? null : colour.ToString();
            if (IsHex(c)) return c.ToLower();
            int id = Convert.ToInt32(deckId);
            return Palette[Math.Abs(id) % Palette.GetLength(0), 0];
        }

        // white text on dark covers, dark text on light ones (same formula as decks.js)
        public static string InkFor(string hex)
        {
            int r = Convert.ToInt32(hex.Substring(1, 2), 16);
            int g = Convert.ToInt32(hex.Substring(3, 2), 16);
            int b = Convert.ToInt32(hex.Substring(5, 2), 16);
            double light = (0.299 * r + 0.587 * g + 0.114 * b) / 255;
            return light > 0.62 ? "#1f1a3d" : "#ffffff";
        }

        // inline style for a deck tile, e.g. "--cover:#4a3a8c;--ink:#ffffff"
        public static string CoverStyle(object colour, object deckId)
        {
            string c = ColourFor(colour, deckId);
            return "--cover:" + c + ";--ink:" + InkFor(c);
        }

        // ---------- text ----------
        public static string CardCountText(object count)
        {
            int n = Convert.ToInt32(count);
            return n == 1 ? "1 card" : n + " cards";
        }

        public static string DescriptionHtml(object description)
        {
            string d = description == null || description == DBNull.Value ? "" : description.ToString().Trim();
            if (d.Length == 0) return "<p class=\"dk-desc is-empty\">No description yet.</p>";
            return "<p class=\"dk-desc\">" + HttpUtility.HtmlEncode(d) + "</p>";
        }

        // ---------- tags ----------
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

        // Cleans what the user typed into "biology,exam". Returns false with a reason if it breaks a rule.
        public static bool TryCleanTags(string raw, out string clean, out string error)
        {
            List<string> list = SplitTags(raw);
            clean = string.Join(",", list);
            error = null;

            if (list.Count > MaxTags) error = "Use " + MaxTags + " tags or fewer.";
            else if (list.Any(t => t.Length > MaxTagLength)) error = "Each tag can be at most " + MaxTagLength + " characters.";
            else if (list.Any(t => !Regex.IsMatch(t, "^[a-z0-9][a-z0-9 \\-]*$"))) error = "Tags can only use letters, numbers, spaces and hyphens.";
            else if (clean.Length > 200) error = "The tags are too long altogether.";

            return error == null;
        }

        public static string TagChips(object tags, int max)
        {
            List<string> list = SplitTags(tags);
            if (list.Count == 0) return "";
            StringBuilder sb = new StringBuilder("<ul class=\"dk-tags\">");
            foreach (string t in list.Take(max))
                sb.Append("<li class=\"dk-tag\">").Append(HttpUtility.HtmlEncode(t)).Append("</li>");
            if (list.Count > max)
                sb.Append("<li class=\"dk-tag-more\">+").Append(list.Count - max).Append("</li>");
            return sb.Append("</ul>").ToString();
        }

        // Escape characters that mean something inside LIKE (same as Admin.aspx.cs)
        public static string EscapeLike(string s)
        {
            return s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
        }

        // ---------- community status changes (owner check is inside every query) ----------
        public static string SubmitToCommunity(int deckId, int uid, out bool ok)
        {
            ok = false;
            DataTable dt = DbHelper.GetTable(
                "SELECT Status, (SELECT COUNT(*) FROM Cards c WHERE c.DeckId = d.DeckId) AS CardCount FROM Decks d WHERE d.DeckId = @id AND d.OwnerId = @uid",
                DbHelper.P("@id", deckId), DbHelper.P("@uid", uid));
            if (dt.Rows.Count != 1) return "That deck does not exist, or it is not yours.";

            int cards = Convert.ToInt32(dt.Rows[0]["CardCount"]);
            if (cards < MinCardsForCommunity)
                return "A deck needs at least " + MinCardsForCommunity + " cards before it can go to the community. This one has " + cards + ".";

            int rows = DbHelper.Execute(
                "UPDATE Decks SET Status = 'Pending' WHERE DeckId = @id AND OwnerId = @uid AND Status IN ('Private', 'Rejected')",
                DbHelper.P("@id", deckId), DbHelper.P("@uid", uid));
            ok = rows == 1;
            return ok ? "Sent for review. An admin will check it before it goes live." : "This deck is already in review or live.";
        }

        public static string MakePrivate(int deckId, int uid, out bool ok)
        {
            int rows = DbHelper.Execute(
                "UPDATE Decks SET Status = 'Private' WHERE DeckId = @id AND OwnerId = @uid AND Status IN ('Pending', 'Approved')",
                DbHelper.P("@id", deckId), DbHelper.P("@uid", uid));
            ok = rows == 1;
            return ok ? "The deck is private again and no longer shows in the community." : "This deck is already private.";
        }

        // A live deck whose content changes goes back to the admin, so only reviewed content is public.
        // Returns true if that happened.
        public static bool SendBackForReview(int deckId, int uid)
        {
            int rows = DbHelper.Execute(
                "UPDATE Decks SET Status = 'Pending' WHERE DeckId = @id AND OwnerId = @uid AND Status = 'Approved'",
                DbHelper.P("@id", deckId), DbHelper.P("@uid", uid));
            return rows == 1;
        }
    }
}
