# Credential scan scope

Read-only, pattern-based scan completed on 2026-12-14. It checked:

- All tracked and non-ignored untracked working files, including dotfiles.
- All local Git blob, commit and tag objects, including unreachable history.
- Ignored non-generated source/configuration files, Git configuration, the supplied website ZIP, and the final Windows build output.
- Common OpenAI/OpenRouter, GitHub, AWS, Google and Slack key formats; bearer tokens, JWTs, private-key blocks, URL-embedded passwords and credential-like literal assignments.

**Result: no findings.** The scanner emitted only the location, category and match length if a pattern matched; it did not print credential values. Generated Unity caches and the large ignored recording/build tree were excluded from repository/history scope, then the final Windows player was scanned separately. This is a pattern-based check, not a mathematical guarantee that every possible secret format is detectable.

