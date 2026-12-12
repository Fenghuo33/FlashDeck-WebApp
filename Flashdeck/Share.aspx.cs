using System;

namespace FlashDeck
{
    public partial class Share : System.Web.UI.Page
    {
        // The owner check is inside every statement, not only in Page_Load.
        private const string CreateSql =
            "INSERT INTO ShareLinks (DeckId) " +
            "SELECT DeckId FROM Decks WHERE DeckId = @d AND OwnerId = @uid " +
            "AND NOT EXISTS (SELECT 1 FROM ShareLinks WHERE DeckId = @d AND IsActive = 1)";

        // One batch, so the old links are never cancelled without a new one being made.
        private const string RegenerateSql = @"
SET XACT_ABORT ON;
BEGIN TRAN;
UPDATE ShareLinks SET IsActive = 0
WHERE DeckId = @d AND IsActive = 1
AND EXISTS (SELECT 1 FROM Decks WHERE DeckId = @d AND OwnerId = @uid);
INSERT INTO ShareLinks (DeckId)
SELECT DeckId FROM Decks WHERE DeckId = @d AND OwnerId = @uid;
COMMIT;";

        private const string CancelSql =
            "UPDATE ShareLinks SET IsActive = 0 " +
            "WHERE DeckId = @d AND IsActive = 1 " +
            "AND EXISTS (SELECT 1 FROM Decks WHERE DeckId = @d AND OwnerId = @uid)";

        private const string RemoveCancelledSql =
            "DELETE FROM ShareLinks " +
            "WHERE DeckId = @d AND IsActive = 0 " +
            "AND EXISTS (SELECT 1 FROM Decks WHERE DeckId = @d AND OwnerId = @uid)";

        private int _deckId;
        private bool _ready;

        protected void Page_Load(object sender, EventArgs e)
        {
            SessionHelper.RequireLogin(this);

            if (!ReadDeckId(out _deckId))
                Response.Redirect("~/MyDecks.aspx");

            string title;
            try
            {
                title = FindOwnedDeckTitle(_deckId);
            }
            catch (Exception)
            {
                ShowError("Sorry, the deck could not be loaded. Please try again in a moment.");
                return;
            }

            // Redirect has to stay outside the try, it works by throwing.
            if (title == null)
                Response.Redirect("~/MyDecks.aspx");

            litTitle.Text = title;
            hlStudy.NavigateUrl = "~/Study.aspx?deckId=" + _deckId;
            hlExport.NavigateUrl = "~/Export.aspx?deckId=" + _deckId;
            pnlShare.Visible = true;
            _ready = true;
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            if (!_ready) return;
            ShowSuccessMessage();
            ShowLinkState();
        }

        protected void btnCreate_Click(object sender, EventArgs e)
        {
            RunAction(CreateLink, "created",
                "Could not create a link. One may already exist, so check the page and try again.");
        }

        protected void btnRegenerate_Click(object sender, EventArgs e)
        {
            RunAction(RegenerateLink, "regenerated",
                "Could not generate a new link. Please try again.");
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            RunAction(CancelLink, "cancelled",
                "There is no active link to cancel.");
        }

        protected void btnRemoveCancelled_Click(object sender, EventArgs e)
        {
            RunAction(RemoveCancelledLinks, "removed",
                "There are no cancelled links to remove.");
        }

        private bool ReadDeckId(out int deckId)
        {
            return int.TryParse(Request.QueryString["deckId"], out deckId) && deckId > 0;
        }

        private string FindOwnedDeckTitle(int deckId)
        {
            object title = DbHelper.Scalar(
                "SELECT Title FROM Decks WHERE DeckId = @id AND OwnerId = @uid",
                DbHelper.P("@id", deckId),
                DbHelper.P("@uid", SessionHelper.UserId));
            return title == null ? null : title.ToString();
        }

        private Guid? FindActiveToken()
        {
            object token = DbHelper.Scalar(
                "SELECT TOP 1 Token FROM ShareLinks WHERE DeckId = @id AND IsActive = 1 ORDER BY ShareId DESC",
                DbHelper.P("@id", _deckId));
            return token == null ? (Guid?)null : (Guid)token;
        }

        private int CountCancelledLinks()
        {
            object count = DbHelper.Scalar(
                "SELECT COUNT(*) FROM ShareLinks WHERE DeckId = @id AND IsActive = 0",
                DbHelper.P("@id", _deckId));
            return Convert.ToInt32(count);
        }

        private bool CreateLink()
        {
            return RunOwnerStatement(CreateSql);
        }

        private bool RegenerateLink()
        {
            return RunOwnerStatement(RegenerateSql);
        }

        private bool CancelLink()
        {
            return RunOwnerStatement(CancelSql);
        }

        private bool RemoveCancelledLinks()
        {
            return RunOwnerStatement(RemoveCancelledSql);
        }

        private bool RunOwnerStatement(string sql)
        {
            int rows = DbHelper.Execute(sql,
                DbHelper.P("@d", _deckId),
                DbHelper.P("@uid", SessionHelper.UserId));
            return rows > 0;
        }

        // Post, redirect, get: a refresh after an action cannot repeat it.
        private void RunAction(Func<bool> action, string message, string failText)
        {
            if (!_ready) return;

            bool done;
            try
            {
                done = action();
            }
            catch (Exception)
            {
                ShowError("Sorry, that did not work. Please try again in a moment.");
                return;
            }

            if (!done)
            {
                ShowError(failText);
                return;
            }

            Response.Redirect("~/Share.aspx?deckId=" + _deckId + "&msg=" + message);
        }

        private void ShowLinkState()
        {
            try
            {
                Guid? token = FindActiveToken();
                int cancelled = CountCancelledLinks();

                pnlActive.Visible = token.HasValue;
                pnlNoLink.Visible = !token.HasValue;
                if (token.HasValue)
                    txtLink.Text = BuildShareUrl(token.Value);

                pnlCancelled.Visible = cancelled > 0;
                lblCancelled.Text = "This deck has " + cancelled + " cancelled link" + (cancelled == 1 ? "" : "s") + ".";
            }
            catch (Exception)
            {
                pnlActive.Visible = false;
                pnlNoLink.Visible = false;
                pnlCancelled.Visible = false;
                ShowError("Sorry, the share link could not be loaded. Please try again in a moment.");
            }
        }

        private string BuildShareUrl(Guid token)
        {
            return Request.Url.GetLeftPart(UriPartial.Authority)
                + ResolveUrl("~/SharedView.aspx?token=" + token.ToString("D"));
        }

        // Only fixed texts are shown. Any other msg value is ignored.
        private void ShowSuccessMessage()
        {
            if (IsPostBack) return;

            string text = SuccessText(Request.QueryString["msg"]);
            if (text == null) return;

            lblSuccess.Text = text;
            lblSuccess.Visible = true;
        }

        private static string SuccessText(string msg)
        {
            switch (msg)
            {
                case "created": return "Share link created.";
                case "regenerated": return "New share link generated. The old link no longer works.";
                case "cancelled": return "Sharing cancelled. The link no longer works.";
                case "removed": return "Cancelled links removed.";
                default: return null;
            }
        }

        private void ShowError(string text)
        {
            lblError.Text = text;
            lblError.Visible = true;
        }
    }
}
