using System;
using System.Data;
using System.Web;
using System.Web.UI.WebControls;

namespace FlashDeck
{
    public partial class SharedView : System.Web.UI.Page
    {
        // Rebuilt on every request from the token in the URL.
        private Guid _token;
        private int _deckId;
        private int _ownerId;
        private DataTable _cards;
        private bool _ready;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!ReadToken(out _token))
            {
                pnlUnavailable.Visible = true;
                return;
            }

            try
            {
                DataRow deck = FindSharedDeck(_token);
                if (deck == null)
                {
                    pnlUnavailable.Visible = true;
                    return;
                }

                _deckId = (int)deck["DeckId"];
                _ownerId = (int)deck["OwnerId"];
                _cards = LoadCards(_deckId);

                ShowDeckDetails(deck);
                pnlDeck.Visible = true;
                _ready = true;
            }
            catch (Exception)
            {
                _ready = false;
                pnlDeck.Visible = false;
                ShowError("Sorry, the shared deck could not be loaded. Please try again in a moment.");
            }
        }

        // Which save option to show depends on the login, so it is set after any click is handled.
        protected void Page_PreRender(object sender, EventArgs e)
        {
            if (!_ready) return;
            ShowCards();
            ShowSaveOptions();
            ShowSavedMessage();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!_ready) return;

            int newDeckId;
            try
            {
                if (!CanSaveCopy())
                {
                    ShowError("This deck cannot be saved. The link may have been cancelled, or you need to log in.");
                    return;
                }
                newDeckId = DeckCopyHelper.CopyDeck(_deckId, SessionHelper.UserId);
            }
            catch (Exception)
            {
                ShowError("Sorry, the deck could not be saved. Please try again in a moment.");
                return;
            }

            if (newDeckId == 0)
            {
                ShowError("The deck could not be found, so no copy was made.");
                return;
            }

            Response.Redirect("~/SharedView.aspx?token=" + _token.ToString("D") + "&saved=1");
        }

        private bool ReadToken(out Guid token)
        {
            return Guid.TryParse(Request.QueryString["token"], out token);
        }

        private DataRow FindSharedDeck(Guid token)
        {
            DataTable dt = DbHelper.GetTable(
                "SELECT TOP 1 d.DeckId, d.OwnerId, d.Title, d.Description, d.Tags, u.Username " +
                "FROM ShareLinks s " +
                "INNER JOIN Decks d ON d.DeckId = s.DeckId " +
                "INNER JOIN Users u ON u.UserId = d.OwnerId " +
                "WHERE s.Token = @t AND s.IsActive = 1",
                DbHelper.P("@t", token));
            return dt.Rows.Count == 1 ? dt.Rows[0] : null;
        }

        private DataTable LoadCards(int deckId)
        {
            return DbHelper.GetTable(
                "SELECT Question, Answer FROM Cards WHERE DeckId = @id ORDER BY Position, CardId",
                DbHelper.P("@id", deckId));
        }

        private bool TokenIsActive(int deckId, Guid token)
        {
            object count = DbHelper.Scalar(
                "SELECT COUNT(*) FROM ShareLinks WHERE DeckId = @id AND Token = @t AND IsActive = 1",
                DbHelper.P("@id", deckId),
                DbHelper.P("@t", token));
            return Convert.ToInt32(count) > 0;
        }

        // CopyDeck does no permission check, so every condition is checked again here.
        private bool CanSaveCopy()
        {
            return SessionHelper.IsLoggedIn
                && SessionHelper.UserId != _ownerId
                && TokenIsActive(_deckId, _token);
        }

        private void ShowDeckDetails(DataRow deck)
        {
            string description = deck["Description"].ToString();
            string tags = deck["Tags"].ToString();

            litTitle.Text = deck["Title"].ToString();
            litOwner.Text = deck["Username"].ToString();

            phDescription.Visible = !string.IsNullOrWhiteSpace(description);
            litDescription.Text = description;
            phTags.Visible = !string.IsNullOrWhiteSpace(tags);
            litTags.Text = tags;

            int count = _cards.Rows.Count;
            lblCardCount.Text = count + (count == 1 ? " card" : " cards");
            hlStudy.NavigateUrl = "~/Study.aspx?deckId=" + _deckId + "&token=" + _token.ToString("D");
        }

        private void ShowCards()
        {
            bool hasCards = _cards.Rows.Count > 0;
            pnlNoCards.Visible = !hasCards;
            gvCards.Visible = hasCards;
            if (!hasCards) return;

            gvCards.DataSource = _cards;
            gvCards.DataBind();
        }

        private void ShowSaveOptions()
        {
            bool loggedIn = SessionHelper.IsLoggedIn;
            bool isOwner = loggedIn && SessionHelper.UserId == _ownerId;

            pnlOwner.Visible = isOwner;
            pnlGuest.Visible = !loggedIn;
            pnlSave.Visible = loggedIn && !isOwner;
        }

        private void ShowSavedMessage()
        {
            if (IsPostBack || !SessionHelper.IsLoggedIn) return;
            pnlSaved.Visible = Request.QueryString["saved"] == "1";
        }

        private void ShowError(string text)
        {
            lblError.Text = text;
            lblError.Visible = true;
        }
    }
}
