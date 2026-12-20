using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

using NeuralSharp;
using NeuralSharp.Activation;
using NeuralSharp.Generators;
using NeuralSharp.Genetic;

using Spectre.Console.Cli;

namespace Demo.Commands;

internal sealed class
    TestEvoStringMatchCommand: Command<TestEvoStringMatchCommand.Settings> //Got rid of the code in this because it's no longer correct with how the products are structured, need to rewrite this at some point.
{
    private static string s_commandName = "Test Evolution String Match";

    public TestEvoStringMatchCommand()
    {
    }

    private class Genome: IGenome<Genome>
    {
        public string Value { get; set; } = string.Empty;
        public Genome Clone()
        {
            return new Genome { Value = this.Value };
        }
    }
    /*
     
        public EvolutionEngine(
    IPopulationEvaluator<TGenome> evaluator,
    IMutator<TGenome> mutator,
    ICrossover<TGenome> crossover,
    IDistance<TGenome> distance,
    ISelectionStrategy<TGenome> selectionStrategy,
    IEnumerable<IEvolutionObserver<TGenome>> observers)
     */
    private class GenomeContractor: IPopulationEvaluator<Genome>, IMutator<Genome>, ICrossover<Genome>, IDistance<Genome>, ISelectionStrategy<Genome>
    {
        private string _targetString;
        public GenomeContractor(string targetString)
        {
            _targetString = targetString;
        }
        public Genome Mutate(Genome genome, float strength, Random random)
        {
            // Simple mutation: randomly change a character in the string
            char[] chars = genome.Value.ToCharArray();
            int indexToMutate = random.Next(chars.Length);
            var alphabet = _targetString.Distinct().ToArray();  // includes space, '.', letters
            chars[indexToMutate] = alphabet[random.Next(alphabet.Length)];
            return new Genome { Value = new string(chars) };
        }
        public Genome Crossover(Genome a, Genome b, Random random)
        {
            // Simple crossover: take half from each parent
            int crossoverPoint = random.Next(Math.Min(a.Value.Length, b.Value.Length));
            string newValue = string.Concat(a.Value.AsSpan(0, crossoverPoint), b.Value.AsSpan(crossoverPoint));
            return new Genome { Value = newValue };
        }
        public float Distance(Genome a, Genome b)
        {
            // Simple distance: number of differing characters
            int differences = 0;
            for(int i = 0; i < Math.Min(a.Value.Length, b.Value.Length); i++)
            {
                if(a.Value[i] != b.Value[i])
                {
                    differences++;
                }
            }
            differences += Math.Abs(a.Value.Length - b.Value.Length);
            return differences;
        }

        Task<IReadOnlyList<(Genome, FitnessResult)>> IPopulationEvaluator<Genome>.EvaluateAsync(
            IReadOnlyList<Genome> population,
            int seed,
            CancellationToken ct)
        {
            List<(Genome, FitnessResult)> oList = [];
            foreach(Genome genome in population)
            {
                // Assumes the length is always constant.
                int fitness = 0;
                for(int i = 0; i < Math.Min(genome.Value.Length, _targetString.Length); i++)
                {
                    if(genome.Value[i] == _targetString[i])
                    {
                        fitness++;
                    }
                }
                oList.Add((genome, new FitnessResult(fitness)));
            }
            return Task.FromResult((IReadOnlyList<(Genome, FitnessResult)>)oList);
        }
        public IReadOnlyList<Genome> SelectParents(
            IReadOnlyList<EvaluatedIndividual<Genome>> ranked,
            int count,
            Random random)
        {
            List<Genome> parents = new();
            for(int i = 0; i < count; i++)
            {
                // Simple selection: pick the top individuals
                parents.Add(ranked[i].Genome);
            }
            return parents;
        }
    }

    public override int Execute([NotNull] CommandContext context, [NotNull] Settings settings, CancellationToken token)
    {
        Console.WriteLine("#####################################");
        Console.WriteLine($"Running {s_commandName} with {settings.Values} values for {settings.Iterations} iterations.");
        Console.WriteLine("#####################################");

        GenomeContractor contractor = new("the quick brown fox jumps over the lazy dog.");

        EvolutionEngine<Genome> engine = new(
            contractor,contractor,contractor,contractor,contractor,
            Array.Empty<IEvolutionObserver<Genome>>());


        // Old crap below
        var neuralNetwork = new NeuralNetwork(_weightGenerator, _biasGenerator, 3, 16, 1);
        var values = new List<(float[], float[])>();
        var rand = new Random();
        for(var i = 0; i < settings.Values; i++)
        {
            var a = rand.Next(0, 100) / 100.0f;
            values.Add((new[] { a }, new[] { (float)Math.Sin(a) }));
        }

        for(var i = 0; i < settings.Iterations; i++)
        {
            foreach(var value in values)
            {
                neuralNetwork.BackPropagate(_activationFunction, value.Item1, value.Item2);
            }
        }

        foreach(var value in values)
        {
            var actualOutput = neuralNetwork.FeedForward(_activationFunction, value.Item1);
            Helpers.Output(value.Item2, actualOutput);
        }

        return 0;
    }


    public sealed class Settings: CommandSettings
    {
        [Description("Values.")]
        [CommandArgument(0, "<values>")]
        public int Values { get; init; }

        [Description("Iteration.")]
        [CommandArgument(1, "<iterations>")]
        public int Iterations { get; init; }
    }
}