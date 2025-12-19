using System;
using System.Collections.Generic;
using System.Diagnostics;       // For Activity (Tracing)
using System.Diagnostics.Metrics; // For Meter (Metrics)
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;    // NEW: Needed for Metrics
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

class Program
{
    // TRACING: The source of your spans (traces)
    static readonly ActivitySource MyActivitySource = new ActivitySource("DummyApp");

    // METRICS: The source of your numeric data
    // Best practice: Create a single static Meter for your app
    static readonly Meter MyMeter = new Meter("DummyApp", "1.0.0");

    // METRICS INSTRUMENTS:
    // 1. Counter: "How many times did X happen?" (Good for throughput/rates)
    static readonly Counter<long> JobCounter = MyMeter.CreateCounter<long>(
        "jobs_processed_total", 
        description: "Total number of jobs processed");

    // 2. Histogram: "What is the distribution of X?" (Good for latency/duration)
    static readonly Histogram<double> JobDuration = MyMeter.CreateHistogram<double>(
        "job_duration_seconds", 
        unit: "s", 
        description: "Distribution of job execution duration");

    static async Task Main(string[] args)
    {
        // --- 1. Configuration & Args ---
        string instanceName = "unnamed";
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-name" && i + 1 < args.Length) instanceName = args[i + 1];
        }

        // Handle OTLP Endpoint (Environment Variable -> Localhost fallback)
        string otelEndpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT") 
                              ?? "http://localhost:4317";

        Console.WriteLine($"Starting Service: DummyApp | Instance: {instanceName} | Endpoint: {otelEndpoint}");

        // --- 2. Resource Definition ---
        var resourceBuilder = ResourceBuilder.CreateDefault()
            .AddService(serviceName: "DummyApp", serviceInstanceId: instanceName);

        // --- 3. Setup Tracing ---
        using var tracerProvider = Sdk.CreateTracerProviderBuilder()
            .SetResourceBuilder(resourceBuilder)
            .AddSource("DummyApp")
            .AddOtlpExporter(opts => opts.Endpoint = new Uri(otelEndpoint))
            .Build();

        // --- 4. Setup Metrics (NEW) ---
        using var meterProvider = Sdk.CreateMeterProviderBuilder()
            .SetResourceBuilder(resourceBuilder)
            .AddMeter("DummyApp") // Must match the name of the static Meter above
            .AddOtlpExporter(opts => opts.Endpoint = new Uri(otelEndpoint))
            .Build();

        // --- 5. Setup Logging ---
        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddOpenTelemetry(options =>
            {
                options.SetResourceBuilder(resourceBuilder);
                options.IncludeScopes = true;
                options.AddOtlpExporter(otlp => otlp.Endpoint = new Uri(otelEndpoint));
                options.AddConsoleExporter(); 
            });
        });

        var logger = loggerFactory.CreateLogger<Program>();
        var random = new Random();

        // --- 6. The Main Loop (Simulating Traffic) ---
        Console.WriteLine("--------------------------------------------------");
        Console.WriteLine("Generating randomized traffic (Metrics + Traces)...");

        // We will simulate 3 different "Endpoints" or "Job Types"
        string[] jobTypes = { "checkout", "api-login", "generate-report" };

        try 
        {
            while (true)
            {
                // A. Randomize the scenario
                string currentJobType = jobTypes[random.Next(jobTypes.Length)];
                bool isError = random.Next(0, 100) < 10; // 10% chance of error
                
                // Randomize duration based on job type (Reports are slow, Login is fast)
                int duration = currentJobType switch {
                    "generate-report" => random.Next(2, 6), // 2-6s
                    "api-login"       => random.Next(1, 3), // 1-3s
                    _                 => random.Next(1, 5)  // others
                };

                // B. Start the Activity (Trace)
                using (var activity = MyActivitySource.StartActivity(currentJobType))
                {
                    // Add semantic tags (good for tracing search)
                    activity?.SetTag("job.type", currentJobType);
                    activity?.SetTag("error", isError);

                    // Simulate work
                    await Task.Delay(TimeSpan.FromSeconds(duration));

                    // C. Record Metrics (The new part!)
                    
                    // 1. Histogram: Record how long it took
                    // We add tags to slice-and-dice data later (e.g. "Show me latency for 'checkout' only")
                    JobDuration.Record(duration, 
                        new KeyValuePair<string, object>("job.type", currentJobType),
                        new KeyValuePair<string, object>("status", isError ? "error" : "success")
                    );

                    // 2. Counter: Increment the count
                    JobCounter.Add(1, 
                        new KeyValuePair<string, object>("job.type", currentJobType),
                        new KeyValuePair<string, object>("status", isError ? "error" : "success")
                    );

                    // D. Log the result
                    string logLevel = isError ? "Error" : "Information";
                    string msg = isError ? "Job failed during processing" : "Job completed successfully";
                    
                    logger.Log(
                        isError ? LogLevel.Error : LogLevel.Information,
                        "{Message}. Type: {JobType}, Duration: {Duration}s", 
                        msg, currentJobType, duration
                    );
                } 
            }
        }
        catch (TaskCanceledException) {}
    }
}