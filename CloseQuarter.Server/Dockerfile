FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["CloseQuarter.Shared/CloseQuarter.Shared.csproj", "CloseQuarter.Shared/"]
COPY ["CloseQuarter.Server/CloseQuarter.Server.csproj", "CloseQuarter.Server/"]
RUN dotnet restore "CloseQuarter.Server/CloseQuarter.Server.csproj"

COPY . .
WORKDIR "/src/CloseQuarter.Server"
RUN dotnet publish "CloseQuarter.Server.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

EXPOSE 5000/tcp
EXPOSE 5001/udp

ENTRYPOINT ["dotnet", "CloseQuarter.Server.dll"]