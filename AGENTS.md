# AlMithaq package cleanup preference

The user requires removing older APK, AAB, APKS and APK signature-sidecar artifacts after each new verified release. Keep only the newest deliverable. This applies to build output/intermediate copies and the chat's outputs/work folders as well. Preserve source code, signing keys, dependencies, and other projects. Do not remove the user's copies outside these project folders.

Use `C:\Users\ADMIN\Documents\Codex\2026-11-03\new-chat-2\work\clean-almithaq-packages.ps1 -KeepPath <absolute verified new package path>` after verifying a new release and before handing it to the user. The user already authorized this ongoing cleanup preference; no repeated confirmation is needed.


## Google Play release warning follow-up

- Before preparing the next store APK/AAB, read `docs/PLAY_STORE_RELEASE_CHECKS.md`. The user explicitly requested tracking the Play Console warnings for release 18 (1.1.14): DEX obfuscation 0% (deadline shown February 2027), edge-to-edge/insets compatibility, and deprecated status/navigation bar color APIs reported in Material Components. Investigate and record results before calling the release ready; do not claim a warning resolved without evidence.
