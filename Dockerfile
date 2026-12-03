# syntax=docker/dockerfile:1

# The image of the app: the API serves the built front-end at the same address (D-016, D-083, D-110).
# The first two stages run on the machine that builds, whatever the target, so no emulation is needed:
# the front-end is the same on every processor, and .NET publishes for the target with -a.

FROM --platform=$BUILDPLATFORM node:26.14-alpine AS web
WORKDIR /src/web
# The dependencies first, so a change in the code reuses this layer
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0.404-noble AS api
ARG TARGETARCH
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Finnanzze.Domain/Finnanzze.Domain.csproj src/Finnanzze.Domain/
COPY src/Finnanzze.Api/Finnanzze.Api.csproj src/Finnanzze.Api/
RUN dotnet restore src/Finnanzze.Api -a $TARGETARCH
COPY src/ src/
RUN dotnet publish src/Finnanzze.Api --no-restore -a $TARGETARCH -c Release -o /app
# The final image has no shell to create folders, so the folder of the keys is created here
RUN mkdir -p /data/keys

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /src/web/dist ./wwwroot
# A new volume copies this owner, so the app, which does not run as root, can write the keys
COPY --from=api --chown=$APP_UID /data /data

ENV ASPNETCORE_ENVIRONMENT=Production \
    DataProtection__KeysPath=/data/keys
EXPOSE 8080
USER $APP_UID

HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 \
    CMD ["dotnet", "Finnanzze.Api.dll", "healthcheck"]
ENTRYPOINT ["dotnet", "Finnanzze.Api.dll"]
