# Build from the main directory: docker build -f JudgeAPI/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY JudgeAPI/JudgeAPI.csproj JudgeAPI/
RUN dotnet restore JudgeAPI/JudgeAPI.csproj
COPY JudgeAPI JudgeAPI
RUN dotnet publish JudgeAPI/JudgeAPI.csproj --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=docker:28-cli /usr/local/bin/docker /usr/local/bin/docker
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "JudgeAPI.dll"]
