
# OpenTelemetry .NET Playground

A simple, containerized "Hello World" environment for exploring OpenTelemetry (OTEL) with .NET.

This project demonstrates a complete Observability pipeline running locally using Docker Compose. It simulates a real-world architecture with an **Edge Agent** (Collector) forwarding data to a **Central Gateway** (Collector), which then distributes logs to **Loki** and metrics to **Prometheus**, all visualized in **Grafana**.

## 🏗 Architecture

The setup follows the "Agent -> Gateway" production pattern:

```mermaid
graph LR
    App[DummyApp (.NET)] -->|OTLP| Agent[OTEL Agent (Edge)]
    Agent -->|OTLP| Central[OTEL Central (Gateway)]
    
    subgraph Observability Stack
    Central -->|OTLP HTTP| Loki[(Loki)]
    Prometheus[(Prometheus)] -->|Scrape| Central
    Grafana[Grafana] --> Loki
    Grafana --> Prometheus
    end

```

* **DummyApp**: A .NET 8 console app that generates random logs (Infos/Errors) and metrics (Counters/Histograms).
* **OTEL Agent**: Sidecar collector that receives data from the app.
* **OTEL Central**: Aggregates data, exposes a Prometheus scrape endpoint, and pushes logs to Loki.
* **Loki**: Stores logs.
* **Prometheus**: Stores metrics.
* **Grafana**: Visualizes everything.

---

## 🚀 Prerequisites

* **Docker Desktop** (running Linux containers).
* **.NET 8.0 SDK** (Only if you want to run the app outside Docker).

---

## 🛠️ Getting Started

### 1. Network Setup

Create the shared network for the containers to communicate:

```bash
docker network create monitoring-network

```

### 2. Run the Stack

This project uses a "Compose of Composes" to launch all services at once. From the root directory:

```bash
docker compose up -d --build

```

This will spin up:

* `dummy-app-container` (The traffic generator)
* `otel-collector` (Edge agent)
* `otel-central` (Central gateway)
* `loki` (Log storage)
* `prometheus` (Metric storage)
* `grafana` (Dashboard UI)

---

## 📊 How to Verify

### 1. Check the UI

* **Grafana**: [http://localhost:3000](https://localhost:3000)
* *No password required (Anonymous Admin enabled).*


* **Prometheus**: [http://localhost:9090](https://localhost:9090)

### 2. View Logs (Loki)

1. Open Grafana -> **Explore** (Compass icon).
2. Select **Loki** from the dropdown.
3. Run query: `{service_name="dummy-app-edge"}` (or just run `{job="otel-central"}`).
4. You should see logs like: *"Job completed successfully. Type: api-login..."*

### 3. View Metrics (Prometheus)

1. Open Grafana -> **Explore**.
2. Select **Prometheus** from the dropdown.
3. Run query: `rate(jobs_processed_total_total[1m])`.
4. You should see a graph of the request throughput.

---

## 💻 Running the App Manually (Optional)

If you want to modify the C# code and run it directly from your terminal (outside Docker) while still feeding the Dockerized stack:

### Prerequisites

Install the required NuGet packages:

```bash
cd DummyApp
dotnet add package OpenTelemetry
dotnet add package OpenTelemetry.Exporter.Console
dotnet add package OpenTelemetry.Exporter.OpenTelemetryProtocol
dotnet add package OpenTelemetry.Extensions.Hosting

```

### Run Command

Use the `OTEL_EXPORTER_OTLP_ENDPOINT` variable to point to your local collector ports:

```bash
# Run Instance A (Talking to Edge Collector on port 4317)
dotnet run --project DummyApp -- -name manual-instance-a

```

---

## 📂 Project Structure

```text
/
├── docker-compose.yaml          # Master compose file
├── DummyApp/                    # .NET Application source
│   ├── Program.cs
│   ├── Dockerfile
│   └── docker-compose.yaml
├── otel_collector/              # Edge Collector Config
├── otel_collector_central/      # Central Collector Config
├── loki/                        # Loki Config
├── prometheus/                  # Prometheus Config
└── grafana/                     # Grafana Config

```

## 📝 Key Concepts Demonstrated

1. **Structured Logging**: Using `{Placeholders}` in C# to send searchable attributes (e.g., `Duration`, `JobType`) to Loki.
2. **Context Propagation**: How `ActivitySource` automatically generates TraceIDs that link logs and traces.
3. **Metrics**: Using `Meter` to generate `Counter` and `Histogram` data.
4. **OTEL Pipeline**: Transforming data (renaming services, adding tags) using OTEL Processors before storage.