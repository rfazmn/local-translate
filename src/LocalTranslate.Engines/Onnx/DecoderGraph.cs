namespace LocalTranslate.Engines.Onnx;

internal sealed class DecoderGraph
{
    private const int GraphField = 7;
    private const int NodeField = 1;
    private const int InitializerField = 5;
    private const int OutputField = 12;
    private const int NodeInputField = 1;
    private const int NodeOutputField = 2;
    private const int NodeTypeField = 4;
    private const int NodeAttributeField = 5;
    private const int AttributeGraphField = 6;
    private const int TensorNameField = 8;
    private const int ValueNameField = 1;
    private const int ValueTypeField = 2;
    private const int TensorTypeField = 1;
    private const int ElementTypeField = 1;

    private readonly ProtoMessage _model;
    private readonly ProtoMessage _graph;
    private readonly Dictionary<string, OnnxTensor> _tensors = [];

    public DecoderGraph(ReadOnlyMemory<byte> file)
    {
        _model = ProtoMessage.Parse(file);
        _graph = _model.Message(GraphField) ?? throw new InvalidDataException("The model file has no graph.");
        foreach (var tensor in Graphs(_graph).SelectMany(g => g.Messages(InitializerField)))
        {
            _tensors.TryAdd(tensor.Text(TensorNameField), new OnnxTensor(tensor));
        }
    }

    public OutputWeights CutOutputLayer()
    {
        var bias = "";
        var table = "";
        var scale = "";
        var branches = Graphs(_graph).Skip(1).ToList();
        foreach (var branch in branches)
        {
            var producers = Producers(branch);
            var output = branch.Messages(OutputField).First();
            var add = Producer(producers, output.Text(ValueNameField), "Add");
            var product = add.Texts(NodeInputField).Select(i => producers.GetValueOrDefault(i)).Single(n => n?.Text(NodeTypeField) == "MatMul")!;
            bias = add.Texts(NodeInputField).Single(i => i != product.Text(NodeOutputField));
            var inputs = product.Texts(NodeInputField).ToArray();
            branch.Remove(add);
            branch.Remove(product);

            var source = inputs[1];
            while (producers.TryGetValue(source, out var node))
            {
                branch.Remove(node);
                if (node.Text(NodeTypeField) == "DequantizeLinear")
                {
                    scale = node.Texts(NodeInputField).ElementAt(1);
                }

                source = node.Text(NodeInputField);
            }

            if (_tensors[source].ElementType != OnnxTensor.FloatType)
            {
                table = source;
            }

            branch.Replace(output, FloatValue(inputs[0]));
        }

        var logits = _graph.Messages(OutputField).First();
        _graph.Replace(logits, FloatValue(logits.Text(ValueNameField)));
        var weights = new OutputWeights(_tensors[table], _tensors[bias].Floats(), _tensors[scale].Floats().Single());
        RemoveUnusedTensors();
        return weights;
    }

    public void Save(string path)
    {
        using var stream = File.Create(path, 1 << 20);
        _model.WriteTo(stream);
    }

    private void RemoveUnusedTensors()
    {
        var used = Graphs(_graph)
            .SelectMany(g => g.Messages(NodeField).SelectMany(n => n.Texts(NodeInputField)).Concat(g.Messages(OutputField).Select(o => o.Text(ValueNameField))))
            .ToHashSet();
        foreach (var tensor in _graph.Messages(InitializerField).Where(t => !used.Contains(t.Text(TensorNameField))).ToList())
        {
            _graph.Remove(tensor);
        }
    }

    private static IEnumerable<ProtoMessage> Graphs(ProtoMessage graph) =>
        graph.Messages(NodeField)
            .Where(n => n.Text(NodeTypeField) == "If")
            .SelectMany(n => n.Messages(NodeAttributeField))
            .Select(a => a.Message(AttributeGraphField))
            .OfType<ProtoMessage>()
            .SelectMany(Graphs)
            .Prepend(graph);

    private static Dictionary<string, ProtoMessage> Producers(ProtoMessage graph) =>
        graph.Messages(NodeField)
            .SelectMany(n => n.Texts(NodeOutputField).Select(o => (Name: o, Node: n)))
            .ToDictionary(p => p.Name, p => p.Node);

    private static ProtoMessage Producer(Dictionary<string, ProtoMessage> producers, string output, string type) =>
        producers.TryGetValue(output, out var node) && node.Text(NodeTypeField) == type
            ? node
            : throw new InvalidDataException("The model's output layer has an unknown form.");

    private static ProtoMessage FloatValue(string name)
    {
        var tensorType = new ProtoMessage();
        tensorType.Add(ElementTypeField, OnnxTensor.FloatType);
        var type = new ProtoMessage();
        type.Add(TensorTypeField, tensorType);
        var value = new ProtoMessage();
        value.Add(ValueNameField, name);
        value.Add(ValueTypeField, type);
        return value;
    }
}
