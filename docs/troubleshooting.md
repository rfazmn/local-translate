# Troubleshooting

The log is in `%LOCALAPPDATA%\LocalTranslate\Logs\app.log`. Each hotkey press adds a line such as `Selection in chrome: Success via UiAutomation, 72 characters`. It never contains your text.

## Windows Search does not find the app

The setup file adds "Local Translate" to the Start menu, where Windows Search and launchers such as Flow Launcher look for apps. It can take a moment to appear after the installation. If you built the app yourself and only start it from its folder, it is not in the Start menu. Use the setup file in `artifacts` instead.

## The hotkey does nothing

- Check that the tray icon is there. Its tooltip shows the active hotkey for the popup, or says that none is active. All hotkeys are on the Shortcuts page, with a note if one is in use by another program.
- Another app may own the combination. Choose a different one on the Shortcuts page.
- Both Alt keys work in combinations with Win. In others, the right Alt key counts as Ctrl+Alt on many keyboards, so use the left one.
- No new line in the log means the key press did not reach the app.

## The right-click button does not appear

- Check that it is turned on in Settings under "Right-click". It is on by default.
- In VS Code, and on web pages that draw their own menu, use the hotkey once. The button then appears until that program is restarted. Some pages never get it.
- It does not appear in terminals, in password fields, in apps running as administrator, or when the menu is opened with the keyboard.

## My selection did not translate

The popup says why:

- **"No selected text found":** the app did not share its selection and Ctrl+C copied nothing. Check that Ctrl+C works there. If "Use the clipboard" is off in Settings, turn it on.
- **"This app runs as administrator":** Windows blocks access from normal apps. Copy the text and paste it into the Local Translate window.
- **"This could be a terminal":** Local Translate does not send Ctrl+C to terminals, because it would stop the running program. The same message appears in JetBrains IDEs, which do not tell what has focus. Copy the text yourself.
- **"The clipboard is busy or holds data that could not be restored":** copy some plain text and try again.
- **"The hotkey was held down too long":** press it briefly.

## My text was not replaced

The popup says why and still shows the translation, so you can copy it:

- **"The selection has changed":** you clicked or typed while the text was being translated. Select it and try again.
- **"This text cannot be replaced here":** the text is read-only, is in a terminal, or the app did not accept the paste.
- **"The clipboard is busy or holds data that could not be restored":** copy some plain text and try again.

If the result is wrong, press Ctrl+Z in the app, or select the translation and press the hotkey again: the exact original comes back. Emoji inside a sentence move to its end, and formatting such as bold is lost. If the hotkey does nothing, see [above](#the-hotkey-does-nothing).

## Letters are missing at the start of a text from a PDF

Edge and Chrome can report other text than the marked one. Since version 0.1.1, PDFs are read by copying instead. Keep "Use the clipboard" on in Settings. PDFs that do not allow copying can be read from the screen with Win+Alt+S.

## The text is an image

Text in pictures, videos and scanned PDFs cannot be selected. Press Win+Alt+S and draw a box around it instead.

## The wrong direction was used

Press the two arrows next to the languages in the popup ("Swap languages"). Very short texts give little to detect.

On the Translate page, check the language on the left. If it is not "Detect language", every text is treated as that language, and other languages give nonsense.

## A model is missing for my languages

The message names the models that are needed. "Get the model" opens the Models page with exactly those at the top. For two languages other than English, each direction needs two models, because the app translates through English.

If your language is not in the list, see [adding a language](development.md#adding-a-language).

## My own model cannot be added

The Models page says why:

- **"The app cannot run this format":** the folder has PyTorch or other files. Look for the same model in ONNX format, for example by Xenova or onnx-community on huggingface.co.
- **"huggingface.co has no public model named …":** check the spelling, or paste the link from your browser.
- **"The 8-bit files the app needs are missing" or "There is no model here":** download `encoder_model_quantized.onnx` and `decoder_model_merged_quantized.onnx` too, and choose the folder that has `config.json`, not the `onnx` folder inside it.
- **"These files of the model are missing":** download the named files into the same folder.
- **"This is a model of the type …":** only Marian models work, such as OPUS-MT.
- **"This model is for …, which the app does not support yet":** see [adding a language](development.md#adding-a-language).
- **"The app cannot run this model":** the files look right but the test failed. The log has the reason. A damaged download is the most likely one.

If the test shows a strange translation, check the two languages in the form. More in [models.md](models.md#your-own-models).

## Text on the screen is not read, or read wrongly

- **"To read … well, add …":** Windows has no text recognition for this language yet. Open the language settings of Windows (there is a button on the Settings page), add the language and keep "Optical character recognition" or "Basic typing" selected.
- **"No text found":** draw the box a little larger than the text, but without other things in it.
- **The picture is black, or nothing appears over a game:** switch the game to borderless or windowed mode. Protected videos cannot be captured.

## There is no Listen button

The button with the loudspeaker needs a voice for the language of the text it would read. In the popup that is the language you translate into. Download the voice on the Models page: it is in the card of the model that translates into that language.

There is no voice for Czech, Danish, Hungarian, Indonesian, Russian and Ukrainian. Since version 0.2.0 the voices of Windows are not used.

## The first translation is slow

The model is loaded on first use, which takes about half a second. The very first translation after a download or an app update takes about a second more, because faster versions of the model files are created. The model is unloaded after 2 minutes without use. Raise that time in Settings, or set it to 0 to keep it loaded.

## Several tray icons, then only one

Only one copy of the app can run. The other icons are left over from copies that crashed or were ended in Task Manager and could not remove their icon. Windows removes such icons when the mouse moves over them. "Quit" in the tray menu always removes the icon.

## A download fails

- Press "Resume". It continues where it stopped.
- "Does not match its checksum" means the file was damaged on the way. It was deleted; download again.
- The app needs access to huggingface.co. Some company networks block it.

## A translation is poor

The models translate sentence by sentence, without knowing the text around it. Slang, single words and technical names suffer most. Characters from other scripts are lost. Laughter, smileys and emoji are kept, but emoji inside a sentence move to its end.
