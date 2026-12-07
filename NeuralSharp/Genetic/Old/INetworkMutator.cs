using NeuralSharp.Serialization;

namespace NeuralSharp.Genetic;

public interface INetworkMutator
{
    NeuralNetwork Mutate(NeuralNetwork network);
    NeuralNetworkData Mutate(NeuralNetworkData network);
    NeuralNetwork MutateFromConfig(NeuralNetworkData network);
}