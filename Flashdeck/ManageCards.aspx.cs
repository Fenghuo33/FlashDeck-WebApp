using System;
using System.Collections.Generic;
using System.Data;
using System.Web;
using System.Web.UI.WebControls;
using FlashDeck;

namespace FlashDeck
{
    // Add, edit, delete and reorder the cards of one of your own decks. ManageCards.aspx?deckId=5
    public partial class ManageCards : System.Web.UI.Page
    {
        private const int MaxBulkLines = 100;

        private int deckId;
        private string status;

        protected string CoverStyle { get; private set; }
        protected string BulkOpen { get; private set; }

        // 0 when the editor is writing a new card
        protected int EditingCardId
        {
            get { int id; return int.TryParse(hfCardId.Value, out id) ? id : 0; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            SessionHelper.RequireLogin(this);
            BulkOpen = "";

            if (!int.TryParse(Request.QueryString["deckId"], out deckId) || !LoadDeck())
            {
                Response.Redirect("~/MyDecks.aspx?msg=notfound");
                return;
            }

            if (!IsPostBack)
            {
                if (Request.QueryString["msg"] == "created")
                    lblMessage.Text = "Deck created. Now write your first card.";
                SetEditorMode();
                BindCards();
                txtQuestion.Focus();
            }
        }

        // Loads the deck header. The OwnerId check here protects every action on this page.
        private bool LoadDeck()
        {
            DataTable dt = DbHelper.GetTable(@"
SELECT d.Title, d.Status, d.CoverColour,
       (SELECT COUNT(*) FROM Cards c WHERE c.DeckId = d.DeckId) AS CardCount
FROM Decks d WHERE d.DeckId = @id AND d.OwnerId = @uid",
                DbHelper.P("@id", deckId), DbHelper.P("@uid", SessionHelper.UserId));
            if (dt.Rows.Count != 1) return false;

            DataRow r = dt.Rows[0];
            string title = r["Title"].ToString();
            int count = Convert.ToInt32(r["CardCount"]);
            status = r["Status"].ToString();

            Title = title + " - FlashDeck";
            litCrumb.Text = HttpUtility.HtmlEncode(title);
            litTitle.Text = HttpUtility.HtmlEncode(title);
            litCount.Text = DeckTools.CardCountText(count);
            CoverStyle = DeckTools.CoverStyle(r["CoverColour"], deckId);

            lblStamp.Text = DeckTools.StatusLabel(status);
            lblStamp.CssClass = "dk-stamp dk-stamp--" + status.ToLower();

            hlStudy.NavigateUrl = "~/Study.aspx?deckId=" + deckId;
            hlStudy.Visible = count > 0;
            hlDetails.NavigateUrl = "~/DeckEdit.aspx?deckId=" + deckId;
            pnlLiveNote.Visible = status == "Approved";
            return true;
        }

        private void BindCards()
        {
            DataTable dt = DbHelper.GetTable(
                "SELECT CardId, Question, Answer FROM Cards WHERE DeckId = @d ORDER BY Position, CardId",
                DbHelper.P("@d", deckId));
            rptCards.DataSource = dt;
            rptCards.DataBind();

            litListCount.Text = dt.Rows.Count.ToString();
            pnlNoCards.Visible = dt.Rows.Count == 0;
            pnlFilter.Visible = dt.Rows.Count >= 6;
            hfOrder.Value = "";
        }

        private void SetEditorMode()
        {
            bool editing = EditingCardId > 0;
            litEditorTitle.Text = editing ? "Edit card" : "New card";
            btnSaveCard.Text = editing ? "Save changes" : "Add card";
            lbCancelEdit.Visible = editing;
            pnlEditor.CssClass = editing ? "dk-panel is-editing" : "dk-panel";
        }

        private void ClearEditor()
        {
            hfCardId.Value = "";
            txtQuestion.Text = "";
            txtAnswer.Text = "";
            SetEditorMode();
        }

        // after any change to the cards: refresh header + list, and tell the user if the deck went back to review
        private void AfterChange(string message)
        {
            if (DeckTools.SendBackForReview(deckId, SessionHelper.UserId))
                message += " The deck was live, so it went back to the admin for review.";
            lblMessage.Text = message;
            LoadDeck();
            BindCards();
        }

        // ---------- validation ----------
        protected void cvDuplicate_ServerValidate(object source, ServerValidateEventArgs args)
        {
            int same = Convert.ToInt32(DbHelper.Scalar(
                "SELECT COUNT(*) FROM Cards WHERE DeckId = @d AND Question = @q AND CardId <> @id",
                DbHelper.P("@d", deckId), DbHelper.P("@q", args.Value.Trim()), DbHelper.P("@id", EditingCardId)));
            args.IsValid = same == 0;
        }

        // ---------- add / update one card ----------
        protected void btnSaveCard_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                BindCards();
                return;
            }

