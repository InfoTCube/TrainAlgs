# The API together with the client. Build from the main directory: docker build -f API/Dockerfile .
FROM node:24-alpine AS client
WORKDIR /client
COPY client/package.json client/package-lock.json ./
RUN npm ci --ignore-scripts
COPY client .
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY API/API.csproj API/
RUN dotnet restore API/API.csproj
COPY API API
RUN dotnet publish API/API.csproj --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
COPY --from=client /client/dist/client wwwroot
# The database, and in HOME the keys of the links sent by email
RUN mkdir /data && chown $APP_UID /data
ENV HOME=/data ConnectionStrings__DefaultConnection="Data source=/data/database.db"
VOLUME /data
USER $APP_UID
ENTRYPOINT ["dotnet", "API.dll"]
