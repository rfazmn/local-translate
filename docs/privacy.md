# Privacy

- Text is translated on your computer and is never sent anywhere.
- The app uses the internet only when you download a model or a voice, or look a model up by its name. That contacts huggingface.co, which sees your IP address as with any download. The app does not look for updates.
- Selected text is read only when you press a shortcut, click the right-click button or click "Replace". For the right-click button, which is on by default, the app also checks for a selection each time a right-click menu opens. It asks for one character, which is not kept. You can turn the button off in Settings.
- Some apps do not share their selection with other programs, and Edge and Chrome can report the wrong text for a PDF. The app then sends Ctrl+C and restores the clipboard afterwards. It never does this in a terminal. You can turn it off in Settings.
- Text in another app is changed only when you press the shortcut for replacing or click "Replace".
- A picture of the screen is taken only when you choose to translate an area of it. It stays in memory and is dropped as soon as the text has been read.
- Text is read aloud on your computer, with a voice that you downloaded.
- Password fields are not read.
- The history is off until you turn it on. It is then saved in `Config\history.json` on your computer, readable by anyone who can open your files. "Delete all" removes the file.
- Your entries on the "My words" page are saved in `Config\words.json` on your computer.
- The log has times, app names such as `chrome`, text lengths and errors. It never has the text itself.
- ONNX Runtime, the library that runs the models and voices, can report usage to Microsoft. The app turns this off before the library is first used.

Everything the app saves is in `%LOCALAPPDATA%\LocalTranslate`.
