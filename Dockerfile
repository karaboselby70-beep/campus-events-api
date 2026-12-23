# ---- build stage: restore, build and publish with the full SDK ----
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
# Copy project files first so `dotnet restore` is cached until dependencies change.
COPY CampusEvents.sln ./
COPY src/CampusEvents.Api/CampusEvents.Api.csproj src/CampusEvents.Api/
COPY tests/CampusEvents.Api.Tests/CampusEvents.Api.Tests.csproj tests/CampusEvents.Api.Tests/
RUN dotnet restore
COPY . .
RUN dotnet publish src/CampusEvents.Api -c Release -o /app --no-restore

# ---- runtime stage: small Alpine image with only the ASP.NET runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS runtime
ARG APP_VERSION=dev
ENV APP_VERSION=$APP_VERSION \
    ASPNETCORE_URLS=http://+:8080
WORKDIR /app
COPY --from=build /app .
# Run as the image's built-in non-root user.
USER app
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=3s --retries=3 CMD wget -qO- http://localhost:8080/health || exit 1
ENTRYPOINT ["dotnet", "CampusEvents.Api.dll"]
