# The Human Vote

Two blocks for the benchmark post of December 2026. **Human Vote Block** goes at the top: two hotels
at a time, no names, pick the better one. **Human Vote Table Block** goes where the post talks about
looks: the ranking by the AI judges' votes and the readers' together, updating while it is on screen.
Backend in `kjeldsen.backend/code/humanvote/`, frontend in `HumanVoteBlock.vue`,
`HumanVoteTableBlock.vue`, `server/api/human-vote/` and `shared/human-vote.ts`.

## What the reader does

Sees the same three pages of each hotel the AI judges saw (front page, a guest, the Cactus Wing) with
the same crop, picks one, and gets the next pair. After six (the block's `rounds`) they choose between
seeing who made them and a few more. Seeing the names ends their voting. "Can't decide" counts
nothing. The ballot and picks stay in that browser's localStorage from the first vote on, so a
returning reader sees their own; clearing it is a new ballot, and nothing tries to prevent that.

**Put the vote above anything that shows a hotel with a name**, and the table below it.

## Keeping it blind

A site goes by a random id, also in its picture's URL
(`kjeldsen.frontend/public/human-vote/<poll>/<id>-<page>-<width>.webp`). The names only come with the
results. They are in the page's source when the table is on the same page, and in this public
repository: it is blind for a reader, not for someone who goes looking.

## Counting

- `kjeldsendev_human_vote`: one row per vote, a ballot can vote once per pair (unique index). No
  address, no cookie, nothing about the reader.
- The AI judges' votes are in the poll's file, `polls/hotels.json`, with the ids and names. The file
  is embedded in the assembly. It leaves out the votes where a judge met its own model's site.
- One vote is one vote, whoever cast it. The 176 judge votes decide the table at first; the readers
  take over as they come to outnumber them.
- The rating is a Bradley-Terry fit, the same as the benchmark's (`arena/style.mjs` in
  umbraco.benchmark): 1000 is an average site, 100 points more wins about 64% of the time. It can go
  below zero. Beating a strong site counts for more, so it does not matter that pairs are not met
  equally often.
- "AI judges" and "Readers" are each side's own ranking. A site gets no reader rank before five meetings.
- Pairs: one of the sites readers have met least, against one it has not met on this ballot, more
  often one of a similar rating.

## Endpoints

The backend's want the delivery key (`Api-Key`), so only the frontend's routes call them:
`GET results`, `POST pair { ballot?, skip? }`, `POST vote { ticket, choice }` under
`/api/human-vote/<poll>/`. A ticket is the pair and ballot, protected with Data Protection for six
hours: a vote can only be cast for a pair that was handed out. The frontend's routes refuse other
sites' pages and brake an address at 200 calls in ten minutes, in memory only. That keeps a bored
visitor honest; it would not stop someone determined.

Results are kept two seconds in the frontend and until the next vote in the backend. Both count on
one instance each, which is what the site runs on.

## Setting it up

The migration plan `HumanVote` makes the table and the two element types and allows them in the
default grid, on the first boot that has the code. **A local boot on the shared database does that to
production** (local-development.md); it was built against LocalDB.

Another poll is a file in `code/humanvote/polls/`, its pictures under `public/human-vote/<poll>/` and
an entry in `POLLS` in `shared/human-vote.ts`. This one's were made by `arena/human-vote-assets.mjs`
in the benchmark repository, which keeps the ids it has given out: votes refer to them.

To start over (after testing in production, say): `DELETE FROM kjeldsendev_human_vote WHERE Poll = 'hotels'`,
and wait a minute or restart.
