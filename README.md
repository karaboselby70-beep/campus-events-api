# Campus Events API with a CI/CD Pipeline

![CI/CD](https://github.com/karaboselby70-beep/campus-events-api/actions/workflows/ci-cd.yml/badge.svg)

A small **ASP.NET Core 8** REST API for campus events, used to show a complete **CI/CD pipeline**: every push is formatted-checked, built and tested; the app is packaged as a **Docker** image, started and smoke-tested inside the pipeline; and on `main` the image is published to the **GitHub Container Registry** and can be deployed automatically.

Everything runs on free tiers: GitHub Actions and GHCR are free for public repositories.

![Swagger UI of the running container](docs/swagger.png)

*Screenshot of the API running in its Docker container.*

## The pipeline

```mermaid
flowchart LR
    A[Push or pull request] --> B[Restore + format check]
    B --> C[Build]
    C --> D[11 xUnit tests + coverage]
    D --> E[Docker build]
    E --> F[Start container + smoke test]
    F -->|main only| G[Push image to GHCR\n:sha and :latest]
    G -->|main only| H[Deploy hook\ne.g. Render]
```

| Stage | What it does | Why |
|---|---|---|
| **test** | `dotnet format --verify-no-changes`, build, `dotnet test` with code coverage, test results uploaded as an artifact | Broken or messy code never gets further |
| **docker** | Multi-stage build with layer caching, then runs the container and calls `/health`, `/version` and a real `POST` | Proves the *image* works, not just the code |
| **publish** | On `main`, pushes `ghcr.io/karaboselby70-beep/campus-events-api` tagged with the commit SHA and `latest` | Every release can be traced to a commit and rolled back |
| **deploy** | On `main`, calls a deploy hook stored as a secret. Skips cleanly if none is set | Continuous deployment without keeping passwords in the code |

Other DevOps practices in this repo:

- **Multi-stage Dockerfile:** built with the 800 MB SDK, shipped on a 163 MB Alpine runtime image
- **Non-root container** and a Docker `HEALTHCHECK`
- **Build-time version:** the commit SHA is baked in and shown at `/version`, so you can see what's live
- **Dependabot** keeps NuGet packages, the Docker base image and the Actions up to date
- **Least-privilege tokens:** only the publish job gets `packages: write`

## The API

| Method | Path | Description |
|---|---|---|
| GET | `/health` | Health check |
| GET | `/version` | Commit SHA the image was built from |
| GET | `/api/events?upcoming=true` | List events, soonest first |
| GET | `/api/events/{id}` | One event |
| POST | `/api/events` | Create an event (validated: title, venue, future date, capacity 1 to 5000) |
| POST | `/api/events/{id}/register` | Take a spot. Returns 409 when full |
| DELETE | `/api/events/{id}` | Delete an event |

Registration is thread-safe: a test fires 500 parallel registrations at a 100-seat event and checks exactly 100 succeed.

## Run it

**With Docker**

```bash
git clone https://github.com/karaboselby70-beep/campus-events-api.git
cd campus-events-api
docker compose up --build          # http://localhost:8080 opens Swagger
```

**With the .NET 8 SDK**

```bash
dotnet test
dotnet run --project src/CampusEvents.Api
```

**From the published image** (after the pipeline has run on `main`)

```bash
docker run -p 8080:8080 ghcr.io/karaboselby70-beep/campus-events-api:latest
```

### Turning on deployment (optional)

1. Create a free web service on [Render](https://render.com) from the image `ghcr.io/karaboselby70-beep/campus-events-api:latest`.
2. Copy its deploy hook URL.
3. In this repo, go to **Settings → Secrets and variables → Actions**, add a secret called `RENDER_DEPLOY_HOOK_URL` with that URL.

The next push to `main` deploys automatically.

## Project structure

```
campus-events-api/
├── src/CampusEvents.Api/          # minimal API, validation, in-memory store
├── tests/CampusEvents.Api.Tests/  # xUnit: store unit tests + WebApplicationFactory API tests
├── Dockerfile                     # multi-stage, non-root, healthcheck
├── docker-compose.yml
└── .github/
    ├── workflows/ci-cd.yml        # test → docker → publish → deploy
    └── dependabot.yml
```

## Tech

C#, ASP.NET Core 8 minimal APIs, xUnit, WebApplicationFactory, Swagger, Docker, GitHub Actions, GitHub Container Registry, Dependabot.

## Author

**Karabo Selby Motsheudi**, IT graduate (Diploma in IT in Software Development, The IIE Rosebank College)
[LinkedIn](https://www.linkedin.com/in/karabo-selby-motsheudi) · [GitHub](https://github.com/karaboselby70-beep)

License: MIT
