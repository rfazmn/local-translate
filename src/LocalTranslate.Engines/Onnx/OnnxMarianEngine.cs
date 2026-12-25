using LocalTranslate.Core.Translation;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace LocalTranslate.Engines.Onnx;

public sealed class OnnxMarianEngine : ITranslationEngine
{
    public const int DefaultBeamWidth = 2;
    private const int CacheParts = 4;

    private readonly MarianConfig _config;
    private readonly MarianTokenizer _tokenizer;
    private readonly InferenceSession _encoder;
    private readonly InferenceSession _decoder;
    private readonly OutputTable _table;
    private readonly OutputLayer _outputLayer;
    private float[] _logits;
    private readonly int _endIndex;
    private readonly int _padIndex;
    private readonly RunOptions _runOptions = OnnxSessions.CreateRunOptions();
    private readonly int _beamWidth;
    private readonly int[] _prefix;

    private readonly string[] _decoderInputs;
    private readonly string[] _firstStepOutputs;
    private readonly string[] _nextStepOutputs;

    public OnnxMarianEngine(string directory, string? targetMarker = null, int beamWidth = DefaultBeamWidth)
    {
        _beamWidth = beamWidth;
        _config = MarianConfig.Load(Path.Combine(directory, MarianFiles.Config));
        _tokenizer = MarianTokenizer.Load(Path.Combine(directory, MarianFiles.SourcePieces), Path.Combine(directory, MarianFiles.Vocabulary));
        _prefix = targetMarker is null ? [] : [_tokenizer.GetId(targetMarker)];

        var model = OptimizedModel.GetOrCreate(directory);
        _table = new OutputTable(model.OutputTablePath);
        try
        {
            _encoder = OnnxSessions.Open(model.EncoderPath);
            _decoder = OnnxSessions.Open(model.DecoderPath);
        }
        catch
        {
            _encoder?.Dispose();
            _table.Dispose();
            throw;
        }

        _outputLayer = new OutputLayer(_table, OnnxSessions.Threads);
        _logits = new float[beamWidth * _table.Tokens.Length];
        _endIndex = Array.IndexOf(_table.Tokens, _config.EndToken);
        _padIndex = Array.IndexOf(_table.Tokens, _config.PadToken);

        string[] parts = ["decoder.key", "decoder.value", "encoder.key", "encoder.value"];
        var layers = Enumerable.Range(0, _config.DecoderLayers).ToArray();
        _decoderInputs = ["encoder_attention_mask", "input_ids", "encoder_hidden_states", "use_cache_branch",
            .. layers.SelectMany(l => parts.Select(p => $"past_key_values.{l}.{p}"))];
        _firstStepOutputs = ["logits", .. layers.SelectMany(l => parts.Select(p => $"present.{l}.{p}"))];
        _nextStepOutputs = ["logits", .. layers.SelectMany(l => parts.Take(2).Select(p => $"present.{l}.{p}"))];
    }

    public Task<string> TranslateAsync(string sentence, CancellationToken cancellationToken) =>
        Task.Run(() => Translate(sentence, cancellationToken), cancellationToken);

    public Task<IReadOnlyList<RankedText>> GetAlternativesAsync(string text, int count, CancellationToken cancellationToken) =>
        Task.Run(() => GetAlternatives(text, count, cancellationToken), cancellationToken);

    private IReadOnlyList<RankedText> GetAlternatives(string text, int count, CancellationToken cancellationToken)
    {
        var source = _tokenizer.Encode(text).Take(_config.MaxLength - 1 - _prefix.Length);
        var search = Search([.. _prefix, .. source, _config.EndToken], count, cancellationToken);
        return [.. search.All().Select(f => new RankedText(_tokenizer.Decode(Tokens(f.Tokens)), MathF.Exp(f.Score)))];
    }

    private string Translate(string sentence, CancellationToken cancellationToken)
    {
        var outputs = new List<string>();
        foreach (var chunk in _tokenizer.Encode(sentence).Chunk(_config.MaxLength - 1 - _prefix.Length))
        {
            outputs.Add(_tokenizer.Decode(Tokens(Search([.. _prefix, .. chunk, _config.EndToken], _beamWidth, cancellationToken).Best())));
        }

        return string.Join(' ', outputs);
    }

