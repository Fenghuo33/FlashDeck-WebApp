using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using FlashDeck;

namespace FlashDeck
{
    // Create a new deck (no ?deckId) or edit the details of one of your own decks (?deckId=5).
    public partial class DeckEdit : System.Web.UI.Page
    {
        private int deckId;              // 0 while creating
        private string status = "Private";
        private int cardCount;
        private DataRow deck;            // the row as it is in the database right now

        // used by the markup
        protected string PreviewStyle { get { return DeckTools.CoverStyle(SelectedColour(), deckId); } }
        protected string PreviewStatusClass { get { return status.ToLower(); } }
        protected string PreviewStatusLabel { get { return DeckTools.StatusLabel(status); } }
        protected string PreviewCardText { get { return DeckTools.CardCountText(cardCount); } }
        protected string Step2Label { get { return status == "Rejected" ? "Rejected" : "In review"; } }
        protected string Step2Note { get { return status == "Rejected" ? "Fix and resend" : "An admin checks it"; } }

        private bool IsNew { get { return deckId == 0; } }

        protected void Page_Load(object sender, EventArgs e)
        {
            SessionHelper.RequireLogin(this);

            if (!LoadDeck())
            {
                Response.Redirect("~/MyDecks.aspx?msg=notfound");
                return;
            }

            BindSwatches();
            if (!IsPostBack)
            {
                FillForm();
                BindSuggestions();
            }
            SetupView();
        }

        // Reads ?deckId. Returns false if it is there but is not a deck owned by this user.
        private bool LoadDeck()
        {
            string raw = Request.QueryString["deckId"];
            if (string.IsNullOrEmpty(raw)) return true;   // new deck
            if (!int.TryParse(raw, out deckId) || deckId <= 0) return false;

            DataTable dt = DbHelper.GetTable(@"
SELECT d.Title, d.Description, d.Tags, d.Status, d.CoverColour,
       (SELECT COUNT(*) FROM Cards c WHERE c.DeckId = d.DeckId) AS CardCount
FROM Decks d WHERE d.DeckId = @id AND d.OwnerId = @uid",
                DbHelper.P("@id", deckId), DbHelper.P("@uid", SessionHelper.UserId));
            if (dt.Rows.Count != 1) return false;

            deck = dt.Rows[0];
            status = deck["Status"].ToString();
            cardCount = Convert.ToInt32(deck["CardCount"]);
            return true;
        }

        private void FillForm()
        {
            if (IsNew)
            {
                hfColour.Value = DeckTools.Palette[0, 0];
                return;
            }
            txtTitle.Text = deck["Title"].ToString();
            txtDesc.Text = deck["Description"].ToString();
            txtTags.Text = string.Join(", ", DeckTools.SplitTags(deck["Tags"]));
            hfColour.Value = DeckTools.ColourFor(deck["CoverColour"], deckId);
        }

        private void BindSwatches()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("Hex");
            dt.Columns.Add("Name");
            dt.Columns.Add("Ink");
            for (int i = 0; i < DeckTools.Palette.GetLength(0); i++)
            {
                string hex = DeckTools.Palette[i, 0];
                dt.Rows.Add(hex, DeckTools.Palette[i, 1], DeckTools.InkFor(hex));
            }
            rptSwatches.DataSource = dt;
            rptSwatches.DataBind();
        }

        // tags the user already uses on other decks, so they stay consistent
        private void BindSuggestions()
        {
            DataTable raw = DbHelper.GetTable(
                "SELECT Tags FROM Decks WHERE OwnerId = @uid AND Tags IS NOT NULL AND Tags <> ''",
                DbHelper.P("@uid", SessionHelper.UserId));
            List<string> all = new List<string>();
            foreach (DataRow r in raw.Rows) all.AddRange(DeckTools.SplitTags(r["Tags"]));

            List<string> top = all.GroupBy(t => t).OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                                  .Select(g => g.Key).Take(10).ToList();
            rptSuggest.DataSource = top;
            rptSuggest.DataBind();
            pnlSuggest.Visible = top.Count > 0;
        }

