using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

using NeuralSharp;
using NeuralSharp.Activation;
using NeuralSharp.Generators;
using NeuralSharp.Genetic;

using Newtonsoft.Json.Linq;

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
        public string Value { get; set; }

        public Genome(string value)
        {
            this.Value = value;
        }
        public Genome Clone()
        {
            return new Genome(Value);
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

    private class GenomeTerminator: ITerminationCriterion<Genome>
    {
        private int _maxGenerations;
        private double _goalFitness;
        public GenomeTerminator(int maxGenerations, double goalFitness)
        {
            _maxGenerations = maxGenerations;
            _goalFitness = goalFitness;
        }
        public StopReason? ShouldStop(
            GenerationSnapshot<Genome> current,
            IReadOnlyList<GenerationSnapshot<Genome>> history)
        {
            if(history.Count >= _maxGenerations)
                return StopReason.MaxGenerations;
            if(current.Best >= _goalFitness)
                return StopReason.FitnessThreshold;
            return null;
        }
    }
    private class GenomeContractor: IPopulationEvaluator<Genome>, IMutator<Genome>, ICrossover<Genome>, IDistance<Genome>, ISelectionStrategy<Genome>
    {
        private string _targetString;

        public int StringLength => _targetString.Length;
        public GenomeContractor(string targetString)
        {
            _targetString = targetString;
        }
        public Genome Mutate(Genome genome, float strength, Random random)
        {
            // Simple mutation: randomly change a character in the string
            if(genome.Value.Length == 0) throw new ArgumentException("Mutate genome length is 0");
            char[] chars = genome.Value.ToCharArray();
            int indexToMutate = random.Next(chars.Length);
            var alphabet = _targetString.Distinct().ToArray();  // includes space, '.', letters
            chars[indexToMutate] = alphabet[random.Next(alphabet.Length)];
            return new Genome(new String(chars));
        }
        public Genome Crossover(Genome a, Genome b, Random random)
        {
            // Simple crossover: take half from each parent.
            int crossoverPoint = random.Next(Math.Min(a.Value.Length, b.Value.Length));
            string newValue = string.Concat(a.Value.AsSpan(0, crossoverPoint), b.Value.AsSpan(crossoverPoint));
            return new Genome(newValue);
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

        public Task<IReadOnlyList<(Genome, FitnessResult)>> EvaluateAsync(
            IReadOnlyList<Genome> population,
            int seed,
            CancellationToken ct)
        {
            List<(Genome, FitnessResult)> oList = [];
            // May later make this async, but for now, not nessesary.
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

    private sealed class ConsoleObserver: IEvolutionObserver<Genome>
    {
        public Task OnGenerationAsync(GenerationSnapshot<Genome> snapshot, CancellationToken ct)
        {
            var best = snapshot.Ranked[0];
            Console.WriteLine(
                $"Gen {snapshot.Index,3}  | best={best.Fitness.Value,2} | \"{best.Genome.Value}\"");
            return Task.CompletedTask;
        }
    }

    public override int Execute([NotNull] CommandContext context, [NotNull] Settings settings, CancellationToken token)
    {
        Console.WriteLine("#####################################");
        Console.WriteLine($"Running {s_commandName} with {settings.Values} values for {settings.Iterations} iterations.");
        Console.WriteLine("#####################################");

        GenomeContractor contractor = new("the quick brown fox jumps over the lazy dog.");

        List<IEvolutionObserver<Genome>> observers = [];
        observers.Add(new ConsoleObserver());
        // Add to list as appropreate later.

        EvolutionEngine<Genome> engine = new(
            contractor,contractor,contractor,contractor,contractor,
            observers.AsEnumerable());

        String seedString = new string(' ',contractor.StringLength);

        List<Genome> population = [];
        for(int x = 0; x < settings.Values; x++)
        {
            population.Add(new Genome(seedString));
        }
        GenomeTerminator terminator = new(settings.Iterations, contractor.StringLength);

        int seed = Environment.TickCount;
        var result = engine.Run(population, terminator, 4, seed, CancellationToken.None)
                   .GetAwaiter().GetResult();
        Console.WriteLine($"Stopped: {result.Reason}, best={result.FinalPopulation[0].Fitness.Value}, gens={result.History.Count}");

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