    private BeamSearch Search(int[] source, int width, CancellationToken cancellationToken)
    {
        if (_logits.Length < width * _table.Tokens.Length)
        {
            _logits = new float[width * _table.Tokens.Length];
        }

        var search = new BeamSearch(width, _endIndex, _padIndex);
        var maxSteps = Math.Min(_config.MaxLength, source.Length * 3 + 20);
        var past = new OrtValue?[_config.DecoderLayers * CacheParts];
        var mask = Tensor(Filled(source.Length, 1L), 1, source.Length);
        var hidden = Encode(source, mask);

        try
        {
            for (var i = 0; i < past.Length; i++)
            {
                past[i] = Empty();
            }

            using (var outputs = RunDecoder(mask, [_config.StartToken], hidden, past, useCache: false, _firstStepOutputs))
            {
                Advance(search, outputs[0], 1);
                for (var i = 0; i < past.Length && !search.IsDone; i++)
                {
                    Replace(ref past[i], SelectRows(outputs[i + 1], search.ParentRows));
                }
            }

            var rows = 1;
            for (var step = 1; step < maxSteps && !search.IsDone; step++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (search.ParentRows.Length != rows)
                {
                    rows = search.ParentRows.Length;
                    ResizeSource(rows, source.Length, ref mask, ref hidden, past);
                }

                using var outputs = RunDecoder(mask, Tokens(search.LastTokens), hidden, past, useCache: true, _nextStepOutputs);
                Advance(search, outputs[0], rows);
                for (var layer = 0; layer < _config.DecoderLayers && !search.IsDone; layer++)
                {
                    Replace(ref past[layer * CacheParts], SelectRows(outputs[1 + layer * 2], search.ParentRows));
                    Replace(ref past[layer * CacheParts + 1], SelectRows(outputs[2 + layer * 2], search.ParentRows));
                }
            }

            return search;
        }
        finally
        {
            hidden.Dispose();
            mask.Dispose();
            foreach (var value in past)
            {
                value?.Dispose();
            }
        }
    }

    private void Advance(BeamSearch search, OrtValue states, int rows)
    {
        _outputLayer.Compute(states.GetTensorDataAsSpan<float>(), rows, _logits);
        search.Advance(_logits, _outputLayer.VocabularySize);
    }

    private int[] Tokens(int[] indexes) => Array.ConvertAll(indexes, i => _table.Tokens[i]);

    private void ResizeSource(int rows, int length, ref OrtValue mask, ref OrtValue hidden, OrtValue?[] past)
    {
        var first = new int[rows];
        Replace(ref mask!, Tensor(Filled(rows * length, 1L), rows, length));
        Replace(ref hidden!, SelectRows(hidden, first));
        for (var layer = 0; layer < _config.DecoderLayers; layer++)
        {
            for (var part = 2; part < CacheParts; part++)
            {
                ref var slot = ref past[layer * CacheParts + part];
                Replace(ref slot, SelectRows(slot!, first));
            }
        }
    }

    private OrtValue Encode(int[] source, OrtValue mask)
    {
        using var ids = Tensor(Array.ConvertAll(source, id => (long)id), 1, source.Length);
        using var outputs = _encoder.Run(_runOptions, ["input_ids", "attention_mask"], [ids, mask], ["last_hidden_state"]);
        return SelectRows(outputs[0], [0]);
    }

    private IDisposableReadOnlyCollection<OrtValue> RunDecoder(
        OrtValue mask, int[] tokens, OrtValue hidden, OrtValue?[] past, bool useCache, string[] outputNames)
    {
        using var ids = Tensor(Array.ConvertAll(tokens, id => (long)id), tokens.Length, 1);
        using var cacheFlag = OrtValue.CreateTensorValueFromMemory([useCache], [1]);
        return _decoder.Run(_runOptions, _decoderInputs, [mask, ids, hidden, cacheFlag, .. past.Select(p => p!)], outputNames);
    }

    private static OrtValue SelectRows(OrtValue source, int[] rows)
    {
        var shape = source.GetTensorTypeAndShape().Shape;
        var data = source.GetTensorDataAsSpan<float>();
        var rowLength = (int)(data.Length / shape[0]);
        shape[0] = rows.Length;

        var result = OrtValue.CreateAllocatedTensorValue(OrtAllocator.DefaultInstance, TensorElementType.Float, shape);
        var target = result.GetTensorMutableDataAsSpan<float>();
        for (var i = 0; i < rows.Length; i++)
        {
            data.Slice(rows[i] * rowLength, rowLength).CopyTo(target[(i * rowLength)..]);
        }

        return result;
    }

    private OrtValue Empty() => OrtValue.CreateAllocatedTensorValue(
        OrtAllocator.DefaultInstance, TensorElementType.Float, [1, _config.DecoderHeads, 0, _config.HeadSize]);

    private static OrtValue Tensor(long[] values, params long[] shape) => OrtValue.CreateTensorValueFromMemory(values, shape);

    private static long[] Filled(int length, long value)
    {
        var values = new long[length];
        Array.Fill(values, value);
        return values;
    }

    private static void Replace(ref OrtValue? slot, OrtValue value)
    {
        slot?.Dispose();
        slot = value;
    }

    public void Dispose()
    {
        _decoder.Dispose();
        _encoder.Dispose();
        _table.Dispose();
        _runOptions.Dispose();
    }
}
