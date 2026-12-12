using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace FlashDeck
{
    public partial class Export : System.Web.UI.Page
    {
        private int _deckId;

        protected void Page_Load(object sender, EventArgs e)
        {
            SessionHelper.RequireLogin(this);

            if (!ReadDeckId(out _deckId))
                Response.Redirect("~/MyDecks.aspx");

            hlShare.NavigateUrl = "~/Share.aspx?deckId=" + _deckId;

            // Everything is built before the response is touched, so a failure never leaves a partial file.
            string json;
            string fileName;
            bool found;
            try
            {
                found = TryBuildExport(out json, out fileName);
            }
            catch (Exception)
            {
                ShowError("Sorry, the deck could not be exported. Please try again in a moment.");
                return;
            }

            // Redirect has to stay outside the try, it works by throwing.
            if (!found)
                Response.Redirect("~/MyDecks.aspx");

            SendFile(json, fileName);
        }

        private bool ReadDeckId(out int deckId)
        {
            return int.TryParse(Request.QueryString["deckId"], out deckId) && deckId > 0;
        }

        private bool TryBuildExport(out string json, out string fileName)
        {
            json = null;
            fileName = null;

            DataRow deck = FindOwnedDeck(_deckId);
            if (deck == null) return false;

            DataTable cards = LoadCards(_deckId);
            json = BuildJson(deck, cards);
            fileName = MakeFileName(deck["Title"].ToString());
            return true;
        }

        private DataRow FindOwnedDeck(int deckId)
        {
            DataTable dt = DbHelper.GetTable(
                "SELECT Title, Description, Tags FROM Decks WHERE DeckId = @id AND OwnerId = @uid",
                DbHelper.P("@id", deckId),
                DbHelper.P("@uid", SessionHelper.UserId));
            return dt.Rows.Count == 1 ? dt.Rows[0] : null;
        }

        private DataTable LoadCards(int deckId)
        {
            return DbHelper.GetTable(
                "SELECT Question, Answer FROM Cards WHERE DeckId = @id ORDER BY Position, CardId",
                DbHelper.P("@id", deckId));
        }

        // The Import page reads this exact format, so do not rename the keys.
        private static string BuildJson(DataRow deck, DataTable cards)
        {
            List<Dictionary<string, string>> cardList = new List<Dictionary<string, string>>();
            foreach (DataRow card in cards.Rows)
            {
                Dictionary<string, string> item = new Dictionary<string, string>();
                item["question"] = card["Question"].ToString();
                item["answer"] = card["Answer"].ToString();
                cardList.Add(item);
            }

            Dictionary<string, object> file = new Dictionary<string, object>();
            file["format"] = "FlashDeck";
            file["version"] = 1;
            file["title"] = deck["Title"].ToString();
            file["description"] = deck["Description"].ToString();
            file["tags"] = deck["Tags"].ToString();
            file["cards"] = cardList;

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            return serializer.Serialize(file);
        }

        // Only plain characters are kept, so nothing in the title can break the header.
        private static string MakeFileName(string title)
        {
            string name = Regex.Replace(title, "[^A-Za-z0-9_-]+", "_").Trim('_');
            if (name.Length > 50)
                name = name.Substring(0, 50).Trim('_');
            if (name.Length == 0)
                name = "flashdeck-deck";
            return name + ".json";
        }

        private void SendFile(string json, string fileName)
        {
            Response.Clear();
            Response.ContentType = "application/json";
            Response.ContentEncoding = Encoding.UTF8;
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + fileName + "\"");
            Response.Write(json);
            Response.Flush();

            // The page keeps running after this, and without this its HTML would end up in the file.
            Response.SuppressContent = true;
            Context.ApplicationInstance.CompleteRequest();
        }

        private void ShowError(string text)
        {
            lblError.Text = text;
            lblError.Visible = true;
        }
    }
}
