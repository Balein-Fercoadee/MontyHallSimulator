# Monty Hall Simulator

A simple, console application that simulates the Monty Hall Problem.

Read more about the Monty Hall Problem on [Wikipedia](https://en.wikipedia.org/wiki/Monty_Hall_problem).

A few years back, my college roommate told me about the Monty Hall Problem. I won't describe it here since Wikipedia does an excellent job. I was convinced I knew the answer. Afterall, I was a Physics major! Turns out, I didn't know squat!

Run the program, take a look at the code and be prepared to have your intuition blown apart.

## Required Software

* .NET 10.0 SDK (Windows/MacOS/Linux)

### Windows/MacOS
.NET 10.0 SDK can be downloaded from [.NET @ Microsoft](https://dotnet.microsoft.com/en-us/download).

### Linux
.NET 10.0 SDK can be installed using APT:

```bash
sudo apt install dotnet-sdk-10.0
```

## Optional Software

* VS Code, my personal favorite free IDE  (Windows/MacOS/Linux)

## Building

### Using Visual Studio (Windows)

Open the solution in Visual Studio and select `Build -> Build Solution`.

### Using the command line interface (Windows/MacOS/Linux)

Run the following command within the solution directory:

```bash
dotnet build MontyHallSimulator.sln
```

Note: Using either build method, NuGet packages will be downloaded and installed for the project.

## Running

To use the default number of trials and threads:

```bash
./MontyHallSimulator
```

This will execute the simulator with the default 100,000 trials on one thread.

Use `--help` to see all available options:

```bash
./MontyHallSimulator --help
```

To supply the number of trials:

`./MontyHallSimulator --trials <numberOfTrials>`

The below example will execute 1,000,000 trials on one thread.

```bash
./MontyHallSimulator --trials 1000000
```

To supply the number of trials and threads:

`./MontyHallSimulator --trials <numberOfTrials> --threads <numberOfThreads>`

The below example will execute 1,000,000 trials on 6 threads. Note that the largest accepted thread count is three-fourths of the available cores, rounded down.

```bash
./MontyHallSimulator --trials 1000000 --threads 6
```

## The Code

The code is split into Console UI, Logic and Tests.
