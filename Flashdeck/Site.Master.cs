using FlashDeck;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace FlashDeck
{
    public partial class Site : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            bool loggedIn = Session["userId"] != null;
            bool isAdmin = loggedIn && (Session["role"] as string) == "Admin";

            phUserNav.Visible = loggedIn;
            phAdminNav.Visible = isAdmin;
            phUserRight.Visible = loggedIn;
            phGuestRight.Visible = !loggedIn;

            if (loggedIn)
            {
                string name = SessionHelper.Username ?? "";
                lblUser.Text = HttpUtility.HtmlEncode(name);

                string pic = SessionHelper.ProfilePic;
                string fullPath = string.IsNullOrEmpty(pic) ? null : Server.MapPath(pic);
                if (fullPath != null && System.IO.File.Exists(fullPath))
                {
                    imgHeaderPic.ImageUrl = pic + "?v=" + System.IO.File.GetLastWriteTime(fullPath).Ticks;
                    imgHeaderPic.Visible = true;
                    lblInitial.Visible = false;
                }
                else
                {
                    imgHeaderPic.Visible = false;
                    lblInitial.Visible = true;
                    lblInitial.Text = HttpUtility.HtmlEncode(name.Length > 0 ? name.Substring(0, 1).ToUpper() : "?");
                }
            }
        }
    }
}