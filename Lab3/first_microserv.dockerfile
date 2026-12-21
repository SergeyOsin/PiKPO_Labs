FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["./FoodSelectionAPI/FoodSelection.csproj", "FoodSelectionAPI/"]
RUN dotnet restore "FoodSelectionAPI/FoodSelection.csproj"

COPY ["./FoodSelectionAPI/", "FoodSelectionAPI/"]
WORKDIR "/src/FoodSelectionAPI"
RUN dotnet publish "./FoodSelection.csproj" -c Release -o /app/publish /p:UseAppHost=false


FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "FoodSelection.dll"]