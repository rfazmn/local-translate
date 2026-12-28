# Development

## Build, run and test

You need Windows and the .NET 10 SDK or later.

```
dotnet build LocalTranslate.slnx
dotnet run --project src/LocalTranslate.App
dotnet test --solution LocalTranslate.slnx
```

Tests that need a real model or voice are skipped if it is not installed. Shortcuts, reading the selection and the windows have no automated tests, because they need a real desktop. Try them by hand after changes.

Only one copy of the app runs for each data folder. Set the environment variable `LOCALTRANSLATE_HOME` to another folder to keep test settings and models away from your own.

This creates the app and its setup file in `artifacts`. The version comes from `Directory.Build.props`.

```
powershell -ExecutionPolicy Bypass -File build/publish.ps1
```

- `build/installer.iss` describes the setup file. [Inno Setup](https://jrsoftware.org/isinfo.php), which makes it, is downloaded as a NuGet package (`build/Installer.csproj`), so you do not need to install it.
- The app is installed for the current user only, so Windows does not ask for an administrator. A running copy is closed before an update.
- Uninstalling asks whether the models, voices and settings should be deleted too.
- Never change `AppId`. Windows would treat the next version as another app.

## Projects

- `src/LocalTranslate.App`: the windows, made with Avalonia. `AppServices.cs` creates all services. Colors, icons and styles are in `Styles`.
- `src/LocalTranslate.Core`: rules and interfaces, such as splitting text into sentences and detecting its language. It depends on no user interface, engine or operating system.
- `src/LocalTranslate.Engines`: runs the models and voices with ONNX Runtime. `Voices` also has the rules for pronunciation.
- `src/LocalTranslate.Infrastructure`: downloads, installed models, settings, history and log.
- `src/LocalTranslate.Platform.Windows`: shortcuts, selected text, clipboard, pictures of the screen and playing sound.
- `tests/LocalTranslate.Tests`: the tests.
- `catalog/models.json`: the models and voices that can be downloaded.

After a shortcut is pressed, `SelectionTranslator` gets the text from `WindowsSelectionReader`, `TranslationService` translates it, and `PopupWindow` shows the result.

To read a text aloud, `VoiceSpeaker` splits it into sentences. `SpokenText` writes out numbers, dates and units, a pronouncer turns the words into phonemes, `KittenVoiceEngine` makes the sound and `WindowsSoundPlayer` plays it.

## Texts of the app

English is written directly in the code. `src/LocalTranslate.Core/Localization/tr.json` has the Turkish text for each English one.

- In code use `Texts.Get("…")`, in windows use `{v:Text '…'}`.
- To show the app in another language, copy `tr.json`, translate the right side, and add the language to `Texts.Languages`.
- A test fails if a translation is missing or no longer used.

## Adding a language

1. Find a Marian (OPUS-MT) model to and from English in 8-bit ONNX format, and add both to `catalog/models.json` with their exact revision, file sizes and SHA-256 hashes. The license must allow any use: Apache-2.0, MIT or CC-BY-4.0.
2. Add the language to `Language.All`, and a profile with its typical letters, words and endings to `LanguageProfiles.cs`.
3. If it has its own abbreviations, add them in `TextSegmenter`.
4. Add test sentences to `LanguageDetectorTests` and `TextSegmenterTests`.
5. Add the authors of the models to `licenses/THIRD_PARTY_NOTICES.md`.

## Adding a voice

1. Write a pronouncer for the language, usually a `RulePronouncer` with a `SpeechProfile` and `NumberWords`, and add it to `KittenVoiceEngine.CreatePronouncer`. The phonemes must be in the `vocab.json` of the voice; others are left out.
2. Add an entry under `voices` in `catalog/models.json`. Source and target language are both the language of the voice. Copy the revision and the hashes of the shared files from another entry, so that they are not downloaded twice.
3. Add examples to `SpokenTextTests`, and let someone who speaks the language listen.

## Code rules

- `.editorconfig` has the code style. The build checks it, and warnings are errors. `dotnet format LocalTranslate.slnx` fixes most of them.
- Never log the text of the user or put it into an error message.
- Never send Ctrl+C to a window that could be a terminal, because that stops the running program.
