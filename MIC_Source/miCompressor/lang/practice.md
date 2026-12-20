# Texts the app shows: how to add and change them

Every text the app shows comes from `meta.csv` in this folder. Never write user-facing text directly in XAML or C#.

To add or change a text:

1. Add a row to `meta.csv`, next to the texts of the same screen: `Key`, `English`, `Notes`.
   - `Key`: a name in PascalCase, letters and digits only, such as `CompressAll`. Never reuse or rename a key: translations are matched by it.
   - `English`: the text. Use `{0}`, `{1}` for values put in by code, never text joined in code, so that each language can order the words its own way.
   - `Notes`: for translators who can't see the app. Say where the text appears (screen and control, such as "Settings panel on the right. Check box."), what it means if that isn't obvious, and what to keep: what each `{0}` stands for, spaces at the start or end, line breaks, names that stay in English, and "Keep it short" for buttons and narrow places.
   - The same English with two meanings gets two keys, such as `FormatKeepSame` and `ResizeKeepSame`.
2. Build. `build-texts.ps1` adds the text to `core/texts/Texts.cs` and, with an empty translation, to every language's file. Never edit `Texts.cs` by hand, and in a language's file change only `Translation` and `Verified by human`: the build writes the rest.
3. Use it as `{x:Bind core:Texts.Key}` in XAML, or `Texts.Key` in C# (`string.Format(Texts.Key, value)` for one with `{0}`).
4. Changing the English of an existing text: if the meaning changes, add a new key and delete the old one, so that translations of the old meaning aren't kept.
5. Deleting a text: delete its row in `meta.csv`. The build removes it from every language's file.

A longer text, or a new translation, can stop fitting where it's shown. Check with `lang-check.ps1` in the `run-mass-image-compressor` skill, for English and each translated language.

A text without a translation is shown in English. Don't write translations unless asked to. A translation you write or change gets `no` in `Verified by human`; only a person sets `yes`.

Commit `meta.csv`, the language files and `Texts.cs` together.
