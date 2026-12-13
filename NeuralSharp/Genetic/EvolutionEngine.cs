using System.Diagnostics;

namespace NeuralSharp.Genetic
{
    public class EvolutionEngine<TGenome> where TGenome : IGenome<TGenome>
    {

        private IPopulationEvaluator<TGenome> _populationEvaluator;
        private IMutator<TGenome> _mutator;
        private ICrossover<TGenome> _crossover;
        private IDistance<TGenome> _distance;
        private ISelectionStrategy<TGenome> _selectionStrategy;
        private IEnumerable<IEvolutionObserver<TGenome>> _observers;

        // Not entirely certain whether terminator should be here or not for convinence. But inserting each time is fine for now.

        public EvolutionEngine(IPopulationEvaluator<TGenome> evaluator, IMutator<TGenome> mutator, ICrossover<TGenome> crossover, IDistance<TGenome> distance, ISelectionStrategy<TGenome> selectionStrategy, IEnumerable<IEvolutionObserver<TGenome>> observers)
        {
            _populationEvaluator = evaluator;
            _mutator = mutator;
            _crossover = crossover;
            _distance = distance;
            _selectionStrategy = selectionStrategy;
            _observers = observers;
        }
        public async Task<EvolutionResult<TGenome>> Run(IEnumerable<TGenome> seedPopulation, ITerminationCriterion<TGenome> termination, int elitismCount, int seed, CancellationToken cToken = default)
        {
            /*evaluate via IPopulationEvaluator, rank, snapshot (including min/mean/max diversity via IDistance), notify observers, check ITerminationCriterion, select parents, elitism, reproduce.*/

            List<TGenome> population = new(seedPopulation); // Not sure if I should just pass in a list instead.

            if(population.Count == 0) throw new ArgumentException("Seed population cannot be empty.");
            if(elitismCount > population.Count/2) throw new ArgumentException("Elitism count exceeds half the seed population size.");

            List<GenerationSnapshot<TGenome>> history = new();
            GenerationSnapshot<TGenome> currentGeneration = null!;

            Random random = new(seed);
            StopReason? stopReason = null;
            List<EvaluatedIndividual<TGenome>> rankedPopulation = null!;
            long evaluations = 0;

            for(int gen = 0; true; gen++) // Breaks in the middle.
            {
                int generationSeed = random.Next();
                Random genRng = new(generationSeed);

                Stopwatch stopwatch = new();
                stopwatch.Start();

                // Wait for all tasks to finish executing
                IReadOnlyList<(TGenome,FitnessResult)> results = await _populationEvaluator.EvaluateAsync(population, generationSeed, cToken);

                stopwatch.Stop(); // May need to expand to cover other expensive calculations. Possibly a seperate value too.

                evaluations += population.Count;
                // Create and populate the evaluated individual list.
                rankedPopulation = results
                    .Select(r => new EvaluatedIndividual<TGenome>(r.Item1, r.Item2))
                    .OrderByDescending(a => a.Fitness.Value)
                    .ToList();
                // Finally, score the whole set.
                double best = rankedPopulation[0].Fitness.Value;
                double worst = rankedPopulation[rankedPopulation.Count - 1].Fitness.Value;
                double mean = 0; // Fuck with these later. Most likely can actually do them inside the previous loop as we add them. Functionality matters more.
                double median = 0;
                double stdDev = 0;
                double minDiversity = 0;
                double meanDiversity = 0;
                double maxDiversity = 0;

                // Write to the record.
                currentGeneration = new(gen, generationSeed, rankedPopulation, best, worst, mean, median, stdDev, minDiversity, meanDiversity, maxDiversity, stopwatch.Elapsed);

                history.Add(currentGeneration);

                // Inform the presses.

                foreach(var observer in _observers)
                    await observer.OnGenerationAsync(currentGeneration, cToken);

                // Stop if we are done.
                stopReason = termination.ShouldStop(currentGeneration, history);
                if(stopReason != null)
                {
                    break;
                }

                // And now, we figure out what to do with all our fancy data.
                // Select parents, do elitism, reproduce, and continue the loop.

                // Survivor selection: elites carry over unchanged (cloned to keep history clean).
                var nextPopulation = new List<TGenome>(population.Count);
                for(int i = 0; i < elitismCount; i++)
                    nextPopulation.Add(rankedPopulation[i].Genome.Clone());

                // Fill the rest by breeding: select two parents, crossover, mutate.
                while(nextPopulation.Count < population.Count)
                {
                    var parents = _selectionStrategy.SelectParents(rankedPopulation, 2, genRng);
                    var child = _crossover.Crossover(parents[0], parents[1], genRng);
                    child = _mutator.Mutate(child, 1.0f, genRng);   // strength: 1.0 for now
                    nextPopulation.Add(child);
                }

                population = nextPopulation;

            }
            return new EvolutionResult<TGenome>(
            rankedPopulation[0].Genome,
            rankedPopulation,
            history,
            stopReason ?? throw new InvalidOperationException("Evolution loop exited without a stop reason"),
            evaluations);
        }


    }
}
