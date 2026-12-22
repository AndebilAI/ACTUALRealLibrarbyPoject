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



---

# Reservations, returns, loan register, available books, overdue (US-16, US-13, US-12, US-05, US-14)

No new migration. No new package. Nothing to set in Azure.

## API
| Request | Who | Notes |
|---|---|---|
| POST /api/books/{id}/reservations | logged in | **Changed:** rejected (409 `copy_available`) while a copy is free. 200 returns `code: reserved`, `message` (confirmation), `queuePosition`. The member also gets a confirmation email. |
| POST /api/books/{id}/return | logged in | Returns `code: returned` or `returned_late` and a `message` with the days late. If someone is waiting: `warning` and `nextWaiting { name, membershipNumber }`. |
| GET /api/books/available | logged in | Unchanged. New message "No books are currently available." also when the search matches only borrowed books. |
| GET /api/loans | librarian | `{ items, totalItems, message }`. Each item: loanId, bookId, title, author, isbn, memberName, membershipNumber, memberEmail, borrowedAt, dueAt, daysLate. Empty: "There are no current loans." |
| GET /api/loans/overdue | librarian | Only loans past the due date, longest overdue first. Empty: "There are no overdue loans." |
| POST /api/loans/{id}/extend | librarian | Adds 14 days. A loan that is already overdue is extended from today. 404 `loan_not_found`, 409 `loan_returned`. |
| POST /api/dev/loans/{id}/due-date?daysFromToday=-3 | nobody in production | Test helper for Postman only. Works only when `Dev:ExposeOutbox` is true (same switch as the email outbox, set in the pipeline). Never set it on Azure. |

## Rules
- A copy that someone could borrow right now means the book cannot be reserved. A copy that is held for the first person in the waiting list does not count as free, so a new member can still join the list.
- Days late are whole calendar days (UTC dates): due today = not late, due yesterday = 1 day late.
- A loan with no due date (made before due dates existed) is treated as borrowed date + 14 days.
- There is no limit on the number of extensions.
- The member's name is "first name last name" from the member profile; accounts without a profile show their email.

## Where each requirement is tested
Unit tests: `ReservationTests` (US-16), `ReturnBookTests` (US-13), `LoanRegisterTests` (US-12, and extending), `AvailableBooksTests` (US-05), `OverdueTests` (US-14). They use a test clock (`TestClock`), so dates do not depend on today.
Postman folders: "Pregled razpoložljivih knjig", "Evidenca izposoje", "Rezervacija knjige", "Vračilo knjige", "Pregled zamud".
The old request "Reserve it" in "Brisanje knjig" was changed, because reserving a free book is now rejected.
The "no loans" / "no overdue" / "nothing available" messages are only checked when the whole database really has none (always true in the pipeline).
