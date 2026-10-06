# syntax=docker/dockerfile:1

# =========================================================================
# Stage 1 — build
# Restores and publishes GoArchUI.Core.Api (and everything it references:
# App, Domain, Infra, IoC, Jobs, CrossCutting) in the .NET 10 SDK image.
# =========================================================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the .csproj files first so this layer (the slow one — NuGet
# restore) is cached and skipped on every rebuild unless a dependency
# actually changed, instead of invalidating on any .cs edit.
COPY Directory.Build.props ./
COPY GoArchUI.Core.Api/GoArchUI.Core.Api.csproj GoArchUI.Core.Api/
COPY GoArchUI.Core.App/GoArchUI.Core.App.csproj GoArchUI.Core.App/
COPY GoArchUI.Core.Domain/GoArchUI.Core.Domain.csproj GoArchUI.Core.Domain/
COPY GoArchUI.Core.Infra/GoArchUI.Core.Infra.csproj GoArchUI.Core.Infra/
COPY GoArchUI.Core.IoC/GoArchUI.Core.IoC.csproj GoArchUI.Core.IoC/
COPY GoArchUI.Core.Jobs/GoArchUI.Core.Jobs.csproj GoArchUI.Core.Jobs/
COPY GoArchUI.Core.CrossCutting/GoArchUI.CrossCutting.csproj GoArchUI.Core.CrossCutting/

RUN dotnet restore GoArchUI.Core.Api/GoArchUI.Core.Api.csproj

# Now bring in the rest of the source and publish (Release, no re-restore).
COPY GoArchUI.Core.Api/ GoArchUI.Core.Api/
COPY GoArchUI.Core.App/ GoArchUI.Core.App/
COPY GoArchUI.Core.Domain/ GoArchUI.Core.Domain/
COPY GoArchUI.Core.Infra/ GoArchUI.Core.Infra/
COPY GoArchUI.Core.IoC/ GoArchUI.Core.IoC/
COPY GoArchUI.Core.Jobs/ GoArchUI.Core.Jobs/
COPY GoArchUI.Core.CrossCutting/ GoArchUI.Core.CrossCutting/

RUN dotnet publish GoArchUI.Core.Api/GoArchUI.Core.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# =========================================================================
# Stage 2 — runtime
# Only the ASP.NET Core runtime + published output ship here — no SDK,
# no source, no NuGet cache — which is what keeps this image small.
# =========================================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Run as a non-root user inside the container.
RUN addgroup --system --gid 1000 appgroup \
 && adduser  --system --uid 1000 --ingroup appgroup appuser

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER appuser

ENTRYPOINT ["dotnet", "GoArchUI.Core.Api.dll"]
