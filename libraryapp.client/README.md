# Library client

Angular + TypeScript frontend for the existing library REST API. All application
data comes from the API; there is no mock data or loan-list request.

## Run

From `libraryapp.client`:

```powershell
npm install
npm start
```

Start the API at `https://localhost:7294` first. Open
`https://127.0.0.1:58844`. The existing start script exports the ASP.NET development
certificate; trust it with `dotnet dev-certs https --trust` if necessary.

For an HTTP frontend without certificate setup:

```powershell
npx ng serve --host 127.0.0.1
```

Then open `http://127.0.0.1:58844`. Both options use the development proxy.

## Connect to another API

Requests use `/api/...`. `src/proxy.conf.js` forwards them to the HTTPS API.
To override its target, set the environment variable before starting the frontend:

```powershell
$env:LIBRARY_API_URL = 'https://localhost:7294'
npm start
```

Restart the dev server after changing the target. The proxy accepts the local
self-signed API certificate for development only.

In production, configure your web server to forward `/api` to the API, or provide
`API_BASE_URL` in `src/app/app-module.ts` with an absolute API origin. A direct
cross-origin connection requires the API to allow the frontend origin with CORS.
The development proxy does not ship with the production build.

## Features

The app opens on the Insights dashboard. Unknown URLs also redirect to Insights.

- Books: list by default; add books from a modal, edit inline, or delete with
  confirmation. The list refreshes after successful changes.
- Borrowers: list, add, edit, and delete; lists refresh after successful changes.
- Books and borrowers default to newest first. Click a data-column heading to sort
  ascending or descending; adding an entity resets the list to newest first.
- Loans: choose an available book and borrower; keep the returned loan ID.
  Return a book by selecting it from the books with active loans.
- Insights dashboard: top borrowers in an inclusive local calendar-date range, fastest
  readers ranked by average pages per day across returned loans, and a pie chart
  showing borrowing shares among the ten most-borrowed books.
  Both reader charts have a bottom dropdown for Top 5, Top 10 (default), or Top 20.
  Most active borrowers uses two side-by-side icon buttons in its upper-right corner to switch between
  vertical columns (default) and a line graph
  connecting borrower counts in ranking order (not a time series).
- Loan dates are sent as ISO 8601 UTC timestamps corresponding to local midnight.
  The return date must be later than the borrowed date.
- API validation and ProblemDetails errors are displayed in the relevant section.

Page components live in `src/app/components`, with kebab-case file names.
The shared REST service is `src/app/library-api.service.ts`.

## Verify

```powershell
npm run build
npm test -- --watch=false --browsers=ChromeHeadless
```
