# NFT API

A .NET 8 Web API for processing NFT-related financial data.

## Features

- Upload and process CSV files containing people and financial records data
- Search for open financial records by exact name
- Comprehensive error handling and validation
- SQL Server database integration

## Prerequisites

- .NET 8.0 SDK
- SQL Server (LocalDB, Express, or full version)

## Setup

1. Clone the repository
2. Update connection string in `appsettings.json` if needed
3. Run database migrations:
   ```bash
   cd NftApi
   dotnet ef database update
   ```

## Troubleshooting & Improvements (TODO)

These notes document known issues, suggestions, and steps I recommend to improve the project. Add or update these items as you make changes.

- **Run tests locally:**

  - `dotnet build` then `dotnet test` from the repository root.
  - If tests fail, open `NftApi.Tests` failures to see expected response shapes and adjust controllers/services accordingly.

- **Stabilize API response contracts:**

  - Use concrete DTOs for all public responses (avoid anonymous objects) so unit tests and clients have stable contracts.
  - Example DTOs already added: `SearchRecordDto`, `SearchResponse<T>`, `UploadResult`.

- **API Key / Auth handling:**

  - Prefer middleware for API key validation rather than inline checks in controllers. This centralizes logic and makes tests clearer.
  - Keep JWT settings (secret) out of source control and use environment variables or a secrets manager in production.

- **EF Migrations and Database:**

  - If `dotnet ef database update` fails with existing objects (e.g., `There is already an object named 'People'`), either:
    - Use a fresh dev database for migrations, or
    - Create a baseline migration matching current schema, or
    - Manually adjust the database to match the migrations' expected state.
  - Add explicit decimal precision to `FinancialRecord` decimal properties in the model configuration to avoid EF warnings.

- **Error messages & test compatibility:**

  - Tests assert on exact string messages in many places. Keep `BadRequest` and `Unauthorized` message shapes stable (prefer plain strings or well-defined DTOs).
  - When changing error text, update tests accordingly.

- **Logging & Observability:**

  - Add structured logs and correlate request IDs for easier debugging.
  - Consider adding health checks and metrics endpoints.

- **Security & Production readiness:**

  - Enforce HTTPS, CORS policies, and rate limiting.
  - Rotate and secure JWT keys; use asymmetric keys if required by compliance.

- **CI / CD:**

  - Add GitHub Actions or Azure DevOps pipeline to run `dotnet build` and `dotnet test` on pull requests.
  - Add a job to run `dotnet ef migrations script` and validate DB updates in a staging environment.

- **Test coverage:**
  - Expand tests for edge cases (malformed CSV, concurrency, large files) and add integration tests against a test SQL instance.

If you want, I can add a `TODO.md` or inline `// TODO:` comments in specific source files (controllers/services) highlighting exactly where to make the improvements above.
