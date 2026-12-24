# The headless controller. Build from the repository root: docker build -t nexus-controller .
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Build.targets ./
COPY NexusAPI/ NexusAPI/
COPY NGController/ NGController/
COPY NGController.Headless/ NGController.Headless/
RUN dotnet publish NGController.Headless/NGController.Headless.csproj -c Release -o /app --no-self-contained -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app ./
# Writable by the image's non-root user. A folder mounted over it must be writable by the user the container runs as.
RUN mkdir /data && chown $APP_UID /data
ENV NEXUS_DATA_DIR=/data
VOLUME /data
EXPOSE 3100 3101
USER $APP_UID
ENTRYPOINT ["dotnet", "NGController.dll"]
