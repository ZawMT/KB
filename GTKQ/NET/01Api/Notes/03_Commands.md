# .NET commands used in 01Api

Every command we used while building 01Api, grouped by what it does. Run .NET commands from the project folder shown in each section (`NET/01Api`, `NET/01Api.Tests` or `NET/jobs-web`).

Passwords and tokens are written as `YOUR_...` placeholders, so this file is safe to commit.

---

## 1. Check your setup

| Command | What it does |
|---|---|
| `dotnet --version` | Shows the .NET SDK version, for example `10.0.401`. |
| `node --version` | Shows the Node.js version. Vite needs Node 20 or later. |
| `brew install node` | Installs Node.js with Homebrew, if it's missing or too old. |

---

## 2. Create projects

| Command | Where | What it does |
|---|---|---|
| `dotnet new webapi -n 01Api` | `NET` | Creates a Web API project in a new `01Api` folder. |
| `dotnet new gitignore` | `01Api` | Adds a .NET `.gitignore`, so `bin/` and `obj/` are left out of Git. |
| `dotnet new xunit -n 01Api.Tests` | `NET` | Creates an xUnit test project next to `01Api`, not inside it. |
| `npm create vite@latest jobs-web -- --template react-ts` | `NET` | Creates a React and TypeScript app with Vite. Answer No to the optional extras. |

Layout after these:

```
NET/
├── 01Api/          the API
├── 01Api.Tests/    the tests
└── jobs-web/       the React page
```

> A project must never sit inside another project's folder. The outer project compiles every `.cs` file below it and breaks.

---

## 3. Run the apps

| Command | Where | What it does |
|---|---|---|
| `dotnet run` | `01Api` | Builds and starts the API once, at http://localhost:5199. |
| `dotnet watch` | `01Api` | Starts the API and reloads it when you save a file (hot reload). |
| `dotnet watch --no-hot-reload` | `01Api` | Restarts fully on every save. Use it if hot reload shows "stale project" (ENC1008). |
| `Ctrl+R` (inside `dotnet watch`) | | Forces a full restart. |
| `npm install` | `jobs-web` | Installs the page's packages into `node_modules`. |
| `npm run dev` | `jobs-web` | Starts the React page at http://localhost:5173. |

---

## 4. Packages and references

Pin package versions to match the SDK. We used `10.0.16` for .NET 10.

| Command | Where | What it does |
|---|---|---|
| `dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.16` | `01Api` | EF Core with the SQLite database provider. |
| `dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.0.16` | `01Api` | Lets the `dotnet ef` tool read your project to make migrations. |
| `dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 10.0.16` | `01Api` | Checks JWT tokens on incoming requests. |
| `dotnet add package Microsoft.AspNetCore.Mvc.Testing --version 10.0.16` | `01Api.Tests` | `WebApplicationFactory`, which runs your API in memory for tests. |
| `dotnet add reference ../01Api/01Api.csproj` | `01Api.Tests` | Lets the tests use the API's classes (`Program`, `AppDbContext`, models). |

> `dotnet add package` installs for this project only, into its `.csproj`. Laravel's equivalent is `composer require`.
> Built-in parts, like `PasswordHasher`, need no package.

---

## 5. Global tools

| Command | What it does |
|---|---|
| `dotnet tool install --global dotnet-ef --version 10.0.16` | Installs the `dotnet ef` command for your whole Mac, not just one project. |
| `dotnet tool update --global dotnet-ef` | Updates it later. |

---

## 6. Database migrations (EF Core)

Run these in `01Api`, with all model files saved first.

| Command | What it does |
|---|---|
| `dotnet ef migrations add Initial` | Compares your models with the last migration and writes a new migration in `Migrations/`. We also made `AddLimits`, `AddUsers` and `LinkApplicationsToUsers`. |
| `dotnet ef database update` | Applies every migration not yet applied to `jobs.db`. Laravel's equivalent is `php artisan migrate`. |
| `dotnet ef migrations remove` | Deletes the newest migration, if it hasn't been applied yet. Use it when a migration came out wrong or empty. |

Each migration makes two files:
- `..._Name.cs`: the `Up` and `Down` changes. You may edit this, for example the `defaultValue`, before applying it.
- `..._Name.Designer.cs`: a snapshot of the model at that point. Don't edit it.

