FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build

WORKDIR /src

COPY . .

RUN dotnet restore "src/SharedNote.API/SharedNote.API.csproj"

RUN dotnet publish "src/SharedNote.API/SharedNote.API.csproj" --configuration Release --output /app/publish --no-restore


FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=10000

EXPOSE 10000

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "SharedNote.API.dll"]