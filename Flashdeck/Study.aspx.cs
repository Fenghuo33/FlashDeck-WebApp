using System;
using System.Data;
using System.Web.UI.HtmlControls;

namespace FlashDeck
{
    public partial class Study : System.Web.UI.Page
    {
        // Rebuilt on every request. They are not kept in ViewState.
        private DataTable _cards;
        private bool _isOwner;
        private bool _isApproved;
        private bool _viaToken;

        // Only these two values live in ViewState.
        private int CurrentIndex
        {
            get { return ViewState["cardIndex"] is int ? (int)ViewState["cardIndex"] : 0; }
            set { ViewState["cardIndex"] = value; }
        }

        private bool AnswerFirst
        {
            get { return ViewState["answerFirst"] is bool && (bool)ViewState["answerFirst"]; }
            set { ViewState["answerFirst"] = value; }
        }

        // Access is checked and the cards are loaded on every request, postbacks included.
        protected void Page_Load(object sender, EventArgs e)
        {
            int deckId;
            Guid? token;
            if (!ReadInputs(out deckId, out token))
            {
                ShowMessage("No deck was chosen. Pick one of your decks to study it.");
                return;
            }

            try
            {
                DataRow deck = FindDeck(deckId);
                if (deck == null || !CheckAccess(deck, token))
                {
                    ShowMessage("This deck is not available.");
                    return;
                }

                _cards = LoadCards(deckId);
                litTitle.Text = deck["Title"].ToString();
                ShowBackLinks(token);
                pnlStudy.Visible = true;
            }
            catch (Exception)
            {
                _cards = null;
                lblError.Text = "Sorry, the deck could not be loaded. Please try again in a moment.";
                lblError.Visible = true;
            }
        }

        // Button and checkbox handlers run after Page_Load, so drawing the card
        // happens here, once the new index is known.
        protected void Page_PreRender(object sender, EventArgs e)
        {
            if (_cards == null) return;
            ShowCard();
        }

        protected void btnPrev_Click(object sender, EventArgs e)
        {
            MoveCard(-1);
        }

        protected void btnNext_Click(object sender, EventArgs e)
        {
            MoveCard(1);
        }

        protected void chkAnswerFirst_CheckedChanged(object sender, EventArgs e)
        {
            if (_cards == null) return;
            AnswerFirst = chkAnswerFirst.Checked;
        }

        // deckId must be a positive number. A token that does not parse is simply ignored.
        private bool ReadInputs(out int deckId, out Guid? token)
        {
            token = null;

            if (!int.TryParse(Request.QueryString["deckId"], out deckId) || deckId <= 0)
                return false;

            Guid parsed;
            if (Guid.TryParse(Request.QueryString["token"], out parsed))
                token = parsed;

            return true;
        }

        private DataRow FindDeck(int deckId)
        {
            DataTable dt = DbHelper.GetTable(
                "SELECT DeckId, OwnerId, Title, Status FROM Decks WHERE DeckId = @id",
                DbHelper.P("@id", deckId));
            return dt.Rows.Count == 1 ? dt.Rows[0] : null;
        }

        // Owner, Approved deck, or an active share link for this deck. Any one is enough.
        private bool CheckAccess(DataRow deck, Guid? token)
        {
            _isOwner = SessionHelper.IsLoggedIn && (int)deck["OwnerId"] == SessionHelper.UserId;
            _isApproved = string.Equals(deck["Status"].ToString(), "Approved", StringComparison.Ordinal);
            _viaToken = token.HasValue && TokenIsActive((int)deck["DeckId"], token.Value);
            return _isOwner || _isApproved || _viaToken;
        }

        private bool TokenIsActive(int deckId, Guid token)
        {
            object count = DbHelper.Scalar(
                "SELECT COUNT(*) FROM ShareLinks WHERE DeckId = @id AND Token = @token AND IsActive = 1",
                DbHelper.P("@id", deckId),
                DbHelper.P("@token", token));
            return Convert.ToInt32(count) > 0;
        }

        private DataTable LoadCards(int deckId)
        {
            return DbHelper.GetTable(
                "SELECT CardId, Question, Answer FROM Cards WHERE DeckId = @id ORDER BY Position, CardId",
                DbHelper.P("@id", deckId));
        }

        private void MoveCard(int step)
        {
            if (_cards == null) return;
            CurrentIndex = ClampIndex(CurrentIndex + step, _cards.Rows.Count);
        }

        // Keeps the index inside the deck, in case cards were removed since the last request.
        private static int ClampIndex(int index, int count)
        {
            return Math.Max(0, Math.Min(index, count - 1));
        }

        private void ShowCard()
        {
            int count = _cards.Rows.Count;
            secCard.Visible = count > 0;
            pnlNoCards.Visible = count == 0;
            if (count == 0) return;

            int index = ClampIndex(CurrentIndex, count);
            CurrentIndex = index;
            DataRow card = _cards.Rows[index];

            litQuestion.Text = card["Question"].ToString();
            litAnswer.Text = card["Answer"].ToString();
            lblCounter.Text = "Card " + (index + 1) + " of " + count;

            btnPrev.Enabled = index > 0;
            btnNext.Enabled = index < count - 1;

            SetHidden(boxQuestion, AnswerFirst);
            SetHidden(boxAnswer, !AnswerFirst);
        }

        private static void SetHidden(HtmlGenericControl box, bool hidden)
        {
            if (hidden)
                box.Attributes["hidden"] = "hidden";
            else
                box.Attributes.Remove("hidden");
        }

        private void ShowBackLinks(Guid? token)
        {
            hlMyDecks.Visible = _isOwner;
            hlCommunity.Visible = _isApproved;
            hlShared.Visible = _viaToken;
            if (_viaToken)
                hlShared.NavigateUrl = "~/SharedView.aspx?token=" + token.Value.ToString("D");
        }

        private void ShowMessage(string text)
        {
            litMessage.Text = text;
            pnlMessage.Visible = true;
        }
    }
}
