# PortfolioAnalyzer

PortfolioAnalyzer is a full-stack portfolio management and analytics application for tracking investments, reviewing transaction history, understanding portfolio performance, and exploring allocation changes.

It combines an ASP.NET Core REST API, Blazor WebAssembly, Entity Framework Core, SQLite, SignalR, and MudBlazor in a .NET 10 solution. Bundled CSV data provides an immediately usable demonstration portfolio with historical prices and transactions.

## Business problem

Investors and portfolio managers need to understand more than a list of holdings. They need to know the current value of their positions, how cost basis and gains have changed, which sectors dominate the portfolio, how investments move together, and what trades would be required to reach an allocation target.

PortfolioAnalyzer brings these concerns into one application. It turns recorded buy and sell transactions into calculated positions and gains, combines historical and live price data, and presents both current-state and decision-support information through an interactive web interface.

## Key features

- **Portfolio dashboard** for total market value, cost basis, unrealized gain/loss, realized gain/loss, portfolio value over time, and sector allocation
- **Holdings view** with ticker, company, sector, quantity, average cost, latest price, market value, and gain/loss details
- **Transaction management** for adding buys and sells, including date, quantity, and execution price
- **Sell validation** against holdings at the selected transaction date
- **Historical security detail** with a Razor/SVG candlestick chart and 10-period/30-period moving averages
- **Performance analytics** including CAGR, annualized volatility, Sharpe ratio, maximum drawdown, and portfolio value history
- **Correlation analysis** with a visual daily-return correlation matrix
- **Sector allocation** reporting
- **Rebalancing suggestions** that compare current and target weights and identify buy, sell, or hold actions
- **Live price updates** broadcast through SignalR every three seconds
- **Responsive MudBlazor interface** with navigation, tables, cards, charts, forms, alerts, dialogs/providers, and snackbars

## Technology stack

| Area | Technologies |
|---|---|
| Runtime | .NET 10 |
| Backend | ASP.NET Core Web API, ASP.NET Core SignalR |
| Frontend | Blazor WebAssembly |
| UI | MudBlazor 7.15.0 |
| Data access | Entity Framework Core 10, Microsoft.Data.Sqlite |
| Database | SQLite |
| Shared contracts | C# DTO and record library shared by the API and client |
| Visualization | MudBlazor charts and custom Razor/SVG charts |

## Solution structure

```text
PortfolioAnalyzer/
├── backend/PortfolioApi/
│   ├── BackgroundServices/       # Simulated live price feed
│   ├── Controllers/              # REST API endpoints
│   ├── Data/                     # DbContext, seed logic, and CSV data
│   ├── Hubs/                     # SignalR price hub
│   ├── Models/                   # EF Core domain entities
│   └── Services/                 # Positions, analytics, rebalancing, live prices
├── frontend/PortfolioClient/
│   ├── Components/               # Candlestick and correlation visualizations
│   ├── Layout/                   # Application shell and navigation
│   ├── Pages/                    # Dashboard and feature pages
│   ├── Services/                 # REST clients and shared frontend state
│   └── wwwroot/                  # Blazor host page and static assets
├── Shared/PortfolioAnalyzer.Shared/
│   └── Dtos.cs                   # Shared API contracts and DTOs
└── PortfolioAnalyzer.slnx
```

## Architecture overview

```mermaid
flowchart LR
	Browser[Blazor WebAssembly browser app]

	subgraph Frontend
		Browser
		Mud[MudBlazor UI]
		HTTP[Typed HttpClient services]
		SignalRClient[SignalR client]
		State[Portfolio state service]
	end

	subgraph Backend
		API[ASP.NET Core REST controllers]
		Services[Domain and analytics services]
		EF[Entity Framework Core]
		Hub[SignalR PriceHub]
		Simulator[Hosted price simulator]
		SQLite[(SQLite portfolio.db)]
	end

	Browser --> Mud
	HTTP --> API
	SignalRClient --> Hub
	API --> Services
	Services --> EF
	EF --> SQLite
	Simulator --> Services
	Simulator --> Hub
	Hub --> SignalRClient
	API --> State
```

The solution is organized into three projects:

1. **PortfolioApi** exposes REST endpoints and a SignalR hub, coordinates domain services, and persists data through EF Core.
2. **PortfolioClient** is a Blazor WebAssembly application that provides the user interface and communicates with the API.
3. **PortfolioAnalyzer.Shared** contains the C# contracts exchanged between frontend and backend.

## Frontend and backend communication

The frontend uses typed `HttpClient` services for normal data operations:

- Portfolio summaries
- Securities and historical prices
- Transactions
- Performance and correlation analytics
- Sector allocation and rebalancing calculations

API requests are JSON over HTTP and use the base address configured in `frontend/PortfolioClient/wwwroot/appsettings.json`. SignalR is kept separate from regular REST communication and is used specifically for live price streaming.

The backend accepts loopback origins for local CORS development and maps the real-time hub to `/hubs/prices`. The Blazor client connects to that hub using `HubConnectionBuilder`, receives `ReceivePriceUpdate` messages, and updates the shared portfolio state automatically.

## Real-time price functionality