> If `Up` is empty, EF didn't see your change. Save the files, run `migrations remove`, then add it again.

---

## 7. Look inside the database (SQLite)

| Command | What it does |
|---|---|
| `sqlite3 jobs.db "select * from Users;"` | Shows users. Passwords appear only as hashes, like `AQAAAAIAAYag...`. |
| `sqlite3 jobs.db "select Id, Company, UserId from JobApplications;"` | Shows applications and their owners. |

Keep `jobs.db`, `jobs.db-shm` and `jobs.db-wal` in `.gitignore`. Commit the `Migrations` folder.

---

## 8. Secrets and keys

| Command | Where | What it does |
|---|---|---|
| `dotnet user-secrets init` | `01Api` | Adds a `UserSecretsId` to the `.csproj`. Run it once per project. |
| `dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 32)"` | `01Api` | Makes a random 256-bit signing key and stores it outside the project folder. |
| `dotnet user-secrets set "Auth:DefaultPassword" "YOUR_DEFAULT_PASSWORD"` | `01Api` | Stores the password used by `/reset-password`. |
| `dotnet user-secrets list` | `01Api` | Shows the stored secrets. |
| `openssl rand -base64 32` | anywhere | Prints 32 random bytes as text. Inside `$( )`, the shell pastes its output into the command around it. |

- User secrets live in `~/.microsoft/usersecrets/<id>/secrets.json`, never in Git.
- They load only when the app runs in Development. Laravel's equivalent is a `.env` file that is never committed.

---

## 9. JWT tokens

| Command | What it does |
|---|---|
| `dotnet user-jwts create` | Makes a test token for development, before we had `/login`. Our API no longer accepts these tokens. |
| `echo 'MIDDLE_PART' \| base64 -d` | Reads the claims in a token. Paste the part between the two dots, and add `=` or `==` at the end if it complains. |

A token has three parts, `header.payload.signature`. Anyone can read the payload, but nobody can change it without the key.

---

## 10. Calling the API with curl

| Flag | Meaning |
|---|---|
| `-X POST` | HTTP method (GET is the default). |
| `-H "Name: value"` | Adds a header. |
| `-d '{...}'` | Request body. Needs `-H "Content-Type: application/json"` for JSON. |
| `-i` | Shows the status and headers too, not just the body. |

```bash
# Register
curl -i -X POST http://localhost:5199/register -H "Content-Type: application/json" \
  -d '{"username":"zaw","password":"YOUR_PASSWORD"}'

# Log in and get a token
curl -X POST http://localhost:5199/login -H "Content-Type: application/json" \
  -d '{"username":"zaw","password":"YOUR_PASSWORD"}'

# Save an application (needs the token)
curl -i -X POST http://localhost:5199/applications -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{"company":"Norg Pte Ltd","role":"Consultant","appliedOn":"2026-12-24T00:00:00"}'

# List your applications (needs the token)
curl http://localhost:5199/applications -H "Authorization: Bearer YOUR_TOKEN"

# Reset a forgotten password to the default
curl -i -X POST http://localhost:5199/reset-password -H "Content-Type: application/json" \
  -d '{"username":"zaw"}'

# Change password (needs the token)
curl -i -X POST http://localhost:5199/change-password -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{"currentPassword":"YOUR_CURRENT_PASSWORD","newPassword":"YOUR_NEW_PASSWORD"}'
```

Status codes you'll see:

| Code | Meaning |
|---|---|
| 200 | OK |
| 201 | Created |
| 204 | Done, no content |
| 400 | Validation failed |
| 401 | No token, a bad token, or wrong login |
| 409 | Username already taken |

---

## 11. Tests

| Command | Where | What it does |
|---|---|---|
| `dotnet test` | `01Api.Tests` | Builds and runs all tests. |
| `dotnet test --logger "console;verbosity=detailed"` | `01Api.Tests` | Lists each test, and each `[InlineData]` case separately. |

---

## 12. Shell commands we used along the way

| Command | What it does |
|---|---|
| `cd ..` | Goes up one folder. |
| `ls` | Lists the files in the current folder. |
| `mv 01Api.Tests ..` | Moves a folder up one level. |
| `rm -rf bin obj` | Deletes build output. It's rebuilt next time. Check the folder you're in first. |
| `rm -rf 01Api.Tests` | Deletes a folder for good. Check the name and the folder you're in first. |