        private string SelectedColour()
        {
            string c = hfColour.Value;
            if (DeckTools.IsHex(c)) return c.ToLower();
            return deck == null ? DeckTools.Palette[0, 0] : DeckTools.ColourFor(deck["CoverColour"], deckId);
        }

        // headings, buttons and the extra panels depend on new / edit and on the status
        private void SetupView()
        {
            if (IsNew)
            {
                Title = "New deck - FlashDeck";
                litEyebrow.Text = "Step 1 of 2";
                litHeading.Text = "Start a <span class=\"dk-mark\">new deck</span>";
                litCrumbHere.Text = "New deck";
                btnSave.Text = "Create deck and add cards";
                hlCancel.NavigateUrl = "~/MyDecks.aspx";
                return;
            }

            string title = HttpUtility.HtmlEncode(deck["Title"].ToString());
            Title = "Edit " + deck["Title"] + " - FlashDeck";
            litEyebrow.Text = DeckTools.CardCountText(cardCount) + " &middot; " + DeckTools.StatusLabel(status);
            litHeading.Text = "Deck <span class=\"dk-mark\">details</span>";
            litCrumbDeck.Text = "<a href=\"ManageCards.aspx?deckId=" + deckId + "\">" + title + "</a><span aria-hidden=\"true\">/</span>";
            litCrumbHere.Text = "Details";
            btnSave.Text = "Save changes";
            hlCancel.NavigateUrl = "~/ManageCards.aspx?deckId=" + deckId;

            // this page only edits the deck's details; the cards live on ManageCards
            hlCards.Visible = true;
            hlCards.NavigateUrl = "~/ManageCards.aspx?deckId=" + deckId;
            hlCards.Text = cardCount == 0 ? "Add cards &rarr;" : "View the " + DeckTools.CardCountText(cardCount) + " &rarr;";

            pnlLiveNote.Visible = status == "Approved";
            pnlCommunity.Visible = true;
            pnlDanger.Visible = true;

            btnSubmit.Visible = DeckTools.CanSubmit(status);
            btnSubmit.Text = status == "Rejected" ? "Send for review again" : "Submit for review";
            btnWithdraw.Visible = DeckTools.CanWithdraw(status);
            btnWithdraw.Text = status == "Pending" ? "Cancel the review" : "Make private again";
            hlLive.Visible = status == "Approved";
            hlLive.NavigateUrl = "~/DeckDetails.aspx?deckId=" + deckId;

            int missing = DeckTools.MinCardsForCommunity - cardCount;
            switch (status)
            {
                case "Pending":
                    litCommunityNote.Text = "Waiting for an admin. You can keep studying it in the meantime.";
                    break;
                case "Approved":
                    litCommunityNote.Text = "Other students can find, upvote, discuss and copy this deck.";
                    break;
                case "Rejected":
                    litCommunityNote.Text = "An admin did not approve this deck. Check the cards for mistakes, then send it again.";
                    break;
                default:
                    litCommunityNote.Text = missing > 0
                        ? "Add " + missing + " more card" + (missing == 1 ? "" : "s") + " before you can share it with everyone (minimum " + DeckTools.MinCardsForCommunity + ")."
                        : "Ready when you are. Submitting sends it to an admin first.";
                    break;
            }
            if (status == "Private" || status == "Rejected") btnSubmit.Enabled = missing <= 0;

            litDeleteNote.Text = "Removes the deck, its " + DeckTools.CardCountText(cardCount) + ", any share links and every discussion about it.";
        }

        protected string StepClass(int step)
        {
            switch (status)
            {
                case "Pending": return step == 1 ? "dk-step is-done" : step == 2 ? "dk-step is-current" : "dk-step";
                case "Approved": return step == 3 ? "dk-step is-live" : "dk-step is-done";
                case "Rejected": return step == 1 ? "dk-step is-done" : step == 2 ? "dk-step is-bad" : "dk-step";
                default: return step == 1 ? "dk-step is-current" : "dk-step";
            }
        }

