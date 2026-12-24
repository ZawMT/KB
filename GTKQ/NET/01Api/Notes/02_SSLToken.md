# Signing Keys and Reading JWTs from the Command Line

## 1. Generating a signing key and storing it in user secrets

`dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 32)"`

This creates a random secret and stores it as the `Jwt:Key` configuration value, so the app can read it with `builder.Configuration["Jwt:Key"]` without the key ever being written to `appsettings.json` (and so never committed to git).

### Breakdown

| Part | Meaning |
|---|---|
| `dotnet user-secrets` | The .NET Secret Manager. It stores values in a JSON file in your user profile (`~/.microsoft/usersecrets/<UserSecretsId>/secrets.json` on macOS/Linux), outside the project folder. |
| `set` | Adds or overwrites a secret. |
| `"Jwt:Key"` | The configuration key. The `:` means nesting, so it is the same as `{ "Jwt": { "Key": "..." } }` in `appsettings.json`. |
| `$( ... )` | Shell command substitution: runs the command inside and pastes its output in its place. |
| `openssl rand` | Generates cryptographically secure random bytes. |
| `-base64` | Prints those bytes as Base64 text instead of raw binary, so they can be stored as a string. |
| `32` | The number of random bytes: 32 bytes = 256 bits, which is the minimum key size for `HmacSha256`. The Base64 output is 44 characters long. |
| `"..."` around `$( )` | Keeps the output as one argument even if it contains characters the shell might split on. |

### Notes

- The project needs a `<UserSecretsId>` in the `.csproj` first. `dotnet user-secrets init` adds it.
- User secrets are only loaded automatically in the `Development` environment. In production, use environment variables or a vault (e.g. Azure Key Vault).
- Useful related commands:
  - `dotnet user-secrets list`: shows all stored secrets.
  - `dotnet user-secrets remove "Jwt:Key"`: deletes one.
  - `dotnet user-secrets clear`: deletes all.
- User secrets are not encrypted; they are only kept out of the source code.

## 2. Reading the contents of a JWT

A JWT has three parts separated by dots:

```
HEADER.PAYLOAD.SIGNATURE
eyJhbGciOi...  .  eyJzdWIiOi...  .  SflKxwRJSM...
```

| Part | Contains |
|---|---|
| Header | The token type and signing algorithm, e.g. `{"alg":"HS256","typ":"JWT"}` |
| Payload (middle part) | The claims: who the token is for, who issued it, when it expires, etc. |
| Signature | A hash of the header and payload made with the secret key. It proves the token has not been changed. |

The header and payload are only **encoded** (Base64Url), not encrypted, so anyone holding the token can read them:

`echo 'MIDDLE_PART' | base64 -d`

- `echo 'MIDDLE_PART'`: prints the payload text (paste the part between the two dots).
- `|`: pipes that text into the next command.
- `base64 -d`: decodes Base64 back to the original JSON (`-d` = decode; older macOS versions use `-D`).

Because JWTs use Base64**Url** (`-` and `_` instead of `+` and `/`, and no `=` padding), `base64 -d` may print `invalid input` or cut off the last character. If that happens, add `=` at the end until the length is a multiple of 4, or convert the characters first:

`echo 'MIDDLE_PART' | tr '_-' '/+' | base64 -d`

The same command works on the **first part** (header), which decodes to something like `{"alg":"HS256","typ":"JWT"}`. The **third part** (signature) also decodes, but the result is raw binary bytes (the HMAC hash), not text, so it shows up as unreadable characters. To see those bytes as hex: `echo 'THIRD_PART' | tr '_-' '/+' | base64 -d | xxd`.

Since anyone can read the payload, never put secrets (passwords, keys) in a JWT. The signature only stops people from **changing** it.

### Example decoded payload

```json
{
  "unique_name": "demo",
  "sub": "demo",
  "jti": "a1b2c3d4",
  "aud": "01Api",
  "iss": "01Api",
  "nbf": 1766534400,
  "iat": 1766534400,
  "exp": 1766538000
}
```

### Common claims

