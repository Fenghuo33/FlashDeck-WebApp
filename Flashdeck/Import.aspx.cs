using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Web.UI.WebControls;

namespace FlashDeck
{
    public partial class Import : System.Web.UI.Page
    {
        private const int MaxFileBytes = 1048576;
        private const int MaxCards = 500;
        private const int MaxQuestion = 500;
        private const int MaxAnswer = 1000;
        private const int MaxTitle = 100;
        private const int MaxDescription = 500;
        private const int MaxTags = 200;

        private const string UnreadableText = "That file could not be read. Is it a file exported from FlashDeck?";
        private const string NotExportText = "This is not a FlashDeck export file.";
        private const string NotAvailableText = "That deck is not available.";

        private const string NewDeckHead = @"
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRAN;
INSERT INTO Decks (OwnerId, Title, Description, Tags)
VALUES (@uid, @title, @desc, @tags);
DECLARE @deck INT = CAST(SCOPE_IDENTITY() AS INT);
";

        // Ownership is checked inside the batch too, not only before it.
        private const string ExistingDeckHead = @"
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRAN;
IF NOT EXISTS (SELECT 1 FROM Decks WHERE DeckId = @deck AND OwnerId = @uid)
BEGIN
    ROLLBACK;
    SELECT 0;
    RETURN;
END
";

        private const string ResetStatusSql = @"
UPDATE Decks SET Status = 'Private'
WHERE DeckId = @deck AND OwnerId = @uid AND Status = 'Approved';
";

        // Same numbering as ManageCards: the first card of a deck is 1, new cards go after the highest one.
        private const string StartPositionSql = @"
DECLARE @start INT = (SELECT ISNULL(MAX(Position), 0) FROM Cards WHERE DeckId = @deck);
";

        private const string InsertCardsStart = @"
INSERT INTO Cards (DeckId, Question, Answer, Position)
VALUES ";

        private const string BatchEnd = @";
COMMIT;
SELECT @deck;";

        private class CardText
        {
            public string Question;
            public string Answer;
        }

        private class ImportFile
        {
            public string Title;
            public string Description;
            public string Tags;
            public bool Shortened;
            public List<object> Cards;
        }

        private class ImportResult
        {
            public int DeckId;
            public bool IsNew;
            public bool Reset;
            public bool Shortened;
            public int Imported;
            public int Blank;
            public int TooLong;
            public int Duplicate;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            SessionHelper.RequireLogin(this);

            if (IsPostBack) return;
            FillTargets();
            PreselectDeck();
            ShowDoneSummary();
        }

        protected void cvFile_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = HasJsonExtension(args.Value);
        }

        protected void btnImport_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            ImportFile file = null;
            string problem = CheckUpload();
            if (problem == null)
                problem = ReadImportFile(out file);
            if (problem != null)
            {
                ShowError(problem);
                return;
            }

            ImportResult result;
            problem = RunImport(ReadTargetDeckId(), file, out result);
            if (problem != null)
            {
                ShowError(problem);
                return;
            }

