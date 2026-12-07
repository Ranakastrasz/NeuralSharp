using NeuralSharp.Serialization;

namespace NeuralSharp.Genetic;

public static class NetworkDiagnostics
{
    public static float[] ToVector(this NeuralNetwork network)
    {
        var values = new List<float>();
        foreach(var layer in network.Layers)
        {
            foreach(var neuron in layer.Neurons)
            {
                values.Add(neuron.Bias);
                foreach(var connection in neuron.Out)
                    values.Add(connection.Weight);
            }
        }
        return values.ToArray();
    }

    public static float[] ToVector(this NeuralNetworkData config)
    {
        var values = new List<float>();
        foreach(var layer in config.Layers)
        {
            foreach(var neuron in layer.Neurons)
            {
                values.Add(neuron.Bias);
                values.AddRange(neuron.Weights);
            }
        }
        return values.ToArray();
    }

    public static float Distance(this NeuralNetwork a, NeuralNetwork b)
        => EuclideanDistance(a.ToVector(), b.ToVector());

    public static float Distance(this NeuralNetworkData a, NeuralNetworkData b)
        => EuclideanDistance(a.ToVector(), b.ToVector());

    public static float EuclideanDistance(float[] a, float[] b)
    {
        if(a.Length != b.Length)
            throw new ArgumentException($"Vector lengths differ: {a.Length} vs {b.Length}");
        float sum = 0;
        for(int i = 0; i < a.Length; i++)
        {
            float d = a[i] - b[i];
            sum += d * d;
        }
        return MathF.Sqrt(sum);
    }
}