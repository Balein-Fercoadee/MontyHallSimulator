using System.Collections.Concurrent;

namespace SimulatorLogic;

/// <summary>
/// Class that encompasses the logic for the Monty Hall Simulation.
/// </summary>
public class MHSimulator
{
    /// <summary>
    /// Event that periodically updates the caller of simulation progress.
    /// </summary>
    public event EventHandler<SimulationProgressEventArgs>? SimulationProgress;

    [ThreadStatic]
    private static Random? __random;

    /// <summary>
    /// Gets an instance of <c>Random</c>. This property will be unique per thread.
    /// If this is the first call to the property for the thread, a new instance is created and returned. Otherwise, the thread's existing instance is returned.
    /// </summary>
    private static Random Random => __random ??= new Random((int)((1 + Environment.CurrentManagedThreadId) * DateTime.UtcNow.Ticks));

    /// <summary>
    /// Runs Monty Hall game simulations with the application defaults.
    /// </summary>
    public MHSimulationOutcome RunSimulation()
    {
        return RunSimulation(Constants.DEFAULT_TRIAL_COUNT, Constants.DEFAULT_THREAD_COUNT);
    }

    /// <summary>
    /// Runs Monty Hall game simulations.
    /// </summary>
    /// <param name="numberOfGames">The number of Monty Hall games to run.</param>
    /// <param name="numberOfThreads">The number of threads to run the simulation on.</param>
    public MHSimulationOutcome RunSimulation(long numberOfGames, int numberOfThreads)
    {
        MHSimulationOutcome results = new MHSimulationOutcome();

        if (numberOfGames <= 0)
            numberOfGames = Constants.DEFAULT_TRIAL_COUNT;
        if (numberOfThreads <= 0)
            numberOfThreads = Constants.DEFAULT_THREAD_COUNT;

        if (numberOfGames > Constants.MAX_TRIAL_COUNT)
            numberOfGames = Constants.MAX_TRIAL_COUNT;
        if (numberOfThreads > (3 * Environment.ProcessorCount / 4))
            numberOfThreads = 3 * Environment.ProcessorCount / 4;

        // make sure the number of threads is at least 1
        if (numberOfThreads < 1)
            numberOfThreads = 1;

        long playerWinsSwitching = 0;
        long playerWinsStayingPat = 0;

        // Guards the merge of each worker's local win counts.
        object syncRoot = new object();

        DateTime startTime = DateTime.UtcNow;
        long tempNumberOfGames = numberOfGames;
        long loopsCompleted = 0;

        do
        {
            long gamesToExecute = 0;

            if (tempNumberOfGames >= Constants.DEFAULT_TRIALS_PER_LOOP)
            {
                gamesToExecute = Constants.DEFAULT_TRIALS_PER_LOOP;
                tempNumberOfGames -= Constants.DEFAULT_TRIALS_PER_LOOP;
            }
            else
            {
                gamesToExecute = tempNumberOfGames;
                tempNumberOfGames -= tempNumberOfGames;
            }

            // Each worker accumulates its own win counts, so the hot loop
            // performs no shared-state updates or allocations.
            long stayWins = 0;
            long switchWins = 0;

            Parallel.ForEach(Partitioner.Create(0, gamesToExecute),
                new ParallelOptions() { MaxDegreeOfParallelism = numberOfThreads },
                () => new GameWinCounts(),
                (range, state, local) =>
                {
                    for (long i = range.Item1; i < range.Item2; i++)
                    {
                        MHGameOutcome outcome = RunSingleGame(Random);

                        if (outcome.WinWithStay)
                            local.StayWins++;

                        if (outcome.WinWithSwitch)
                            local.SwitchWins++;
                    }

                    return local;
                },
                local =>
                {
                    lock (syncRoot)
                    {
                        stayWins += local.StayWins;
                        switchWins += local.SwitchWins;
                    }
                });

            playerWinsStayingPat += stayWins;
            playerWinsSwitching += switchWins;

            loopsCompleted += 1;
            long gamesCompleted;

            if (tempNumberOfGames > 0)
            {
                gamesCompleted = loopsCompleted * Constants.DEFAULT_TRIALS_PER_LOOP;
            }
            else
            {
                gamesCompleted = numberOfGames;
            }

            OnSimulationProgress(new SimulationProgressEventArgs(gamesCompleted, (DateTime.UtcNow - startTime).TotalSeconds));
        } while (tempNumberOfGames > 0);

        DateTime endTime = DateTime.UtcNow;

        results.TotalGamesPlayed = numberOfGames;
        results.TotalThreadsUsed = numberOfThreads;
        results.TotalWinsWithStay = playerWinsStayingPat;
        results.TotalWinsWithSwitch = playerWinsSwitching;
        results.SimulationEndDateTime = endTime;
        results.SimulationStartDateTime = startTime;

        return results;
    }

    private MHGameOutcome RunSingleGame(Random rng)
    {
        MHGameOutcome roundOutcome = new MHGameOutcome();

        // Pick a door to put the car behind.
        int doorWithCar = rng.Next(3);

        // Have the player choose a door.
        int playerDoorChoice = rng.Next(3);

        // The host shows one of the other two doors, which must hide a goat.
        // If both remaining doors hide goats, either may be shown.
        int shownDoor;
        if (playerDoorChoice == doorWithCar)
        {
            shownDoor = (playerDoorChoice + 1 + rng.Next(2)) % 3;
        }
        else
        {
            // Exactly one of the other two doors hides the car; show the other one.
            shownDoor = (playerDoorChoice + doorWithCar) % 3;
        }

        // If the car is behind the player's initial door then they win by staying!
        if (playerDoorChoice == doorWithCar)
            roundOutcome.WinWithStay = true;

        // Now have the player switch to the only door that is neither their
        // original choice nor the shown door.
        int newPlayerDoorChoice = 3 - playerDoorChoice - shownDoor;

        // Switching wins exactly when the player's initial choice was wrong,
        // because the host's reveal forces the remaining door to hide the car.
        if (playerDoorChoice != doorWithCar)
            roundOutcome.WinWithSwitch = true;

        return roundOutcome;
    }

    /// <summary>
    /// Raises the SimulationProgress event.
    /// </summary>
    /// <param name="e"></param>
    protected virtual void OnSimulationProgress(SimulationProgressEventArgs e)
    {
        SimulationProgress?.Invoke(this, e);
    }

    /// <summary>
    /// Per-worker win counts used to avoid shared-state updates in the simulation loop.
    /// </summary>
    private struct GameWinCounts
    {
        public long StayWins;
        public long SwitchWins;
    }
}
