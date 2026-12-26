# Localization

Languages: uk, en, ru, pl, de, fr, it, es. Files: `src/LankciTweaks.Core/Localization/<code>.json`,
embedded at build time.

- XAML: `{v:T key}`. Code: `Loc.T("key", args)`.
- A missing text falls back to English, then to the key.
- "Automatic" follows the Windows display language and falls back to English.
- A change applies immediately: pages are rebuilt. An unsaved draft on a page is discarded.
- The local log stays in English. Names such as Windows, Alt, Ctrl and registry paths are not translated.

## Add a language
1. Copy `en.json` to `<code>.json` and translate, keeping `{0}` placeholders.
2. Add the code and native name to `Loc.Languages`.
3. Run the tests: they check that all keys and placeholders are present.

The translations were written by an AI and have not been reviewed by native speakers.
