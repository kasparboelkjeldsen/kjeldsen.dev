# SlowPoke team space

A small API for SlowPoke, a desktop app a small team runs on their own machines (each with their own
copy of the data). It needs one place where their notes and todos meet, and this site lends it one:
`kjeldsen.backend/code/slowpoke/`. Nothing on the site reads or shows it.

## What the server holds

One table, `kjeldsendev_slowpoke_event`: per space, an ordered list of edits. `Seq` (identity) is
the order every SlowPoke reads in and the cursor it asks from; `EventId` is the client's id, unique
per space, so a retried send is skipped instead of stored twice; `Author` comes from the token that
posted it; `Blob` is the edit.

**The server cannot read a blob.** SlowPoke encrypts every edit (AES-256-GCM) with a key the team
shares among themselves before it is sent, bound to the space and the edit's id. The database, its
backups and anyone with access to this host see ciphertext, ids, authors and times. The server
cannot forge or swap an edit either: it would not decrypt. Rows are never updated or deleted by the
API; a deleted note is one more edit.

## Tokens

`SlowPoke:Space:Members` (configuration: an app setting `SlowPoke__Space__Members` or a secret, not
this public repository) lists who may read and write, separated by `;`:

```
name:space:sha256-hex-of-their-token
```

SlowPoke makes each person's token (random, 256 bits) and shows the line to add. Only the hash is
here, so the setting holds nothing that lets anyone in. Taking one line out shuts that person out
(they keep what they have already read: a clean break is a new space with a new key). A setting
change restarts the app.

## Endpoints

All want `Authorization: Bearer <token>`; space and author come from the token. Every answer is
`no-store`.

- `GET /api/slowpoke/space/me` → `{ name, space }`
- `GET /api/slowpoke/space/events?after=<seq>&limit=<1-500>` → `{ events: [{ seq, id, author, at, blob }] }`
- `POST /api/slowpoke/space/events` with `{ events: [{ id, blob }] }` (1-200, blob ≤ 96 KB base64) → `{ added }`

## Running it

The migration creates the table on the first boot that has the code. Local runs share the
production database (local-development.md), so a local boot creates it there too. Not run yet
against a real database: the first boot and the first SlowPoke connecting need the owner watching.
