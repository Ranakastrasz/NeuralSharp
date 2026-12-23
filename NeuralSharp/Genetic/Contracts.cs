namespace NeuralSharp.Genetic
{
    /// <summary>
    /// Represents a solution candidate managed by an evolutionary algorithm.
    /// </summary>
    /// <typeparam name="TGenome">The concrete genome type.</typeparam>
    public interface IGenome<TGenome> where TGenome : IGenome<TGenome>
    {
        /// <summary>
        /// Creates an independent copy of this genome.
        /// </summary>
        /// <returns>A cloned genome.</returns>
        TGenome Clone();
    }

    /// <summary>
    /// Defines an operation that applies random or guided mutations to a genome.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    public interface IMutator<TGenome>
    {
        /// <summary>
        /// Creates a mutated copy of the specified genome.
        /// </summary>
        /// <param name="genome">The genome to mutate.</param>
        /// <param name="strength">The relative magnitude of the mutation.</param>
        /// <returns>The mutated genome.</returns>
        TGenome Mutate(TGenome genome, float strength, Random random);
    }

    /// <summary>
    /// Defines an operation that combines two genomes to produce an offspring.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    public interface ICrossover<TGenome>
    {
        /// <summary>
        /// Combines two parent genomes.
        /// </summary>
        /// <param name="a">The first parent genome.</param>
        /// <param name="b">The second parent genome.</param>
        /// <returns>The resulting offspring genome.</returns>
        TGenome Crossover(TGenome a, TGenome b, Random random);
    }

    /// <summary>
    /// Defines a measurement of distance or dissimilarity between genomes.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    public interface IDistance<TGenome>
    {
        /// <summary>
        /// Calculates the distance between two genomes.
        /// </summary>
        /// <param name="a">The first genome.</param>
        /// <param name="b">The second genome.</param>
        /// <returns>A non-negative distance value.</returns>
        float Distance(TGenome a, TGenome b);
    }

    /// <summary>
    /// Defines a strategy for selecting parent genomes from a ranked population.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    public interface ISelectionStrategy<TGenome>
    {
        /// <summary>
        /// Selects the requested number of parent genomes.
        /// </summary>
        /// <param name="ranked">Individuals ordered from best to worst.</param>
        /// <param name="count">The number of parents to select.</param>
        /// <param name="rng">The random-number generator used by the strategy.</param>
        /// <returns>The selected parent genomes.</returns>
        IReadOnlyList<TGenome> SelectParents(
            IReadOnlyList<EvaluatedIndividual<TGenome>> ranked, int count, Random random);
    }

    /// <summary>
    /// Defines an asynchronous evaluator for an entire population.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    public interface IPopulationEvaluator<TGenome>
    {
        /// <summary>
        /// Evaluates all genomes in a population.
        /// </summary>
        /// <param name="population">The population genomes to evaluate.</param>
        /// <param name="ct">A token that can cancel evaluation.</param>
        /// <returns>Fitness results corresponding to the population.</returns>
        Task<IReadOnlyList<(TGenome, FitnessResult)>> EvaluateAsync(
            IReadOnlyList<TGenome> population, int seed, CancellationToken ct);
    }

    /// <summary>
    /// Defines an asynchronous evaluator for a single genome.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    public interface IIndividualEvaluator<TGenome>
    {
        /// <summary>
        /// Evaluates a single genome.
        /// </summary>
        /// <param name="genome">The genome to evaluate.</param>
        /// <param name="ct">A token that can cancel evaluation.</param>
        /// <returns>The fitness result for the genome.</returns>
        Task<FitnessResult> EvaluateAsync(TGenome genome, int seed, CancellationToken ct);
    }

    /// <summary>
    /// Defines a criterion that determines whether evolutionary processing should stop.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    public interface ITerminationCriterion<TGenome>
    {
        /// <summary>
        /// Determines whether the evolution should terminate.
        /// </summary>
        /// <param name="current">The snapshot for the current generation.</param>
        /// <param name="history">Snapshots from all preceding generations.</param>
        /// <returns><see langword="true"/> to stop evolution; otherwise, <see langword="false"/>.</returns>
        StopReason? ShouldStop(GenerationSnapshot<TGenome> current,
                        IReadOnlyList<GenerationSnapshot<TGenome>> history);
    }

    public sealed record FitnessResult(float Value);   // grow later: dictionary/breakdown, wins/losses, eval count

    /// <summary>
    /// Associates a genome with its evaluated fitness.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    /// <param name="Genome">The evaluated genome.</param>
    /// <param name="Fitness">The genome's fitness result.</param>
    public sealed record EvaluatedIndividual<TGenome>(TGenome Genome, FitnessResult Fitness);

    /// <summary>
    /// Captures population statistics and timing for a completed generation.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    /// <param name="Index">The zero-based or one-based generation index, according to the evolution implementation.</param>
    /// <param name="Ranked">Evaluated individuals ordered from best to worst.</param>
    /// <param name="Best">The best fitness value in the population.</param>
    /// <param name="Mean">The arithmetic mean fitness value.</param>
    /// <param name="Median">The median fitness value.</param>
    /// <param name="Worst">The worst fitness value in the population.</param>
    /// <param name="StdDev">The fitness standard deviation.</param>
    /// <param name="MinDiversity">The minimum measured population diversity.</param>
    /// <param name="MeanDiversity">The mean measured population diversity.</param>
    /// <param name="MaxDiversity">The maximum measured population diversity.</param>
    /// <param name="Elapsed">The time spent producing and evaluating the generation.</param>
    public sealed record GenerationSnapshot<TGenome>(
        int Index, int Seed,
        IReadOnlyList<EvaluatedIndividual<TGenome>> Ranked,
        double Best, double Worst, double Mean, double Median, double StdDev,
        double MinDiversity, double MeanDiversity, double MaxDiversity,
        TimeSpan Elapsed);

    /// <summary>
    /// Identifies the reason that evolution terminated.
    /// </summary>
    public enum StopReason
    {
        /// <summary>The configured maximum generation count was reached.</summary>
        MaxGenerations,

        /// <summary>The configured fitness threshold was reached.</summary>
        FitnessThreshold,

        /// <summary>Fitness stopped improving for the configured period.</summary>
        Stagnation,

        /// <summary>Population diversity fell below the configured threshold.</summary>
        DiversityCollapse,

        /// <summary>Evolution was cancelled by a caller or timeout.</summary>
        Cancelled
    }

    /// <summary>
    /// Contains the final result of an evolutionary run.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    /// <param name="Best">The highest-ranked genome in the final population.</param>
    /// <param name="FinalPopulation">The evaluated genomes produced at the end of the run.</param>
    /// <param name="History">Generation snapshots recorded during the run.</param>
    /// <param name="Reason">The reason the run stopped.</param>
    /// <param name="TotalEvaluations">The total number of individual genome evaluations performed.</param>
    public sealed record EvolutionResult<TGenome>(
        TGenome Best,
        IReadOnlyList<EvaluatedIndividual<TGenome>> FinalPopulation,
        IReadOnlyList<GenerationSnapshot<TGenome>> History,
        StopReason Reason,
        long TotalEvaluations);

    /// <summary>
    /// Defines an observer that receives notifications after generations complete.
    /// </summary>
    /// <typeparam name="TGenome">The genome type.</typeparam>
    public interface IEvolutionObserver<TGenome>
    {
        /// <summary>
        /// Handles a completed generation asynchronously.
        /// </summary>
        /// <param name="snapshot">The completed generation's snapshot.</param>
        /// <param name="ct">A token that can cancel notification processing.</param>
        /// <returns>A task representing the asynchronous notification operation.</returns>
        Task OnGenerationAsync(GenerationSnapshot<TGenome> snapshot, CancellationToken ct);
    }

    /*
     * Example delegate for each class allowing simple inline definining.
     public sealed class DelegateMutator<TGenome> : IMutator<TGenome>
    {
        private readonly Func<TGenome, float, Random, TGenome> _fn;
        public DelegateMutator(Func<TGenome, float, Random, TGenome> fn) => _fn = fn;
        public TGenome Mutate(TGenome genome, float strength, Random random)
            => _fn(genome, strength, random);
    }
     */
}