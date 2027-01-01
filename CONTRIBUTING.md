# Contributing

Pull requests and bug reports are welcome.

Luna Player is under active pre-1.0 development and changes frequently. For anything beyond a small
fix, open an issue first to discuss the approach before writing code.

## Requirements

- .NET 11 SDK
- Visual Studio 2022 Build Tools or later, with the MSVC v143 x64 build tools
- Python 3, with the documentation packages in `docs/requirements.txt`
- GNU gettext tools
- 7-Zip, for extracting the pinned mpv and FFmpeg release archives
- CMake, only if you modify the native windowing wrapper

## Building

```
git clone --recurse-submodules https://github.com/diamondStar35/luna_player
cd luna_player
python -m pip install --requirement docs/requirements.txt
python scripts/download-media-components.py
dotnet build src/LunaPlayer.csproj
```

The build output is written to `src/bin/<Configuration>/net11.0-windows10.0.19041.0/win-x64/`.

The release tag is pinned directly in `scripts/download-media-components.py`.
The script extracts the complete shared mpv package into `third-party`, including
FFmpeg and the `include` folder, and renames `libmpv-2.dll` to `mpv.dll`.

If the repository was cloned without submodules, run:

```
git submodule update --init --recursive
```

Enable the repository's version-consistency check once per clone:

```
git config core.hooksPath .githooks
```

The pre-commit hook blocks a release version that differs between `info.json` and the project. The
release workflow runs the same check; the build derives the numeric Windows manifest version from it.

### Known build issue

If the build fails at the native link step with `MSB3073` and a message about `vswhere.exe`, add the
Visual Studio Installer directory to `PATH`:

```
C:\Program Files (x86)\Microsoft Visual Studio\Installer
```

The error text names the linker rather than the actual cause. Only the ahead-of-time compilation step
is affected; the managed build succeeds without this.

### Rebuilding the native wrapper

Required only when changing files under `third-party/WxSharp/src/WxSharp.Native`. From an x64 Native
Tools Command Prompt:

```
cd third-party/WxSharp
powershell -ExecutionPolicy Bypass -File scripts/build-wrapper-windows.ps1 -Configuration Release
```

Copy the resulting `wx.dll` from `third-party/WxSharp/build/stage/win-x64/native/` to `third-party/`.

## Documentation

User-guide sources are Markdown files named `docs/<language-code>/user-guide.md`. The language-code
directory uses the same code as the corresponding application translation, such as `en` or `ar`.
Generated HTML is build output and must not be committed.

After changing a guide or adding one for another language, render every guide locally:

```powershell
python docs/render_docs.py
```

Open the generated `docs/<language-code>/user-guide.html` and check its headings, lists, tables,
links, code blocks and language. Then build Luna and confirm that the HTML appears under
`src/bin/<Configuration>/net11.0-windows10.0.19041.0/win-x64/docs/<language-code>/`, while the
Markdown source does not. If the Help integration changed, run Luna in that language and verify
that <kbd>F1</kbd> opens the corresponding guide, falling back to English when necessary.

The normal build runs the same renderer, so Python and the packages from `docs/requirements.txt`
must be installed even when documentation is not the focus of the change.

## Testing changes

Every pull request must pass the full automated test suite before it is submitted or merged.
When introducing a new feature, add automated tests for its behavior, including relevant error
cases. Update existing tests when intended behavior changes, and add regression coverage for
bug fixes where practical. Organize tests under `tests/` by feature folder and namespace.

