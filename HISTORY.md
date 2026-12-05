# History rewrite — 2026-12-04

On **2026-12-04 at 21:10 UTC** the history of `main` in this repository was rewritten and force-pushed. This file records what changed, what did not, and how anyone can check it independently.

## What changed

1. **Author email addresses.** Every commit's author/committer email was replaced with the GitHub no-reply address `1145357+rieekan@users.noreply.github.com`. Names, dates and commit messages are unchanged.
2. **Wording in one comment.** A commit made earlier that day (`968fbf7`, "Replaces informal wording in a comment with plain terms before the repo goes public") was folded back into the history, so the informal wording never appears in any commit. The complete change:

| File | Before | After |
|---|---|---|
| `src/MusicPlayer.Core/RemoteTrack.cs` | `// "I don't want garbage .mp3 files in my app" (Bryan, 2026-09-21): a track missing` | `// No incomplete .mp3 files in the app (Bryan, 2026-09-21): a track missing` |

## What did not change

- **No executable code, project file or build workflow was changed in any commit.** Every rewritten commit differs from its original only by the line above.
- The final source tree is byte-identical before and after: both `968fbf7` (old) and `3e1628e` (new) have tree `388e5613754d3cea09174c1fbff3246713b70f83`.
- No commit was added, removed or reordered.

## Branch head, before → after

| Branch | Before | After |
|---|---|---|
| `main` | `968fbf76211c79e617b1508610d84bdcbccd3d6c` | `3e1628ef6c772451a8135705c074263c491e95e6` |

The force push is also recorded in this repository's public Activity view (`/activity`).

That view also shows the tag `ios-v1.0.0-1` being deleted on 2026-10-30, a month before the rewrite. That tag belonged to a temporary GitHub Release used to carry one `.ipa` build (see commit "Documents that the build's release is temporary: the .ipa is published on MusicAdmin"). It pointed to `60eacdc351df9cb5376e0932381658ba1a7b34de`, an original commit of `main`.

## How to verify

A git commit hash is a cryptographic fingerprint of the commit's content and all of its history, so the "before" hash above can only match the original history.

```sh
git clone https://github.com/rieekan/MusicPlayerAppCrossPlatform.git && cd MusicPlayerAppCrossPlatform
git fetch origin 968fbf76211c79e617b1508610d84bdcbccd3d6c

# Final trees are identical: prints nothing (the second hash is the rewritten head, before this file was added)
git diff FETCH_HEAD 3e1628ef6c772451a8135705c074263c491e95e6

# Every line that differs in any commit, old vs new
paste -d' ' <(git rev-list --reverse --topo-order FETCH_HEAD^) \
            <(git rev-list --reverse --topo-order 3e1628ef6c772451a8135705c074263c491e95e6) |
while read o n; do git diff -U0 "$o" "$n" | grep -E '^[-+][^-+]'; done | sort -u
```

The last command prints only the before/after line in the table above.

If GitHub ever stops serving the original commits, an archive of the pre-rewrite history is kept by the owner:

- `MusicPlayerAppCrossPlatform-pre-rewrite.bundle`, SHA-256 `e22048b19c1ad9920df298b1f590ae7211aad9673808e20f4b64bd8a09890621`

Anyone given that file can check its SHA-256 against this line, then run `git fetch MusicPlayerAppCrossPlatform-pre-rewrite.bundle 'refs/pre-rewrite/*:refs/pre-rewrite/*'` and compare the hash to the table above.

## Going forward

History on this repository will not be rewritten again. Corrections are made with new commits.
