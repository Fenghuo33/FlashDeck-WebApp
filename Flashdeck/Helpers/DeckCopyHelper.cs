using System;
using System.Configuration;
using System.Data.SqlClient;

namespace FlashDeck
{
    // Copies a deck and all its cards into a new PRIVATE deck owned by newOwnerId.
    // Used by "Save to my collection" (shared link) and "Save copy" (community).
    // IMPORTANT: this method does NOT check permission. The calling page must first check that
    // the user may copy the deck (valid active share token, or deck Status = 'Approved', or they own it).
    public static class DeckCopyHelper
    {
        // Returns the new DeckId, or 0 if the source deck does not exist.
        public static int CopyDeck(int sourceDeckId, int newOwnerId)
        {
            const string sql = @"
INSERT INTO Decks (OwnerId, Title, Description, Tags, Status, CopiedFromDeckId, CoverColour)
SELECT @owner, Title, Description, Tags, 'Private', DeckId, CoverColour FROM Decks WHERE DeckId = @src;
IF @@ROWCOUNT = 0
BEGIN
    SELECT 0;
    RETURN;
END
DECLARE @new INT = CAST(SCOPE_IDENTITY() AS INT);
INSERT INTO Cards (DeckId, Question, Answer, Position) 
SELECT @new, Question, Answer, Position FROM Cards WHERE DeckId = @src
SELECT @new;";

            using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["ConnectionString"].ConnectionString))
            {
                con.Open();
                using (SqlTransaction tx = con.BeginTransaction())
                {
                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(sql, con, tx))
                        {
                            cmd.Parameters.AddWithValue("@owner", newOwnerId);
                            cmd.Parameters.AddWithValue("@src", sourceDeckId);
                            int newId = Convert.ToInt32(cmd.ExecuteScalar());
                            tx.Commit();
                            return newId;
                        }
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