            string q = txtQuestion.Text.Trim();
            string a = txtAnswer.Text.Trim();
            int editing = EditingCardId;

            try
            {
                if (editing > 0)
                {
                    // the JOIN makes sure the card belongs to this deck AND the deck belongs to this user
                    int rows = DbHelper.Execute(@"
UPDATE c SET Question = @q, Answer = @a
FROM Cards c JOIN Decks d ON d.DeckId = c.DeckId
WHERE c.CardId = @id AND c.DeckId = @deck AND d.OwnerId = @uid",
                        DbHelper.P("@q", q), DbHelper.P("@a", a), DbHelper.P("@id", editing),
                        DbHelper.P("@deck", deckId), DbHelper.P("@uid", SessionHelper.UserId));
                    ClearEditor();
                    if (rows == 0) { lblError.Text = "That card no longer exists."; BindCards(); return; }
                    AfterChange("Card updated.");
                }
                else
                {
                    DbHelper.Execute(@"
INSERT INTO Cards (DeckId, Question, Answer, Position)
VALUES (@deck, @q, @a, (SELECT ISNULL(MAX(Position), 0) + 1 FROM Cards WHERE DeckId = @deck))",
                        DbHelper.P("@deck", deckId), DbHelper.P("@q", q), DbHelper.P("@a", a));
                    ClearEditor();
                    AfterChange("Card added. Keep going!");
                }
                txtQuestion.Focus();
            }
            catch (Exception)
            {
                lblError.Text = "The card could not be saved. Please try again.";
                BindCards();
            }
        }

        protected void lbCancelEdit_Click(object sender, EventArgs e)
        {
            ClearEditor();
            BindCards();
        }

