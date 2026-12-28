# Models

A model translates in one direction, for example Turkish → English. You download only the ones you need, on the **Models** page.

- There is one model for each direction between English and the other 15 languages. All are from the [OPUS-MT](https://github.com/Helsinki-NLP/Opus-MT) project of the University of Helsinki.
- A download has 106 to 133 MB. English → Turkish is larger (535 MB).
- Two languages without English, such as German → Turkish, are translated through English and need two models for each direction.
- Every downloaded file is checked against a hash that is part of the app.
- The models translate sentence by sentence. Slang, single words and technical names are the hardest for them.

## Voices

The app reads text aloud with voices that you download, also on the **Models** page. A voice is in the card of each model that translates into its language, so Turkish → English has the English voice.

- There are voices for Dutch, English, Finnish, French, German, Italian, Portuguese (Brazilian), Spanish, Swedish and Turkish. All are from [Kitten TTS 2 Mini](https://huggingface.co/KittenML/kitten-tts-2-mini) by KittenML.
- A download has 84 to 95 MB. Most of it is the same for every language, so each further voice downloads only 1 to 12 MB.
- The popup reads the translation. The Translate page can read both sides, and Win+Alt+V reads the selected text.
- The app decides with its own rules how words are pronounced. Names, foreign words and the stress of long words are sometimes wrong.

## Your own models

**Add from Hugging Face** and **Add from disk** on the Models page add other models. The app reads the languages from the files, translates a test sentence and lets you check the result before you add it.

- From Hugging Face you need a name such as `Xenova/opus-mt-en-sv`, or a link.
- From disk you need a folder with `config.json`, `source.spm`, `vocab.json`, preferably `target.spm`, and the encoder and the merged decoder as 8-bit ONNX files, for example `encoder_model_quantized.onnx` and `decoder_model_merged_quantized.onnx`.
- Only Marian models work, such as OPUS-MT, and only for the languages that the app knows.
- If there are several models for the same languages, the one that was added last is used. **Use this model** chooses another one.
- Check the license of a model that you add. The app shows what the model says about it.
