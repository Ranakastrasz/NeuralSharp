using System.Diagnostics;
using Microsoft.Extensions.Logging;
using NeuralSharp.Serialization;

namespace NeuralSharp.Genetic;

public sealed class NetworkTrainer
{
    private readonly ILogger<NetworkTrainer> _logger;
    private readonly INetworkMutator _mutation;
    public NetworkTrainer(ILogger<NetworkTrainer> logger, INetworkMutator mutation)
    {
        _mutation = mutation;
        _logger = logger;
    }

    public async Task<NeuralNetwork> Run(NeuralNetwork initialNetwork, NetworkTrainerConfig trainingConfig,
        Func<NeuralNetwork, Task<float>> executor, INeuralNetworkIo neuralNetworkIo)
    {
        var offspring = new NeuralNetwork[trainingConfig.Offspring];
        var tasks = new Task<(NeuralNetwork, float)>[trainingConfig.Offspring];

        // Generate initial generation from given network
        var bestNetwork = offspring[0] = initialNetwork;
        for (int x = 1; x < offspring.Length; x++)
        {
            offspring[x] = _mutation.Mutate(new NeuralNetwork(NeuralNetworkData.From(bestNetwork)));
        }

        _logger.LogInformation("Starting training: {config}", trainingConfig);

        for (var x = 0; x < trainingConfig.Generations; x++)
        {
            // Time iteration
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            // Get the average score for each network
            for(var y = 0; y < tasks.Length; y++)
            {
                // capture k
                var index = y;

                tasks[index] = (Task.Run(async () => {
                    var network = offspring[index];
                    var averageScore = await GetAverageNetworkScore(network, executor, trainingConfig.Runs);
                    return (network, averageScore);
                    }
                ));
            }

            // Wait for all tasks to finish executing
            var results = await Task.WhenAll(tasks);

            stopwatch.Stop();
            var networks = results.Select(r => r.Item1).ToArray();
            int n = networks.Length;
            float sum = 0, min = float.MaxValue, max = 0;
            int pairs = 0;
            for(int y = 0; y < n; y++)
            {
                for(int z = y + 1; z < n; z++)
                {
                    var d = networks[y].Distance(networks[z]);
                    sum += d;
                    if(d < min) min = d;
                    if(d > max) max = d;
                    pairs++;
                }
            }
            Console.WriteLine($"gen {x} diversity: min={min:F3} mean={sum/pairs:F3} max={max:F3}");
            // The most successful reproduce

            var ranked = results.OrderByDescending(x => x.Item2).ToList();
            var parentCount = Math.Max(2, Math.Min(5, trainingConfig.Offspring / 10));
            var parents = ranked.Take(parentCount).Select(r => r.Item1).ToArray();
            bestNetwork = offspring[0] = parents[0];   // elitism

            for(int y = 1; y < offspring.Length; y++)
            {
                var p1 = parents[Random.Shared.Next(parents.Length)];
                var p2 = parents[Random.Shared.Next(parents.Length)];

                var childConfig = NeuralNetworkData.From(p1).CrossOver(NeuralNetworkData.From(p2));   // the NetworkConfig version
                var child = _mutation.MutateFromConfig(childConfig);
                offspring[y] = child;
            }

            /*
            var mostSuccessfulOffspring = results.OrderByDescending(x => x.Item2);
            bestNetwork = offspring[0] = mostSuccessfulOffspring.ElementAt(0).Item1;
            for (int i = 1; i < offspring.Length; i++)
            {
                offspring[i] = _mutation.Mutate(new NeuralNetwork(NetworkConfig.From(bestNetwork)));
            }*/

            //_logger.LogInformation("Completed generation {generation} in {duration}. Average: '{results}', Best: '{best}'", j, stopwatch.Elapsed, string.Join(", ", mostSuccessfulOffspring.Select(r => r.Item2).Average()), mostSuccessfulOffspring.First().Item2);

            //Save file
            await neuralNetworkIo.Save(NeuralNetworkData.From(bestNetwork));
        }

        _logger.LogInformation("Finished training: {config}", trainingConfig);

        return bestNetwork;
    }

    //private float EuclideanDistance(object v1, object v2)
    //{
    //    float[] vector1 = (float[])v1;
    //    float[] vector2 = (float[])v2;
    //    if(vector1.Length != vector2.Length)
    //        throw new ArgumentException("Vectors must be of the same length.");
    //    float sum = 0;
    //    for(int i = 0; i < vector1.Length; i++)
    //    {
    //        float diff = vector1[i] - vector2[i];
    //        sum += diff * diff;
    //    }
    //    return (float)Math.Sqrt(sum);
    //}
    //private object FlattenToVector(NeuralNetwork item1)
    //{
    //    var weights = item1.GetWeights();
    //    var biases = item1.GetBiases();
    //    float[] vector = new float[weights.Length + biases.Length];
    //    Array.Copy(weights, 0, vector, 0, weights.Length);
    //    Array.Copy(biases, 0, vector, weights.Length, biases.Length);
    //    return vector;
    //}

    /// <summary>
    /// Executes the given network task a specified number of times and returns the average score
    /// </summary>
    /// <param name="network"></param>
    /// <param name="networkTask"></param>
    /// <param name="runs"></param>
    /// <returns></returns>
    private async Task<float> GetAverageNetworkScore(
        NeuralNetwork network,
        Func<NeuralNetwork, Task<float>> networkTask,
        int runs)
    {
        float totalScore = 0.0f;
        for (var i = 0; i < runs; i++)
        {
            totalScore += await networkTask(network);
        }

        return totalScore / runs;
    }
}