        // ---------- edit / delete from the list ----------
        protected void rptCards_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int cardId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out cardId)) return;

            try
            {
                if (e.CommandName == "EditCard")
                {
                    DataTable dt = DbHelper.GetTable(
                        "SELECT Question, Answer FROM Cards WHERE CardId = @id AND DeckId = @deck",
                        DbHelper.P("@id", cardId), DbHelper.P("@deck", deckId));
                    if (dt.Rows.Count == 1)
                    {
                        hfCardId.Value = cardId.ToString();
                        txtQuestion.Text = dt.Rows[0]["Question"].ToString();
                        txtAnswer.Text = dt.Rows[0]["Answer"].ToString();
                        SetEditorMode();
                        txtQuestion.Focus();
                    }
                    BindCards();
                }
                else if (e.CommandName == "DeleteCard")
                {
                    int rows = DbHelper.Execute(@"
DELETE c FROM Cards c JOIN Decks d ON d.DeckId = c.DeckId
WHERE c.CardId = @id AND c.DeckId = @deck AND d.OwnerId = @uid",
                        DbHelper.P("@id", cardId), DbHelper.P("@deck", deckId), DbHelper.P("@uid", SessionHelper.UserId));
                    if (cardId == EditingCardId) ClearEditor();
                    if (rows == 1) AfterChange("Card deleted.");
                    else { lblError.Text = "That card was already gone."; BindCards(); }
                }
            }
            catch (Exception)
            {
                lblError.Text = "Something went wrong. Please try again.";
                BindCards();
            }
        }

        // ---------- save the order after dragging ----------
        protected void btnSaveOrder_Click(object sender, EventArgs e)
        {
            string[] parts = (hfOrder.Value ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            try
            {
                int position = 1;
                foreach (string p in parts)
                {
                    int cardId;
                    if (!int.TryParse(p, out cardId)) continue;
                    DbHelper.Execute(@"
UPDATE c SET Position = @pos
FROM Cards c JOIN Decks d ON d.DeckId = c.DeckId
WHERE c.CardId = @id AND c.DeckId = @deck AND d.OwnerId = @uid",
                        DbHelper.P("@pos", position++), DbHelper.P("@id", cardId),
                        DbHelper.P("@deck", deckId), DbHelper.P("@uid", SessionHelper.UserId));
                }
                lblMessage.Text = parts.Length > 0 ? "New order saved." : "Nothing to save.";
            }
            catch (Exception)
            {
                lblError.Text = "The order could not be saved. Please try again.";
            }
            BindCards();
        }

        // ---------- quick add: one "question | answer" per line ----------
        protected void btnBulk_Click(object sender, EventArgs e)
        {
            BulkOpen = "open";
            if (!Page.IsValid) { BindCards(); return; }

            string[] lines = txtBulk.Text.Replace("\r", "").Split('\n');
            List<string[]> good = new List<string[]>();
            List<string> badLines = new List<string>();     // kept in the box so the user can fix them
            List<int> badNumbers = new List<int>();
            int duplicates = 0;

            // questions already in the deck, so we do not add the same card twice
            HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow r in DbHelper.GetTable("SELECT Question FROM Cards WHERE DeckId = @d", DbHelper.P("@d", deckId)).Rows)
                existing.Add(r["Question"].ToString().Trim());

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;

                int cut = line.IndexOf('\t');            // pasted from a spreadsheet
                if (cut < 0) cut = line.IndexOf('|');
                string q = cut > 0 ? line.Substring(0, cut).Trim() : "";
                string a = cut > 0 ? line.Substring(cut + 1).Trim() : "";

                if (q.Length == 0 || a.Length == 0 || q.Length > 500 || a.Length > 1000)
                {
                    badNumbers.Add(i + 1);
                    badLines.Add(line);
                    continue;
                }
                if (existing.Contains(q)) { duplicates++; continue; }
                existing.Add(q);
                good.Add(new[] { q, a });
            }

            if (good.Count > MaxBulkLines)
            {
                lblError.Text = "That is " + good.Count + " cards. Please add at most " + MaxBulkLines + " at a time.";
                BindCards();
                return;
            }

            try
            {
                if (good.Count > 0)
                {
                    int start = Convert.ToInt32(DbHelper.Scalar(
                        "SELECT ISNULL(MAX(Position), 0) FROM Cards WHERE DeckId = @d", DbHelper.P("@d", deckId)));
                    foreach (string[] card in good)
                    {
                        DbHelper.Execute("INSERT INTO Cards (DeckId, Question, Answer, Position) VALUES (@d, @q, @a, @p)",
                            DbHelper.P("@d", deckId), DbHelper.P("@q", card[0]), DbHelper.P("@a", card[1]), DbHelper.P("@p", ++start));
                    }
                }
            }
            catch (Exception)
            {
                lblError.Text = "The cards could not be added. Please try again.";
                BindCards();
                return;
            }

            txtBulk.Text = string.Join(Environment.NewLine, badLines);
            if (badNumbers.Count == 0) BulkOpen = "";

            string msg = good.Count == 0 ? "No new cards were added." : "Added " + DeckTools.CardCountText(good.Count) + ".";
            if (duplicates > 0) msg += " Skipped " + duplicates + " already in this deck.";
            if (badNumbers.Count > 0)
                lblError.Text = "Line " + string.Join(", ", badNumbers) + (badNumbers.Count == 1 ? " needs" : " need") +
                                " the format question | answer. " + (badNumbers.Count == 1 ? "It is" : "They are") +
                                " still in the box so you can fix " + (badNumbers.Count == 1 ? "it." : "them.");

            if (good.Count > 0) AfterChange(msg);
            else { lblMessage.Text = msg; BindCards(); }
        }
    }
}