        // ---------- validation ----------
        protected void cvTitle_ServerValidate(object source, ServerValidateEventArgs args)
        {
            int same = Convert.ToInt32(DbHelper.Scalar(
                "SELECT COUNT(*) FROM Decks WHERE OwnerId = @uid AND Title = @t AND DeckId <> @id",
                DbHelper.P("@uid", SessionHelper.UserId), DbHelper.P("@t", args.Value.Trim()), DbHelper.P("@id", deckId)));
            args.IsValid = same == 0;
        }

        protected void cvTags_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string clean, error;
            args.IsValid = DeckTools.TryCleanTags(args.Value, out clean, out error);
            if (!args.IsValid) ((CustomValidator)source).ErrorMessage = error;
        }

        // ---------- save ----------
        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string title = txtTitle.Text.Trim();
            string desc = txtDesc.Text.Trim();
            string tags, tagError;
            DeckTools.TryCleanTags(txtTags.Text, out tags, out tagError);
            string colour = SelectedColour();
            int uid = SessionHelper.UserId;
            int newId = 0;

            try
            {
                if (IsNew)
                {
                    newId = DbHelper.Insert(
                        "INSERT INTO Decks (OwnerId, Title, Description, Tags, CoverColour) VALUES (@o, @t, @d, @g, @c)",
                        DbHelper.P("@o", uid), DbHelper.P("@t", title),
                        DbHelper.P("@d", desc.Length == 0 ? null : desc),
                        DbHelper.P("@g", tags.Length == 0 ? null : tags),
                        DbHelper.P("@c", colour));
                }
                else
                {
                    // did anything the admin reviewed change? (colour is only cosmetic)
                    bool contentChanged = title != deck["Title"].ToString()
                        || desc != deck["Description"].ToString()
                        || tags != string.Join(",", DeckTools.SplitTags(deck["Tags"]));

                    int rows = DbHelper.Execute(
                        "UPDATE Decks SET Title = @t, Description = @d, Tags = @g, CoverColour = @c WHERE DeckId = @id AND OwnerId = @uid",
                        DbHelper.P("@t", title), DbHelper.P("@d", desc.Length == 0 ? null : desc),
                        DbHelper.P("@g", tags.Length == 0 ? null : tags), DbHelper.P("@c", colour),
                        DbHelper.P("@id", deckId), DbHelper.P("@uid", uid));

                    if (rows == 0)
                    {
                        lblError.Text = "This deck no longer exists.";
                        return;
                    }

                    lblMessage.Text = "Saved.";
                    if (contentChanged && DeckTools.SendBackForReview(deckId, uid))
                        lblMessage.Text = "Saved. Because the deck was live, it went back to the admin for review.";

                    LoadDeck();
                    SetupView();
                }
            }
            catch (Exception)
            {
                lblError.Text = "The deck could not be saved. Please try again.";
                return;
            }

            // outside the try block so the redirect is not caught as an error
            if (newId > 0) Response.Redirect("~/ManageCards.aspx?deckId=" + newId + "&msg=created");
        }

        // ---------- community ----------
        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            ChangeStatus(true);
        }

        protected void btnWithdraw_Click(object sender, EventArgs e)
        {
            ChangeStatus(false);
        }

        private void ChangeStatus(bool submit)
        {
            try
            {
                bool ok;
                string msg = submit
                    ? DeckTools.SubmitToCommunity(deckId, SessionHelper.UserId, out ok)
                    : DeckTools.MakePrivate(deckId, SessionHelper.UserId, out ok);
                if (ok) lblMessage.Text = msg; else lblError.Text = msg;
                LoadDeck();
                SetupView();
            }
            catch (Exception)
            {
                lblError.Text = "Something went wrong. Please try again.";
            }
        }

        // ---------- delete ----------
        protected void btnDelete_Click(object sender, EventArgs e)
        {
            int rows;
            try
            {
                rows = DbHelper.Execute("DELETE FROM Decks WHERE DeckId = @id AND OwnerId = @uid",
                    DbHelper.P("@id", deckId), DbHelper.P("@uid", SessionHelper.UserId));
            }
            catch (Exception)
            {
                lblError.Text = "The deck could not be deleted. Please try again.";
                return;
            }
            Response.Redirect(rows == 1 ? "~/MyDecks.aspx?msg=deleted" : "~/MyDecks.aspx?msg=notfound");
        }
    }
}
