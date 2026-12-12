using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;
using FlashDeck;

namespace FlashDeck
{
    // Every discussion across the community decks. Guests can read; members can start one.
    // State is in the URL: Forum.aspx?q=dna&show=open&hidden=1&n=40
    public partial class Forum : System.Web.UI.Page
    {
        private const int PageSize = 20;

        private string query;
        private string show;      // latest | new | busy | open
        private bool showHidden;  // admins only
        private int shown;

        protected string ComposeOpen { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            ComposeOpen = "";
            query = (Request.QueryString["q"] ?? "").Trim();
            if (query.Length > 100) query = query.Substring(0, 100);
            show = Request.QueryString["show"];
            if (show != "new" && show != "busy" && show != "open") show = "latest";
            showHidden = SessionHelper.IsAdmin && Request.QueryString["hidden"] == "1";
            if (!int.TryParse(Request.QueryString["n"], out shown) || shown < PageSize || shown > 400) shown = PageSize;

            bool loggedIn = SessionHelper.IsLoggedIn;
            pnlCompose.Visible = loggedIn;
            pnlLoginToPost.Visible = !loggedIn;

            if (!IsPostBack)
            {
                txtSearch.Text = query;
                if (Request.QueryString["msg"] == "deleted") lblMessage.Text = "Discussion deleted.";
                try
                {
                    if (loggedIn) BindDeckChoices();
                    BindStats();
                    BindThreads();
                }
                catch (Exception)
                {
                    lblError.Text = "The forum could not be loaded right now. Please refresh the page.";
                }
            }
        }

        private string Url(string q, string s, bool hidden, int n)
        {
            List<string> parts = new List<string>();
            if (!string.IsNullOrEmpty(q)) parts.Add("q=" + HttpUtility.UrlEncode(q));
            if (s != "latest") parts.Add("show=" + s);
            if (hidden) parts.Add("hidden=1");
            if (n > PageSize) parts.Add("n=" + n);
            return "Forum.aspx" + (parts.Count > 0 ? "?" + string.Join("&", parts) : "");
        }