Run the tests using the commands in [README.md](README.md#running-tests). Include the native
playback checks when changing playback or native integration.

Also test your changes manually before submitting:

- Run the application and exercise the affected functionality, including error cases: no file loaded,
  a missing or deleted file, an empty input field, an empty playlist.
- Test with a screen reader. NVDA is free and is what most users run. Confirm that new or modified
  controls are reachable and announced correctly.
- For settings changes, confirm the value persists: change it, confirm with OK, restart the
  application, and check that it was restored.
- Verify the build is clean. Warnings are treated as errors, and the AOT and trimming analyzers are
  enabled. If a suppression is unavoidable, explain why in the pull request.

State in the pull request what you tested and what you were unable to test.

## Code standards

- Follow the conventions of the surrounding code: naming, formatting, and file organisation.
- Preserve useful existing comments and keep them accurate when changing the code they describe.
  Write clear comments for platform behaviour, ordering requirements and non-obvious constraints.
  Comments should explain why the code is written that way, not merely restate what it does.
- Do not prefix file or type names with context already supplied by their folder and namespace. For
  example, prefer `DownloadQueue` inside `YouTube.Download` to `YouTubeDownloadQueue`.
- User-facing strings are part of the interface. Match the style of existing messages, and provide
  both a full and a short form where the surrounding code does.
- Handle errors or report them. An empty catch block requires a comment explaining why.
- Keep pull requests focused. Submit unrelated cleanups separately.

## Accessibility

Changes to the user interface should meet the following:

- All controls reachable by keyboard, in a logical tab order
- All controls labelled so a screen reader can announce them
- Actions that change state produce a spoken announcement
- No information conveyed by colour, position or icon alone
- New settings include context help text, so <kbd>F1</kbd> describes them

## Translations

Every string the user can read or hear must be wrapped in `Tr(...)` or the matching translation
helper already used by the surrounding code, such as `TrFormat(...)`. Every call carries a
`// Translators:` comment on the line above it saying what the string is and where it appears.
That comment is the only context a translator gets, so write it for someone who cannot see the
code: name the kind of control, the page it sits on, and explain any word that must be left
alone. Where a message contains a value, use a named placeholder and say what it holds:

```csharp
// Translators: Asks the user which file in the playlist to move to. {count} is how many files are loaded.
TrFormat("Enter file number (1-{count})", _player.Count)
```

Names bind values to placeholders, not positions, so a translation is free to reorder them. Two
`Tr` calls on one line share a single comment, so give each string its own line.

After changing a string or its translator comment, rebuild the English source template:

```powershell
./scripts/update-pot.ps1
```

This needs the GNU gettext tools on `PATH`. By default it rewrites only
`locale/LunaPlayer.pot`; it does not change any language catalogue.

For application changes, include only the English template updates in the pull request. Leave
language catalogue updates to the translators of those languages. Only include changes to a
language's `.po` file when you contribute to that language as a translator. Do not add translations
or merge template changes into catalogues for other languages.

When contributing a translation, use `./scripts/update-pot.ps1 -Language <code>` to merge the
template into that language's `locale/<language>/LC_MESSAGES/LunaPlayer.po`, creating the catalogue
if needed. This option updates only the selected language and should only be used by its translators.

Normal builds run `scripts/compile-translations.ps1` to compile every catalogue and fail if a
translation changes the named placeholders in its source message. The build copies the resulting
`.mo` files into the matching locale directories in the application output. Run that script directly
when you only want to compile translations. Never commit compiled binary translation files such as
`.mo` files; they are generated build output.

## Pull request requirements

Before submitting a new pull request:

- Follow the code, comment, naming, accessibility and translation rules in this guide.
- Add automated tests for new features and confirm that the full test suite passes.
- Keep comments clear and update nearby comments when their assumptions or behaviour change.
- Do not commit generated files, build output or compiled translation files.
- Avoid committing binary files directly. If a binary change is necessary and cannot be generated
  during the build, explain why the binary belongs in the repository and how it was produced in the
  pull request description.
- Confirm that every new user-visible or spoken string uses `Tr(...)`, `TrFormat(...)` or the
  equivalent translation helper used by the surrounding code.
- Describe what changed, why it changed, how it was tested, and any limitations or work that could
  not be tested.

## Submodules

The windowing layer is a Git submodule with its own repository and contribution guidelines. Submit
changes to it there, then update this repository to reference the new commit. Do not commit build
output.

## Commits and pull requests

Prefer the existing commit style: a type prefix followed by a colon and a short summary, such as
`feat:`, `fix:`, `docs:`, `chore:`, `refactor:`, `test:`, `build:`, or `ci:`. When a longer description is
needed, leave a blank line after the summary and explain the reason for the change or any important
details:

```text
fix: preserve the selected Spotify track during transitions

Synchronize native track advancement before calculating a navigation target.
```

In the pull request description, satisfy all requirements above.

## Bug reports

Include:

- Windows version
- Screen reader and version
- Steps to reproduce
- Expected and actual behaviour
- The file format involved, if a specific file triggers the issue

## License

Contributions to Luna Player's original source code are licensed under the
[GNU General Public License, version 3 or any later version](LICENSE) (`GPL-3.0-or-later`).
Changes to a separately licensed file remain under that file's terms; in particular,
contributions to `src/Mpv.cs` are licensed under LGPL-2.1-or-later.
