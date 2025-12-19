# Build Stage: Use SDK 9.0
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["DummyApp.csproj", "./"]
RUN dotnet restore "DummyApp.csproj"
COPY . .
RUN dotnet publish "DummyApp.csproj" -c Release -o /app/publish

# Run Stage: Use Runtime 9.0
FROM mcr.microsoft.com/dotnet/runtime:9.0
WORKDIR /app
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "DummyApp.dll"]