using System;
using System.Data;
using System.Web;
using FlashDeck;

namespace FlashDeck
{
    // One community deck: its catalogue record, the cards, upvote, save a copy, and its discussions.
    // DeckDetails.aspx?deckId=4
    public partial class DeckDetails : System.Web.UI.Page
    {
        private const int MaxCardsShown = 60;

        private int deckId;
        private int ownerId;
        private string status;
        private bool isOwner;

        protected string DeckCss { get; private set; }
        protected string ComposeOpen { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            ComposeOpen = "";
            if (!int.TryParse(Request.QueryString["deckId"], out deckId) || !LoadDeck())
            {
                ShowMissing();
                return;
            }
            if (!IsPostBack) BindLists();
        }

        private void ShowMissing()
        {
            pnlMissing.Visible = true;
            pnlDeck.Visible = false;
            Title = "Deck not found - FlashDeck";
        }

        // Loads the record. Approved decks are public. The owner and admins can also preview
        // a deck that is not approved (so an admin can read it before approving).
        private bool LoadDeck()
        {
            int uid = SessionHelper.IsLoggedIn ? SessionHelper.UserId : 0;
            DataTable dt = DbHelper.GetTable(@"
SELECT d.OwnerId, d.Title, d.Description, d.Tags, d.Status, d.CreatedAt" + CommunityTools.ColourColumn("d") + @",
       u.Username, u.ProfilePic, u.CreatedAt AS MemberSince, u.IsActive,
       (SELECT COUNT(*) FROM Cards c WHERE c.DeckId = d.DeckId) AS CardCount,
       (SELECT COUNT(*) FROM Upvotes v WHERE v.DeckId = d.DeckId) AS Votes,
       (SELECT COUNT(*) FROM Threads t WHERE t.DeckId = d.DeckId AND t.IsHidden = 0) AS ThreadCount,
       (SELECT COUNT(*) FROM Decks k WHERE k.CopiedFromDeckId = d.DeckId AND k.OwnerId <> d.OwnerId) AS Saves,
       (SELECT COUNT(*) FROM Decks k WHERE k.CopiedFromDeckId = d.DeckId AND k.OwnerId = @uid) AS MyCopies,
       CASE WHEN EXISTS (SELECT 1 FROM Upvotes v WHERE v.DeckId = d.DeckId AND v.UserId = @uid) THEN 1 ELSE 0 END AS Voted
FROM Decks d JOIN Users u ON u.UserId = d.OwnerId
WHERE d.DeckId = @id", DbHelper.P("@id", deckId), DbHelper.P("@uid", uid));
            if (dt.Rows.Count != 1) return false;

            DataRow r = dt.Rows[0];
            ownerId = Convert.ToInt32(r["OwnerId"]);
            status = r["Status"].ToString();
            isOwner = uid > 0 && uid == ownerId;
            bool isPublic = status == "Approved" && Convert.ToBoolean(r["IsActive"]);
            if (!isPublic && !isOwner && !SessionHelper.IsAdmin) return false;

            string title = r["Title"].ToString();
            Title = title + " - FlashDeck community";
            DeckCss = CommunityTools.DeckStyle(r["CoverColour"], deckId);

            litCrumb.Text = HttpUtility.HtmlEncode(title);
            litCallNo.Text = CommunityTools.CallNumber(deckId);
            litTitle.Text = HttpUtility.HtmlEncode(title);
            litAvatar.Text = CommunityTools.Avatar(r["Username"], r["ProfilePic"], "cm-av--lg");
            litAuthor.Text = HttpUtility.HtmlEncode(r["Username"].ToString()) + (isOwner ? " <span class=\"cm-badge cm-badge--you\">you</span>" : "");
            litDates.Text = "Added " + CommunityTools.TimeAgo(r["CreatedAt"]) + " &middot; member since " + Convert.ToDateTime(r["MemberSince"]).ToString("MMM yyyy");

            string desc = r["Description"].ToString().Trim();
            litDesc.Text = desc.Length == 0 ? "<em class=\"muted\">The author did not add a description.</em>" : HttpUtility.HtmlEncode(desc);
            litTags.Text = CommunityTools.TagLinks(r["Tags"], 8);

            int votes = Convert.ToInt32(r["Votes"]);
            litCards.Text = r["CardCount"].ToString();
            litVotes.Text = votes.ToString();
            litThreads.Text = r["ThreadCount"].ToString();
            litSaves.Text = r["Saves"].ToString();

            if (!isPublic)
            {
                pnlNotPublic.Visible = true;
                litBadge.Text = "<span class=\"cm-badge cm-badge--hidden\">Not public</span>";
                litNotPublic.Text = (isOwner ? "Only you" : "Only you as an admin") + " can see this page right now. The deck is <strong>" +
                    (status == "Pending" ? "waiting for review" : status.ToLower()) + "</strong>, so it is not in the library.";
            }
            else
            {
                litBadge.Text = "";
            }

            SetupActions(r, votes, isPublic);
            return true;
        }

        private void SetupActions(DataRow r, int votes, bool isPublic)
        {
            bool loggedIn = SessionHelper.IsLoggedIn;
            bool voted = Convert.ToInt32(r["Voted"]) == 1;
            string arrow = "<svg class=\"cm-ico\"><use href=\"#cm-i-up\" /></svg>";

            // upvote: real button for other members, login link for guests, plain count for the owner
            lbUpvote.Visible = loggedIn && !isOwner && isPublic;
            lbUpvote.CssClass = voted ? "cm-upvote is-on" : "cm-upvote";
            lbUpvote.Text = arrow + "<span>" + (voted ? "Upvoted" : "Upvote") + "</span><b>" + votes + "</b>";
            lbUpvote.ToolTip = voted ? "Click to remove your upvote" : "Tell others this deck is good";

            hlLoginVote.Visible = !loggedIn;
            hlLoginVote.Text = arrow + "<span>Log in to upvote</span><b>" + votes + "</b>";

            litOwnerVotes.Text = isOwner || (!isPublic && loggedIn)
                ? "<span class=\"cm-upvote is-off\">" + arrow + "<span>Upvotes</span><b>" + votes + "</b></span>"
                : "";

            // save a copy
            int mine = Convert.ToInt32(r["MyCopies"]);
            btnSaveCopy.Visible = loggedIn && !isOwner && isPublic;
            btnSaveCopy.Text = mine > 0 ? "Save another copy" : "Save to my decks";
            hlLoginSave.Visible = !loggedIn;
            hlManage.Visible = isOwner;
            hlManage.NavigateUrl = "~/ManageCards.aspx?deckId=" + deckId;

            if (isOwner) litSaveNote.Text = "This is your deck. Edit it from My decks.";
            else if (mine > 0) litSaveNote.Text = "You already have " + CommunityTools.Plural(mine, "copy", "copies") + " of this deck in My decks.";
            else litSaveNote.Text = "Saving makes your own private copy. Changing it will not touch the original.";

            pnlCompose.Visible = loggedIn && isPublic;
            pnlLoginToPost.Visible = !loggedIn;
        }

        private void BindLists()
        {
            DataTable cards = DbHelper.GetTable(
                "SELECT TOP " + (MaxCardsShown + 1) + " Question, Answer FROM Cards WHERE DeckId = @d ORDER BY " + CommunityTools.CardOrder(),
                DbHelper.P("@d", deckId));
            bool more = cards.Rows.Count > MaxCardsShown;
            if (more) cards.Rows.RemoveAt(MaxCardsShown);
            rptCards.DataSource = cards;
            rptCards.DataBind();
            litMoreCards.Text = more ? "<p class=\"cm-hint\">Showing the first " + MaxCardsShown + " cards. Save a copy to see them all.</p>"
                              : cards.Rows.Count == 0 ? "<p class=\"cm-hint\">This deck has no cards yet.</p>" : "";

            // admins also see hidden threads so they can bring them back
            DataTable threads = DbHelper.GetTable(@"
SELECT t.ThreadId, t.Title, t.Body, t.IsHidden, u.Username, u.ProfilePic,
       (SELECT COUNT(*) FROM Comments c WHERE c.ThreadId = t.ThreadId AND c.IsHidden = 0) AS Replies,
       ISNULL((SELECT MAX(c.CreatedAt) FROM Comments c WHERE c.ThreadId = t.ThreadId AND c.IsHidden = 0), t.CreatedAt) AS LastActivity
FROM Threads t JOIN Users u ON u.UserId = t.UserId
WHERE t.DeckId = @d AND (t.IsHidden = 0 OR @admin = 1)
ORDER BY LastActivity DESC", DbHelper.P("@d", deckId), DbHelper.P("@admin", SessionHelper.IsAdmin ? 1 : 0));
            rptThreads.DataSource = threads;
            rptThreads.DataBind();
            pnlNoThreads.Visible = threads.Rows.Count == 0;
            litThreadCount.Text = threads.Rows.Count == 0 ? "" : "<span class=\"cm-badge\">" + threads.Rows.Count + "</span>";
            if (threads.Rows.Count == 0) ComposeOpen = "open";
        }

        // ---------- actions ----------
        protected void lbUpvote_Click(object sender, EventArgs e)
        {
            if (!SessionHelper.IsLoggedIn) { Response.Redirect("~/Login.aspx"); return; }
            try
            {
                bool nowOn;
                string problem = CommunityTools.ToggleUpvote(deckId, SessionHelper.UserId, out nowOn);
                if (problem != null) lblError.Text = problem;
                else lblMessage.Text = nowOn ? "Upvoted. Thanks for helping others find good decks." : "Upvote removed.";
            }
            catch (Exception)
            {
                lblError.Text = "Your upvote could not be saved. Please try again.";
            }
            Reload();
        }

        protected void btnSaveCopy_Click(object sender, EventArgs e)
        {
            if (!SessionHelper.IsLoggedIn) { Response.Redirect("~/Login.aspx"); return; }

            // DeckCopyHelper does not check permission, so check here: only approved decks of other people
            if (status != "Approved" || isOwner)
            {
                lblError.Text = "This deck cannot be copied.";
                Reload();
                return;
            }
            try
            {
                int newId = DeckCopyHelper.CopyDeck(deckId, SessionHelper.UserId);
                if (newId > 0)
                    lblMessage.Text = "Saved to your decks. <a href=\"ManageCards.aspx?deckId=" + newId + "\">Open your copy</a>";
                else
                    lblError.Text = "The deck could not be copied.";
            }
            catch (Exception)
            {
                lblError.Text = "The deck could not be copied. Please try again.";
            }
            Reload();
        }

        protected void btnPost_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { BindLists(); ComposeOpen = "open"; return; }
            if (!SessionHelper.IsLoggedIn) { Response.Redirect("~/Login.aspx"); return; }
            if (status != "Approved")
            {
                lblError.Text = "Discussions can only be started on decks in the community library.";
                Reload();
                return;
            }

            int threadId;
            try
            {
                threadId = DbHelper.Insert("INSERT INTO Threads (DeckId, UserId, Title, Body) VALUES (@d, @u, @t, @b)",
                    DbHelper.P("@d", deckId), DbHelper.P("@u", SessionHelper.UserId),
                    DbHelper.P("@t", txtThreadTitle.Text.Trim()), DbHelper.P("@b", txtThreadBody.Text.Trim()));
            }
            catch (Exception)
            {
                lblError.Text = "Your discussion could not be posted. Please try again.";
                ComposeOpen = "open";
                BindLists();
                return;
            }
            Response.Redirect("~/Thread.aspx?threadId=" + threadId + "&msg=posted");
        }

        private void Reload()
        {
            if (!LoadDeck()) { ShowMissing(); return; }
            BindLists();
        }
    }
}