A hosted background service initializes an in-memory live-price cache from the latest historical closing price for each security. It then updates every configured security at a fixed three-second interval with a random change of up to 0.4% per tick.

The server publishes a `LivePriceUpdate` for all connected clients through the `PriceHub`. The WebAssembly client:

- Displays a Live/Connecting status indicator
- Supports automatic reconnect behavior
- Updates the latest price, market value, and unrealized gain/loss for held positions
- Refreshes the affected UI without requiring a REST call for every price tick

Live prices are simulation data and are not persisted to SQLite. The historical database and transaction ledger remain the source of portfolio and analytics history.

## Data model and calculations

The SQLite database contains:

- **Securities**: ticker, company name, sector, and relationships to price history and transactions
- **PriceBars**: OHLC prices and volume keyed by security and date
- **Transactions**: buy/sell type, date, quantity, execution price, and security

Positions are calculated from the transaction ledger rather than stored as a separate balance. The position service uses weighted-average cost, tracks quantities and realized gain/loss, and prevents inconsistent sell quantities where possible.

The analytics service calculates portfolio value over time by replaying transactions against daily closing prices. It derives CAGR, annualized volatility, Sharpe ratio, and maximum drawdown from that history. The correlation service computes Pearson correlations between daily return series.

Entity Framework Core is configured with decimal precision for financial values, a unique ticker index, a unique security/date price index, and database constraints for related records. On startup, `DbInitializer` creates the database and seeds it from the CSV files only when no securities exist.

## REST API

| Method | Route | Purpose |
|---|---|---|
| `GET` | `/api/portfolio/summary` | Calculate the portfolio summary and current positions |
| `GET` | `/api/securities` | List securities |
| `GET` | `/api/securities/{ticker}/prices?days=180` | Get recent historical OHLC price bars |
| `GET` | `/api/transactions` | List transactions |
| `POST` | `/api/transactions` | Create a buy or sell transaction |
| `GET` | `/api/analytics/performance` | Get portfolio performance metrics |
| `GET` | `/api/analytics/correlation` | Get the daily-return correlation matrix |
| `GET` | `/api/analytics/sector-allocation` | Get allocation grouped by sector |
| `POST` | `/api/analytics/rebalance` | Calculate buy/sell suggestions for target weights |
| SignalR | `/hubs/prices` | Stream live `ReceivePriceUpdate` messages |

## Local setup

### Prerequisites

- .NET 10 SDK
- Visual Studio 2026 or a terminal that supports `dotnet`
- A modern web browser

### 1. Clone the repository

```bash
git clone https://github.com/Shavkats/PortfolioAnalyzer.git
cd PortfolioAnalyzer
```

### 2. Restore and run the API

Open a terminal in the repository root:

```bash
dotnet restore PortfolioAnalyzer.slnx
dotnet run --project backend/PortfolioApi/PortfolioApi.csproj
```

The development API uses:

- HTTPS: `https://localhost:7050`
- HTTP: `http://localhost:5050`

On first startup, EF Core creates `backend/PortfolioApi/portfolio.db` and loads the bundled CSV data. The data is seeded only once, when the securities table is empty.

### 3. Run the Blazor WebAssembly frontend

Open a second terminal:

```bash
dotnet run --project frontend/PortfolioClient/PortfolioClient.csproj
```

The development frontend uses:

- HTTPS: `https://localhost:7100`
- HTTP: `http://localhost:5100`

Open `https://localhost:7100` in the browser.

The frontend's API address is `https://localhost:7050/` by default. If either launch profile is changed, update `frontend/PortfolioClient/wwwroot/appsettings.json` or use a matching environment-specific configuration.

### Visual Studio

Open `PortfolioAnalyzer.slnx`, set both `PortfolioApi` and `PortfolioClient` as startup projects if needed, and run the solution using HTTPS launch profiles.

## Configuration

| File | Purpose |
|---|---|
| `backend/PortfolioApi/appsettings.json` | SQLite connection string and general logging |
| `backend/PortfolioApi/appsettings.Development.json` | Development logging overrides |
| `backend/PortfolioApi/Properties/launchSettings.json` | API HTTP/HTTPS development URLs |
| `frontend/PortfolioClient/wwwroot/appsettings.json` | Frontend API base URL |
| `frontend/PortfolioClient/Properties/launchSettings.json` | Blazor WebAssembly development URLs |

The default SQLite connection is:

```text
Data Source=portfolio.db
```

SQLite is a file-based database, so no separate database server is required for local use.

## Screenshots

> Replace the placeholders below with repository-relative images from the running application.

### Dashboard

![Portfolio dashboard placeholder](docs/screenshots/dashboard.png)

### Holdings and live prices

![Holdings placeholder](docs/screenshots/holdings.png)

### Transaction entry

![Transactions placeholder](docs/screenshots/transactions.png)

### Performance analytics

![Analytics placeholder](docs/screenshots/analytics.png)

### Rebalancing

![Rebalancing placeholder](docs/screenshots/rebalancing.png)

### Security price history

![Security chart placeholder](docs/screenshots/security-detail.png)

## License

License information has not been included in this repository.
