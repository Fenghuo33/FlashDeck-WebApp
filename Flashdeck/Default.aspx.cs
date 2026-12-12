using System;
using System.Data;
using FlashDeck;

namespace FlashDeck
{
    public partial class _Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            bool loggedIn = SessionHelper.IsLoggedIn;
            pnlGuest.Visible = !loggedIn;
            pnlUser.Visible = loggedIn;

            try
            {
                if (loggedIn) LoadUserView();
                else LoadGuestView();
            }
            catch (Exception)
            {
                lblError.Text = "Some information could not be loaded.";
            }
        }

        private void LoadGuestView()
        {
            int n = Convert.ToInt32(DbHelper.Scalar("SELECT COUNT(*) FROM Decks WHERE Status = 'Approved'"));
            lblCommunityCount.Text = n == 0 ? "" : n + (n == 1 ? " deck" : " decks") + " in the community library.";
        }

        private void LoadUserView()
        {
            int uid = SessionHelper.UserId;

            // first name if we have a full name, otherwise the username
            DataTable u = DbHelper.GetTable("SELECT FullName, Username FROM Users WHERE UserId = @id", DbHelper.P("@id", uid));
            string name = SessionHelper.Username ?? "";
            if (u.Rows.Count == 1)
            {
                string full = u.Rows[0]["FullName"].ToString().Trim();
                name = full.Length > 0 ? full.Split(' ')[0] : u.Rows[0]["Username"].ToString();
            }
            lblName.Text = Server.HtmlEncode(name);

            int decks = Convert.ToInt32(DbHelper.Scalar("SELECT COUNT(*) FROM Decks WHERE OwnerId = @id", DbHelper.P("@id", uid)));
            int cards = Convert.ToInt32(DbHelper.Scalar(
                "SELECT COUNT(*) FROM Cards c JOIN Decks d ON d.DeckId = c.DeckId WHERE d.OwnerId = @id",
                DbHelper.P("@id", uid)));
            lblSummary.Text = "You have " + decks + (decks == 1 ? " deck" : " decks") + " and " + cards + (cards == 1 ? " card." : " cards.");

            gvRecent.DataSource = DbHelper.GetTable(
                "SELECT TOP 5 DeckId, Title, Tags, Status FROM Decks WHERE OwnerId = @id ORDER BY CreatedAt DESC, DeckId DESC",
                DbHelper.P("@id", uid));
            gvRecent.DataBind();

            if (SessionHelper.IsAdmin)
            {
                int pending = Convert.ToInt32(DbHelper.Scalar("SELECT COUNT(*) FROM Decks WHERE Status = 'Pending'"));
                if (pending > 0)
                {
                    lblPending.Text = pending + (pending == 1 ? " deck is" : " decks are") + " waiting for approval.";
                    pnlAdmin.Visible = true;
                }
            }
        }
    }
}
