# SlowPoke team space

A small API for SlowPoke, a desktop app a small team runs on their own machines (each with their own
copy of the data). It needs one place where their notes and todos meet, and this site lends it one:
`kjeldsen.backend/code/slowpoke/`. Nothing on the site reads or shows it.

## What the server holds

`kjeldsendev_slowpoke_event`: per space, an ordered list of edits. `Seq` (identity) is the order
every SlowPoke reads in and the cursor it asks from; `EventId` is the client's id, unique per space,
so a retried send is skipped instead of stored twice; `Author` comes from the token that posted it;
`Blob` is the edit.

**The server cannot read a blob.** SlowPoke encrypts every edit (AES-256-GCM) with a key the team
shares among themselves before it is sent, bound to the space and the edit's id. The database, its
backups and anyone with access to this host see ciphertext, ids, authors and times. The server
cannot forge or swap an edit either: it would not decrypt. Rows are never updated or deleted by the
API; a deleted note is one more edit.

`kjeldsendev_slowpoke_member`: the members someone invited (name, space, the SHA-256 of their token,
who added them, when, and when the token was last used, to the nearest ten minutes).

## Tokens

Every token is made by SlowPoke (random, 256 bits) and only its SHA-256 is ever sent here, so
nothing on this side lets anyone in.

**Admins**: `SlowPoke:Space:Members` (configuration: an app setting `SlowPoke__Space__Members` or a
secret, not this public repository), separated by `;`:

```
name:space:sha256-hex-of-their-token
```

The first person of a space starts it this way (SlowPoke shows the line). An admin can take invited
members out. **The app reads the setting when it starts**: saving it in the portal did not restart
the app on 2026-12-08, so restart it after a change.

**Everyone else is invited by a member**: SlowPoke makes the new person's token, sends its hash to
`POST members`, and hands the token over in an invite only that person gets. No setting changes.
Any member may invite (they all hold the team's key already, so they could share the notes anyway);
only an admin removes. An invite nobody has used within 7 days stops working.

Taking someone out (a line out of the setting, or `DELETE members/{id}`) shuts them out at once; they
keep what they have already read, and the key: a clean break is a new space with a new key.

## Endpoints

All want `Authorization: Bearer <token>`; space and author come from the token. Every answer is
`no-store`.

- `GET /api/slowpoke/space/me` → `{ name, space, admin }`
- `GET /api/slowpoke/space/events?after=<seq>&limit=<1-500>` → `{ events: [{ seq, id, author, at, blob }] }`
- `POST /api/slowpoke/space/events` with `{ events: [{ id, blob }] }` (1-200, blob ≤ 96 KB base64) → `{ added }`
- `GET /api/slowpoke/space/members` → `{ members: [{ id?, name, admin, addedBy?, added?, lastSeen?, expires? }] }` (never a hash)
- `POST /api/slowpoke/space/members` with `{ name, hash }` → `{ id, expires }` (409 when that hash is in already; at most 100 per space)
- `DELETE /api/slowpoke/space/members/{id}` → `{ removed }` (admins only, 403 otherwise)

## Running it

The migration plan `SlowPokeSpace` creates the tables on the first boot that has the code. Local runs
share the production database (local-development.md), so a local boot creates them there too. The
event table and the first connect ran on 2026-12-08.
