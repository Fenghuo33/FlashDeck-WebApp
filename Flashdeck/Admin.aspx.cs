using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI.WebControls;
using FlashDeck;

namespace FlashDeck
{
    public partial class Admin : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            SessionHelper.RequireAdmin(this);

            if (!IsPostBack)
            {
                BindPending();
                BindUsers();
            }
        }

        // ---------- pending decks ----------
        private void BindPending()
        {
            try
            {
                gvPending.DataSource = DbHelper.GetTable(@"
                    SELECT d.DeckId, d.Title, d.Tags, d.CreatedAt, u.Username,
                           (SELECT COUNT(*) FROM Cards c WHERE c.DeckId = d.DeckId) AS CardCount
                    FROM Decks d JOIN Users u ON u.UserId = d.OwnerId
                    WHERE d.Status = 'Pending'
                    ORDER BY d.CreatedAt");
                gvPending.DataBind();
                lblEmpty.Visible = gvPending.Rows.Count == 0;
            }
            catch (Exception)
            {
                lblError.Text = "Could not load pending decks.";
            }
        }

        protected void gvPending_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int deckId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out deckId)) return;

            try
            {
                if (e.CommandName == "ViewCards")
                {
                    ShowCards(deckId);
                }
                else if (e.CommandName == "Approve" || e.CommandName == "Reject")
                {
                    string status = e.CommandName == "Approve" ? "Approved" : "Rejected";
                    int rows = DbHelper.Execute(
                        "UPDATE Decks SET Status = @s WHERE DeckId = @id AND Status = 'Pending'",
                        DbHelper.P("@s", status), DbHelper.P("@id", deckId));

                    pnlCards.Visible = false;
                    lblMessage.Text = rows == 1 ? "Deck " + status.ToLower() + "." : "That deck is no longer pending.";
                    BindPending();
                }
            }
            catch (Exception)
            {
                lblError.Text = "Something went wrong. Please try again.";
            }
        }

        private void ShowCards(int deckId)
        {
            DataTable deck = DbHelper.GetTable("SELECT Title FROM Decks WHERE DeckId = @id AND Status = 'Pending'",
                DbHelper.P("@id", deckId));
            if (deck.Rows.Count != 1)
            {
                pnlCards.Visible = false;
                return;
            }

            lblDeckTitle.Text = Server.HtmlEncode(deck.Rows[0]["Title"].ToString());
            gvCards.DataSource = DbHelper.GetTable("SELECT Question, Answer FROM Cards WHERE DeckId = @id ORDER BY CardId",
                DbHelper.P("@id", deckId));
            gvCards.DataBind();
            pnlCards.Visible = true;
        }

        // ---------- users ----------
        private string ViewStr(string key, string fallback)
        {
            return ViewState[key] as string ?? fallback;
        }

        // Escape characters that mean something inside LIKE, so what the admin types is matched literally.
        private static string EscapeLike(string s)
        {
            return s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
        }

        private void BindUsers()
        {
            try
            {
                string q = ViewStr("q", "");
                string role = ViewStr("role", "");
                string status = ViewStr("status", "");
                string sort = ViewStr("sort", "Username");
                string dir = ViewStr("dir", "ASC");

                // sort column and direction come from a fixed whitelist, never straight from the page
                if (sort != "Username" && sort != "LastLoginAt") sort = "Username";
                if (dir != "ASC" && dir != "DESC") dir = "ASC";

                List<string> where = new List<string>();
                List<SqlParameter> ps = new List<SqlParameter>();

                if (q.Length > 0)
                {
                    where.Add("(Username LIKE @q ESCAPE '\\' OR Email LIKE @q ESCAPE '\\' OR FullName LIKE @q ESCAPE '\\')");
                    ps.Add(DbHelper.P("@q", "%" + EscapeLike(q) + "%"));
                }
                if (role == "Admin" || role == "User")
                {
                    where.Add("Role = @role");
                    ps.Add(DbHelper.P("@role", role));
                }
                if (status == "Active") where.Add("IsActive = 1");
                else if (status == "Deactivated") where.Add("IsActive = 0");
                else if (status == "Locked") where.Add("LockedUntil > GETDATE()");

                string sql = "SELECT UserId, Username, Email, Role, IsActive, LastLoginAt, " +
                             "CASE WHEN LockedUntil > GETDATE() THEN 1 ELSE 0 END AS IsLocked FROM Users" +
                             (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "") +
                             " ORDER BY " + sort + " " + dir + ", UserId";

                DataTable dt = DbHelper.GetTable(sql, ps.ToArray());

                // after filtering or deactivating, the current page may no longer exist
                int pages = Math.Max(1, (int)Math.Ceiling(dt.Rows.Count / (double)gvUsers.PageSize));
                if (gvUsers.PageIndex >= pages) gvUsers.PageIndex = pages - 1;

                gvUsers.DataSource = dt;
                gvUsers.DataBind();
                lblCount.Text = dt.Rows.Count + (dt.Rows.Count == 1 ? " user found." : " users found.");
            }
            catch (Exception)
            {
                lblUserError.Text = "Could not load users.";
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            ViewState["q"] = txtSearch.Text.Trim();
            ViewState["role"] = ddlRole.SelectedValue;
            ViewState["status"] = ddlStatus.SelectedValue;
            gvUsers.PageIndex = 0;
            BindUsers();
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "";
            ddlRole.SelectedIndex = 0;
            ddlStatus.SelectedIndex = 0;
            ViewState["q"] = "";
            ViewState["role"] = "";
            ViewState["status"] = "";
            ViewState["sort"] = "Username";
            ViewState["dir"] = "ASC";
            gvUsers.PageIndex = 0;
            BindUsers();
        }

        protected void gvUsers_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvUsers.PageIndex = e.NewPageIndex;
            BindUsers();
        }

        protected void gvUsers_Sorting(object sender, GridViewSortEventArgs e)
        {
            if (ViewStr("sort", "Username") == e.SortExpression)
            {
                ViewState["dir"] = ViewStr("dir", "ASC") == "ASC" ? "DESC" : "ASC";   // same column again: flip
            }
            else
            {
                ViewState["sort"] = e.SortExpression;
                ViewState["dir"] = "ASC";
            }
            gvUsers.PageIndex = 0;
            BindUsers();
        }

        protected void gvUsers_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            // the pager and the sort headers also raise RowCommand; they are handled by their own events
            if (e.CommandName == "Page" || e.CommandName == "Sort") return;

            int userId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out userId)) return;

            // An admin cannot change their own role or active state. This also guarantees
            // there is always at least one active admin (the one doing the change).
            if ((e.CommandName == "ToggleRole" || e.CommandName == "ToggleActive") && userId == SessionHelper.UserId)
            {
                lblUserError.Text = "You cannot change your own role or active status.";
                return;
            }

            try
            {
                string sql = null;
                string msg = null;
                switch (e.CommandName)
                {
                    case "ToggleRole":
                        sql = "UPDATE Users SET Role = CASE Role WHEN 'Admin' THEN 'User' ELSE 'Admin' END WHERE UserId = @id";
                        msg = "Role updated.";
                        break;
                    case "ToggleActive":
                        sql = "UPDATE Users SET IsActive = CASE IsActive WHEN 1 THEN 0 ELSE 1 END WHERE UserId = @id";
                        msg = "Account status updated.";
                        break;
                    case "Unlock":
                        sql = "UPDATE Users SET LockedUntil = NULL, FailedLogins = 0 WHERE UserId = @id";
                        msg = "Account unlocked.";
                        break;
                }
                if (sql == null) return;

                DbHelper.Execute(sql, DbHelper.P("@id", userId));
                lblUserMsg.Text = msg;
                BindUsers();
            }
            catch (Exception)
            {
                lblUserError.Text = "Something went wrong. Please try again.";
            }
        }
    }
}
