using NeuralSharp.Serialization;

namespace NeuralSharp.Genetic;

public interface INeuralNetworkIo
{
    Task<NeuralNetworkData?> Load();
    Task Save(NeuralNetworkData network);
}