        // approved decks for the "which deck is it about?" list (?deckId=4 preselects one)
        private void BindDeckChoices()
        {
            DataTable dt = DbHelper.GetTable(@"
SELECT d.DeckId, d.Title + ' (by ' + u.Username + ')' AS Label
FROM Decks d JOIN Users u ON u.UserId = d.OwnerId
WHERE d.Status = 'Approved' AND u.IsActive = 1
ORDER BY d.Title");
            ddlDeck.DataSource = dt;
            ddlDeck.DataTextField = "Label";
            ddlDeck.DataValueField = "DeckId";
            ddlDeck.DataBind();
            ddlDeck.Items.Insert(0, new ListItem("Choose a deck", ""));

            string pre = Request.QueryString["deckId"];
            if (pre != null && ddlDeck.Items.FindByValue(pre) != null)
            {
                ddlDeck.SelectedValue = pre;
                ComposeOpen = "open";
            }
            if (dt.Rows.Count == 0) pnlCompose.Visible = false;
        }

        private void BindStats()
        {
            DataTable dt = DbHelper.GetTable(@"
SELECT COUNT(*) AS Threads
FROM Threads t JOIN Decks d ON d.DeckId = t.DeckId
WHERE t.IsHidden = 0 AND d.Status = 'Approved'");
            DataRow r = dt.Rows[0];

            // masthead: the issue number is simply how many discussions exist, the date is today
            litIssue.Text = r["Threads"].ToString();
            litDate.Text = DateTime.Now.ToString("dddd, d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);

            // side column: newest discussions nobody has answered yet
            DataTable waiting = DbHelper.GetTable(@"
SELECT TOP 4 t.ThreadId, t.Title, t.CreatedAt, d.Title AS DeckTitle
FROM Threads t JOIN Decks d ON d.DeckId = t.DeckId
WHERE t.IsHidden = 0 AND d.Status = 'Approved'
  AND NOT EXISTS (SELECT 1 FROM Comments c WHERE c.ThreadId = t.ThreadId AND c.IsHidden = 0)
ORDER BY t.CreatedAt DESC, t.ThreadId DESC");
            rptWaiting.DataSource = waiting;
            rptWaiting.DataBind();
            pnlWaiting.Visible = waiting.Rows.Count > 0;
        }

        // ---------- helpers used by the story template ----------
        // the first story on the page is printed as the big lead story
        protected string StoryCss(int index, object hidden, object replies)
        {
            string css = index == 0 ? "np-story np-lead" : "np-story";
            if (Convert.ToBoolean(hidden)) css += " is-hidden";
            return css;
        }

        protected string ReplyNote(object replies, object lastActivity)
        {
            int n = Convert.ToInt32(replies);
            if (n == 0) return "<span class=\"np-awaiting\">Awaiting a reply</span>";
            return "<span class=\"np-replies\"><b>" + CommunityTools.Plural(n, "reply", "replies") + "</b> &middot; last " +
                   CommunityTools.TimeAgo(lastActivity) + "</span>";
        }

        private void BindThreads()
        {
            List<string> where = new List<string> { "d.Status = 'Approved'" };
            List<SqlParameter> ps = new List<SqlParameter>();
            if (!showHidden) where.Add("t.IsHidden = 0");
            if (query.Length > 0)
            {
                where.Add("(t.Title LIKE @q ESCAPE '\\' OR t.Body LIKE @q ESCAPE '\\' OR d.Title LIKE @q ESCAPE '\\')");
                ps.Add(DbHelper.P("@q", "%" + CommunityTools.EscapeLike(query) + "%"));
            }
            if (show == "open")
                where.Add("NOT EXISTS (SELECT 1 FROM Comments c WHERE c.ThreadId = t.ThreadId AND c.IsHidden = 0)");
            string whereSql = string.Join(" AND ", where);

            string order;
            switch (show)
            {
                case "new": order = "t.CreatedAt DESC, t.ThreadId DESC"; break;
                case "busy": order = "Replies DESC, LastActivity DESC"; break;
                default: order = "LastActivity DESC, t.ThreadId DESC"; break;
            }

            int total = Convert.ToInt32(DbHelper.Scalar(
                "SELECT COUNT(*) FROM Threads t JOIN Decks d ON d.DeckId = t.DeckId WHERE " + whereSql, CommunityTools.Copy(ps)));

            ps.Add(DbHelper.P("@n", shown));
            DataTable dt = DbHelper.GetTable(@"
SELECT t.ThreadId, t.Title, t.Body, t.IsHidden, t.CreatedAt, u.Username, u.ProfilePic,
       d.DeckId, d.Title AS DeckTitle" + CommunityTools.ColourColumn("d") + @",
       (SELECT COUNT(*) FROM Comments c WHERE c.ThreadId = t.ThreadId AND c.IsHidden = 0) AS Replies,
       ISNULL((SELECT MAX(c.CreatedAt) FROM Comments c WHERE c.ThreadId = t.ThreadId AND c.IsHidden = 0), t.CreatedAt) AS LastActivity
FROM Threads t
JOIN Users u ON u.UserId = t.UserId
JOIN Decks d ON d.DeckId = t.DeckId
WHERE " + whereSql + @"
ORDER BY " + order + @"
OFFSET 0 ROWS FETCH NEXT @n ROWS ONLY", ps.ToArray());

            rptThreads.DataSource = dt;
            rptThreads.DataBind();

            string[,] tabs = { { "latest", "Latest activity" }, { "new", "Newest" }, { "busy", "Most replies" }, { "open", "Unanswered" } };
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < tabs.GetLength(0); i++)
            {
                bool on = tabs[i, 0] == show;
                sb.Append("<a href=\"").Append(HttpUtility.HtmlAttributeEncode(Url(query, tabs[i, 0], showHidden, PageSize))).Append("\"")
                  .Append(on ? " class=\"on\" aria-current=\"true\"" : "").Append(">").Append(tabs[i, 1]).Append("</a>");
            }
            litTabs.Text = sb.ToString();

            litResult.Text = query.Length > 0
                ? CommunityTools.Plural(total, "discussion") + " found for &ldquo;" + HttpUtility.HtmlEncode(query) + "&rdquo; &middot; <a href=\"" +
                  HttpUtility.HtmlAttributeEncode(Url("", show, showHidden, PageSize)) + "\">clear search</a>"
                : "";

            if (SessionHelper.IsAdmin)
            {
                hlHidden.Visible = true;
                hlHidden.Text = showHidden ? "Hide removed posts" : "Show removed posts";
                hlHidden.NavigateUrl = Url(query, show, !showHidden, PageSize);
            }

            pnlNone.Visible = dt.Rows.Count == 0;
            litNone.Text = query.Length > 0 ? "Nothing matches that search. Try fewer words."
                         : show == "open" ? "Every discussion has at least one reply. Nice work, everyone."
                         : "No discussions yet. Open a deck in the library and start one.";

            hlMore.Visible = total > dt.Rows.Count;
            hlMore.NavigateUrl = Url(query, show, showHidden, shown + PageSize);
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            Response.Redirect(Url(txtSearch.Text.Trim(), show, showHidden, PageSize));
        }

        protected void btnPost_Click(object sender, EventArgs e)
        {
            if (!SessionHelper.IsLoggedIn) { Response.Redirect("~/Login.aspx"); return; }
            if (!Page.IsValid)
            {
                ComposeOpen = "open";
                BindStats();
                BindThreads();
                return;
            }

            int deckId;
            int threadId = 0;
            try
            {
                // the deck must still be approved; checked inside the INSERT itself
                if (int.TryParse(ddlDeck.SelectedValue, out deckId))
                {
                    threadId = DbHelper.Insert(@"
INSERT INTO Threads (DeckId, UserId, Title, Body)
SELECT @d, @u, @t, @b FROM Decks WHERE DeckId = @d AND Status = 'Approved'",
                        DbHelper.P("@d", deckId), DbHelper.P("@u", SessionHelper.UserId),
                        DbHelper.P("@t", txtTitle.Text.Trim()), DbHelper.P("@b", txtBody.Text.Trim()));
                }
            }
            catch (Exception)
            {
                threadId = 0;
            }

            if (threadId == 0)
            {
                lblError.Text = "That discussion could not be posted. The deck may no longer be public.";
                ComposeOpen = "open";
                BindStats();
                BindThreads();
                return;
            }
            Response.Redirect("~/Thread.aspx?threadId=" + threadId + "&msg=posted");
        }
    }
}
