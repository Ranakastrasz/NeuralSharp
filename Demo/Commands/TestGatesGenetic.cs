using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml.Linq;

using Demo.Gates;

using Microsoft.Extensions.Logging;

using NeuralSharp;
using NeuralSharp.Activation;
using NeuralSharp.Generators;
using NeuralSharp.Genetic;
using NeuralSharp.Serialization;

using Newtonsoft.Json.Linq;

using Snake;

using Spectre.Console;
using Spectre.Console.Cli;

using static System.Net.Mime.MediaTypeNames;
using static Demo.Gates.Gates;
using static Demo.Helpers;

namespace Demo.Commands;

internal sealed class
    TestGatesGenetic: AsyncCommand<TestGatesGenetic.Settings> //Got rid of the code in this because it's no longer correct with how the products are structured, need to rewrite this at some point.
{
    private readonly IActivationFunction _activationFunction;
    private readonly IBiasGenerator _biasGenerator;
    private readonly IWeightGenerator _weightGenerator;
    private readonly NetworkTrainer _evolution;

    private Gates.Gates.GateTest[] _tests;
    private NeuralNetwork[] _networks;
    private List<float>[] _fitnessScores;

    private int[] _softPassAt;
    private int[] _hardPassAt;


    public TestGatesGenetic(IWeightGenerator weightGenerator, IBiasGenerator biasGenerator,
        IActivationFunction activationFunction, NetworkTrainer evolution)
    {
        _weightGenerator = weightGenerator;
        _biasGenerator = biasGenerator;
        _activationFunction = activationFunction;
        _evolution = evolution;
        _tests = Array.Empty<Gates.Gates.GateTest>();
        _networks = Array.Empty<NeuralNetwork>();
        _fitnessScores = Array.Empty<List<float>>();
        _softPassAt = Array.Empty<int>();
        _hardPassAt = Array.Empty<int>();
    }


    public override async Task<int> ExecuteAsync([NotNull] CommandContext context, [NotNull] Settings settings, CancellationToken token)
    {
        Console.WriteLine("#####################################");
        Console.WriteLine($"Running TestGatesGenetic with {settings.Offspring} population, network size {settings.Size} for {settings.Generations} generations.");
        Console.WriteLine("#####################################");

        _tests = Gates.Gates.GetTest("XOR", settings.Size);
        _networks = new NeuralNetwork[_tests.Length];

        _fitnessScores = new List<float>[_tests.Length];
        for(int i = 0; i < _fitnessScores.Length; i++)
            _fitnessScores[i] = new List<float>();
        _softPassAt = new int[_tests.Length];
        _hardPassAt = new int[_tests.Length];

        //int gateIndex = 1;

        //Gates.Gates.GateTest gateTest = _tests[gateIndex];
        //RunSetupGateTest(gateIndex, settings);

        var tasks = Enumerable.Range(0, _tests.Length)
            .Select(i => RunSetupGateTest(i, settings))
            .ToArray();
        await Task.WhenAll(tasks);

        for (int gateIndex = 0; gateIndex < _tests.Length; gateIndex++)
        {
            Gates.Gates.GateTest gateTest = _tests[gateIndex];

            if (_softPassAt[gateIndex] > 0)
                Console.WriteLine($"Gate {gateTest.Name} soft pass at generation: {_softPassAt[gateIndex]}");
            else
                Console.WriteLine($"Gate {gateTest.Name} did not pass soft threshold.");
            if (_hardPassAt[gateIndex] > 0)
                Console.WriteLine($"Gate {gateTest.Name} hard pass at generation: {_hardPassAt[gateIndex]}");
            else
                Console.WriteLine($"Gate {gateTest.Name} did not pass hard threshold.");

            Console.WriteLine($"{gateTest.Name} curve: {string.Join(", ", _fitnessScores[gateIndex].Select(f => f.ToString("F3")))}");

            foreach ((float[] inputs, float[] expected) in gateTest.TruthTables)
            {
                float[] actual =
                    _networks[gateIndex].FeedForward(_activationFunction, inputs);
                Output(gateTest.Name,
                    inputs,
                    expected,
                    actual);
            }
        }

        return 0;
    }

    public async Task RunSetupGateTest(int testIndex, [NotNull] Settings settings)
    {
        GateTest test = _tests[testIndex];
        int[] layers = test.LayerSizes;
        string fileName = $"network_{test.Name}_{string.Join("_", layers)}.json";
        FileNetworkIo fileNetwork = new FileNetworkIo(fileName);
        NeuralNetworkData? networkConfig = null;//await fileNetwork.Load(); // Dont include load right now, since the algorithm only barely works as is. Later
        if(networkConfig != null)
        {
            _networks[testIndex] = new NeuralNetwork(networkConfig);
        }
        else
        {
            _networks[testIndex] = new NeuralNetwork(_weightGenerator, _biasGenerator, layers);
        }

        await RunEvolution(testIndex, settings, fileNetwork);
    }

    public async Task RunEvolution(int testIndex, Settings settings, FileNetworkIo fileNetwork)
    {
        GateTest test = _tests[testIndex];
        var perGenConfig = new NetworkTrainerConfig(1, settings.Offspring, 1);

        float fitness = await Run(test, _networks[testIndex], settings);

        float error = 1 - fitness;

        Console.WriteLine($"[thread {Environment.CurrentManagedThreadId}] Untrained {test.Name} fitness={fitness:F3}");

        for(int gen = 1; gen <= settings.Generations; gen++)
        {
            _networks[testIndex] = await _evolution.Run(_networks[testIndex], perGenConfig, net => Run(test, net, settings), fileNetwork);

            fitness = await Run(test, _networks[testIndex], settings);

            _fitnessScores[testIndex].Add(fitness);

            error = 1 - fitness;

            if(_softPassAt[testIndex] == 0 && error <= 0.1f)
            {
                Console.WriteLine($"Soft Pass: [thread {Environment.CurrentManagedThreadId,3}] Gen[{gen,5}] {test.Name,-6} fitness-so-far={fitness:F3}");
                _softPassAt[testIndex] = gen;
            }
            if(_hardPassAt[testIndex] == 0 && error <= 0.001f) 
            {
                Console.WriteLine($"Hard Pass: [thread {Environment.CurrentManagedThreadId,3}] Gen[{gen,5}] {test.Name,-6} fitness-so-far={fitness:F3}");
                _hardPassAt[testIndex] = gen;
            }
            if(_softPassAt[testIndex] > 0 && _hardPassAt[testIndex] > 0) break;
        }
        //NetworkTrainerConfig evolutionConfig = new(settings.Generations, settings.Offspring, 1);
        //await _evolution.Run(network, evolutionConfig, net => Run(test, net, settings), fileNetwork);
    }

    public async Task<float> Run(GateTest test, NeuralNetwork network, Settings settings)
    {

        float fitness = 0;
        foreach((float[] inputs, float[] expected) in test.TruthTables)
        {
            float[] actual =
                network.FeedForward(_activationFunction, inputs);
        
            for(int outputIndex = 0;
                 outputIndex < actual.Length;
                 outputIndex++)
            {
                fitness += 1;
                fitness -= Math.Abs(expected[outputIndex] - actual[outputIndex]);
            }
        }
        fitness /= test.TruthTables.Count;
        return fitness;

    }


    public sealed class Settings: CommandSettings
    {
        [Description("Generations.")]
        [CommandArgument(0, "<generations>")]
        public int Generations { get; init; }

        [Description("Offspring.")]
        [CommandArgument(1, "<offspring>")]
        public int Offspring { get; init; }

        [Description("Size.")]
        [CommandArgument(3, "<size>")]
        public int Size { get; init; }
    }

    public static void Output(string name, float[] input, float[] expected, float[] actual)
    {
        string formattedInput = string.Join(", ", input.Select(f => f.ToString("0.0000")));
        string expectedOutput = string.Join(", ", expected.Select(f => f.ToString("0.0000")));
        string actualOutput = string.Join(", ", actual.Select(f => f.ToString("0.0000")));
        float error = expected.Zip(actual, (e, a) => Math.Abs(e - a)).Sum();
        StringBuilder outputBuilder = new StringBuilder();
        outputBuilder.Append("Input: \t").Append(name).Append("(").Append(formattedInput).AppendLine(") ");
        outputBuilder.Append("Expected: \t'").Append(expectedOutput).AppendLine("' ");
        outputBuilder.Append("Actual: \t'").Append(actualOutput).AppendLine("' ");
        outputBuilder.AppendLine($"Error: \t'{error}' ");
        outputBuilder.AppendLine("----------------------------------------");
        Console.WriteLine(outputBuilder.ToString());
    }


    public class FloatOutputComparer: IEqualityComparer<float>
    {
        float _tolerance;
        public FloatOutputComparer(float tolerance = 0.1f)
        {
            _tolerance = tolerance;
        }
        public bool Equals(float x, float y)
        {
            return Math.Abs(x - y) < _tolerance;
        }

        public int GetHashCode(float obj)
        {
            return obj.GetHashCode();
        }
    }

}