            // Redirect has to stay outside the try, it works by throwing.
            Response.Redirect(BuildDoneUrl(result));
        }

        private void FillTargets()
        {
            try
            {
                DataTable dt = DbHelper.GetTable(
                    "SELECT DeckId, Title, Status FROM Decks WHERE OwnerId = @uid ORDER BY Title",
                    DbHelper.P("@uid", SessionHelper.UserId));
                foreach (DataRow row in dt.Rows)
                {
                    ddlTarget.Items.Add(new ListItem(
                        row["Title"].ToString() + " (" + row["Status"].ToString() + ")",
                        row["DeckId"].ToString()));
                }
            }
            catch (Exception)
            {
                ShowError("Sorry, your decks could not be loaded. Please try again in a moment.");
            }
        }

        private void PreselectDeck()
        {
            int deckId;
            if (!int.TryParse(Request.QueryString["deckId"], out deckId) || deckId <= 0)
                return;

            ListItem item = ddlTarget.Items.FindByValue(deckId.ToString());
            if (item != null)
                ddlTarget.SelectedValue = item.Value;
        }

        // Only whole numbers are read from the URL. The deck title is loaded again with an owner check.
        private void ShowDoneSummary()
        {
            if (Request.QueryString["done"] != "1") return;

            int deckId = 0, isNew = 0, imported = 0, blank = 0, tooLong = 0, duplicate = 0, reset = 0, shortened = 0;
            if (!(ReadWholeNumber("deck", out deckId) && ReadWholeNumber("isnew", out isNew)
                && ReadWholeNumber("imported", out imported) && ReadWholeNumber("blank", out blank)
                && ReadWholeNumber("long", out tooLong) && ReadWholeNumber("dup", out duplicate)
                && ReadWholeNumber("reset", out reset) && ReadWholeNumber("short", out shortened)))
                return;
            if (deckId <= 0 || isNew > 1 || reset > 1 || shortened > 1) return;

            string title;
            try
            {
                object found = DbHelper.Scalar(
                    "SELECT Title FROM Decks WHERE DeckId = @id AND OwnerId = @uid",
                    DbHelper.P("@id", deckId),
                    DbHelper.P("@uid", SessionHelper.UserId));
                if (found == null) return;
                title = found.ToString();
            }
            catch (Exception)
            {
                ShowError("Sorry, the import result could not be loaded. Please try again in a moment.");
                return;
            }

            pnlDone.Visible = true;
            litDone.Text = isNew == 1
                ? "Created the deck \"" + title + "\" with " + CardCount(imported) + "."
                : "Imported " + CardCount(imported) + " into \"" + title + "\".";

            string skipped = SkippedText(blank, tooLong, duplicate);
            pnlSkipped.Visible = skipped.Length > 0;
            litSkipped.Text = skipped;
            pnlReset.Visible = reset == 1;
            pnlShortened.Visible = shortened == 1;

            hlStudy.NavigateUrl = "~/Study.aspx?deckId=" + deckId;
            hlEdit.NavigateUrl = "~/ManageCards.aspx?deckId=" + deckId;
        }

        private bool ReadWholeNumber(string name, out int value)
        {
            return int.TryParse(Request.QueryString[name], NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        private static bool HasJsonExtension(string fileName)
        {
            return fileName != null && fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
        }

        private string CheckUpload()
        {
            if (!fuImport.HasFile)
                return "Choose a file to import.";
            if (!HasJsonExtension(fuImport.FileName))
                return "Only .json files exported from FlashDeck can be imported.";
            if (fuImport.PostedFile.ContentLength > MaxFileBytes)
                return "That file is too large. The limit is 1 MB.";
            return null;
        }

        private int ReadTargetDeckId()
        {
            int deckId;
            return int.TryParse(ddlTarget.SelectedValue, out deckId) ? deckId : -1;
        }

        private string ReadImportFile(out ImportFile file)
        {
            file = null;

            object root;
            try
            {
                root = new JavaScriptSerializer().DeserializeObject(ReadFileText());
            }
            catch (Exception)
            {
                return UnreadableText;
            }

            IDictionary<string, object> map = root as IDictionary<string, object>;
            if (map == null)
                return UnreadableText;

            string problem = CheckHeader(map);
            if (problem != null)
                return problem;

            List<object> cards = AsList(GetValue(map, "cards"));
            if (cards == null || cards.Count == 0)
                return "The file has no cards.";
            if (cards.Count > MaxCards)
                return "The file has more than 500 cards. Please split it into smaller files.";

            file = BuildImportFile(map, cards);
            return null;
        }

        private string ReadFileText()
        {
            using (StreamReader reader = new StreamReader(fuImport.PostedFile.InputStream, Encoding.UTF8, true))
            {
                return reader.ReadToEnd().TrimStart('\uFEFF');
            }
        }

        // The format and version are what Export.aspx.cs writes.
        private static string CheckHeader(IDictionary<string, object> map)
        {
            if ((GetValue(map, "format") as string) != "FlashDeck")
                return NotExportText;

            double version;
            if (!TryGetNumber(GetValue(map, "version"), out version))
                return NotExportText;
            if (version > 1)
                return "This file was made by a newer version of FlashDeck and cannot be imported.";
            if (version != 1)
                return NotExportText;
            return null;
        }

        // The serializer gives int, long, decimal or double depending on the number.
        private static bool TryGetNumber(object value, out double number)
        {
            number = 0;
            if (!(value is int || value is long || value is decimal || value is double))
                return false;
            number = Convert.ToDouble(value);
            return true;
        }

        private static object GetValue(IDictionary<string, object> map, string key)
        {
            object value;
            return map.TryGetValue(key, out value) ? value : null;
        }

        private static List<object> AsList(object value)
        {
            if (value == null || value is string || value is IDictionary || !(value is IEnumerable))
                return null;

            List<object> items = new List<object>();
            foreach (object item in (IEnumerable)value)
                items.Add(item);
            return items;
        }

        private static ImportFile BuildImportFile(IDictionary<string, object> map, List<object> cards)
        {
            ImportFile file = new ImportFile();
            file.Cards = cards;

            string title = TrimmedText(GetValue(map, "title"));
            string description = TrimmedText(GetValue(map, "description"));
            string tags = TrimmedText(GetValue(map, "tags"));

            file.Title = Cut(title.Length == 0 ? "Imported deck" : title, MaxTitle, file);
            file.Description = description.Length == 0 ? null : Cut(description, MaxDescription, file);
            file.Tags = tags.Length == 0 ? null : Cut(tags, MaxTags, file);
            return file;
        }

        private static string Cut(string text, int maxLength, ImportFile file)
        {
            if (text.Length <= maxLength)
                return text;
            file.Shortened = true;
            return text.Substring(0, maxLength);
        }

        private static string TrimmedText(object value)
        {
            string text = value as string;
            return text == null ? "" : text.Trim();
        }

        private string RunImport(int targetDeckId, ImportFile file, out ImportResult result)
        {
            result = new ImportResult();
            result.IsNew = targetDeckId == 0;

            try
            {
                HashSet<string> seen = new HashSet<string>();
                if (!result.IsNew)
                {
                    DataRow deck = FindOwnedDeck(targetDeckId);
                    if (deck == null)
                        return NotAvailableText;
                    result.Reset = string.Equals(deck["Status"].ToString(), "Approved", StringComparison.Ordinal);
                    seen = LoadQuestionKeys(targetDeckId);
                }

                List<CardText> cards = PickCards(file.Cards, seen, result);
                if (cards.Count == 0)
                    return "No cards could be imported. " + SkippedText(result.Blank, result.TooLong, result.Duplicate);

                result.Imported = cards.Count;
                result.DeckId = SaveCards(targetDeckId, file, cards, result.Reset);
                if (result.DeckId == 0)
                    return NotAvailableText;

                result.Shortened = result.IsNew && file.Shortened;
                return null;
            }
            catch (Exception)
            {
                return "Something went wrong and nothing was imported. Please try again.";
            }
        }

        private DataRow FindOwnedDeck(int deckId)
        {
            DataTable dt = DbHelper.GetTable(
                "SELECT Title, Status FROM Decks WHERE DeckId = @id AND OwnerId = @uid",
                DbHelper.P("@id", deckId),
                DbHelper.P("@uid", SessionHelper.UserId));
            return dt.Rows.Count == 1 ? dt.Rows[0] : null;
        }

        private HashSet<string> LoadQuestionKeys(int deckId)
        {
            DataTable dt = DbHelper.GetTable(
                "SELECT Question FROM Cards WHERE DeckId = @id",
                DbHelper.P("@id", deckId));

            HashSet<string> keys = new HashSet<string>();
            foreach (DataRow row in dt.Rows)
                keys.Add(DuplicateKey(row["Question"].ToString()));
            return keys;
        }

        private static List<CardText> PickCards(List<object> items, HashSet<string> seen, ImportResult result)
        {
            List<CardText> picked = new List<CardText>();
            foreach (object item in items)
            {
                string question = CardField(item, "question");
                string answer = CardField(item, "answer");

                if (question.Length == 0 || answer.Length == 0)
                {
                    result.Blank++;
                    continue;
                }
                if (question.Length > MaxQuestion || answer.Length > MaxAnswer)
                {
                    result.TooLong++;
                    continue;
                }
                if (!seen.Add(DuplicateKey(question)))
                {
                    result.Duplicate++;
                    continue;
                }

                CardText card = new CardText();
                card.Question = question;
                card.Answer = answer;
                picked.Add(card);
            }
            return picked;
        }

        private static string CardField(object item, string key)
        {
            IDictionary<string, object> card = item as IDictionary<string, object>;
            return card == null ? "" : TrimmedText(GetValue(card, key));
        }

        private static string DuplicateKey(string question)
        {
            return Regex.Replace(question.Trim(), @"\s+", " ").ToLowerInvariant();
        }

        private int SaveCards(int targetDeckId, ImportFile file, List<CardText> cards, bool resetStatus)
        {
            bool isNew = targetDeckId == 0;

            List<SqlParameter> ps = new List<SqlParameter>();
            ps.Add(DbHelper.P("@uid", SessionHelper.UserId));
            if (isNew)
            {
                ps.Add(DbHelper.P("@title", file.Title));
                ps.Add(DbHelper.P("@desc", file.Description));
                ps.Add(DbHelper.P("@tags", file.Tags));
            }
            else
            {
                ps.Add(DbHelper.P("@deck", targetDeckId));
            }
            for (int i = 0; i < cards.Count; i++)
            {
                ps.Add(DbHelper.P("@q" + i, cards[i].Question));
                ps.Add(DbHelper.P("@a" + i, cards[i].Answer));
            }

            object saved = DbHelper.Scalar(BuildBatch(isNew, resetStatus, cards.Count), ps.ToArray());
            return saved == null ? 0 : Convert.ToInt32(saved);
        }

        // Only parameter names and numbers built from the loop index are joined into the SQL text.
        private static string BuildBatch(bool isNew, bool resetStatus, int cardCount)
        {
            StringBuilder sql = new StringBuilder();
            sql.Append(isNew ? NewDeckHead : ExistingDeckHead);
            if (!isNew && resetStatus)
                sql.Append(ResetStatusSql);
            sql.Append(StartPositionSql);

            sql.Append(InsertCardsStart);
            for (int i = 0; i < cardCount; i++)
            {
                if (i > 0) sql.Append(", ");
                sql.Append("(@deck, @q").Append(i).Append(", @a").Append(i).Append(", @start + ").Append(i + 1).Append(")");
            }
            sql.Append(BatchEnd);
            return sql.ToString();
        }

        private static string BuildDoneUrl(ImportResult result)
        {
            return "~/Import.aspx?done=1"
                + "&deck=" + result.DeckId
                + "&isnew=" + (result.IsNew ? 1 : 0)
                + "&imported=" + result.Imported
                + "&blank=" + result.Blank
                + "&long=" + result.TooLong
                + "&dup=" + result.Duplicate
                + "&reset=" + (result.Reset ? 1 : 0)
                + "&short=" + (result.Shortened ? 1 : 0);
        }

        private static string CardCount(int count)
        {
            return count + (count == 1 ? " card" : " cards");
        }

        private static string SkippedText(int blank, int tooLong, int duplicate)
        {
            int total = blank + tooLong + duplicate;
            if (total == 0) return "";

            List<string> reasons = new List<string>();
            if (blank > 0) reasons.Add(blank + " blank");
            if (tooLong > 0) reasons.Add(tooLong + " too long");
            if (duplicate > 0) reasons.Add(duplicate + " duplicate");
            return total + (total == 1 ? " card was" : " cards were") + " skipped: " + string.Join(", ", reasons) + ".";
        }

        private void ShowError(string text)
        {
            lblError.Text = text;
        }
    }
}
