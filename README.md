# FlashDeck

**Better questions. Brighter minds.**

FlashDeck is a collaborative flashcard platform. Students build their own decks, study them with a flip-card mode, share them by link, and publish them to a moderated community library where other learners can discuss, upvote and save copies.

It was built by a team of four as a web application project (Group 24), using ASP.NET Web Forms and SQL Server.

![Home page](docs/screenshots/home.png)

## Features

**Visitors**
- Browse the community library of approved decks and search by tag
- Open a shared deck from a link and study it without an account

**Members**
- Register and log in, with a profile (full name, date of birth, country, picture with instant preview)
- Create decks with tags and a cover colour; add, edit, reorder and delete cards
- Search, filter and sort your own decks
- Study mode: flip each card, move forward and back, or show the answer first
- Share a deck by link; regenerate or cancel the link at any time
- Save a shared or community deck to your own collection
- Export a deck to a JSON file and import it back (as a new deck or into an existing one)
- Submit a deck to the community for review, upvote decks, and join discussions

**Administrators**
- Review pending decks (preview the cards, then approve or reject)
- Manage users: search, filter by role or status, sort and page; promote or demote, activate or deactivate, unlock locked accounts
- Hide inappropriate forum content

## Tech stack

| Area | Technology |
| --- | --- |
| Framework | ASP.NET Web Forms, .NET Framework 4.7.2 |
| Language | C# |
| Database | SQL Server LocalDB, accessed with ADO.NET |
| Front end | HTML5, CSS3 (one shared stylesheet plus page styles), a little JavaScript |

## Demo

- Video walkthrough: https://youtu.be/US2bHKA3ro0
- More screenshots are in [`docs/screenshots`](docs/screenshots)

## Getting started

**Requirements**
- Windows
- Visual Studio 2022 or later, with the *ASP.NET and web development* workload
- SQL Server LocalDB (installed with that workload)

**Steps**
1. Clone the repository and open `Flashdeck.slnx` in Visual Studio.
2. Create the database: right-click the `App_Data` folder, choose **Add > New Item > SQL Server Database**, and name it **`Database1.mdf`** (this name matches the connection string in `Web.config`).
3. Open **View > Server Explorer**, expand the new database, right-click it and choose **New Query**. Run `Database/Schema.sql`, then `Database/SeedData.sql`.
4. Press **F5** to run the site.

**Demo accounts** (local test data only)

| Username | Role | Password |
| --- | --- | --- |
| `admin` | Administrator | `Test1234!` |
| `alice` | Member | `Test1234!` |
| `bob` | Member | `Test1234!` |

## Security highlights

- Every SQL statement is parameterised (no string-built queries)
- Passwords are stored as salted PBKDF2 hashes, never as text
- Login lockout after five wrong passwords (ten minutes)
- Role checks on every protected page, plus owner checks on deck and card queries
- `returnUrl` after login accepts local paths only (no open redirects)
- User text is HTML-encoded on output
- Profile pictures are type- and size-checked and saved under the user ID

## Project structure

```
Flashdeck.slnx
Flashdeck/
├── Helpers/          DbHelper, SessionHelper, PasswordHelper, DeckCopyHelper
├── Content/          Stylesheets
├── App_Data/         Local database (not in Git)
├── ProfilePic/       Uploaded pictures (not in Git)
├── Site.Master       Shared layout and navigation
├── *.aspx            Pages (one .aspx, .aspx.cs and .designer.cs per page)
└── Web.config        Connection string and settings
Database/
├── Schema.sql        Creates all tables
└── SeedData.sql      Test users, decks, cards and discussions
```

## Team

Group 24

| Name | Area | What they built |
| --- | --- | --- |
| **Fenghuo** ([@Fenghuo33](https://github.com/Fenghuo33)) | Accounts, administration and shared foundation | Register, Login and lockout, Edit Profile, Admin (deck approval and user management), Home page, `Site.Master`, shared stylesheet, and the shared helpers `DbHelper`, `SessionHelper`, `PasswordHelper` and `DeckCopyHelper` |
| **Divansshi Mukunthan**  ([@Divansshi](https://github.com/Divansshi)) | Deck and card management | My Decks (search, filter, sort), deck create and edit, card management and ordering, submit for review |
| **Yasamin Fatehi** ([@yasaminfatehi](https://github.com/yasaminfatehi)) | Study, sharing, export and import | Study mode, share links, shared deck view, JSON export and import |
| **Suhaib Khan** ([@Suhaib](https://github.com/suhaib2k3)) | Community and forum | Community library, deck details, upvotes, discussions and replies |

## Known limitations and future work

- Deactivating a user takes effect at their next login, not instantly
- Profile pictures are checked by file type and size, not by file content
- No password reset by email
- Uses LocalDB and Windows hosting, so there is no public live demo

## Licence

Released under the [MIT Licence](LICENSE).
