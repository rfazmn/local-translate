using System.Numerics.Tensors;

namespace LocalTranslate.Engines.Voices;

internal sealed class SpellingModel
{
    private const int PositionOffset = 2;
    private const int SpecialTokens = 4;
    private const float Epsilon = 1e-5f;

    private readonly SpellingConfig _config;
    private readonly Dictionary<string, float[]> _weights;
    private readonly Dictionary<char, int> _letters;

    public SpellingModel(string configPath, string weightsPath)
    {
        _config = SpellingConfig.Load(configPath);
        _weights = SafeTensors.Load(weightsPath);
        _letters = _config.Letters.Select((c, i) => (c, i)).Skip(SpecialTokens).ToDictionary(p => p.c, p => p.i);
    }

    public string Guess(string word)
    {
        var letters = word.Where(_letters.ContainsKey).Take(_config.MaxLength - 2).Select(c => _letters[c]).ToArray();
        if (letters.Length == 0)
        {
            return "";
        }

        var source = Encode([_config.StartToken, .. letters, _config.EndToken]);
        var tokens = new List<int> { _config.StartToken };
        while (tokens.Count < _config.MaxLength)
        {
            var next = Next(tokens, source);
            if (next == _config.EndToken)
            {
                break;
            }

            tokens.Add(next);
        }

        return string.Concat(tokens.Skip(1).Where(t => t >= SpecialTokens).Select(t => _config.Phonemes[t]));
    }

    private float[][] Encode(int[] tokens)
    {
        const string Layer = "model.encoder.layers.0.";
        var states = Embed(tokens, "model.encoder.");
        states = AddAndNormalize(states, Attend(states, states, Layer + "self_attn", isCausal: false), Layer + "self_attn_layer_norm");
        return AddAndNormalize(states, FeedForward(states, Layer), Layer + "final_layer_norm");
    }

    private int Next(List<int> tokens, float[][] source)
    {
        const string Layer = "model.decoder.layers.0.";
        var states = Embed([.. tokens], "model.decoder.");
        states = AddAndNormalize(states, Attend(states, states, Layer + "self_attn", isCausal: true), Layer + "self_attn_layer_norm");
        states = AddAndNormalize(states, Attend(states, source, Layer + "encoder_attn", isCausal: false), Layer + "encoder_attn_layer_norm");
        states = AddAndNormalize(states, FeedForward(states, Layer), Layer + "final_layer_norm");

        var scores = Multiply("model.shared.weight", states[^1]);
        TensorPrimitives.Add(scores, _weights["final_logits_bias"], scores);
        return TensorPrimitives.IndexOfMax(scores);
    }

    private float[][] Embed(int[] tokens, string part)
    {
        var size = _config.ModelSize;
        var positions = _weights[part + "embed_positions.weight"];
        var states = new float[tokens.Length][];
        for (var i = 0; i < tokens.Length; i++)
        {
            states[i] = new float[size];
            TensorPrimitives.Add(_weights["model.shared.weight"].AsSpan(tokens[i] * size, size), positions.AsSpan((i + PositionOffset) * size, size), states[i]);
            Normalize(states[i], part + "layernorm_embedding");
        }

        return states;
    }

    private float[][] Attend(float[][] states, float[][] source, string layer, bool isCausal)
    {
        var keys = Array.ConvertAll(source, s => Linear(layer + ".k_proj", s));
        var values = Array.ConvertAll(source, s => Linear(layer + ".v_proj", s));
        var scale = MathF.Sqrt(_config.ModelSize);
        return [.. states.Select((state, row) =>
        {
            var query = Linear(layer + ".q_proj", state);
            var scores = new float[isCausal ? row + 1 : source.Length];
            for (var i = 0; i < scores.Length; i++)
            {
                scores[i] = TensorPrimitives.Dot(query, keys[i]) / scale;
            }

            TensorPrimitives.SoftMax(scores, scores);
            var mixed = new float[_config.ModelSize];
            for (var i = 0; i < scores.Length; i++)
            {
                TensorPrimitives.MultiplyAdd(values[i], scores[i], mixed, mixed);
            }

            return Linear(layer + ".out_proj", mixed);
        })];
    }

    private float[][] FeedForward(float[][] states, string layer) => Array.ConvertAll(states, state =>
    {
        var hidden = Linear(layer + "fc1", state);
        for (var i = 0; i < hidden.Length; i++)
        {
            hidden[i] = Gelu(hidden[i]);
        }

        return Linear(layer + "fc2", hidden);
    });

    private float[][] AddAndNormalize(float[][] states, float[][] change, string layer)
    {
        for (var i = 0; i < states.Length; i++)
        {
            TensorPrimitives.Add(states[i], change[i], change[i]);
            Normalize(change[i], layer);
        }

        return change;
    }

    private void Normalize(float[] state, string layer)
    {
        var mean = TensorPrimitives.Sum(state) / state.Length;
        TensorPrimitives.Subtract(state, mean, state);
        var deviation = MathF.Sqrt(TensorPrimitives.SumOfSquares(state) / state.Length + Epsilon);
        TensorPrimitives.Divide(state, deviation, state);
        TensorPrimitives.MultiplyAdd(state, _weights[layer + ".weight"], _weights[layer + ".bias"], state);
    }

    private float[] Linear(string layer, float[] input)
    {
        var output = Multiply(layer + ".weight", input);
        TensorPrimitives.Add(output, _weights[layer + ".bias"], output);
        return output;
    }

    private float[] Multiply(string weight, float[] input)
    {
        var matrix = _weights[weight];
        var output = new float[matrix.Length / input.Length];
        for (var i = 0; i < output.Length; i++)
        {
            output[i] = TensorPrimitives.Dot(matrix.AsSpan(i * input.Length, input.Length), input);
        }

        return output;
    }

    private static float Gelu(float x)
    {
        var z = Math.Abs(x) / Math.Sqrt(2);
        var t = 1 / (1 + 0.3275911 * z);
        var error = 1 - ((((1.061405429 * t - 1.453152027) * t + 1.421413741) * t - 0.284496736) * t + 0.254829592) * t * Math.Exp(-z * z);
        return (float)(0.5 * x * (1 + Math.Sign(x) * error));
    }
}
