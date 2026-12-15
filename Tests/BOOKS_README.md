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
