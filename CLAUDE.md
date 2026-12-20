# Instructions for AI assistants

- Before adding, changing or deleting any text the app shows, read `MIC_Source/miCompressor/lang/practice.md`.
- After adding or changing translations, run the text check for that language (`lang-check.ps1`, in the `run-mass-image-compressor` skill) and fix every text it reports.
- Prefer simple, predictable code to clever behavior. Guard against what can really happen, but don't add checks for states the UI or input rules already prevent: before adding a guard, name the path that reaches it.
- Use US English in code, comments and the UI ("color", not "colour").
- Before changing code, read the "Native AOT" section of `MIC_Source/miCompressor/README.md`: some code patterns build in Debug but break the release build.
- Check UI changes on the native AOT publish, not only a Debug or Release build: `{Binding}` and WinUI casts can fail only there. The `run-mass-image-compressor` skill shows how to publish and run it.
- Before calling a bug old, check it against the latest release tag (`git tag --sort=-creatordate`; `git archive <tag>` builds with the current SDK). A bug is old only if that release has it too.
- To change the version or make a release, follow `MIC_Source/miCompressorSetup/README.md`.
- For Store screenshots and the trailer, follow `screenshots/guide/README.md`.
- Known bugs are listed in `BACKLOG.md`. Check it before reporting a bug as new.
