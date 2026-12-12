using System;
using System.Data;
using System.Web;
using System.Web.UI.WebControls;
using FlashDeck;

namespace FlashDeck
{
    // One discussion: the opening post and its replies. Thread.aspx?threadId=1
    // Members reply and can edit/delete their own posts. Admins can hide, show again or delete anything.
    public partial class Thread : System.Web.UI.Page
    {
        private int threadId;
        private int authorId;
        private bool threadHidden;

        protected string PostCss { get; private set; }
        protected string DeckCss { get; private set; }

        private int EditingCommentId
        {
            get { return ViewState["editing"] == null ? 0 : (int)ViewState["editing"]; }
            set { ViewState["editing"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!int.TryParse(Request.QueryString["threadId"], out threadId) || !LoadThread())
            {
                ShowMissing();
                return;
            }
            if (!IsPostBack)
            {
                if (Request.QueryString["msg"] == "posted") lblMessage.Text = "Your discussion is live.";
                else if (Request.QueryString["msg"] == "replied") lblMessage.Text = "Reply posted.";
                BindReplies();
            }
        }

        private void ShowMissing()
        {
            pnlMissing.Visible = true;
            pnlThread.Visible = false;
            Title = "Discussion not found - FlashDeck";
        }

        // Members see visible threads on approved decks. Admins see everything so they can moderate.
        private bool LoadThread()
        {
            DataTable dt = DbHelper.GetTable(@"
SELECT t.UserId, t.Title, t.Body, t.IsHidden, t.CreatedAt, u.Username, u.ProfilePic, u.Role,
       d.DeckId, d.Title AS DeckTitle, d.Status AS DeckStatus" + CommunityTools.ColourColumn("d") + @",
       o.Username AS DeckOwner,
       (SELECT COUNT(*) FROM Cards c WHERE c.DeckId = d.DeckId) AS CardCount
FROM Threads t
JOIN Users u ON u.UserId = t.UserId
JOIN Decks d ON d.DeckId = t.DeckId
JOIN Users o ON o.UserId = d.OwnerId
WHERE t.ThreadId = @id", DbHelper.P("@id", threadId));
            if (dt.Rows.Count != 1) return false;

            DataRow r = dt.Rows[0];
            threadHidden = Convert.ToBoolean(r["IsHidden"]);
            bool deckPublic = r["DeckStatus"].ToString() == "Approved";
            if ((threadHidden || !deckPublic) && !SessionHelper.IsAdmin) return false;

            authorId = Convert.ToInt32(r["UserId"]);
            int deckId = Convert.ToInt32(r["DeckId"]);
            string title = r["Title"].ToString();
            string deckTitle = HttpUtility.HtmlEncode(r["DeckTitle"].ToString());
            bool mine = CommunityTools.IsMine(authorId);

            Title = title + " - FlashDeck forum";
            litCrumb.Text = HttpUtility.HtmlEncode(title);
            litCrumbDeck.Text = "<a href=\"DeckDetails.aspx?deckId=" + deckId + "\">" + deckTitle + "</a>";
            litDate.Text = DateTime.Now.ToString("dddd, d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);

            PostCss = threadHidden ? "np-article is-hidden" : "np-article";
            DeckCss = CommunityTools.DeckStyle(r["CoverColour"], deckId);
            litKicker.Text = "<a class=\"np-kicker\" href=\"DeckDetails.aspx?deckId=" + deckId + "\">" + deckTitle + "</a>";
            litPostAvatar.Text = CommunityTools.Avatar(r["Username"], r["ProfilePic"], "cm-av--lg");
            litPostAuthor.Text = HttpUtility.HtmlEncode(r["Username"].ToString());
            litPostBadges.Text = " <span class=\"cm-badge cm-badge--op\">Started it</span>" +
                (r["Role"].ToString() == "Admin" ? " <span class=\"cm-badge cm-badge--admin\">Admin</span>" : "") +
                (mine ? " <span class=\"cm-badge cm-badge--you\">You</span>" : "") +
                (threadHidden ? " <span class=\"cm-badge cm-badge--hidden\">Hidden from members</span>" : "") +
                (!deckPublic ? " <span class=\"cm-badge cm-badge--hidden\">Deck not public</span>" : "");
            litPostWhen.Text = CommunityTools.TimeAgo(r["CreatedAt"]);
            litPostTitle.Text = HttpUtility.HtmlEncode(title);
            litPostBody.Text = HttpUtility.HtmlEncode(r["Body"].ToString());

            if (!IsPostBack || !pnlPostEdit.Visible)
            {
                txtEditTitle.Text = title;
                txtEditBody.Text = r["Body"].ToString();
            }

            // who can do what with the opening post
            lbEditThread.Visible = mine && !threadHidden;
            lbHideThread.Visible = CommunityTools.CanModerate();
            lbHideThread.Text = threadHidden ? "Show to members again" : "Hide from members";
            lbDeleteThread.Visible = mine || CommunityTools.CanModerate();

            // the deck this thread is about, boxed like a notice in the paper
            litDeckRef.Text =
                "<div class=\"np-box np-deckbox\" style=\"" + DeckCss + "\">" +
                "<h2>About the deck</h2>" +
                "<p class=\"np-kicker\">" + CommunityTools.CallNumber(deckId) + "</p>" +
                "<p class=\"np-deckbox-title\">" + deckTitle + "</p>" +
                "<p class=\"np-letter-sub\">by " + HttpUtility.HtmlEncode(r["DeckOwner"].ToString()) + " &middot; " + CommunityTools.Plural(r["CardCount"], "card") + "</p>" +
                "<a class=\"np-more\" href=\"DeckDetails.aspx?deckId=" + deckId + "\">Open the deck &rarr;</a></div>";

            // reply box
            bool loggedIn = SessionHelper.IsLoggedIn;
            pnlReply.Visible = loggedIn && !threadHidden;
            pnlLoginToReply.Visible = !loggedIn;
            pnlClosed.Visible = loggedIn && threadHidden;
            if (loggedIn)
                litMyAvatar.Text = CommunityTools.Avatar(SessionHelper.Username, SessionHelper.ProfilePic, "cm-av--sm") +
                                   " <b>" + HttpUtility.HtmlEncode(SessionHelper.Username) + "</b>";
            return true;
        }

        private void BindReplies()
        {
            DataTable dt = DbHelper.GetTable(@"
SELECT c.CommentId, c.UserId, c.Body, c.IsHidden, c.CreatedAt, u.Username, u.ProfilePic, u.Role
FROM Comments c JOIN Users u ON u.UserId = c.UserId
WHERE c.ThreadId = @t AND (c.IsHidden = 0 OR @admin = 1)
ORDER BY c.CreatedAt, c.CommentId", DbHelper.P("@t", threadId), DbHelper.P("@admin", SessionHelper.IsAdmin ? 1 : 0));
            rptReplies.DataSource = dt;
            rptReplies.DataBind();

            int visible = 0;
            foreach (DataRow r in dt.Rows)
                if (!Convert.ToBoolean(r["IsHidden"])) visible++;

            litReplyCount.Text = visible == 0 ? "" : "(" + visible + ")";
            pnlNoReplies.Visible = dt.Rows.Count == 0;
        }

        // ---------- helpers used by the reply template ----------
        protected bool IsEditing(object commentId)
        {
            return Convert.ToInt32(commentId) == EditingCommentId;
        }

        protected bool CanEdit(object dataItem)
        {
            DataRowView r = (DataRowView)dataItem;
            return CommunityTools.IsMine(r["UserId"]) && !Convert.ToBoolean(r["IsHidden"]) && !IsEditing(r["CommentId"]);
        }

        protected bool CanDelete(object dataItem)
        {
            DataRowView r = (DataRowView)dataItem;
            return CommunityTools.IsMine(r["UserId"]) || CommunityTools.CanModerate();
        }

        protected string ReplyCss(object dataItem)
        {
            DataRowView r = (DataRowView)dataItem;
            string css = "np-reply";
            if (Convert.ToInt32(r["UserId"]) == authorId) css += " is-op";
            if (CommunityTools.IsMine(r["UserId"])) css += " is-mine";
            if (Convert.ToBoolean(r["IsHidden"])) css += " is-hidden";
            return css;
        }

        protected string Badges(object dataItem)
        {
            DataRowView r = (DataRowView)dataItem;
            string b = "";
            if (Convert.ToInt32(r["UserId"]) == authorId) b += "<span class=\"cm-badge cm-badge--op\">OP</span> ";
            if (r["Role"].ToString() == "Admin") b += "<span class=\"cm-badge cm-badge--admin\">Admin</span> ";
            if (CommunityTools.IsMine(r["UserId"])) b += "<span class=\"cm-badge cm-badge--you\">You</span> ";
            if (Convert.ToBoolean(r["IsHidden"])) b += "<span class=\"cm-badge cm-badge--hidden\">Hidden</span> ";
            return b;
        }

        // ---------- post a reply ----------
        protected void btnReply_Click(object sender, EventArgs e)
        {
            if (!SessionHelper.IsLoggedIn) { Response.Redirect("~/Login.aspx"); return; }
            if (!Page.IsValid) { BindReplies(); return; }

            int newId;
            try
            {
                // the INSERT only happens while the thread is still visible
                newId = DbHelper.Insert(@"
INSERT INTO Comments (ThreadId, UserId, Body)
SELECT @t, @u, @b FROM Threads WHERE ThreadId = @t AND IsHidden = 0",
                    DbHelper.P("@t", threadId), DbHelper.P("@u", SessionHelper.UserId), DbHelper.P("@b", txtReply.Text.Trim()));
            }
            catch (Exception)
            {
                newId = 0;
            }

            if (newId == 0)
            {
                lblError.Text = "Your reply could not be posted. Please try again.";
                BindReplies();
                return;
            }
            // redirect after posting so refreshing the page does not post the reply twice
            Response.Redirect("~/Thread.aspx?threadId=" + threadId + "&msg=replied#c" + newId);
        }

        // ---------- reply actions ----------
        protected void rptReplies_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int commentId;
            int.TryParse(Convert.ToString(e.CommandArgument), out commentId);
            int uid = SessionHelper.IsLoggedIn ? SessionHelper.UserId : 0;
            if (uid == 0) { Response.Redirect("~/Login.aspx"); return; }

            try
            {
                switch (e.CommandName)
                {
                    case "Edit":
                        EditingCommentId = commentId;
                        break;

                    case "CancelEdit":
                        EditingCommentId = 0;
                        break;

                    case "SaveEdit":
                        if (!Page.IsValid) break;
                        TextBox box = (TextBox)e.Item.FindControl("txtEditReply");
                        string body = box.Text.Trim();
                        if (body.Length == 0 || body.Length > 1000) { lblError.Text = "A reply needs 1 to 1000 characters."; break; }
                        int saved = DbHelper.Execute(
                            "UPDATE Comments SET Body = @b WHERE CommentId = @id AND ThreadId = @t AND UserId = @u AND IsHidden = 0",
                            DbHelper.P("@b", body), DbHelper.P("@id", commentId), DbHelper.P("@t", threadId), DbHelper.P("@u", uid));
                        EditingCommentId = 0;
                        if (saved == 1) lblMessage.Text = "Reply updated."; else lblError.Text = "You can only edit your own replies.";
                        break;

                    case "Hide":
                        if (!CommunityTools.CanModerate()) break;
                        DbHelper.Execute("UPDATE Comments SET IsHidden = CASE IsHidden WHEN 1 THEN 0 ELSE 1 END WHERE CommentId = @id AND ThreadId = @t",
                            DbHelper.P("@id", commentId), DbHelper.P("@t", threadId));
                        lblMessage.Text = "Reply visibility changed.";
                        break;

                    case "Remove":
                        int gone = DbHelper.Execute(
                            "DELETE FROM Comments WHERE CommentId = @id AND ThreadId = @t AND (UserId = @u OR @admin = 1)",
                            DbHelper.P("@id", commentId), DbHelper.P("@t", threadId), DbHelper.P("@u", uid),
                            DbHelper.P("@admin", CommunityTools.CanModerate() ? 1 : 0));
                        if (gone == 1) lblMessage.Text = "Reply deleted."; else lblError.Text = "That reply could not be deleted.";
                        break;
                }
            }
            catch (Exception)
            {
                lblError.Text = "Something went wrong. Please try again.";
            }
            BindReplies();
        }

        // ---------- opening post actions ----------
        protected void lbEditThread_Click(object sender, EventArgs e)
        {
            pnlPostView.Visible = false;
            phPostBody.Visible = false;
            pnlPostEdit.Visible = true;
            lbEditThread.Visible = false;
            BindReplies();
        }

        protected void lbCancelThread_Click(object sender, EventArgs e)
        {
            pnlPostView.Visible = true;
            phPostBody.Visible = true;
            pnlPostEdit.Visible = false;
            LoadThread();
            BindReplies();
        }

        protected void btnSaveThread_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { BindReplies(); return; }
            try
            {
                int rows = DbHelper.Execute(
                    "UPDATE Threads SET Title = @title, Body = @body WHERE ThreadId = @id AND UserId = @u AND IsHidden = 0",
                    DbHelper.P("@title", txtEditTitle.Text.Trim()), DbHelper.P("@body", txtEditBody.Text.Trim()),
                    DbHelper.P("@id", threadId), DbHelper.P("@u", SessionHelper.IsLoggedIn ? SessionHelper.UserId : 0));
                if (rows == 1) lblMessage.Text = "Discussion updated."; else lblError.Text = "You can only edit your own discussions.";
            }
            catch (Exception)
            {
                lblError.Text = "Your changes could not be saved. Please try again.";
            }
            pnlPostView.Visible = true;
            phPostBody.Visible = true;
            pnlPostEdit.Visible = false;
            LoadThread();
            BindReplies();
        }

        protected void lbHideThread_Click(object sender, EventArgs e)
        {
            if (!CommunityTools.CanModerate()) return;
            try
            {
                DbHelper.Execute("UPDATE Threads SET IsHidden = CASE IsHidden WHEN 1 THEN 0 ELSE 1 END WHERE ThreadId = @id",
                    DbHelper.P("@id", threadId));
                lblMessage.Text = threadHidden ? "Members can see this discussion again." : "Hidden. Only admins can see it now.";
            }
            catch (Exception)
            {
                lblError.Text = "Something went wrong. Please try again.";
            }
            LoadThread();
            BindReplies();
        }

        protected void lbDeleteThread_Click(object sender, EventArgs e)
        {
            int uid = SessionHelper.IsLoggedIn ? SessionHelper.UserId : 0;
            int rows = 0;
            try
            {
                // comments go with it (ON DELETE CASCADE)
                rows = DbHelper.Execute("DELETE FROM Threads WHERE ThreadId = @id AND (UserId = @u OR @admin = 1)",
                    DbHelper.P("@id", threadId), DbHelper.P("@u", uid), DbHelper.P("@admin", CommunityTools.CanModerate() ? 1 : 0));
            }
            catch (Exception)
            {
                rows = 0;
            }
            if (rows == 1) Response.Redirect("~/Forum.aspx?msg=deleted");
            lblError.Text = "That discussion could not be deleted.";
            BindReplies();
        }
    }
}