| Claim | Name | Meaning |
|---|---|---|
| `sub` | Subject | Who the token is about, usually the user's ID or username. |
| `unique_name` | Unique name | The user's display/login name. Added by tools such as `dotnet user-jwts`; .NET maps it to `ClaimTypes.Name`, so it shows up as `User.Identity.Name`. |
| `jti` | JWT ID | A unique ID for this token, useful for blocking (revoking) a specific token. |
| `iss` | Issuer | Who created the token. Checked against `ValidIssuer`. |
| `aud` | Audience | Who the token is meant for. Checked against `ValidAudience`. Can be a single value or an array. |
| `iat` | Issued at | When the token was created. |
| `nbf` | Not before | The token is not valid before this time. |
| `exp` | Expires | The token is not valid after this time. |
| `role` | Role | The user's role(s), used by `[Authorize(Roles = "...")]` / `RequireRole(...)`. |

`iat`, `nbf` and `exp` are Unix timestamps (seconds since 1 January 1970 UTC). To convert one to a readable date on macOS:

`date -r 1766538000`

(On Linux: `date -d @1766538000`.)

## 3. The quick way for development: `dotnet user-jwts create` with an empty `AddJwtBearer()`

.NET ships a tool that makes test JWTs for you, so you can call protected endpoints without writing a login endpoint or handling keys yourself.

### The setup

In `Program.cs`, one line turns on JWT validation:

```csharp
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddAuthorization();
```

An endpoint that needs a token:

```csharp
app.MapGet("/secret", () => "You are authenticated").RequireAuthorization();
```

Then, in the project folder, run:

`dotnet user-jwts create`

It prints a token you can use straight away:

`curl http://localhost:5000/secret -H "Authorization: Bearer <TOKEN>"`

### What `dotnet user-jwts create` does behind the scenes

1. **It makes a signing key** and saves it in **user secrets** under `Authentication:Schemes:Bearer:SigningKeys`. If the project doesn't use user secrets yet, the tool sets them up and adds `<UserSecretsId>` to the `.csproj`.
2. **It writes the validation settings** to `appsettings.Development.json`:

   ```json
   "Authentication": {
     "Schemes": {
       "Bearer": {
         "ValidAudiences": [ "http://localhost:5000", "https://localhost:5001" ],
         "ValidIssuer": "dotnet-user-jwts"
       }
     }
   }
   ```

   The audiences are the app's URLs, taken from `Properties/launchSettings.json`.
3. **It makes a token** signed with that key, with the issuer `dotnet-user-jwts` and those audiences. By default the token holds `unique_name` and `sub` (your OS user name), `jti`, `aud`, `iss`, `nbf`, `iat` and `exp`.

### Why the empty `AddJwtBearer()` works

With no options, `AddJwtBearer()` reads its settings from configuration, in the `Authentication:Schemes:Bearer` section: issuer, audiences and signing keys. That is exactly where the tool saved them. So the tool and the app share the same settings without any extra code.

### Useful options and commands

| Command | Purpose |
|---|---|
| `dotnet user-jwts create --name alice` | Sets the user name (`unique_name` / `sub`). |
| `dotnet user-jwts create --role Admin` | Adds a `role` claim (can be repeated). Works with `RequireAuthorization(p => p.RequireRole("Admin"))`. |
| `dotnet user-jwts create --claim department=IT` | Adds any custom claim. |
| `dotnet user-jwts create --scope "jobs:read"` | Adds a `scope` claim. |
| `dotnet user-jwts create --valid-for 7d` | Sets how long the token lasts. |
| `dotnet user-jwts list` | Lists the tokens made for this project. |
| `dotnet user-jwts print <ID> --show-all` | Shows a token and its decoded header and payload. |
| `dotnet user-jwts remove <ID>` / `clear` | Deletes one / all tokens. |
| `dotnet user-jwts key --reset` | Makes a new signing key. Old tokens stop working. |

### When to use it

- **Local development and testing:** to try out `RequireAuthorization()`, roles or claims before any login system exists.
- **APIs where a separate service issues the tokens:** e.g. Microsoft Entra ID (Azure AD), Auth0 or Keycloak. The API only validates tokens and never makes them. During development `user-jwts` stands in for that service. In production, the same empty `AddJwtBearer()` is pointed at the real service through configuration (e.g. `Authentication:Schemes:Bearer:Authority`), with no code change.

### When not to use it

- **Production:** the tool and its key exist only on your machine, and user secrets are only loaded in the `Development` environment.
- **When the API makes its own tokens** (e.g. a `/login` endpoint that signs JWTs): the endpoint needs the key, issuer and audience in code to sign tokens. In that case it's simpler to keep your own settings (e.g. a `Jwt` section plus a key set with `dotnet user-secrets set`, as in section 1) and pass them to `AddJwtBearer(o => { o.TokenValidationParameters = ... })`. That way signing and validation use the same values.
