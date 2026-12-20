# Book management

## Setup
1. Extract into the repository root, on a new branch (`git checkout -b book-management`).
2. Package Manager Console (required, the migration is not included):
   `Add-Migration AddBookManagement` then `Update-Database`
3. Manage User Secrets, next to the connection string (your own values):
   `"Librarian": { "Email": "librarian@example.com", "Password": "<strong password>" }`
   The password needs upper and lower case, a digit and a symbol. Restart the app.
4. Unit tests: Test Explorer > Run All.
5. Postman: import the collection, set `baseUrl`, `librarianEmail`, `librarianPassword`, run the whole collection in order.
6. Deployed app: set `Librarian__Email` and `Librarian__Password` in Azure, and apply the migration to the production database before merging to main.

## API
| Request | Who |
|---|---|
| GET /api/books, /api/books/available (`search`, `author`, `genre`, `year`), /api/books/{id} | logged in |
| GET /api/books/inventory, /api/books/{id}/loans | librarian |
| POST /api/books (`increaseCopies`: true = da, false = ne), PUT /api/books/{id} | librarian |
| DELETE /api/books/{id}?confirm=true | librarian |
| POST /api/books/{id}/borrow, /return, /reservations; DELETE /reservations | logged in |

## Where each requirement is tested
Unit tests are in `AddBookTests`, `EditBookTests` and `DeleteBookTests`. Postman folders are
"Dodajanje knjig", "Urejanje knjig" and "Brisanje knjig"; request names follow your list.

## Notes for the report
- There is no UI, so "preklic urejanja" is tested as: open the book, send no update, check it is unchanged.
  "Preklic brisanja" is DELETE with `confirm=false`.
- A deleted book is hidden, not removed, so loan history stays. Adding its ISBN again creates a new record.
- Borrowing is minimal: no due dates, and two simultaneous requests for the last copy are not guarded against.

---

# Catalogue, search and ISBN lookup (US-04, US-07, US-11)

No new migration or setting is needed.

## API
| Request | Who | Notes |
|---|---|---|
| GET /api/books, /api/books/available, /api/books/inventory (inventory: librarian) | logged in | **Now paged.** Parameters: `page` (default 1), `pageSize` (default 20, 1-100), `search`, `author`, `genre`, `year` |
| GET /api/books/isbn?isbn=... | logged in | Exactly one book, or 400 / 404 with a message |

The list response is no longer a plain array. It is
`{ items, page, pageSize, totalItems, totalPages, firstPage, lastPage, hasPrevious, hasNext, message }`.
`message` is empty unless the list is empty: "There are no books in the catalogue.", "No books match your search." or
"No books are currently available.". A page after the last one returns 400 `page_out_of_range`.

ISBN errors (400): `isbn_required`, `isbn_invalid` (length or characters), `isbn_check_digit`. Unknown ISBN: 404 `isbn_not_found`.

## Search rules
- Looks in title and author. Ignores case and accents (č=c, š=s, ž=z, đ=d), in both directions.
- Matches anywhere in the text: start, middle or end of a word.
- Empty or blank search shows all books. Special characters are plain text (`%` finds only a title containing `%`).
- **Changed:** the search box no longer matches ISBN digits; use the ISBN lookup. Search, author and genre filters can be combined.

## ISBN lookup rules
- Spaces, hyphens, line breaks and typographic dashes are removed; lowercase `x` is accepted.
- ISBN-10 and ISBN-13 of the same edition find the same book.
- A deleted book is not found.

## Where each requirement is tested
| Story | MSTest | Postman folder |
|---|---|---|
| US-04 Pregled zaloge | `CatalogueTests` | Pregled zaloge |
| US-07 Iskanje knjig | `SearchBookTests` | Iskanje knjig |
| US-11 Iskanje po ISBN | `IsbnSearchTests` | Iskanje po ISBN |

## Notes for the report
- **10,000 books:** replaced with 50 books (3 pages of 20, 20 and 10) by agreement. Search and paging load the whole
  catalogue into memory on each request, which is fine for hundreds or a few thousand books, but 10,000 would need the
  filtering moved into the database.
- **Empty catalogue in Postman:** a shared database is rarely empty, so that check only runs its assertions when the catalogue
  really is empty (always in the pipeline, which starts from a new database). The unit test `Catalogue_Empty_ShowsNoBooksMessage`
  always runs.
- **"Vnos s tipkovnico":** with no screen this is tested as typed or scanned input: spaces, a line break from Enter, a tab, lowercase `x`,
  pasted en dashes.
- The new Postman folders create their own books and delete them again in the last request of "Iskanje po ISBN".
- The older Postman checks "Not in search/filter/inventory/available" now also narrow by title and have a matching
  "Before deleting: found ..." check, so they still prove something with paging.
- `postman/collections/...` (Postman's own sync folder) was not changed; the pipeline uses `Tests/postman/*.json`.

